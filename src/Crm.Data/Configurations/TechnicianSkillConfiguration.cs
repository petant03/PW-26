using Crm.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Crm.Data.Configurations;

public class TechnicianSkillConfiguration : IEntityTypeConfiguration<TechnicianSkill>
{
    public void Configure(EntityTypeBuilder<TechnicianSkill> builder)
    {
        builder.ToTable("TechnicianSkill");
        builder.HasOne(e => e.Technician).WithMany(t => t.Skills).HasForeignKey(e => e.TechnicianId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Skill).WithMany(s => s.Technicians).HasForeignKey(e => e.SkillId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => new { e.TechnicianId, e.SkillId }).IsUnique();
    }
}
