using Shelved.Web.Infrastructure;

namespace Shelved.Web.Services;

/// <summary>Checks size, extension and file signature ("magic bytes") so renamed non-images are rejected.</summary>
public static class ImageValidator
{
    public const long MaxBytes = 2 * 1024 * 1024;

    private static readonly Dictionary<string, byte[][]> Signatures = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = new[] { new byte[] { 0xFF, 0xD8, 0xFF } },
        [".jpeg"] = new[] { new byte[] { 0xFF, 0xD8, 0xFF } },
        [".png"] = new[] { new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A } },
        [".gif"] = new[] { "GIF87a"u8.ToArray(), "GIF89a"u8.ToArray() },
        [".webp"] = new[] { "RIFF"u8.ToArray() },
    };

    public static IReadOnlyCollection<string> AllowedExtensions => Signatures.Keys;

    /// <summary>Returns the normalised extension, or throws <see cref="BusinessRuleException"/>.</summary>
    public static string Validate(string fileName, long length, Stream content)
    {
        if (length <= 0) throw new BusinessRuleException("The cover image is empty.");
        if (length > MaxBytes) throw new BusinessRuleException("Cover images must be 2 MB or smaller.");

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (!Signatures.TryGetValue(ext, out var sigs))
            throw new BusinessRuleException("Cover images must be JPG, PNG, GIF or WEBP.");

        var header = new byte[12];
        var read = content.Read(header, 0, header.Length);
        if (content.CanSeek) content.Seek(0, SeekOrigin.Begin);

        var matches = sigs.Any(sig => read >= sig.Length && header.AsSpan(0, sig.Length).SequenceEqual(sig));
        if (matches && ext == ".webp")
            matches = read >= 12 && header.AsSpan(8, 4).SequenceEqual("WEBP"u8);

        if (!matches) throw new BusinessRuleException("That file doesn't look like a valid image.");
        return ext == ".jpeg" ? ".jpg" : ext;
    }
}
