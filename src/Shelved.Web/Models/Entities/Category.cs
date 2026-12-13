namespace Shelved.Web.Models.Entities;

/// <summary>A genre, e.g. Fantasy or Biography.</summary>
public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public ICollection<BookCategory> BookCategories { get; set; } = new List<BookCategory>();
}
