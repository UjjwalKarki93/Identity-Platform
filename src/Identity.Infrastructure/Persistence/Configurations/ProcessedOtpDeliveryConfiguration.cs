using Identity.Infrastructure.Persistence.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.Persistence.Configurations;

public sealed class ProcessedOtpDeliveryConfiguration : IEntityTypeConfiguration<ProcessedOtpDelivery>
{
    public void Configure(EntityTypeBuilder<ProcessedOtpDelivery> builder)
    {
        builder.ToTable("otp_delivery_processed");
        builder.HasKey(x => x.MessageId);
        builder.Property(x => x.MessageId).HasColumnName("message_id").ValueGeneratedNever();
        builder.Property(x => x.ProcessedAt).HasColumnName("processed_at").IsRequired();
    }
}
