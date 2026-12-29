using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Features.Billing;
using EventMngt.Infrastructure.Identity;
using EventMngt.Infrastructure.Persistence;
using EventMngt.Infrastructure.Persistence.Interceptors;
using EventMngt.Infrastructure.Persistence.Seed;
using EventMngt.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EventMngt.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = DatabaseSelector.ConnectionString(configuration);

        services.AddScoped<AuditSaveChangesInterceptor>();
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure(maxRetryCount: 3);
                sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
            });
            options.AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>());
        });
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddOptions<JwtOptions>().Bind(configuration.GetSection(JwtOptions.Section)).ValidateDataAnnotations();
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.Section));

        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddSingleton<IEmailSender, LoggingEmailSender>();
        services.AddSingleton<IPaymentProofStorage, PaymentProofStorage>();
        services.AddScoped<DbSeeder>();
        return services;
    }
}
