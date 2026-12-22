namespace QestByQest.Application.Common;

/// <summary>Expected failure. <see cref="AppException.Code"/> is stable so clients can localize it.</summary>
public abstract class AppException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class NotFoundException(string code = "not_found", string message = "Resource not found.")
    : AppException(code, message);

public sealed class ConflictException(string code, string message) : AppException(code, message);

public sealed class AuthFailedException(string code, string message) : AppException(code, message);

public sealed class BusinessRuleException(string code, string message) : AppException(code, message);
