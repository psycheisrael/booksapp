namespace Shelved.Web.Models.Entities;

/// <summary>Join table: which books belong to which genres.</summary>
public class BookCategory
{
    public int BookId { get; set; }
    public Book? Book { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }
}
