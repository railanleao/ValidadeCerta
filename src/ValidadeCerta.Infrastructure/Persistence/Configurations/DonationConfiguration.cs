using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ValidadeCerta.Domain.Entities;

namespace ValidadeCerta.Infrastructure.Persistence.Configurations;

public class DonationConfiguration : IEntityTypeConfiguration<Donation>
{
    public void Configure(EntityTypeBuilder<Donation> builder)
    {
        builder.ToTable("donations");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedNever();

        builder.Property(d => d.EstimatedWeightKg).HasPrecision(10, 3);

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(d => d.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Store>()
            .WithMany()
            .HasForeignKey(d => d.StoreId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<PartnerInstitution>()
            .WithMany()
            .HasForeignKey(d => d.InstitutionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(d => new { d.StoreId, d.DonatedAt });
    }
}
