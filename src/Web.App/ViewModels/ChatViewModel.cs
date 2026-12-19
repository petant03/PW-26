using Agent.Core.Agent;
using Agent.Core.Llm;
using ModelContextProtocol;
using Web.App.Services;
using Web.App.State;

namespace Web.App.ViewModels;

/// <summary>
/// Stato della conversazione per la pagina chat: righe mostrate, richiesta in corso, conferma in attesa.
/// Non conosce Blazor né il modello: parla con <see cref="IAgentRunner"/> e avvisa la pagina con <see cref="Changed"/>.
/// </summary>
public sealed class ChatViewModel : IDisposable
{
    private readonly SessionState _session;
    private readonly IAgentRunner _runner;
    private readonly List<ChatEntry> _entries = [];
    private readonly List<ChatMessage> _history = [];
    private CancellationTokenSource? _cts;
    private TaskCompletionSource<ConfirmationDecision>? _pending;
    private int _generation;

    public ChatViewModel(SessionState session, IAgentRunner runner)
    {
        _session = session;
        _runner = runner;
        _session.Changed += OnSessionChanged;
    }

    public IReadOnlyList<ChatEntry> Entries => _entries;

    public bool IsBusy { get; private set; }

    /// <summary>Che cosa sta facendo l'agente, mentre una richiesta è in corso.</summary>
    public string Status { get; private set; } = string.Empty;

    /// <summary>Scrittura in attesa della decisione dell'utente.</summary>
    public ConfirmationRequest? PendingConfirmation { get; private set; }

    public event Action? Changed;

    public async Task SendAsync(string text)
    {
        text = text.Trim();
        if (text.Length == 0 || IsBusy) return;

        var generation = _generation;
        _entries.Add(ChatEntry.User(text));
        IsBusy = true;
        Status = ThinkingStatus;
        using var cts = _cts = new CancellationTokenSource();
        Raise();

        try
        {
            var request = new AgentRunRequest(_session.Role, _session.SessionId, _history.ToList(), text);
            var result = await _runner.RunAsync(request, new ViewModelConfirmation(this), new StepProgress(this), cts.Token);
            if (generation != _generation) return;

            _history.AddRange(result.NewMessages);
            ShowResult(result);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            if (generation == _generation) _entries.Add(ChatEntry.Notice("Richiesta interrotta."));
        }
        catch (OperationCanceledException)
        {
            if (generation == _generation) _entries.Add(ChatEntry.Error("Tempo scaduto in attesa del server o del modello."));
        }
        catch (Exception ex) when (ex is HttpRequestException or McpException)
        {
            if (generation == _generation)
                _entries.Add(ChatEntry.Error($"Non riesco a contattare il server MCP o il modello. Sono avviati? ({ex.Message})"));
        }
        finally
        {
            if (generation == _generation)
            {
                IsBusy = false;
                Status = string.Empty;
                _cts = null;
                Raise();
            }
        }
    }

    public void Approve() => _pending?.TrySetResult(ConfirmationDecision.Approve);

    public void Deny() => _pending?.TrySetResult(ConfirmationDecision.Deny);

    /// <summary>Ferma la richiesta in corso; una conferma in attesa conta come rifiutata.</summary>
    public void Cancel() => _cts?.Cancel();

    /// <summary>Ricomincia: nuova sessione, conversazione e cronologia del modello svuotate (lo fa <see cref="OnSessionChanged"/>).</summary>
    public void Clear() => _session.Restart();

    public void Dispose()
    {
        _session.Changed -= OnSessionChanged;
        Cancel();
    }

    private const string ThinkingStatus = "Sto pensando…";

    // A role change (or a restart) starts another session: the old conversation no longer applies
    private void OnSessionChanged()
    {
        if (_entries.Count == 0 && !IsBusy) return;
        _generation++;
        Cancel();
        _entries.Clear();
        _history.Clear();
        IsBusy = false;
        Status = string.Empty;
        Raise();
    }

    private void ShowResult(AgentRunResult result)
    {
        switch (result.StopReason)
        {
            case StopReason.Completed:
            case StopReason.ConfirmationDenied:
                _entries.Add(result.FinalMessage.Length > 0
                    ? ChatEntry.Assistant(result.FinalMessage, result.TotalUsage, result.Duration)
                    : ChatEntry.Notice("Nessuna risposta dal modello."));
                break;
            case StopReason.IterationLimit:
                if (result.FinalMessage.Length > 0)
                    _entries.Add(ChatEntry.Assistant(result.FinalMessage, result.TotalUsage, result.Duration));
                _entries.Add(ChatEntry.Notice("Mi sono fermato dopo troppi passaggi senza arrivare a una risposta. Prova a riformulare la richiesta in modo più preciso."));
                break;
            case StopReason.ModelFailure:
                _entries.Add(ChatEntry.Error($"Il modello non ha risposto in modo utilizzabile: {result.Error}"));
                break;
        }
    }

    private async Task<ConfirmationDecision> RequestConfirmationAsync(ConfirmationRequest request, CancellationToken cancellationToken)
    {
        var pending = new TaskCompletionSource<ConfirmationDecision>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending = pending;
        PendingConfirmation = request;
        Status = "In attesa della tua conferma";
        Raise();

        using var registration = cancellationToken.Register(() => pending.TrySetCanceled(cancellationToken));
        try
        {
            return await pending.Task;
        }
        finally
        {
            _pending = null;
            PendingConfirmation = null;
            Status = ThinkingStatus;
            Raise();
        }
    }

    private void Raise() => Changed?.Invoke();

    private sealed class ViewModelConfirmation(ChatViewModel owner) : IConfirmationHandler
    {
        public Task<ConfirmationDecision> ConfirmAsync(ConfirmationRequest request, CancellationToken cancellationToken = default) =>
            owner.RequestConfirmationAsync(request, cancellationToken);
    }

    private sealed class StepProgress(ChatViewModel owner) : IProgress<AgentStep>
    {
        public void Report(AgentStep step)
        {
            switch (step)
            {
                case ToolStep tool:
                    owner._entries.Add(ChatEntry.ForTool(tool));
                    break;
                case ModelStep { ToolCallCount: > 0 }:
                    owner.Status = "Eseguo gli strumenti…";
                    break;
            }
            owner.Raise();
        }
    }
}
