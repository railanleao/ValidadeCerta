using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ValidadeCerta.Domain.Entities;

namespace ValidadeCerta.Infrastructure.Persistence.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.Name).HasMaxLength(120).IsRequired();
        builder.Property(p => p.Category).HasMaxLength(60).IsRequired();
        builder.Property(p => p.Unit).HasMaxLength(30).IsRequired();
        builder.Property(p => p.PhotoUrl).HasMaxLength(500).IsRequired();
        builder.Property(p => p.StorageCondition).HasConversion<string>().HasMaxLength(30);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(30);

        builder.Property(p => p.OriginalPrice).HasPrecision(10, 2);
        builder.Property(p => p.CurrentPrice).HasPrecision(10, 2);
        builder.Property(p => p.MinimumPrice).HasPrecision(10, 2);
        builder.Property(p => p.EstimatedWeightKg).HasPrecision(8, 3);

        builder.Property<uint>("Version").IsRowVersion();

        builder.HasOne<Store>()
            .WithMany()
            .HasForeignKey(p => p.StoreId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => new { p.StoreId, p.Status });
        builder.HasIndex(p => new { p.Status, p.ExpirationDate });

        builder.Ignore(p => p.AvailableQuantity);
        builder.Ignore(p => p.SoldQuantity);
        builder.Ignore(p => p.DisplayedDiscountPercent);
    }
}
