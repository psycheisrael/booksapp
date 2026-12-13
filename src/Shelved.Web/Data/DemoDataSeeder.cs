using Microsoft.EntityFrameworkCore;
using Shelved.Web.Models.Entities;

namespace Shelved.Web.Data;

/// <summary>
/// Fills an empty database with well-known books (covers come from Open Library by ISBN) and a few reviews,
/// so a freshly deployed site doesn't look empty. Enabled with "Database:SeedDemoData": true.
/// The demo reviewer accounts have no password, so nobody can sign in as them.
/// </summary>
public static class DemoDataSeeder
{
    private record DemoBook(string Title, string Author, string Isbn, int Year, int[] Genres, string Description, int[] Ratings);

    // Genre ids match SeedData.Categories.
    private static readonly DemoBook[] Books =
    {
        new("Project Hail Mary", "Andy Weir", "9780593135204", 2021, new[] { 4 },
            "A lone astronaut wakes up on a spacecraft with no memory, and the fate of humanity on his shoulders.", new[] { 5, 5, 5, 4 }),
        new("The Hobbit", "J.R.R. Tolkien", "9780547928227", 1937, new[] { 3, 13 },
            "Bilbo Baggins is swept into a quest with thirteen dwarves to reclaim their mountain home from the dragon Smaug.", new[] { 5, 5, 4 }),
        new("Pride and Prejudice", "Jane Austen", "9780141439518", 1813, new[] { 13, 7 },
            "Elizabeth Bennet and Mr. Darcy clash, misjudge and slowly come to understand one another.", new[] { 5, 4 }),
        new("Educated", "Tara Westover", "9780399590504", 2018, new[] { 9, 2 },
            "A memoir of a woman raised by survivalists in Idaho who goes on to earn a PhD from Cambridge.", new[] { 5, 4 }),
        new("Dune", "Frank Herbert", "9780441172719", 1965, new[] { 4, 13 },
            "On the desert planet Arrakis, Paul Atreides is caught in a deadly struggle over the most valuable substance in the universe.", new[] { 4, 5, 4 }),
        new("Circe", "Madeline Miller", "9780316556347", 2018, new[] { 3, 1 },
            "The witch of Aiaia tells her own story, from the halls of Helios to her island exile.", new[] { 5, 4 }),
        new("1984", "George Orwell", "9780451524935", 1949, new[] { 13, 4 },
            "Winston Smith works for the Ministry of Truth in a world of perpetual war and constant surveillance.", new[] { 5, 4, 4 }),
        new("Gone Girl", "Gillian Flynn", "9780307588371", 2012, new[] { 6, 5 },
            "On their fifth anniversary, Nick Dunne's wife Amy disappears, and suspicion quickly falls on him.", new[] { 3, 4 }),
        new("Sapiens", "Yuval Noah Harari", "9780062316097", 2011, new[] { 10, 2 },
            "A brief history of humankind, from the Stone Age to the twenty-first century.", new[] { 4, 3 }),
        new("The Silent Patient", "Alex Michaelides", "9781250301697", 2019, new[] { 6, 5 },
            "Alicia Berenson shoots her husband and never speaks another word. Her therapist is determined to find out why.", new[] { 3, 4 }),
        new("The Name of the Wind", "Patrick Rothfuss", "9780756404741", 2007, new[] { 3 },
            "Kvothe, now a humble innkeeper, tells the true story of how he became a legend.", new[] { 5 }),
        new("To Kill a Mockingbird", "Harper Lee", "9780061120084", 1960, new[] { 13, 1 },
            "Scout Finch watches her father defend a Black man falsely accused of a crime in 1930s Alabama.", Array.Empty<int>()),
    };

    private static readonly (string UserName, string DisplayName)[] Reviewers =
    {
        ("demo_maya", "Maya"), ("demo_tom", "Tom B."), ("demo_priya", "Priya K."), ("demo_sam", "Sam"),
    };

    private static readonly string[] Comments =
    {
        "Couldn't put it down.", "", "Lived up to the hype.", "A little slow in places, but worth it.", "",
    };

    public static async Task SeedAsync(ApplicationDbContext db, ILogger logger, CancellationToken ct = default)
    {
        if (await db.Books.AnyAsync(ct)) return;

        var users = Reviewers.Select(r => new ApplicationUser
        {
            UserName = r.UserName,
            NormalizedUserName = r.UserName.ToUpperInvariant(),
            DisplayName = r.DisplayName,
            SecurityStamp = Guid.NewGuid().ToString(),
            // No PasswordHash: these accounts can't be signed in to.
        }).ToList();
        db.Users.AddRange(users);

        var i = 0;
        foreach (var b in Books)
        {
            var book = new Book
            {
                Title = b.Title,
                Author = b.Author,
                Isbn = b.Isbn,
                PublishedYear = b.Year,
                Description = b.Description,
                ExternalCoverUrl = $"https://covers.openlibrary.org/b/isbn/{b.Isbn}-L.jpg",
                CreatedByUser = users[i++ % users.Count],
                CreatedAtUtc = DateTime.UtcNow.AddDays(-Books.Length + i),
                BookCategories = b.Genres.Select(g => new BookCategory { CategoryId = g }).ToList(),
                Reviews = b.Ratings.Select((stars, n) => new Review
                {
                    User = users[n % users.Count],
                    Rating = stars,
                    Comment = string.IsNullOrEmpty(Comments[(i + n) % Comments.Length]) ? null : Comments[(i + n) % Comments.Length],
                }).ToList(),
            };
            db.Books.Add(book);
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeded {Count} demo books", Books.Length);
    }
}
