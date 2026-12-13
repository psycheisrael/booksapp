using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Shelved.Web.Infrastructure;
using Shelved.Web.Models.Entities;

namespace Shelved.Web.Models.ViewModels;

public enum BookSort
{
    TopRated,
    MostReviewed,
    Newest,
    Title
}

/// <summary>Query-string parameters for the book list: /Books?q=dune&amp;categoryId=4&amp;sort=TopRated&amp;page=2</summary>
public class BookQuery
{
    [StringLength(100)]
    public string? Q { get; set; }

    public int? CategoryId { get; set; }

    public BookSort Sort { get; set; } = BookSort.TopRated;

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    public const int PageSize = 12;
}

public record BookSummary(
    int Id,
    string Title,
    string Author,
    string? CoverUrl,
    double? AverageRating,
    int ReviewCount,
    IReadOnlyList<string> Categories);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}

public class BookListViewModel
{
    public required BookQuery Query { get; init; }
    public required PagedResult<BookSummary> Results { get; init; }
    public required IReadOnlyList<Category> Categories { get; init; }
    public string Heading { get; init; } = "All books";
}

public class BookFormViewModel
{
    public int? Id { get; set; }

    [Required, StringLength(200, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(150)]
    [RegularExpression(ValidationPatterns.PersonName, ErrorMessage = "Author name contains characters that aren't allowed.")]
    public string Author { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; set; }

    [Isbn, Display(Name = "ISBN")]
    [RegularExpression(ValidationPatterns.Isbn, ErrorMessage = "ISBN may only contain digits, hyphens, spaces and a final X.")]
    public string? Isbn { get; set; }

    [PublishedYear, Display(Name = "Published year")]
    public int? PublishedYear { get; set; }

    [Display(Name = "Genres")]
    [MinLength(1, ErrorMessage = "Pick at least one genre.")]
    public List<int> CategoryIds { get; set; } = new();

    [Display(Name = "Cover image (optional)")]
    public IFormFile? CoverImage { get; set; }

    [RegularExpression(ValidationPatterns.OpenLibraryCoverUrl, ErrorMessage = "Cover URL must come from Open Library.")]
    public string? ExternalCoverUrl { get; set; }

    [RegularExpression(ValidationPatterns.OpenLibraryWorkKey)]
    public string? OpenLibraryKey { get; set; }

    /// <summary>Cover currently stored (edit form only).</summary>
    public string? CurrentCoverUrl { get; set; }

    public bool RemoveCover { get; set; }

    public IEnumerable<SelectListItem> AvailableCategories { get; set; } = Enumerable.Empty<SelectListItem>();
}

public class BookDetailsViewModel
{
    public required Book Book { get; init; }
    public double? AverageRating { get; init; }
    public int ReviewCount { get; init; }
    public required IReadOnlyList<Review> Reviews { get; init; }
    public Review? CurrentUserReview { get; init; }
    public bool CanEditBook { get; init; }
    public ReviewFormViewModel NewReview { get; init; } = new();
}
