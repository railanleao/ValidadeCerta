using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ValidadeCerta.Domain.Entities;

namespace ValidadeCerta.Infrastructure.Persistence.Configurations;

public class CounterSaleConfiguration : IEntityTypeConfiguration<CounterSale>
{
    public void Configure(EntityTypeBuilder<CounterSale> builder)
    {
        builder.ToTable("counter_sales");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.UnitPrice).HasPrecision(10, 2);
        builder.Property(s => s.OriginalUnitPrice).HasPrecision(10, 2);
        builder.Property(s => s.EstimatedWeightKg).HasPrecision(10, 3);

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(s => s.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Store>()
            .WithMany()
            .HasForeignKey(s => s.StoreId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(s => new { s.ProductId, s.SoldAt });
        builder.HasIndex(s => new { s.StoreId, s.SoldAt });

        builder.Ignore(s => s.RecoveredAmount);
    }
}
