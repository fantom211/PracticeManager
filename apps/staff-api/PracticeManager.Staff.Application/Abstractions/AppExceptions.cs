namespace PracticeManager.Staff.Application.Abstractions;

/// <summary>Business error mapped to an RFC 7807 response by the API exception handler.</summary>
public class ServiceException : Exception
{
    public int StatusCode { get; }
    public IDictionary<string, string[]>? Errors { get; }

    public ServiceException(int statusCode, string message, IDictionary<string, string[]>? errors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Errors = errors;
    }
}

public static class Errors
{
    public static ServiceException BadRequest(string message, IDictionary<string, string[]>? errors = null) => new(400, message, errors);
    public static ServiceException Forbidden(string message) => new(403, message);
    public static ServiceException NotFound(string message) => new(404, message);
    public static ServiceException Conflict(string message) => new(409, message);
    public static ServiceException Unprocessable(string message, IDictionary<string, string[]>? errors = null) => new(422, message, errors);
    public static ServiceException PayloadTooLarge(string message) => new(413, message);
    public static ServiceException UnsupportedMedia(string message) => new(415, message);
    public static ServiceException TooManyRequests(string message) => new(429, message);
}
