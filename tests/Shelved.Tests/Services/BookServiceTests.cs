using Microsoft.EntityFrameworkCore;
using Shelved.Tests.Helpers;
using Shelved.Web.Infrastructure;
using Shelved.Web.Models.ViewModels;

namespace Shelved.Tests.Services;

public class BookServiceTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly string _alice;
    private readonly string _bob;
    private readonly string _cara;

    public BookServiceTests()
    {
        _alice = _t.AddUser("alice").Id;
        _bob = _t.AddUser("bob").Id;
        _cara = _t.AddUser("cara").Id;
    }

    public void Dispose() => _t.Dispose();

    [Fact]
    public async Task TopRated_orders_by_average_then_review_count_and_puts_unrated_last()
    {
        var unrated = await _t.AddBookAsync(_alice, "Unrated");
        var good = await _t.AddBookAsync(_alice, "Good");          // avg 4.0 from 1 review
        var great = await _t.AddBookAsync(_alice, "Great");        // avg 4.5
        var goodPopular = await _t.AddBookAsync(_alice, "Good+");  // avg 4.0 from 2 reviews
        var bad = await _t.AddBookAsync(_alice, "Bad");            // avg 1.0

        await _t.RateAsync(good, _bob, 4);
        await _t.RateAsync(great, _bob, 5);
        await _t.RateAsync(great, _cara, 4);
        await _t.RateAsync(goodPopular, _bob, 4);
        await _t.RateAsync(goodPopular, _cara, 4);
        await _t.RateAsync(bad, _bob, 1);

        var result = await _t.Books().SearchAsync(new BookQuery { Sort = BookSort.TopRated });

        Assert.Equal(new[] { great, goodPopular, good, bad, unrated }, result.Items.Select(i => i.Id));
        Assert.Equal(4.5, result.Items[0].AverageRating);
        Assert.Null(result.Items[^1].AverageRating);
    }

    [Theory]
    [InlineData("hobbit")]   // title, case-insensitive
    [InlineData("TOLKIEN")]  // author
    public async Task Search_matches_title_or_author(string q)
    {
        await _t.AddBookAsync(_alice, "The Hobbit", "J.R.R. Tolkien");
        await _t.AddBookAsync(_alice, "Dune", "Frank Herbert");

        var result = await _t.Books().SearchAsync(new BookQuery { Q = q });

        Assert.Single(result.Items);
        Assert.Equal("The Hobbit", result.Items[0].Title);
    }

    [Fact]
    public async Task Search_filters_by_genre()
    {
        await _t.AddBookAsync(_alice, "Dune", "Frank Herbert", 4);          // Sci-fi
        await _t.AddBookAsync(_alice, "The Hobbit", "J.R.R. Tolkien", 3, 1); // Fantasy + Fiction

        var result = await _t.Books().SearchAsync(new BookQuery { CategoryId = 3 });

        Assert.Equal("The Hobbit", Assert.Single(result.Items).Title);
        Assert.Equal(new[] { "Fantasy", "Fiction" }, result.Items[0].Categories);
    }

    [Fact]
    public async Task Search_can_be_limited_to_books_posted_by_one_user()
    {
        await _t.AddBookAsync(_alice, "Alice's book");
        await _t.AddBookAsync(_bob, "Bob's book");

        var result = await _t.Books().SearchAsync(new BookQuery(), createdByUserId: _bob);

        Assert.Equal("Bob's book", Assert.Single(result.Items).Title);
    }

    [Fact]
    public async Task Search_pages_results()
    {
        for (var i = 0; i < BookQuery.PageSize + 3; i++)
            await _t.AddBookAsync(_alice, $"Book {i:00}");

        var page2 = await _t.Books().SearchAsync(new BookQuery { Sort = BookSort.Title, Page = 2 });

        Assert.Equal(3, page2.Items.Count);
        Assert.Equal(2, page2.TotalPages);
        Assert.False(page2.HasNext);
    }

    [Fact]
    public async Task Create_normalises_isbn_and_rejects_duplicates()
    {
        var id = await _t.Books().CreateAsync(new BookFormViewModel
        {
            Title = "  The Hobbit ", Author = "J.R.R. Tolkien", Isbn = "978-0-261-10221-7", CategoryIds = { 3 },
        }, _alice);

        var book = await _t.Db.Books.SingleAsync(b => b.Id == id);
        Assert.Equal("The Hobbit", book.Title);
        Assert.Equal("9780261102217", book.Isbn);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _t.AddBookAsync(_bob, "the hobbit", "j.r.r. tolkien"));
    }

    [Fact]
    public async Task Create_rejects_unknown_genres() =>
        await Assert.ThrowsAsync<BusinessRuleException>(() => _t.AddBookAsync(_alice, "X", "Y", 999));

    [Fact]
    public async Task Only_the_poster_can_edit_or_delete_a_book()
    {
        var id = await _t.AddBookAsync(_alice, "Mine");
        var form = new BookFormViewModel { Title = "Hijacked", Author = "Bob", CategoryIds = { 1 } };

        await Assert.ThrowsAsync<ForbiddenException>(() => _t.Books().UpdateAsync(id, form, _bob));
        await Assert.ThrowsAsync<ForbiddenException>(() => _t.Books().DeleteAsync(id, _bob));
        await Assert.ThrowsAsync<ForbiddenException>(() => _t.Books().GetForEditAsync(id, _bob));
    }

    [Fact]
    public async Task Update_replaces_genres()
    {
        var id = await _t.AddBookAsync(_alice, "Dune", "Frank Herbert", 1);

        await _t.Books().UpdateAsync(id, new BookFormViewModel { Title = "Dune", Author = "Frank Herbert", CategoryIds = { 4, 13 } }, _alice);

        using var fresh = _t.NewContext();
        var genres = await fresh.BookCategories.Where(bc => bc.BookId == id).Select(bc => bc.CategoryId).OrderBy(x => x).ToListAsync();
        Assert.Equal(new[] { 4, 13 }, genres);
    }

    [Fact]
    public async Task Delete_removes_reviews_and_uploaded_cover()
    {
        var id = await _t.AddBookAsync(_alice, "Doomed");
        await _t.RateAsync(id, _bob, 3);
        var book = await _t.Db.Books.SingleAsync(b => b.Id == id);
        book.UploadedCoverPath = "/uploads/doomed.png";
        await _t.Db.SaveChangesAsync();

        await _t.Books().DeleteAsync(id, _alice);

        Assert.False(await _t.Db.Books.AnyAsync(b => b.Id == id));
        Assert.False(await _t.Db.Reviews.AnyAsync(r => r.BookId == id));
        Assert.Contains("/uploads/doomed.png", _t.Images.Deleted);
    }

    [Fact]
    public async Task Details_of_missing_book_throws_not_found() =>
        await Assert.ThrowsAsync<NotFoundException>(() => _t.Books().GetDetailsAsync(12345, null));

    [Fact]
    public async Task Details_computes_average_and_flags_current_users_review()
    {
        var id = await _t.AddBookAsync(_alice, "Rated");
        await _t.RateAsync(id, _bob, 5);
        await _t.RateAsync(id, _cara, 2);

        var details = await _t.Books().GetDetailsAsync(id, _bob);

        Assert.Equal(3.5, details.AverageRating);
        Assert.Equal(2, details.ReviewCount);
        Assert.Equal(_bob, details.CurrentUserReview?.UserId);
        Assert.False(details.CanEditBook);
    }
}
