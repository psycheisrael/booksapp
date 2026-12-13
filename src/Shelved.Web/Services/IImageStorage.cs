namespace Shelved.Web.Services;

public interface IImageStorage
{
    /// <summary>Validates and saves an uploaded cover. Returns its public relative URL (e.g. "/uploads/abc.jpg").</summary>
    Task<string> SaveCoverAsync(IFormFile file, CancellationToken ct = default);

    Task DeleteAsync(string? publicPath, CancellationToken ct = default);
}
