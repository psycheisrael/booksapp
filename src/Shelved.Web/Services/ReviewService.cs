using Microsoft.EntityFrameworkCore;
using Shelved.Web.Data;
using Shelved.Web.Infrastructure;
using Shelved.Web.Models.Entities;
using Shelved.Web.Models.ViewModels;

namespace Shelved.Web.Services;

public interface IReviewService
{
    Task<int> AddAsync(ReviewFormViewModel form, string userId, CancellationToken ct = default);
    Task<Review> GetForEditAsync(int id, string userId, CancellationToken ct = default);
    Task UpdateAsync(int id, ReviewFormViewModel form, string userId, CancellationToken ct = default);
    /// <returns>The id of the book the review belonged to.</returns>
    Task<int> DeleteAsync(int id, string userId, CancellationToken ct = default);
}

public class ReviewService : IReviewService
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<ReviewService> _logger;

    public ReviewService(ApplicationDbContext db, ILogger<ReviewService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<int> AddAsync(ReviewFormViewModel form, string userId, CancellationToken ct = default)
    {
        ValidateRating(form.Rating);

        if (!await _db.Books.AnyAsync(b => b.Id == form.BookId, ct))
            throw new NotFoundException("Book", form.BookId);

        if (await _db.Reviews.AnyAsync(r => r.BookId == form.BookId && r.UserId == userId, ct))
            throw new BusinessRuleException("You've already reviewed this book — edit your existing review instead.");

        var review = new Review
        {
            BookId = form.BookId,
            UserId = userId,
            Rating = form.Rating,
            Comment = Clean(form.Comment),
        };
        _db.Reviews.Add(review);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} rated book {BookId} {Rating}★", userId, form.BookId, form.Rating);
        return review.Id;
    }

    public async Task<Review> GetForEditAsync(int id, string userId, CancellationToken ct = default)
    {
        var review = await _db.Reviews.AsNoTracking().Include(r => r.Book).FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException("Review", id);
        EnsureOwner(review, userId);
        return review;
    }

    public async Task UpdateAsync(int id, ReviewFormViewModel form, string userId, CancellationToken ct = default)
    {
        ValidateRating(form.Rating);
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException("Review", id);
        EnsureOwner(review, userId);

        review.Rating = form.Rating;
        review.Comment = Clean(form.Comment);
        review.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} edited review {ReviewId}", userId, id);
    }

    public async Task<int> DeleteAsync(int id, string userId, CancellationToken ct = default)
    {
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException("Review", id);
        EnsureOwner(review, userId);

        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} deleted review {ReviewId}", userId, id);
        return review.BookId;
    }

    private static void EnsureOwner(Review review, string userId)
    {
        if (review.UserId != userId)
            throw new ForbiddenException("You can only change your own reviews.");
    }

    private static void ValidateRating(int rating)
    {
        if (rating is < 1 or > 5) throw new BusinessRuleException("Ratings must be between 1 and 5 stars.");
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
