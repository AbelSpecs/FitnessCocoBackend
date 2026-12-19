using InsightCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InsightCore.Persistence.Configurations
{
    public class PlanConfiguration : IEntityTypeConfiguration<Plan>
    {
        public void Configure(EntityTypeBuilder<Plan> builder)
        {
            builder.ToTable("Plans");

            builder.HasKey(p => p.Id);

            builder.Property(p => p.Code)
                   .IsRequired()
                   .HasMaxLength(50);

            builder.HasIndex(p => p.Code)
                   .IsUnique();

            builder.Property(p => p.Name)
                   .IsRequired()
                   .HasMaxLength(100);

            builder.Property(p => p.Description)
                   .HasColumnType("text");

            builder.Property(p => p.MonthlyPriceUsd)
                   .HasPrecision(10, 2);

            builder.Property(p => p.QuarterlyPriceUsd)
                   .HasPrecision(10, 2);

            builder.Property(p => p.YearlyPriceUsd)
                   .HasPrecision(10, 2);

            builder.Property(p => p.CreatedAt)
                   .IsRequired()
                   .HasColumnType("timestamptz");

            builder.Property(p => p.UpdatedAt)
                   .HasColumnType("timestamptz");

            builder.HasIndex(p => p.IsActive)
                   .HasDatabaseName("IX_Plans_IsActive");
        }
    }
}
