using Shelved.Web.Models.Entities;

namespace Shelved.Web.Data;

public static class SeedData
{
    public static readonly Category[] Categories =
    {
        new() { Id = 1, Name = "Fiction" },
        new() { Id = 2, Name = "Non-Fiction" },
        new() { Id = 3, Name = "Fantasy" },
        new() { Id = 4, Name = "Science Fiction" },
        new() { Id = 5, Name = "Mystery" },
        new() { Id = 6, Name = "Thriller" },
        new() { Id = 7, Name = "Romance" },
        new() { Id = 8, Name = "Horror" },
        new() { Id = 9, Name = "Biography" },
        new() { Id = 10, Name = "History" },
        new() { Id = 11, Name = "Self-Help" },
        new() { Id = 12, Name = "Young Adult" },
        new() { Id = 13, Name = "Classics" },
        new() { Id = 14, Name = "Poetry" },
        new() { Id = 15, Name = "Graphic Novel" },
    };
}
