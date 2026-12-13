namespace Shelved.Web.Models.Entities;

/// <summary>
/// A user's star rating + comment on a book. This is the books ⇄ users join table
/// (one review per user per book), carrying the rating as payload.
/// </summary>
public class Review
{
    public int Id { get; set; }

    public int BookId { get; set; }
    public Book? Book { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    /// <summary>1 to 5 stars.</summary>
    public int Rating { get; set; }
    public string? Comment { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}
