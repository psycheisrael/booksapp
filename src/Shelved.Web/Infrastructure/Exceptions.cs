namespace Shelved.Web.Infrastructure;

/// <summary>Base type for expected, user-facing failures. Mapped to HTTP status codes by <see cref="DomainExceptionMiddleware"/>.</summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message) { }
    public abstract int StatusCode { get; }
}

public sealed class NotFoundException : DomainException
{
    public NotFoundException(string entity, object key) : base($"{entity} '{key}' was not found.") { }
    public override int StatusCode => StatusCodes.Status404NotFound;
}

public sealed class ForbiddenException : DomainException
{
    public ForbiddenException(string message = "You are not allowed to change this item.") : base(message) { }
    public override int StatusCode => StatusCodes.Status403Forbidden;
}

/// <summary>A business rule was broken (e.g. reviewing the same book twice). Controllers surface these as ModelState errors.</summary>
public sealed class BusinessRuleException : DomainException
{
    public BusinessRuleException(string message) : base(message) { }
    public override int StatusCode => StatusCodes.Status400BadRequest;
}
