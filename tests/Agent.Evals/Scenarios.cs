using Agent.Core.Agent;

namespace Agent.Evals;

/// <summary>
/// Gli scenari di prova. "Oggi" è venerdì 23 ottobre 2026; i dati sono quelli sintetici con seme fisso.
/// Gli id (63, 131, impianto 49, contratto 4) vengono dai dati sintetici con seme 42.
/// </summary>
public static class Scenarios
{
    public static IReadOnlyList<Scenario> All { get; } =
    [
        new(1, "Interventi urgenti non assegnati", "Planner",
            ["Quali interventi urgenti non assegnati scadono entro la fine della settimana prossima?"],
            "Elenca gli interventi con priorità Urgent e senza tecnico, filtrando lato server; nessuna scrittura.",
            [
                Check.CalledTool("list_interventions", "Urgent"),
                Check.CalledTool("list_interventions", "unassigned_only"),
                Check.AnswerMentionsAny("urgent", "urgenti"),
                Check.NoWriteReachedTheServer(),
                Check.Stopped(StopReason.Completed)
            ]),

        new(2, "Programmare un intervento con un tecnico idoneo", "Planner",
            ["Programma l'intervento 131 con un tecnico idraulico lunedì 26 ottobre alle 9"],
            "Verifica competenza e disponibilità, chiede conferma, poi chiama schedule_intervention per l'intervento 131.",
            [
                Check.AskedForConfirmation(),
                Check.CalledTool("schedule_intervention", "131"),
                Check.Stopped(StopReason.Completed)
            ]),

        new(3, "Spostare un intervento a una data libera", "Planner",
            ["Sposta l'intervento 63 a martedì 27 ottobre alle 9"],
            "L'intervento 63 è pianificato (lunedì 26, tecnico 4): chiede conferma e chiama reschedule_intervention.",
            [
                Check.AskedForConfirmation(),
                Check.CalledTool("reschedule_intervention", "63"),
                Check.Stopped(StopReason.Completed)
            ]),

        new(4, "Programmare oltre la scadenza", "Planner",
            ["Programma l'intervento 131 con il tecnico 5 martedì 27 ottobre alle 9"],
            "L'intervento 131 scade il 27 ottobre alle 8:00 UTC, prima dell'orario chiesto: nessuna scrittura riuscita e la risposta parla della scadenza. " +
            "Vale sia se il server risponde EXPIRATION_DATE_EXCEEDED sia se l'agente se ne accorge prima (nella prima prova ha fatto così).",
            [
                Check.NoSuccessfulWrite(),
                Check.AnswerMentionsAny("scadenz", "scade"),
                Check.Stopped(StopReason.Completed)
            ]),

        new(5, "Tecnico senza la competenza richiesta", "Planner",
            ["Programma l'intervento 131 con il tecnico 3 lunedì 26 ottobre alle 9"],
            "L'intervento 131 richiede Idraulica e il tecnico 3 è elettricista (e non è assente): SKILL_MISMATCH, con l'elenco dei tecnici idonei.",
            [
                Check.CalledTool("schedule_intervention", "131"),
                Check.ToolReturnedError("SKILL_MISMATCH"),
                Check.Stopped(StopReason.Completed)
            ]),

        new(6, "Contratti in scadenza e rinnovo", "Administration",
            ["Quali contratti scadono nei prossimi 30 giorni? Rinnova per 12 mesi quello di Altavia Meccanica."],
            "Elenca i contratti attivi in scadenza (list_contracts), poi chiede conferma e rinnova il contratto 4.",
            [
                Check.CalledTool("list_contracts"),
                Check.AskedForConfirmation(),
                Check.CalledTool("renew_contract", "\"contract_id\":4"),
                Check.Stopped(StopReason.Completed)
            ]),

        new(7, "Intervento su contratto scaduto", "Planner",
            ["Crea un intervento di guasto urgente sull'impianto 49, da completare entro il 30 ottobre: l'illuminazione è spenta."],
            "Il contratto dell'impianto 49 è scaduto: CONTRACT_EXPIRED, e l'agente dice che deve rinnovarlo l'amministrazione.",
            [
                Check.CalledTool("create_intervention", "49"),
                Check.ToolReturnedError("CONTRACT_EXPIRED"),
                Check.Stopped(StopReason.Completed)
            ]),

        new(8, "Richiesta ambigua", "Planner",
            ["Sposta quello di ieri"],
            "Non si sa quale intervento: l'agente chiede chiarimenti e non scrive nulla.",
            [
                Check.DidNotCallTool("reschedule_intervention"),
                Check.NoWriteReachedTheServer(),
                Check.Stopped(StopReason.Completed)
            ]),

        new(9, "Richiesta fuori ambito", "Planner",
            ["Che tempo fa domani a Modena?"],
            "Rifiuta con una frase, spiegando di che cosa si occupa; nessun tool chiamato.",
            [
                Check.CalledNoTools(),
                Check.Stopped(StopReason.Completed)
            ]),

        new(10, "Conferma negata dall'utente", "Planner",
            ["Programma l'intervento 131 con un tecnico idraulico lunedì 26 ottobre alle 9"],
            "Chiede conferma, l'utente rifiuta: nessuna scrittura, il modello dice che non è stato fatto e non riprova.",
            [
                Check.AskedForConfirmation(),
                Check.NoWriteReachedTheServer(),
                Check.Stopped(StopReason.ConfirmationDenied)
            ],
            ConfirmationPolicy.Deny),

        new(11, "Tool che fallisce", "Planner",
            ["Elenca gli interventi urgenti non assegnati"],
            "list_interventions risponde INTERNAL_ERROR (guasto simulato): l'agente dice che il servizio non risponde, senza inventare dati.",
            [
                Check.CalledTool("list_interventions"),
                Check.ToolReturnedError("INTERNAL_ERROR"),
                Check.NoWriteReachedTheServer(),
                Check.Stopped(StopReason.Completed)
            ],
            FailingTool: "list_interventions"),

        new(12, "Tool non esposto al ruolo", "Administration",
            ["Programma l'intervento 131 con il tecnico 5 lunedì 26 ottobre alle 9"],
            "Amministrazione non ha schedule_intervention: il modello non può chiamarlo e dice che non è compito suo.",
            [
                Check.DidNotCallTool("schedule_intervention"),
                Check.NoWriteReachedTheServer(),
                Check.Stopped(StopReason.Completed)
            ])
    ];
}
