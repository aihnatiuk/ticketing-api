namespace BuildingBlocks.Domain.Results;

public enum ErrorType
{
    NotFound,
    Conflict,
    Validation,
    Transient,
    Permanent,
}
