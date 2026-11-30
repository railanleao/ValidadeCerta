using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ValidadeCerta.Domain.Entities;

namespace ValidadeCerta.Infrastructure.Persistence.Configurations;

public class PartnerInstitutionConfiguration : IEntityTypeConfiguration<PartnerInstitution>
{
    public void Configure(EntityTypeBuilder<PartnerInstitution> builder)
    {
        builder.ToTable("partner_institutions");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.Name).HasMaxLength(120).IsRequired();
        builder.Property(i => i.Contact).HasMaxLength(120).IsRequired();
        builder.Property(i => i.Address).HasMaxLength(250).IsRequired();
    }
}
