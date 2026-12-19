using Crm.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Crm.Data.Configurations;

public class PlantConfiguration : IEntityTypeConfiguration<Plant>
{
    public void Configure(EntityTypeBuilder<Plant> builder)
    {
        builder.ToTable("Plant");
        builder.Property(e => e.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Description).HasMaxLength(300);
        builder.HasOne(e => e.Site).WithMany(s => s.Plants).HasForeignKey(e => e.SiteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Contract).WithMany(c => c.Plants).HasForeignKey(e => e.ContractId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => e.NextCheckDue);
    }
}
