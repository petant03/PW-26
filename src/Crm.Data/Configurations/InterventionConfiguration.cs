using Crm.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Crm.Data.Configurations;

public class InterventionConfiguration : IEntityTypeConfiguration<Intervention>
{
    public void Configure(EntityTypeBuilder<Intervention> builder)
    {
        builder.ToTable("Intervention");
        builder.Property(e => e.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Priority).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Description).HasMaxLength(500);
        builder.HasOne(e => e.Plant).WithMany(p => p.Interventions).HasForeignKey(e => e.PlantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Contract).WithMany(c => c.Interventions).HasForeignKey(e => e.ContractId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.RequiredSkill).WithMany().HasForeignKey(e => e.RequiredSkillId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Technician).WithMany(t => t.Interventions).HasForeignKey(e => e.TechnicianId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => new { e.TechnicianId, e.ScheduledStart });
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.ExpirationDate);
    }
}
