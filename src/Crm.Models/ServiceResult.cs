namespace Crm.Models;

/// <summary>Esito di un'operazione senza valore di ritorno. Le eccezioni restano per i guasti veri.</summary>
public class ServiceResult
{
    protected ServiceResult(ServiceError? error) => Error = error;

    public ServiceError? Error { get; }
    public bool IsSuccess => Error is null;

    public static ServiceResult Ok() => new(null);

    public static ServiceResult Fail(ErrorCode code, string message) => new(new ServiceError(code, message));
}
