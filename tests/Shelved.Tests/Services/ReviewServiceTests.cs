using Microsoft.EntityFrameworkCore;
using Shelved.Tests.Helpers;
using Shelved.Web.Infrastructure;
using Shelved.Web.Models.ViewModels;

namespace Shelved.Tests.Services;

public class ReviewServiceTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly string _alice;
    private readonly string _bob;
    private int _bookId;

    public ReviewServiceTests()
    {
        _alice = _t.AddUser("alice").Id;
        _bob = _t.AddUser("bob").Id;
        _bookId = _t.AddBookAsync(_alice, "Book").GetAwaiter().GetResult();
    }

    public void Dispose() => _t.Dispose();

    [Fact]
    public async Task Add_saves_trimmed_comment()
    {
        var id = await _t.Reviews().AddAsync(new ReviewFormViewModel { BookId = _bookId, Rating = 4, Comment = "  Loved it  " }, _bob);

        var review = await _t.Db.Reviews.SingleAsync(r => r.Id == id);
        Assert.Equal(4, review.Rating);
        Assert.Equal("Loved it", review.Comment);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task Rating_must_be_1_to_5(int rating) =>
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _t.Reviews().AddAsync(new ReviewFormViewModel { BookId = _bookId, Rating = rating }, _bob));

    [Fact]
    public async Task One_review_per_user_per_book()
    {
        await _t.RateAsync(_bookId, _bob, 3);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _t.RateAsync(_bookId, _bob, 5));
    }

    [Fact]
    public async Task Reviewing_a_missing_book_throws_not_found() =>
        await Assert.ThrowsAsync<NotFoundException>(() => _t.RateAsync(999, _bob, 5));

    [Fact]
    public async Task Owner_can_edit_and_edit_is_timestamped()
    {
        var id = await _t.Reviews().AddAsync(new ReviewFormViewModel { BookId = _bookId, Rating = 2 }, _bob);

        await _t.Reviews().UpdateAsync(id, new ReviewFormViewModel { BookId = _bookId, Rating = 5, Comment = "Changed my mind" }, _bob);

        var review = await _t.Db.Reviews.SingleAsync(r => r.Id == id);
        Assert.Equal(5, review.Rating);
        Assert.Equal("Changed my mind", review.Comment);
        Assert.NotNull(review.UpdatedAtUtc);
    }

    [Fact]
    public async Task Others_cannot_edit_or_delete_a_review()
    {
        var id = await _t.Reviews().AddAsync(new ReviewFormViewModel { BookId = _bookId, Rating = 2 }, _bob);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _t.Reviews().UpdateAsync(id, new ReviewFormViewModel { BookId = _bookId, Rating = 1 }, _alice));
        await Assert.ThrowsAsync<ForbiddenException>(() => _t.Reviews().DeleteAsync(id, _alice));
    }

    [Fact]
    public async Task Delete_returns_book_id()
    {
        var id = await _t.Reviews().AddAsync(new ReviewFormViewModel { BookId = _bookId, Rating = 2 }, _bob);

        Assert.Equal(_bookId, await _t.Reviews().DeleteAsync(id, _bob));
        Assert.False(await _t.Db.Reviews.AnyAsync());
    }
}
