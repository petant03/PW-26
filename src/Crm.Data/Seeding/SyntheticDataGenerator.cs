using System.Text.RegularExpressions;
using Crm.Entities;
using Crm.Shared;
using Crm.Shared.Enums;

namespace Crm.Data.Seeding;

/// <summary>
/// Genera un database fittizio ma coerente con le regole di business: stessi <paramref name="seed"/> e
/// <paramref name="now"/> producono sempre gli stessi dati. Gli orari sono tutti UTC.
/// </summary>
public sealed partial class SyntheticDataGenerator(DateTimeOffset now, int seed)
{
    public const int CustomerCount = 40;
    public const int SiteCount = 60;
    public const int PlantCount = 100;
    public const int ContractCount = 25;
    public const int TechnicianCount = 8;
    public const int PracticeCount = 30;

    private const int CompletedCount = 45;
    private const int InProgressCount = 3;
    private const int PlannedCount = 50;
    private const int RequestedCount = 40;
    private const int CancelledCount = 12;

    private static readonly int[] DurationsMinutes = [30, 60, 90, 120, 180];

    private readonly Random _rng = new(seed);
    private readonly DateOnly _today = DateOnly.FromDateTime(now.UtcDateTime);
    private readonly Dictionary<Technician, List<DateRange>> _busy = [];
    private readonly Dictionary<Customer, Contract> _contractOf = [];

    private Skill _electrical = null!;
    private Skill _plumbing = null!;
    private List<Technician> _technicians = null!;

    public static SyntheticDataSet Generate(DateTimeOffset now, int seed) =>
        new SyntheticDataGenerator(now, seed).Build();

    private SyntheticDataSet Build()
    {
        _electrical = new Skill { Name = SkillNames.Electrical };
        _plumbing = new Skill { Name = SkillNames.Plumbing };
        var customers = CreateCustomers();
        var contracts = CreateContracts(customers);
        var plants = customers.SelectMany(c => c.Sites).SelectMany(s => s.Plants).ToList();
        AssignContractsToPlants(plants);
        _technicians = CreateTechnicians();

        var interventions = CreateInterventions(plants);
        AddNotes(interventions);
        var practices = CreatePractices(customers, contracts);

        return new SyntheticDataSet([_electrical, _plumbing], customers, contracts, _technicians, interventions, practices);
    }

    // ---------- customers, sites, plants ----------

    private List<Customer> CreateCustomers()
    {
        var customers = new List<Customer>();
        for (var i = 0; i < CustomerCount; i++)
        {
            var (type, name) = i switch
            {
                < 18 => (CustomerType.Private,
                    $"{SeedNames.FirstNames[i % SeedNames.FirstNames.Length]} {SeedNames.LastNames[(i * 7 + 3) % SeedNames.LastNames.Length]}"),
                < 30 => (CustomerType.Company,
                    $"{SeedNames.CompanyPrefixes[i - 18]} {SeedNames.CompanySectors[i - 18]} S.r.l."),
                _ => (CustomerType.Condominium, $"Condominio {SeedNames.Condominiums[i - 30]}")
            };
            customers.Add(new Customer
            {
                Name = name,
                Type = type,
                Email = $"info@{Slug(name)}.example.com",
                Phone = $"+39 000 {_rng.Next(1_000_000, 9_999_999)}"
            });
        }

        // One site each, then extra sites for companies and condominiums
        foreach (var customer in customers) AddSite(customer);
        for (var i = 0; i < SiteCount - CustomerCount; i++) AddSite(customers[18 + i]);

        // One plant per site, then extra plants on random sites
        var sites = customers.SelectMany(c => c.Sites).ToList();
        foreach (var site in sites) AddPlant(site);
        for (var i = 0; i < PlantCount - SiteCount; i++) AddPlant(Pick(sites));
        return customers;
    }

    private void AddSite(Customer customer) =>
        customer.Sites.Add(new Site
        {
            Customer = customer,
            Address = $"{Pick(SeedNames.Streets)} {_rng.Next(1, 120)}",
            City = Pick(SeedNames.Cities)
        });

    private void AddPlant(Site site)
    {
        var type = _rng.NextDouble() < 0.55 ? PlantType.Electrical : PlantType.Plumbing;
        var next = _rng.NextDouble() < 0.15
            ? _today.AddDays(_rng.Next(0, 31))          // check due within 30 days
            : _today.AddDays(_rng.Next(-20, 361));      // some already overdue
        site.Plants.Add(new Plant
        {
            Site = site,
            Type = type,
            Description = Pick(type == PlantType.Electrical ? SeedNames.ElectricalPlants : SeedNames.PlumbingPlants),
            NextCheckDue = next,
            LastCheckDate = next.AddDays(-365)
        });
    }

    // ---------- contracts ----------

    private List<Contract> CreateContracts(List<Customer> customers)
    {
        // The first 4 expire within 30 days, then 3 already expired, then 1 cancelled
        int[] expiringInDays = [5, 12, 20, 28];
        int[] expiredDaysAgo = [12, 45, 90];
        var contractCustomers = customers.Skip(18).Concat(customers.Take(3)).Take(ContractCount).ToList();
        var contracts = new List<Contract>();
        for (var c = 0; c < ContractCount; c++)
        {
            var (end, status) = c switch
            {
                < 4 => (_today.AddDays(expiringInDays[c]), ContractStatus.Active),
                < 7 => (_today.AddDays(-expiredDaysAgo[c - 4]), ContractStatus.Expired),
                7 => (_today.AddDays(100), ContractStatus.Cancelled),
                _ => (_today.AddDays(_rng.Next(60, 366)), ContractStatus.Active)
            };
            var type = (ContractType)(c % 3);
            var customer = contractCustomers[c];
            var contract = new Contract
            {
                Customer = customer,
                Type = type,
                StartDate = end.AddDays(-365),
                EndDate = end,
                Status = status,
                ResponseSlaHours = type switch { ContractType.OnCall => 4, ContractType.Extraordinary => 24, _ => 72 },
                AnnualFee = _rng.Next(400, 6001)
            };
            customer.Contracts.Add(contract);
            _contractOf[customer] = contract;
            contracts.Add(contract);
        }
        return contracts;
    }

    private void AssignContractsToPlants(List<Plant> plants)
    {
        foreach (var customerGroup in plants.GroupBy(p => p.Site.Customer))
        {
            if (!_contractOf.TryGetValue(customerGroup.Key, out var contract)) continue;
            var first = true;
            foreach (var plant in customerGroup)
            {
                if (first || _rng.NextDouble() < 0.85) plant.Contract = contract;   // every contract covers at least one plant
                first = false;
            }
        }
    }

    // ---------- technicians ----------

    private List<Technician> CreateTechnicians()
    {
        var technicians = new List<Technician>();
        for (var i = 0; i < TechnicianCount; i++)
        {
            var technician = new Technician
            {
                FullName = SeedNames.Technicians[i],
                WorkStart = i is 2 or 6 ? new TimeOnly(7, 0) : new TimeOnly(8, 0),
                WorkEnd = i is 2 or 6 ? new TimeOnly(16, 0) : new TimeOnly(17, 0),
                IsActive = i != 5
            };
            // 0-2 electricians, 3-5 plumbers, 6-7 both
            if (i is <= 2 or >= 6) technician.Skills.Add(new TechnicianSkill { Technician = technician, Skill = _electrical });
            if (i is >= 3) technician.Skills.Add(new TechnicianSkill { Technician = technician, Skill = _plumbing });
            technicians.Add(technician);
            _busy[technician] = [];
        }

        AddAbsence(technicians[0], 3, 8, "Ferie");
        AddAbsence(technicians[1], 3, 3, "Permesso");
        AddAbsence(technicians[2], -20, -15, "Ferie");
        AddAbsence(technicians[3], 7, 14, "Ferie");
        AddAbsence(technicians[4], 20, 27, "Ferie");
        AddAbsence(technicians[6], 2, 2, "Permesso");
        return technicians;
    }

    private void AddAbsence(Technician technician, int fromDay, int toDay, string reason)
    {
        var from = AtMidnight(_today.AddDays(fromDay));
        var to = AtMidnight(_today.AddDays(toDay + 1));
        technician.Absences.Add(new TechnicianAbsence { Technician = technician, From = from, To = to, Reason = reason });
        _busy[technician].Add(new DateRange(from, to));
    }

    // ---------- interventions ----------

    private List<Intervention> CreateInterventions(List<Plant> plants)
    {
        var interventions = new List<Intervention>();

        for (var i = 0; i < CompletedCount; i++)
        {
            var plant = Pick(plants);
            var minutes = Pick(DurationsMinutes);
            var (technician, slot) = AllocateRandom(plant.Type, minutes, -60, -1, activeOnly: false);
            interventions.Add(NewIntervention(plant, InterventionStatus.Completed, technician, slot, minutes, slot.End.AddDays(_rng.Next(2, 16))));
        }

        for (var i = 0; i < InProgressCount; i++)
        {
            var plant = Pick(plants);
            var minutes = Pick(DurationsMinutes);
            var (technician, slot) = AllocateToday(plant.Type, minutes);
            interventions.Add(NewIntervention(plant, InterventionStatus.InProgress, technician, slot, minutes, slot.End.AddDays(_rng.Next(1, 6))));
        }

        for (var i = 0; i < PlannedCount; i++)
        {
            var plant = Pick(plants);
            var minutes = Pick(DurationsMinutes);
            var (technician, slot) = AllocateRandom(plant.Type, minutes, 1, 21, activeOnly: true);
            interventions.Add(NewIntervention(plant, InterventionStatus.Planned, technician, slot, minutes, slot.End.AddDays(_rng.Next(3, 21))));
        }

        // The first 8 requests are urgent faults expiring within the week
        int[] urgentExpiryDays = [1, 2, 2, 3, 4, 5, 6, 7];
        for (var i = 0; i < RequestedCount; i++)
        {
            var urgent = i < urgentExpiryDays.Length;
            var expiration = now.AddDays(urgent ? urgentExpiryDays[i] : _rng.Next(2, 31));
            interventions.Add(NewIntervention(Pick(plants), InterventionStatus.Requested, null, null, Pick(DurationsMinutes), expiration,
                urgent ? InterventionType.Fault : null, urgent ? InterventionPriority.Urgent : null));
        }

        for (var i = 0; i < CancelledCount; i++)
            interventions.Add(NewIntervention(Pick(plants), InterventionStatus.Cancelled, null, null, Pick(DurationsMinutes), now.AddDays(_rng.Next(-30, 30))));

        return interventions;
    }

    private Intervention NewIntervention(
        Plant plant, InterventionStatus status, Technician? technician, DateRange? slot, int minutes, DateTimeOffset expiration,
        InterventionType? forcedType = null, InterventionPriority? forcedPriority = null)
    {
        var type = forcedType ?? PickType();
        var priority = forcedPriority ?? PickPriority(type);
        // Open work is never attached to a contract that is no longer active
        var keepContract = status is InterventionStatus.Completed or InterventionStatus.Cancelled
                           || plant.Contract?.Status == ContractStatus.Active;
        return new Intervention
        {
            Plant = plant,
            Contract = keepContract ? plant.Contract : null,
            Type = type,
            Priority = priority,
            Status = status,
            RequiredSkill = plant.Type == PlantType.Electrical ? _electrical : _plumbing,
            EstimatedMinutes = minutes,
            ExpirationDate = expiration,
            ScheduledStart = slot?.Start,
            ScheduledEnd = slot?.End,
            Technician = technician,
            Description = $"{TypeLabel(type)}: {plant.Description}"
        };
    }

    private InterventionType PickType() => _rng.NextDouble() switch
    {
        < 0.5 => InterventionType.Scheduled,
        < 0.8 => InterventionType.Fault,
        _ => InterventionType.Inspection
    };

    private InterventionPriority PickPriority(InterventionType type)
    {
        if (type == InterventionType.Fault)
            return _rng.NextDouble() < 0.5 ? InterventionPriority.Urgent : InterventionPriority.High;
        return _rng.NextDouble() switch
        {
            < 0.2 => InterventionPriority.Low,
            < 0.85 => InterventionPriority.Normal,
            _ => InterventionPriority.High
        };
    }

    private static string TypeLabel(InterventionType type) => type switch
    {
        InterventionType.Scheduled => "Manutenzione programmata",
        InterventionType.Fault => "Guasto segnalato",
        _ => "Verifica periodica"
    };

    private void AddNotes(List<Intervention> interventions)
    {
        var withTechnician = interventions.Where(i => i.Technician is not null).ToList();
        for (var n = 0; n < 20; n++)
        {
            var intervention = Pick(withTechnician);
            intervention.Notes.Add(new InterventionNote
            {
                Intervention = intervention,
                AuthorRole = n % 2 == 0 ? UserRole.Planner : UserRole.Administration,
                Text = SeedNames.Notes[n % SeedNames.Notes.Length]
            });
        }
    }

    // ---------- calendar allocation ----------

    private bool HasSkill(Technician technician, PlantType plantType)
    {
        var skill = plantType == PlantType.Electrical ? _electrical : _plumbing;
        return technician.Skills.Any(s => s.Skill == skill);
    }

    private (Technician, DateRange) AllocateRandom(PlantType plantType, int minutes, int fromDay, int toDay, bool activeOnly)
    {
        var candidates = _technicians.Where(t => HasSkill(t, plantType) && (!activeOnly || t.IsActive)).ToList();
        for (var attempt = 0; attempt < 500; attempt++)
        {
            var technician = Pick(candidates);
            var day = _today.AddDays(_rng.Next(fromDay, toDay + 1));
            if (TryAllocate(technician, minutes, day, latestStart: null, rotate: true, out var slot))
                return (technician, slot);
        }
        throw new InvalidOperationException("No free slot found while generating synthetic data.");
    }

    private (Technician, DateRange) AllocateToday(PlantType plantType, int minutes)
    {
        foreach (var technician in _technicians.Where(t => t.IsActive && HasSkill(t, plantType)))
            if (TryAllocate(technician, minutes, _today, latestStart: now, rotate: false, out var slot))
                return (technician, slot);
        throw new InvalidOperationException("No technician can have work in progress today.");
    }

    /// <summary>Cerca uno slot libero in un giorno feriale, dentro l'orario di lavoro e fuori da assenze e altri interventi.</summary>
    private bool TryAllocate(Technician technician, int minutes, DateOnly day, DateTimeOffset? latestStart, bool rotate, out DateRange slot)
    {
        slot = default;
        if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) return false;

        var dayStart = new DateTimeOffset(day.ToDateTime(technician.WorkStart), TimeSpan.Zero);
        var dayEnd = new DateTimeOffset(day.ToDateTime(technician.WorkEnd), TimeSpan.Zero);
        var starts = new List<DateTimeOffset>();
        for (var start = dayStart; start.AddMinutes(minutes) <= dayEnd; start = start.AddMinutes(30))
            if (latestStart is null || start <= latestStart) starts.Add(start);
        if (starts.Count == 0) return false;

        var offset = rotate ? _rng.Next(starts.Count) : 0;
        for (var i = 0; i < starts.Count; i++)
        {
            var start = starts[(i + offset) % starts.Count];
            var candidate = new DateRange(start, start.AddMinutes(minutes));
            if (_busy[technician].Any(b => b.Overlaps(candidate))) continue;
            _busy[technician].Add(candidate);
            slot = candidate;
            return true;
        }
        return false;
    }

    // ---------- practices ----------

    private List<Practice> CreatePractices(List<Customer> customers, List<Contract> contracts)
    {
        var practices = new List<Practice>();

        // The 4 expiring contracts each have an open renewal practice
        foreach (var contract in contracts.Take(4))
            practices.Add(new Practice
            {
                Customer = contract.Customer,
                Type = PracticeType.Renewal,
                Status = PracticeStatus.Open,
                OpenedAt = now.AddDays(-_rng.Next(1, 15)),
                ExpirationDate = AtMidnight(contract.EndDate),
                Description = "Rinnovo del contratto di manutenzione in scadenza."
            });

        for (var i = practices.Count; i < PracticeCount; i++)
        {
            var type = (PracticeType)_rng.Next(4);
            var status = _rng.NextDouble() switch { < 0.5 => PracticeStatus.Open, < 0.8 => PracticeStatus.InProgress, _ => PracticeStatus.Closed };
            var opened = now.AddDays(-_rng.Next(1, 91));
            var expiration = i < 8 ? now.AddDays(_rng.Next(1, 7)) : opened.AddDays(_rng.Next(20, 61));
            practices.Add(new Practice
            {
                Customer = Pick(customers),
                Type = type,
                Status = i < 8 ? PracticeStatus.Open : status,
                OpenedAt = opened,
                ExpirationDate = expiration,
                Description = PracticeLabel(type)
            });
        }
        return practices;
    }

    private static string PracticeLabel(PracticeType type) => type switch
    {
        PracticeType.Quote => "Richiesta di preventivo per nuovi lavori.",
        PracticeType.Renewal => "Rinnovo del contratto di manutenzione.",
        PracticeType.Complaint => "Reclamo del cliente su un intervento recente.",
        _ => "Contestazione di una fattura."
    };

    // ---------- helpers ----------

    private T Pick<T>(IReadOnlyList<T> items) => items[_rng.Next(items.Count)];

    private static DateTimeOffset AtMidnight(DateOnly day) => new(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    private static string Slug(string text) =>
        NonAlphanumeric().Replace(text.ToLowerInvariant(), ".").Trim('.');

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumeric();
}
