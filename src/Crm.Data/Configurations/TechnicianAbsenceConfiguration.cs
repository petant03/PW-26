using Crm.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Crm.Data.Configurations;

public class TechnicianAbsenceConfiguration : IEntityTypeConfiguration<TechnicianAbsence>
{
    public void Configure(EntityTypeBuilder<TechnicianAbsence> builder)
    {
        builder.ToTable("TechnicianAbsence");
        builder.Property(e => e.Reason).HasMaxLength(200);
        builder.HasOne(e => e.Technician).WithMany(t => t.Absences).HasForeignKey(e => e.TechnicianId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => new { e.TechnicianId, e.From });
    }
}
