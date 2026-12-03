using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ValidadeCerta.Domain.Entities;
using ValidadeCerta.Domain.ValueObjects;

namespace ValidadeCerta.Infrastructure.Persistence.Configurations;

public class StoreConfiguration : IEntityTypeConfiguration<Store>
{
    public void Configure(EntityTypeBuilder<Store> builder)
    {
        builder.ToTable("stores");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.Name).HasMaxLength(120).IsRequired();
        builder.Property(s => s.Type).HasMaxLength(60).IsRequired();
        builder.Property(s => s.Address).HasMaxLength(250).IsRequired();
        builder.Property(s => s.WhatsApp).HasColumnName("whatsapp").HasMaxLength(20).IsRequired();
        builder.Property(s => s.OpeningHours).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Document).HasMaxLength(20).IsRequired();
        builder.Property(s => s.RejectionReason).HasMaxLength(500);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(30);

        builder.Property(s => s.Location).HasColumnType("geography (point, 4326)").IsRequired();
        builder.HasIndex(s => s.Location).HasMethod("gist");

        builder.Property(s => s.DiscountTiers)
            .HasColumnType("jsonb")
            .HasConversion(DiscountTiersJson.Converter, DiscountTiersJson.Comparer);

        builder.Property(s => s.CheckInToken).HasMaxLength(Store.CheckInTokenLength).IsRequired();
        builder.HasIndex(s => s.CheckInToken).IsUnique();

        builder.HasIndex(s => s.OwnerId).IsUnique();
        builder.HasIndex(s => s.Status);

        builder.Ignore(s => s.CanReceiveReservations);
    }

    private static class DiscountTiersJson
    {
        private sealed record Tier(int DaysRemaining, decimal DiscountPercent);

        public static readonly ValueConverter<ProgressiveDiscountTiers, string> Converter = new(
            tiers => Serialize(tiers),
            json => Deserialize(json));

        public static readonly ValueComparer<ProgressiveDiscountTiers> Comparer = new(
            (a, b) => Serialize(a!) == Serialize(b!),
            tiers => Serialize(tiers).GetHashCode(StringComparison.Ordinal),
            tiers => Deserialize(Serialize(tiers)));

        private static string Serialize(ProgressiveDiscountTiers tiers)
            => JsonSerializer.Serialize(tiers.Tiers.Select(t => new Tier(t.DaysRemaining, t.DiscountPercent)));

        private static ProgressiveDiscountTiers Deserialize(string json)
            => new(JsonSerializer.Deserialize<Tier[]>(json)!.Select(t => new DiscountTier(t.DaysRemaining, t.DiscountPercent)));
    }
}
