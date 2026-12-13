using System.ComponentModel.DataAnnotations;

namespace Shelved.Web.Models.ViewModels;

public class ReviewFormViewModel
{
    public int? Id { get; set; }

    [Required]
    public int BookId { get; set; }

    public string? BookTitle { get; set; }

    [Required, Range(1, 5, ErrorMessage = "Pick a rating from 1 to 5 stars.")]
    public int Rating { get; set; }

    [StringLength(2000, ErrorMessage = "Reviews are limited to 2000 characters.")]
    public string? Comment { get; set; }
}

public class UserProfileViewModel
{
    public required string UserName { get; init; }
    public required string DisplayName { get; init; }
    public DateTime JoinedAtUtc { get; init; }
    public required PagedResult<BookSummary> BooksAdded { get; init; }
    public int ReviewCount { get; init; }
}
