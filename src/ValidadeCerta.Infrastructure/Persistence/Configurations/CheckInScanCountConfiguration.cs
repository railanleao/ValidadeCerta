using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ValidadeCerta.Domain.Entities;

namespace ValidadeCerta.Infrastructure.Persistence.Configurations;

public class CheckInScanCountConfiguration : IEntityTypeConfiguration<CheckInScanCount>
{
    public void Configure(EntityTypeBuilder<CheckInScanCount> builder)
    {
        builder.ToTable("check_in_scan_counts");
        builder.HasKey(s => new { s.StoreId, s.Hour });

        builder.HasOne<Store>()
            .WithMany()
            .HasForeignKey(s => s.StoreId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
