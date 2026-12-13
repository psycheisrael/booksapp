namespace Shelved.Web.Services;

/// <summary>
/// Saves covers under wwwroot/uploads. On AWS, swap this for an S3-backed implementation
/// (same interface) so files survive redeploys and scale-out.
/// </summary>
public class LocalImageStorage : IImageStorage
{
    private const string Folder = "uploads";
    private readonly string _root;
    private readonly ILogger<LocalImageStorage> _logger;

    public LocalImageStorage(IWebHostEnvironment env, ILogger<LocalImageStorage> logger)
    {
        _root = Path.Combine(env.WebRootPath, Folder);
        _logger = logger;
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveCoverAsync(IFormFile file, CancellationToken ct = default)
    {
        await using var input = file.OpenReadStream();
        var ext = ImageValidator.Validate(file.FileName, file.Length, input);

        // Never trust the client file name: generate our own.
        var name = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(_root, name);

        await using (var output = File.Create(fullPath))
            await input.CopyToAsync(output, ct);

        _logger.LogInformation("Saved cover {FileName} ({Bytes} bytes)", name, file.Length);
        return $"/{Folder}/{name}";
    }

    public Task DeleteAsync(string? publicPath, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(publicPath) || !publicPath.StartsWith($"/{Folder}/", StringComparison.Ordinal))
            return Task.CompletedTask;

        // Path.GetFileName blocks traversal like "/uploads/../appsettings.json".
        var fullPath = Path.Combine(_root, Path.GetFileName(publicPath));
        try
        {
            if (File.Exists(fullPath)) File.Delete(fullPath);
        }
        catch (IOException ex)
        {
            _logger.LogWarning(ex, "Could not delete cover {Path}", fullPath);
        }
        return Task.CompletedTask;
    }
}
