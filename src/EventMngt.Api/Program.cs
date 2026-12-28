using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Asp.Versioning;
using EventMngt.Api;
using EventMngt.Api.Infrastructure;
using EventMngt.Api.Middleware;
using EventMngt.Application;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Common.Models;
using EventMngt.Infrastructure;
using EventMngt.Infrastructure.Identity;
using EventMngt.Infrastructure.Persistence;
using EventMngt.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Events;
using Serilog.Sinks.MSSqlServer;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    var config = builder.Configuration;
    // Database:UseTestDatabase picks Event_DB_Tests (true) or the live Event_DB (false)
    var connectionString = DatabaseSelector.ConnectionString(config);

    // ---- JWT signing key: never stored in the repo -------------------------------------------
    if (string.IsNullOrWhiteSpace(config["Jwt:Key"]))
    {
        if (!builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing"))
            throw new InvalidOperationException("Jwt:Key is not set. Set it with the Jwt__Key environment variable (at least 32 characters).");
        config["Jwt:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        Log.Warning("No Jwt:Key configured; using a temporary development key. Tokens stop working when the API restarts. Set one with: dotnet user-secrets set \"Jwt:Key\" \"<32+ chars>\"");
    }
    if (config["Jwt:Key"]!.Length < 32) throw new InvalidOperationException("Jwt:Key must be at least 32 characters.");

    // ---- Logging: console, rolling files and the SystemLogs table ---------------------------
    builder.Host.UseSerilog((ctx, services, lc) =>
    {
        lc.ReadFrom.Configuration(ctx.Configuration)
          .ReadFrom.Services(services)
          .Enrich.FromLogContext()
          .Enrich.WithProperty("Application", "EventMngt.Api")
          .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {CorrelationId} {Message:lj}{NewLine}{Exception}")
          .WriteTo.File("logs/eventmngt-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 30,
              outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {CorrelationId} {SourceContext} {Message:lj}{NewLine}{Exception}");
        if (ctx.Configuration.GetValue("Logging:Database:Enabled", true))
        {
            var columns = new ColumnOptions();
            columns.TimeStamp.ConvertToUtc = true;
            columns.Store.Remove(StandardColumn.Properties);
            lc.WriteTo.MSSqlServer(connectionString,
                new MSSqlServerSinkOptions { TableName = "SystemLogs", SchemaName = "dbo", AutoCreateSqlTable = false, BatchPostingLimit = 50 },
                restrictedToMinimumLevel: LogEventLevel.Warning, columnOptions: columns);
        }
    });

    // ---- Application layers ---------------------------------------------------------------
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(config);
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUser, CurrentUser>();
    builder.Services.AddSingleton<LogQueue>();
    builder.Services.AddHostedService<LogWriterService>();
    builder.Services.AddMemoryCache();

    builder.Services.AddControllers(o =>
        {
            o.Filters.Add<ValidationFilter>();
            o.ModelBinderProviders.Insert(0, new SnakeCaseEnumBinderProvider());
        })
        .AddJsonOptions(o =>
        {
            o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false));
            o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        })
        .ConfigureApiBehaviorOptions(o =>
        {
            // Model-binding errors use the same envelope as everything else.
            o.InvalidModelStateResponseFactory = ctx =>
            {
                var errors = ctx.ModelState.Where(e => e.Value?.Errors.Count > 0)
                    .ToDictionary(e => string.IsNullOrEmpty(e.Key) ? "body" : char.ToLowerInvariant(e.Key.TrimStart('$', '.')[0]) + e.Key.TrimStart('$', '.')[1..],
                        e => e.Value!.Errors.Select(x => string.IsNullOrEmpty(x.ErrorMessage) ? "Invalid value." : x.ErrorMessage).ToArray());
                return new BadRequestObjectResult(ApiResponse.Fail("Some fields need attention.", errors, ctx.HttpContext.TraceIdentifier));
            };
        });
    builder.Services.AddRouting(o => o.LowercaseUrls = true);

    builder.Services.AddApiVersioning(o =>
        {
            o.DefaultApiVersion = new ApiVersion(1, 0);
            o.AssumeDefaultVersionWhenUnspecified = true;
            o.ReportApiVersions = true;
            o.ApiVersionReader = new UrlSegmentApiVersionReader();
        })
        .AddMvc()
        .AddApiExplorer(o =>
        {
            o.GroupNameFormat = "'v'VVV";
            o.SubstituteApiVersionInUrl = true;
        });

    // ---- Authentication & authorisation --------------------------------------------------
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(o =>
        {
            var jwt = config.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
            o.MapInboundClaims = false;
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwt.Issuer,
                ValidateAudience = true,
                ValidAudience = jwt.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30),
                NameClaimType = "name",
                RoleClaimType = System.Security.Claims.ClaimTypes.Role,
            };
            o.Events = new JwtBearerEvents
            {
                // Tokens stop working at once after a password change, logout-all, suspension or account closure.
                OnTokenValidated = async ctx =>
                {
                    var sub = ctx.Principal?.FindFirst("sub")?.Value;
                    var stamp = ctx.Principal?.FindFirst(AppClaims.SecurityStamp)?.Value;
                    if (!Guid.TryParse(sub, out var userId) || stamp is null)
                    {
                        ctx.Fail("Invalid token.");
                        return;
                    }
                    var cache = ctx.HttpContext.RequestServices.GetRequiredService<IMemoryCache>();
                    var key = UserSessionCache.Key(userId);
                    if (!cache.TryGetValue(key, out string? current))
                    {
                        var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                        current = await db.Users.AsNoTracking()
                            .Where(u => u.Id == userId && u.Status == EventMngt.Domain.Enums.AccountStatus.Active)
                            .Select(u => u.SecurityStamp).FirstOrDefaultAsync(ctx.HttpContext.RequestAborted) ?? string.Empty;
                        cache.Set(key, current, UserSessionCache.Lifetime);
                    }
                    if (current != stamp) ctx.Fail("This session has ended. Please sign in again.");
                },
                OnChallenge = async ctx =>
                {
                    ctx.HandleResponse();
                    ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    var json = ctx.HttpContext.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.JsonSerializerOptions;
                    await ctx.Response.WriteAsJsonAsync(ApiResponse.Fail("Please sign in to continue.", traceId: ctx.HttpContext.TraceIdentifier), json);
                },
                OnForbidden = async ctx =>
                {
                    ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                    var json = ctx.HttpContext.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.JsonSerializerOptions;
                    await ctx.Response.WriteAsJsonAsync(ApiResponse.Fail("You don't have permission to do that.", traceId: ctx.HttpContext.TraceIdentifier), json);
                },
            };
        });
    builder.Services.AddAuthorization();

    // ---- CORS -----------------------------------------------------------------------------
    var origins = config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    // In Development any http://localhost:<port> is allowed too, so the site still works when Nuxt picks 3001, 3002...
    var allowAnyLocalhost = builder.Environment.IsDevelopment();
    builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
        .SetIsOriginAllowed(origin => origins.Contains(origin, StringComparer.OrdinalIgnoreCase)
            || (allowAnyLocalhost && Uri.TryCreate(origin, UriKind.Absolute, out var u) && u.IsLoopback))
        .AllowAnyHeader().AllowAnyMethod()
        .WithExposedHeaders(CorrelationIdMiddleware.Header, "api-supported-versions", "Retry-After")));

    // ---- Rate limiting ----------------------------------------------------------------------
    builder.Services.AddRateLimiter(o =>
    {
        o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        static string Ip(HttpContext c) => c.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(c =>
            RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new FixedWindowRateLimiterOptions { PermitLimit = config.GetValue("RateLimiting:GlobalPerMinute", 300), Window = TimeSpan.FromMinutes(1) }));
        o.AddPolicy(RateLimits.Auth, c => RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new FixedWindowRateLimiterOptions { PermitLimit = config.GetValue("RateLimiting:AuthPerMinute", 10), Window = TimeSpan.FromMinutes(1) }));
        o.AddPolicy(RateLimits.Forms, c => RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new FixedWindowRateLimiterOptions { PermitLimit = config.GetValue("RateLimiting:FormsPerMinute", 5), Window = TimeSpan.FromMinutes(1) }));
        o.AddPolicy(RateLimits.Uploads, c => RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new FixedWindowRateLimiterOptions { PermitLimit = config.GetValue("RateLimiting:UploadsPerMinute", 30), Window = TimeSpan.FromMinutes(1) }));
        o.OnRejected = async (ctx, ct) =>
        {
            if (ctx.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry)) ctx.HttpContext.Response.Headers.RetryAfter = ((int)retry.TotalSeconds).ToString();
            await ctx.HttpContext.Response.WriteAsJsonAsync(ApiResponse.Fail("Too many requests. Please wait a moment and try again.", traceId: ctx.HttpContext.TraceIdentifier), ct);
        };
    });

    // ---- Misc --------------------------------------------------------------------------------
    builder.Services.AddResponseCompression(o =>
    {
        o.EnableForHttps = true;
        o.Providers.Add<BrotliCompressionProvider>();
        o.Providers.Add<GzipCompressionProvider>();
    });
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.KnownNetworks.Clear();
        o.KnownProxies.Clear();
    });
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<AppDbContext>("database", HealthStatus.Unhealthy, ["ready"]);

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(o =>
    {
        o.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "EventMngt API",
            Version = "v1",
            Description = "Event planning and vendor marketplace API. Every response uses { success, message, data, errors, traceId }. " +
                          "There is no HTTP DELETE: deleting is POST .../{id}/delete, which sets IsActiveStatus = false.",
        });
        o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Paste the accessToken from /api/v1/auth/login.",
        });
        o.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = [],
        });
        foreach (var xml in Directory.GetFiles(AppContext.BaseDirectory, "EventMngt.*.xml")) o.IncludeXmlComments(xml);
        o.CustomSchemaIds(t => t.FullName?.Replace("+", "."));
        o.SupportNonNullableReferenceTypes();
    });

    builder.Services.Configure<EventMngt.Application.Common.Models.AppUrlOptions>(config.GetSection(EventMngt.Application.Common.Models.AppUrlOptions.Section));
    builder.Services.Configure<EventMngt.Application.Common.Models.PaymentOptions>(config.GetSection(EventMngt.Application.Common.Models.PaymentOptions.Section));

    var app = builder.Build();
    Log.Information("Database: {Name} ({Database})", DatabaseSelector.ConnectionName(config),
        new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString).InitialCatalog);

    // ---- Database: migrate and seed when configured --------------------------------------
    using (var scope = app.Services.CreateScope())
    {
        var seed = scope.ServiceProvider.GetRequiredService<IOptions<SeedOptions>>().Value;
        if (seed.MigrateOnStartup)
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            // SQL Server Express creates databases with AUTO_CLOSE ON, which makes the first request after idle time out.
            await db.Database.ExecuteSqlRawAsync(
                "IF DATABASEPROPERTYEX(DB_NAME(), 'IsAutoClose') = 1 EXEC(N'ALTER DATABASE CURRENT SET AUTO_CLOSE OFF')");
            await scope.ServiceProvider.GetRequiredService<DbSeeder>().SeedAsync();
        }
    }

    // ---- Pipeline ------------------------------------------------------------------------------
    app.UseForwardedHeaders();
    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseMiddleware<SecurityHeadersMiddleware>();
    app.UseSerilogRequestLogging(o => o.GetLevel = (ctx, _, ex) => ex is not null || ctx.Response.StatusCode >= 500 ? LogEventLevel.Error : LogEventLevel.Information);
    app.UseResponseCompression();
    if (!app.Environment.IsDevelopment()) app.UseHsts();
    if (config.GetValue("UseHttpsRedirection", false)) app.UseHttpsRedirection();

    app.UseStaticFiles();
    app.UseCors();
    app.UseAuthentication();
    app.UseMiddleware<RequestLoggingMiddleware>();
    app.UseMiddleware<ExceptionHandlingMiddleware>();
    app.UseRateLimiter();
    app.UseAuthorization();

    if (app.Environment.IsDevelopment() || config.GetValue("Swagger:Enabled", false))
    {
        app.UseSwagger();
        app.UseSwaggerUI(o =>
        {
            o.SwaggerEndpoint("/swagger/v1/swagger.json", "EventMngt API v1");
            o.DocumentTitle = "EventMngt API";
            o.EnablePersistAuthorization();
        });
    }

    app.MapControllers();
    app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
    app.MapHealthChecks("/health", new() { Predicate = c => c.Tags.Contains("ready") });
    app.MapGet("/", () => Results.Redirect(app.Environment.IsDevelopment() ? "/swagger" : "/health")).ExcludeFromDescription();

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "The API failed to start");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

/// <summary>Entry point (public for integration tests).</summary>
public partial class Program;
