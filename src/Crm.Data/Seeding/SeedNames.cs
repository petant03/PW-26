namespace Crm.Data.Seeding;

/// <summary>Nomi interamente inventati per i dati sintetici: nessun dato reale.</summary>
internal static class SeedNames
{
    public static readonly string[] FirstNames =
    [
        "Luca", "Marco", "Giulia", "Sara", "Paolo", "Elena", "Andrea", "Chiara", "Davide", "Francesca",
        "Simone", "Alessia", "Roberto", "Martina", "Fabio", "Silvia", "Giorgio", "Anna", "Stefano", "Irene"
    ];

    public static readonly string[] LastNames =
    [
        "Valli", "Brusa", "Tonelli", "Ghidini", "Rinaldi", "Casadei", "Bortolotti", "Marchesi", "Pellegri",
        "Sandri", "Fontana", "Zanardi", "Baldini", "Corradi", "Mantovani", "Gualandi", "Poletti", "Cevenini",
        "Zucchi", "Ferrante", "Lombardini", "Bassi", "Tosi", "Vitali", "Orlandi"
    ];

    public static readonly string[] CompanyPrefixes =
    [
        "Altavia", "Cerrito", "Dorelli", "Esperia", "Fornaci", "Girasole", "Lumina", "Marenco", "Novaterra",
        "Pratolino", "Sorgiva", "Tramonto"
    ];

    public static readonly string[] CompanySectors =
    [
        "Meccanica", "Ceramiche", "Logistica", "Alimentari", "Plastiche", "Tessuti", "Imballaggi", "Arredi",
        "Metalli", "Servizi", "Costruzioni", "Vernici"
    ];

    public static readonly string[] Condominiums =
    [
        "Le Magnolie", "Il Glicine", "Aurora", "Girasoli", "Belvedere", "Le Ginestre", "Villa Serena",
        "Primavera", "Mirabella", "Il Noce"
    ];

    public static readonly string[] Streets =
    [
        "Via dei Tigli", "Via delle Acacie", "Via del Lavoro", "Via dell'Industria", "Viale dei Pini", "Via Mazzini",
        "Via Roma", "Via Verdi", "Via dei Mille", "Via della Pace", "Via dei Gelsi", "Via Dante", "Via Cavour",
        "Via delle Querce", "Via del Commercio"
    ];

    public static readonly string[] Cities =
        ["Bologna", "Modena", "Ferrara", "Ravenna", "Reggio Emilia", "Parma", "Forlì", "Rimini"];

    public static readonly string[] Technicians =
    [
        "Ivan Zanotti", "Nicola Bertozzi", "Daniele Fabbri", "Mirko Lanzoni", "Gianni Rossetti",
        "Tommaso Bellini", "Renato Cavalli", "Luisa Montanari"
    ];

    public static readonly string[] ElectricalPlants =
    [
        "Quadro elettrico generale", "Impianto di illuminazione", "Gruppo di continuità",
        "Impianto di messa a terra", "Impianto di allarme antincendio"
    ];

    public static readonly string[] PlumbingPlants =
        ["Caldaia", "Impianto idrico", "Centrale termica", "Impianto di scarico", "Autoclave"];

    public static readonly string[] Notes =
    [
        "Cliente reperibile solo al mattino.", "Accesso tramite portineria.", "Ricambio ordinato, attendere la consegna.",
        "Portare scala da 4 metri.", "Verificare il pagamento della fattura precedente.", "Chiamare il referente prima di partire."
    ];
}
