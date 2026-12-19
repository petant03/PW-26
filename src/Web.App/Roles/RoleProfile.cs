using Crm.Shared;

namespace Web.App.Roles;

/// <summary>Come un ruolo si presenta nell'interfaccia e al modello.</summary>
/// <param name="PromptDescription">Frase per il prompt di sistema: chi parla e di cosa si occupa.</param>
public sealed record RoleProfile(UserRole Role, string DisplayName, string Summary, string PromptDescription, IReadOnlyList<string> Examples)
{
    public static RoleProfile For(UserRole role) => role switch
    {
        UserRole.Planner => new(
            role, "Pianificatore",
            "Crea e programma gli interventi di manutenzione e controlla la disponibilità dei tecnici.",
            "sei il pianificatore: crei e programmi gli interventi di manutenzione e controlli la disponibilità dei tecnici.",
            [
                "Quali interventi urgenti non assegnati scadono questa settimana?",
                "Quali tecnici idraulici sono liberi lunedì mattina?",
                "Quali controlli periodici degli impianti sono in scadenza?",
                "Programma l'intervento 131 con un tecnico idraulico lunedì alle 9"
            ]),
        UserRole.Administration => new(
            role, "Amministrazione",
            "Segue contratti, rinnovi e pratiche dei clienti.",
            "sei l'amministrazione: segui contratti, rinnovi e pratiche dei clienti.",
            [
                "Quali contratti scadono nei prossimi 60 giorni?",
                "Elenca le pratiche in scadenza questa settimana",
                "Cerca il cliente Condominio Aurora",
                "Rinnova per 12 mesi il contratto 7"
            ]),
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "No profile for this role.")
    };

    public static IReadOnlyList<RoleProfile> All { get; } = Enum.GetValues<UserRole>().Select(For).ToList();
}
