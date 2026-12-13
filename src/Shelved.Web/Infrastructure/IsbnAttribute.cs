using System.ComponentModel.DataAnnotations;

namespace Shelved.Web.Infrastructure;

/// <summary>Validates ISBN-10/13 format and checksum. Empty values are allowed (combine with [Required] if needed).</summary>
public sealed class IsbnAttribute : ValidationAttribute
{
    public IsbnAttribute() : base("{0} is not a valid ISBN-10 or ISBN-13.") { }

    public override bool IsValid(object? value) =>
        value is null || value is string s && (string.IsNullOrWhiteSpace(s) || ValidationPatterns.NormalizeIsbn(s) is not null);
}
