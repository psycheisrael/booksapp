using Microsoft.EntityFrameworkCore;
using Shelved.Web.Data;
using Shelved.Web.Infrastructure;
using Shelved.Web.Models.Entities;
using Shelved.Web.Models.ViewModels;

namespace Shelved.Web.Services;

public interface IBookService
{
    Task<PagedResult<BookSummary>> SearchAsync(BookQuery query, string? createdByUserId = null, CancellationToken ct = default);
    Task<BookDetailsViewModel> GetDetailsAsync(int id, string? currentUserId, CancellationToken ct = default);
    Task<Book> GetForEditAsync(int id, string userId, CancellationToken ct = default);
    Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken ct = default);
    Task<int> CreateAsync(BookFormViewModel form, string userId, CancellationToken ct = default);
    Task UpdateAsync(int id, BookFormViewModel form, string userId, CancellationToken ct = default);
    Task DeleteAsync(int id, string userId, CancellationToken ct = default);
}

public class BookService : IBookService
{
    private readonly ApplicationDbContext _db;
    private readonly IImageStorage _images;
    private readonly ILogger<BookService> _logger;

    public BookService(ApplicationDbContext db, IImageStorage images, ILogger<BookService> logger)
    {
        _db = db;
        _images = images;
        _logger = logger;
    }

    public async Task<PagedResult<BookSummary>> SearchAsync(BookQuery query, string? createdByUserId = null, CancellationToken ct = default)
    {
        var books = _db.Books.AsNoTracking();

        if (createdByUserId is not null)
            books = books.Where(b => b.CreatedByUserId == createdByUserId);

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            // Matches title OR author. ToLower keeps behaviour identical on case-sensitive providers.
            var term = query.Q.Trim().ToLower();
            books = books.Where(b => b.Title.ToLower().Contains(term) || b.Author.ToLower().Contains(term));
        }

        if (query.CategoryId is { } categoryId)
            books = books.Where(b => b.BookCategories.Any(bc => bc.CategoryId == categoryId));

        var projected = books.Select(b => new
        {
            b.Id,
            b.Title,
            b.Author,
            b.UploadedCoverPath,
            b.ExternalCoverUrl,
            b.CreatedAtUtc,
            Average = b.Reviews.Average(r => (double?)r.Rating),
            Count = b.Reviews.Count,
        });

        projected = query.Sort switch
        {
            // Unrated books sink to the bottom; ties broken by number of reviews (more votes = more trustworthy).
            BookSort.TopRated => projected
                .OrderByDescending(b => b.Average.HasValue)
                .ThenByDescending(b => b.Average)
                .ThenByDescending(b => b.Count)
                .ThenBy(b => b.Title),
            BookSort.MostReviewed => projected.OrderByDescending(b => b.Count).ThenBy(b => b.Title),
            BookSort.Newest => projected.OrderByDescending(b => b.CreatedAtUtc).ThenByDescending(b => b.Id),
            _ => projected.OrderBy(b => b.Title).ThenBy(b => b.Id),
        };

        var total = await projected.CountAsync(ct);
        var page = Math.Max(1, query.Page);
        var rows = await projected
            .Skip((page - 1) * BookQuery.PageSize)
            .Take(BookQuery.PageSize)
            .ToListAsync(ct);

        var ids = rows.Select(r => r.Id).ToList();
        var categories = await _db.BookCategories.AsNoTracking()
            .Where(bc => ids.Contains(bc.BookId))
            .Select(bc => new { bc.BookId, bc.Category!.Name })
            .ToListAsync(ct);
        var categoriesByBook = categories.ToLookup(c => c.BookId, c => c.Name);

        var items = rows.Select(r => new BookSummary(
            r.Id, r.Title, r.Author,
            r.UploadedCoverPath ?? r.ExternalCoverUrl,
            r.Average.HasValue ? Math.Round(r.Average.Value, 1) : null,
            r.Count,
            categoriesByBook[r.Id].OrderBy(n => n).ToList())).ToList();

        return new PagedResult<BookSummary>(items, page, BookQuery.PageSize, total);
    }

    public async Task<BookDetailsViewModel> GetDetailsAsync(int id, string? currentUserId, CancellationToken ct = default)
    {
        var book = await _db.Books.AsNoTracking()
            .Include(b => b.CreatedByUser)
            .Include(b => b.BookCategories).ThenInclude(bc => bc.Category)
            .Include(b => b.Reviews).ThenInclude(r => r.User)
            .AsSplitQuery()
            .FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new NotFoundException("Book", id);

        var reviews = book.Reviews.OrderByDescending(r => r.UpdatedAtUtc ?? r.CreatedAtUtc).ToList();
        return new BookDetailsViewModel
        {
            Book = book,
            Reviews = reviews,
            ReviewCount = reviews.Count,
            AverageRating = reviews.Count > 0 ? Math.Round(reviews.Average(r => r.Rating), 1) : null,
            CurrentUserReview = currentUserId is null ? null : reviews.FirstOrDefault(r => r.UserId == currentUserId),
            CanEditBook = currentUserId is not null && book.CreatedByUserId == currentUserId,
            NewReview = new ReviewFormViewModel { BookId = book.Id, BookTitle = book.Title },
        };
    }

    public async Task<Book> GetForEditAsync(int id, string userId, CancellationToken ct = default)
    {
        var book = await _db.Books.AsNoTracking()
            .Include(b => b.BookCategories)
            .FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new NotFoundException("Book", id);
        EnsureOwner(book, userId);
        return book;
    }

    public async Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken ct = default) =>
        await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);

    public async Task<int> CreateAsync(BookFormViewModel form, string userId, CancellationToken ct = default)
    {
        var title = form.Title.Trim();
        var author = form.Author.Trim();

        var duplicate = await _db.Books.AnyAsync(
            b => b.Title.ToLower() == title.ToLower() && b.Author.ToLower() == author.ToLower(), ct);
        if (duplicate)
            throw new BusinessRuleException($"\"{title}\" by {author} is already on Shelved — add your review to it instead.");

        var categoryIds = await ValidCategoryIdsAsync(form.CategoryIds, ct);

        var book = new Book
        {
            Title = title,
            Author = author,
            Description = Clean(form.Description),
            Isbn = ValidationPatterns.NormalizeIsbn(form.Isbn),
            PublishedYear = form.PublishedYear,
            ExternalCoverUrl = Clean(form.ExternalCoverUrl),
            OpenLibraryKey = Clean(form.OpenLibraryKey),
            CreatedByUserId = userId,
            BookCategories = categoryIds.Select(cid => new BookCategory { CategoryId = cid }).ToList(),
        };

        if (form.CoverImage is not null)
            book.UploadedCoverPath = await _images.SaveCoverAsync(form.CoverImage, ct);

        _db.Books.Add(book);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            await _images.DeleteAsync(book.UploadedCoverPath, ct); // don't leave orphaned files
            throw;
        }

        _logger.LogInformation("User {UserId} added book {BookId} \"{Title}\"", userId, book.Id, book.Title);
        return book.Id;
    }

    public async Task UpdateAsync(int id, BookFormViewModel form, string userId, CancellationToken ct = default)
    {
        var book = await _db.Books.Include(b => b.BookCategories).FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new NotFoundException("Book", id);
        EnsureOwner(book, userId);

        var categoryIds = await ValidCategoryIdsAsync(form.CategoryIds, ct);

        book.Title = form.Title.Trim();
        book.Author = form.Author.Trim();
        book.Description = Clean(form.Description);
        book.Isbn = ValidationPatterns.NormalizeIsbn(form.Isbn);
        book.PublishedYear = form.PublishedYear;

        book.BookCategories.Clear();
        foreach (var cid in categoryIds)
            book.BookCategories.Add(new BookCategory { BookId = book.Id, CategoryId = cid });

        var oldUpload = book.UploadedCoverPath;
        if (form.CoverImage is not null)
        {
            book.UploadedCoverPath = await _images.SaveCoverAsync(form.CoverImage, ct);
        }
        else if (form.RemoveCover)
        {
            book.UploadedCoverPath = null;
            book.ExternalCoverUrl = null;
        }

        await _db.SaveChangesAsync(ct);
        if (oldUpload != book.UploadedCoverPath)
            await _images.DeleteAsync(oldUpload, ct);

        _logger.LogInformation("User {UserId} updated book {BookId}", userId, id);
    }

    public async Task DeleteAsync(int id, string userId, CancellationToken ct = default)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new NotFoundException("Book", id);
        EnsureOwner(book, userId);

        _db.Books.Remove(book); // reviews + genre links cascade
        await _db.SaveChangesAsync(ct);
        await _images.DeleteAsync(book.UploadedCoverPath, ct);

        _logger.LogInformation("User {UserId} deleted book {BookId}", userId, id);
    }

    private static void EnsureOwner(Book book, string userId)
    {
        if (book.CreatedByUserId != userId)
            throw new ForbiddenException("Only the person who added this book can change it.");
    }

    private async Task<List<int>> ValidCategoryIdsAsync(IEnumerable<int> requested, CancellationToken ct)
    {
        var ids = requested.Distinct().ToList();
        var valid = await _db.Categories.Where(c => ids.Contains(c.Id)).Select(c => c.Id).ToListAsync(ct);
        if (valid.Count == 0) throw new BusinessRuleException("Pick at least one genre.");
        return valid;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
