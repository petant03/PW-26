using Crm.Shared;

namespace Web.App.State;

/// <summary>Stato di una sessione del browser: il ruolo scelto e l'identificativo della conversazione (per i log).</summary>
public sealed class SessionState
{
    public UserRole Role { get; private set; } = UserRole.Planner;

    public string SessionId { get; private set; } = NewSessionId();

    /// <summary>Cambia quando cambia il ruolo o si ricomincia: chi mostra la conversazione deve ripartire da zero.</summary>
    public event Action? Changed;

    /// <summary>Un altro ruolo vede altri tool: la conversazione precedente non ha più senso e si apre una nuova sessione.</summary>
    public void SetRole(UserRole role)
    {
        if (role == Role) return;
        Role = role;
        SessionId = NewSessionId();
        Changed?.Invoke();
    }

    public void Restart()
    {
        SessionId = NewSessionId();
        Changed?.Invoke();
    }

    private static string NewSessionId() => Guid.NewGuid().ToString("N");
}
