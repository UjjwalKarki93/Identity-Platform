using Identity.Domain.Otp;
using Identity.Domain.Users;
using Identity.Infrastructure.Persistence.Audit;
using Identity.Infrastructure.Persistence.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();

    public DbSet<User> Users => Set<User>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbSet<SecurityAuditRecord> SecurityAuditEvents => Set<SecurityAuditRecord>();

    public DbSet<ProcessedOtpDelivery> ProcessedOtpDeliveries => Set<ProcessedOtpDelivery>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
