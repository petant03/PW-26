using Crm.Shared.Enums;

namespace Crm.Shared;

/// <summary>Nomi delle competenze; la competenza richiesta da un intervento segue il tipo di impianto.</summary>
public static class SkillNames
{
    public const string Electrical = "Elettrica";
    public const string Plumbing = "Idraulica";

    public static string For(PlantType plantType) => plantType switch
    {
        PlantType.Electrical => Electrical,
        PlantType.Plumbing => Plumbing,
        _ => throw new ArgumentOutOfRangeException(nameof(plantType), plantType, null)
    };
}
