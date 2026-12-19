using Crm.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Crm.Data.Configurations;

public class SiteConfiguration : IEntityTypeConfiguration<Site>
{
    public void Configure(EntityTypeBuilder<Site> builder)
    {
        builder.ToTable("Site");
        builder.Property(e => e.Address).IsRequired().HasMaxLength(200);
        builder.Property(e => e.City).IsRequired().HasMaxLength(100);
        builder.HasOne(e => e.Customer).WithMany(c => c.Sites).HasForeignKey(e => e.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}
