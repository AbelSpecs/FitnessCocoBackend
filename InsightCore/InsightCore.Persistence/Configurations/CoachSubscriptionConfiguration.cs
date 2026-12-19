using InsightCore.Domain.Entities;
using InsightCore.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InsightCore.Persistence.Configurations
{
    public class CoachSubscriptionConfiguration : IEntityTypeConfiguration<CoachSubscription>
    {
        public void Configure(EntityTypeBuilder<CoachSubscription> builder)
        {
            builder.ToTable("CoachSubscriptions");

            builder.HasKey(s => s.Id);

            builder.Property(s => s.BillingCycle)
                   .IsRequired()
                   .HasConversion<string>()
                   .HasMaxLength(20)
                   .HasDefaultValue(BillingCycle.Monthly);

            builder.Property(s => s.Status)
                   .IsRequired()
                   .HasConversion<string>()
                   .HasMaxLength(20)
                   .HasDefaultValue(SubscriptionStatus.Active);

            builder.Property(s => s.StartsAt)
                   .IsRequired()
                   .HasColumnType("timestamptz");

            builder.Property(s => s.EndsAt)
                   .IsRequired()
                   .HasColumnType("timestamptz");

            builder.Property(s => s.GraceEndsAt)
                   .HasColumnType("timestamptz");

            builder.Property(s => s.LockedPriceUsd)
                   .HasPrecision(10, 2);

            builder.Property(s => s.Notes)
                   .HasColumnType("text");

            builder.Property(s => s.CreatedAt)
                   .IsRequired()
                   .HasColumnType("timestamptz");

            builder.Property(s => s.UpdatedAt)
                   .HasColumnType("timestamptz");

            builder.HasIndex(s => s.CoachId)
                   .HasDatabaseName("IX_CoachSubscriptions_CoachId");

            builder.HasIndex(s => new { s.Status, s.EndsAt })
                   .HasDatabaseName("IX_CoachSubscriptions_Status_EndsAt");

            builder.HasIndex(s => s.PlanId)
                   .HasDatabaseName("IX_CoachSubscriptions_PlanId");

            builder.HasIndex(s => s.CoachId)
                   .IsUnique()
                   .HasDatabaseName("UX_CoachSubscriptions_SingleActive")
                   .HasFilter("\"Status\" IN ('Active', 'GracePeriod')");

            builder.HasOne(s => s.Coach)
                   .WithMany()
                   .HasForeignKey(s => s.CoachId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(s => s.Plan)
                   .WithMany()
                   .HasForeignKey(s => s.PlanId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(s => s.LastPayment)
                   .WithMany()
                   .HasForeignKey(s => s.LastPaymentId)
                   .IsRequired(false)
                   .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
