using Crm.Data.Conversions;
using Crm.Entities;
using Microsoft.EntityFrameworkCore;

namespace Crm.Data;

/// <summary>Contesto EF Core del database di business (SQLite).</summary>
public class CrmDbContext(DbContextOptions<CrmDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Site> Sites => Set<Site>();
    public DbSet<Plant> Plants => Set<Plant>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<TechnicianSkill> TechnicianSkills => Set<TechnicianSkill>();
    public DbSet<TechnicianAbsence> TechnicianAbsences => Set<TechnicianAbsence>();
    public DbSet<Intervention> Interventions => Set<Intervention>();
    public DbSet<InterventionNote> InterventionNotes => Set<InterventionNote>();
    public DbSet<Practice> Practices => Set<Practice>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToUtcTicksConverter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CrmDbContext).Assembly);
}
