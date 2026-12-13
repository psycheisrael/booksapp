namespace Shelved.Web.Models.ViewModels;

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public int StatusCode { get; set; } = 500;
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

    public string Title => StatusCode switch
    {
        400 => "Bad request",
        403 => "Not allowed",
        404 => "Page not found",
        _ => "Something went wrong"
    };

    public string Message => StatusCode switch
    {
        400 => "We couldn't process that request.",
        403 => "You don't have permission to do that.",
        404 => "That book (or page) isn't on our shelves.",
        _ => "An unexpected error occurred. It has been logged and we'll look into it."
    };
}
