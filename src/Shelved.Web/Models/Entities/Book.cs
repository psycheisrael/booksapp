namespace Shelved.Web.Models.Entities;

public class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Isbn { get; set; }
    public int? PublishedYear { get; set; }

    /// <summary>Relative path of a cover the user uploaded (wwwroot/uploads/...).</summary>
    public string? UploadedCoverPath { get; set; }

    /// <summary>Cover URL pulled from the Open Library API.</summary>
    public string? ExternalCoverUrl { get; set; }

    /// <summary>Open Library work key, e.g. "/works/OL45804W".</summary>
    public string? OpenLibraryKey { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>The user who posted the book (books ⇄ users "posted by" relationship).</summary>
    public string CreatedByUserId { get; set; } = string.Empty;
    public ApplicationUser? CreatedByUser { get; set; }

    public ICollection<BookCategory> BookCategories { get; set; } = new List<BookCategory>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    public string? CoverUrl => UploadedCoverPath ?? ExternalCoverUrl;
}
