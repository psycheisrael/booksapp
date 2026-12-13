using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Shelved.Tests.Helpers;
using Shelved.Web.Data;
using Shelved.Web.Infrastructure;

namespace Shelved.Tests.Services;

public class DemoDataSeederTests
{
    [Fact]
    public async Task Seeds_once_with_valid_isbns_and_unusable_demo_accounts()
    {
        using var t = new TestDb();

        await DemoDataSeeder.SeedAsync(t.Db, NullLogger.Instance);
        await DemoDataSeeder.SeedAsync(t.Db, NullLogger.Instance); // second run is a no-op

        var books = await t.Db.Books.ToListAsync();
        Assert.Equal(12, books.Count);
        Assert.All(books, b => Assert.Equal(b.Isbn, ValidationPatterns.NormalizeIsbn(b.Isbn)));
        Assert.All(books, b => Assert.Matches(ValidationPatterns.OpenLibraryCoverUrl, b.ExternalCoverUrl!));
        Assert.All(await t.Db.Users.ToListAsync(), u => Assert.Null(u.PasswordHash));
        Assert.True(await t.Db.Reviews.AnyAsync());
    }
}
