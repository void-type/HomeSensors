using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HomeSensors.Model.Utilities.Entities;

public class UtilityConfiguration : IEntityTypeConfiguration<Utility>
{
    public void Configure(EntityTypeBuilder<Utility> builder)
    {
        builder.ToTable(nameof(Utility));

        builder.Property(x => x.Name).HasMaxLength(100);
        builder.Property(x => x.UsageUnit).HasMaxLength(30);
        builder.Property(x => x.Color).HasMaxLength(20);

        builder.HasIndex(x => x.Order);

        builder.HasIndex(x => x.Name)
            .IsUnique();
    }
}
