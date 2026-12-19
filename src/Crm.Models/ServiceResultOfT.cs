namespace Crm.Models;

/// <summary>Esito di un'operazione con valore di ritorno.</summary>
public class ServiceResult<T> : ServiceResult
{
    private readonly T? _value;

    private ServiceResult(T? value, ServiceError? error) : base(error) => _value = value;

    /// <summary>Valore dell'operazione; lancia se l'esito è un errore.</summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Result is an error: {Error!.Code.ToWireCode()}.");

    public static ServiceResult<T> Ok(T value) => new(value, null);

    public new static ServiceResult<T> Fail(ErrorCode code, string message) => new(default, new ServiceError(code, message));
}
