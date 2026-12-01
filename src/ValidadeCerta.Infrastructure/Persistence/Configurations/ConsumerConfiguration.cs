using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ValidadeCerta.Domain.Entities;

namespace ValidadeCerta.Infrastructure.Persistence.Configurations;

public class ConsumerConfiguration : IEntityTypeConfiguration<Consumer>
{
    public void Configure(EntityTypeBuilder<Consumer> builder)
    {
        builder.ToTable("consumers");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Name).HasMaxLength(120).IsRequired();
        builder.Property(c => c.Email).HasMaxLength(254).IsRequired();
        builder.HasIndex(c => c.Email).IsUnique();

        builder.Ignore(c => c.FirstName);
    }
}
