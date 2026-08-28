using Identity.Infrastructure.Persistence.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.Persistence.Configurations;

public sealed class SecurityAuditRecordConfiguration : IEntityTypeConfiguration<SecurityAuditRecord>
{
    public void Configure(EntityTypeBuilder<SecurityAuditRecord> builder)
    {
        builder.ToTable("security_audit_events");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.EventName).HasColumnName("event_name").HasMaxLength(128).IsRequired();
        builder.Property(x => x.OccurredAt).HasColumnName("occurred_at").IsRequired();
        builder.Property(x => x.ChallengeId).HasColumnName("challenge_id");
        builder.Property(x => x.UserId).HasColumnName("user_id");
        builder.Property(x => x.Purpose).HasColumnName("purpose").HasConversion<int?>();
        builder.Property(x => x.Result).HasColumnName("result").HasMaxLength(64).IsRequired();
        builder.Property(x => x.CorrelationId).HasColumnName("correlation_id").HasMaxLength(128);

        builder.HasIndex(x => x.OccurredAt)
            .HasDatabaseName("ix_security_audit_events_occurred_at");

        builder.HasIndex(x => new { x.EventName, x.OccurredAt })
            .HasDatabaseName("ix_security_audit_events_event_occurred");
    }
}
