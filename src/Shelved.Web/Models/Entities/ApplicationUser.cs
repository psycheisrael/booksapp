using Microsoft.AspNetCore.Identity;

namespace Shelved.Web.Models.Entities;

/// <summary>Registered member. Stored in the AspNetUsers table (ASP.NET Core Identity).</summary>
public class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
    public DateTime JoinedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<Book> BooksAdded { get; set; } = new List<Book>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}
