using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ValidadeCerta.Domain.Entities;
using ValidadeCerta.Domain.Enums;
using ValidadeCerta.Domain.ValueObjects;

namespace ValidadeCerta.Infrastructure.Persistence.Configurations;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("reservations");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.Code)
            .HasConversion(code => code.Value, value => new ReservationCode(value))
            .HasMaxLength(ReservationCode.Length)
            .IsFixedLength();

        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(r => r.PickupMethod).HasConversion<string>().HasMaxLength(30);
        builder.Property(r => r.CancelledBy).HasConversion<string>().HasMaxLength(30);
        builder.Property(r => r.CancellationReason).HasMaxLength(500);
        builder.Property(r => r.UnitPrice).HasPrecision(10, 2);

        builder.Property<uint>("Version").IsRowVersion();

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(r => r.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Store>()
            .WithMany()
            .HasForeignKey(r => r.StoreId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Consumer>()
            .WithMany()
            .HasForeignKey(r => r.ConsumerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.StoreId, r.Code })
            .IsUnique()
            .HasFilter($"status = '{nameof(ReservationStatus.Active)}'");

        builder.HasIndex(r => new { r.ConsumerId, r.Status });
        builder.HasIndex(r => new { r.Status, r.ExpiresAt });
        builder.HasIndex(r => new { r.StoreId, r.CreatedAt });

        builder.Ignore(r => r.TotalPrice);
        builder.Ignore(r => r.PickupDeadline);
        builder.Ignore(r => r.IsActive);
    }
}
