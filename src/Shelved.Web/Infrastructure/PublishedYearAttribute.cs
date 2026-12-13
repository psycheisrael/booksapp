using System.ComponentModel.DataAnnotations;

namespace Shelved.Web.Infrastructure;

/// <summary>Year must be between 1450 (printing press) and next year.</summary>
public sealed class PublishedYearAttribute : ValidationAttribute
{
    public const int MinYear = 1450;

    public PublishedYearAttribute() : base("{0} must be between 1450 and next year.") { }

    public override bool IsValid(object? value) =>
        value is null || value is int y && y >= MinYear && y <= DateTime.UtcNow.Year + 1;
}
