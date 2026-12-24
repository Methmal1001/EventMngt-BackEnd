using EventMngt.Domain.Entities.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventMngt.Infrastructure.Persistence.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.Property(x => x.EntityName).HasMaxLength(100).IsRequired();
        b.Property(x => x.EntityId).HasMaxLength(64).IsRequired();
        b.Property(x => x.UserEmail).HasMaxLength(256);
        b.Property(x => x.IpAddress).HasMaxLength(64);
        b.Property(x => x.CorrelationId).HasMaxLength(64);
        b.HasIndex(x => new { x.EntityName, x.EntityId });
        b.HasIndex(x => x.UserId);
    }
}

public sealed class ApiRequestLogConfiguration : IEntityTypeConfiguration<ApiRequestLog>
{
    public void Configure(EntityTypeBuilder<ApiRequestLog> b)
    {
        b.Property(x => x.CorrelationId).HasMaxLength(64).IsRequired();
        b.Property(x => x.Method).HasMaxLength(10).IsRequired();
        b.Property(x => x.Path).HasMaxLength(500).IsRequired();
        b.Property(x => x.QueryString).HasMaxLength(2000);
        b.Property(x => x.IpAddress).HasMaxLength(64);
        b.Property(x => x.UserAgent).HasMaxLength(512);
        b.HasIndex(x => x.CorrelationId);
        b.HasIndex(x => x.StatusCode);
    }
}

public sealed class ErrorLogConfiguration : IEntityTypeConfiguration<ErrorLog>
{
    public void Configure(EntityTypeBuilder<ErrorLog> b)
    {
        b.Property(x => x.CorrelationId).HasMaxLength(64).IsRequired();
        b.Property(x => x.ExceptionType).HasMaxLength(300);
        b.Property(x => x.Path).HasMaxLength(500);
        b.Property(x => x.Method).HasMaxLength(10);
        b.Property(x => x.IpAddress).HasMaxLength(64);
        b.HasIndex(x => x.CorrelationId);
    }
}

public sealed class LoginHistoryConfiguration : IEntityTypeConfiguration<LoginHistory>
{
    public void Configure(EntityTypeBuilder<LoginHistory> b)
    {
        b.ToTable("LoginHistory");
        b.Property(x => x.Email).HasMaxLength(256).IsRequired();
        b.Property(x => x.FailureReason).HasMaxLength(200);
        b.Property(x => x.IpAddress).HasMaxLength(64);
        b.Property(x => x.UserAgent).HasMaxLength(512);
        b.HasIndex(x => new { x.Email, x.CreatedAtUtc });
        b.HasIndex(x => x.UserId);
    }
}

/// <summary>Matches the column layout the Serilog MSSqlServer sink writes to (the table is created by migrations, not by Serilog).</summary>
public sealed class SystemLogConfiguration : IEntityTypeConfiguration<SystemLog>
{
    public void Configure(EntityTypeBuilder<SystemLog> b)
    {
        b.ToTable("SystemLogs");
        b.Property(x => x.Level).HasMaxLength(16);
        b.Property(x => x.TimeStamp).HasColumnType("datetime2");
        b.HasIndex(x => x.TimeStamp);
    }
}
