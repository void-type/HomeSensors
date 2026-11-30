using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HomeSensors.Model.Utilities.Entities;

public class UtilityBillConfiguration : IEntityTypeConfiguration<UtilityBill>
{
    public void Configure(EntityTypeBuilder<UtilityBill> builder)
    {
        builder.ToTable(nameof(UtilityBill));

        builder.Property(x => x.Cost).HasPrecision(10, 2);
        builder.Property(x => x.Usage).HasPrecision(12, 2);
        builder.Property(x => x.Notes).HasMaxLength(500);

        // One bill per utility per month. Also serves the year and report queries.
        builder.HasIndex(x => new { x.UtilityId, x.Year, x.Month })
            .IsUnique();

        builder.HasOne(x => x.Utility)
            .WithMany(x => x.Bills)
            .HasForeignKey(x => x.UtilityId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
