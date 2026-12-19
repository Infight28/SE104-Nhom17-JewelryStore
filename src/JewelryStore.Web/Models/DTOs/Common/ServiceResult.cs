namespace JewelryStore.Web.Models.DTOs.Common;

public enum ServiceErrorCode
{
    None = 0,
    ValidationError = 400,
    Forbidden = 403,
    NotFound = 404,
    Conflict = 409
}

public class ServiceResult
{
    public bool Succeeded { get; init; }
    public ServiceErrorCode ErrorCode { get; init; } = ServiceErrorCode.None;
    public string? Message { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public static ServiceResult Ok(string? message = null) =>
        new() { Succeeded = true, Message = message };

    public static ServiceResult Fail(ServiceErrorCode code, params string[] errors) =>
        new()
        {
            Succeeded = false,
            ErrorCode = code,
            Message = errors.FirstOrDefault(),
            Errors = errors
        };

    public static ServiceResult Validation(params string[] errors) =>
        Fail(ServiceErrorCode.ValidationError, errors);

    public static ServiceResult Forbidden(string message) =>
        Fail(ServiceErrorCode.Forbidden, message);

    public static ServiceResult NotFound(string message) =>
        Fail(ServiceErrorCode.NotFound, message);

    public static ServiceResult Conflict(string message) =>
        Fail(ServiceErrorCode.Conflict, message);
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; init; }

    public static ServiceResult<T> Ok(T data, string? message = null) =>
        new() { Succeeded = true, Data = data, Message = message };

    public new static ServiceResult<T> Fail(ServiceErrorCode code, params string[] errors) =>
        new()
        {
            Succeeded = false,
            ErrorCode = code,
            Message = errors.FirstOrDefault(),
            Errors = errors
        };

    public new static ServiceResult<T> Validation(params string[] errors) =>
        Fail(ServiceErrorCode.ValidationError, errors);

    public new static ServiceResult<T> Forbidden(string message) =>
        Fail(ServiceErrorCode.Forbidden, message);

    public new static ServiceResult<T> NotFound(string message) =>
        Fail(ServiceErrorCode.NotFound, message);

    public new static ServiceResult<T> Conflict(string message) =>
        Fail(ServiceErrorCode.Conflict, message);
}
