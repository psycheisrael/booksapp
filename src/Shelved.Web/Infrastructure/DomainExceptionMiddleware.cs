namespace Shelved.Web.Infrastructure;

/// <summary>
/// Turns expected domain exceptions into status codes (rendered by the status-code pages).
/// Anything else bubbles up to UseExceptionHandler, which logs it and shows the generic error page.
/// </summary>
public class DomainExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<DomainExceptionMiddleware> _logger;

    public DomainExceptionMiddleware(RequestDelegate next, ILogger<DomainExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (DomainException ex) when (!context.Response.HasStarted)
        {
            _logger.LogWarning("{ExceptionType} on {Method} {Path}: {Message}",
                ex.GetType().Name, context.Request.Method, context.Request.Path, ex.Message);
            context.Response.Clear();
            context.Response.StatusCode = ex.StatusCode;
        }
    }
}
