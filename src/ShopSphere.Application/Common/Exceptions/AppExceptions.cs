namespace ShopSphere.Application.Common.Exceptions;

public abstract class AppException : Exception
{
    public int StatusCode { get; }
    public string ErrorCode { get; }

    protected AppException(string message, int statusCode, string errorCode)
        : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
    }
}

public sealed class NotFoundException(string entityName, object key)
    : AppException($"{entityName} with identifier '{key}' was not found.", 404, "NOT_FOUND");

public sealed class BadRequestException(string message, string errorCode = "BAD_REQUEST")
    : AppException(message, 400, errorCode);

public sealed class ConflictException(string message, string errorCode = "CONFLICT")
    : AppException(message, 409, errorCode);

public sealed class UnauthorizedException(string message = "Authentication is required.")
    : AppException(message, 401, "UNAUTHORIZED");

public sealed class ForbiddenException(string message = "You do not have permission to perform this action.")
    : AppException(message, 403, "FORBIDDEN");

public sealed class AppValidationException : AppException
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public AppValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.", 400, "VALIDATION_FAILED")
    {
        Errors = errors;
    }
}

