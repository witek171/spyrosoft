namespace EvCharging.Core.Common;

public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Unprocessable,
}

public sealed record Error(string Code, string Message, ErrorType Type);
