using Crm.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Crm.Data.Configurations;

public class InterventionNoteConfiguration : IEntityTypeConfiguration<InterventionNote>
{
    public void Configure(EntityTypeBuilder<InterventionNote> builder)
    {
        builder.ToTable("InterventionNote");
        builder.Property(e => e.AuthorRole).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Text).IsRequired().HasMaxLength(1000);
        builder.HasOne(e => e.Intervention).WithMany(i => i.Notes).HasForeignKey(e => e.InterventionId).OnDelete(DeleteBehavior.Restrict);
    }
}
