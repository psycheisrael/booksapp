using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Shelved.Web.Infrastructure;
using Shelved.Web.Models.ViewModels;
using Shelved.Web.Services;

namespace Shelved.Web.Controllers;

[Authorize]
public class BooksController : Controller
{
    private readonly IBookService _books;

    public BooksController(IBookService books) => _books = books;

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private string RequiredUserId => CurrentUserId ?? throw new ForbiddenException();

    // GET /Books?q=tolkien&categoryId=3&sort=TopRated&page=1   (guests allowed)
    [AllowAnonymous]
    public async Task<IActionResult> Index([FromQuery] BookQuery query, CancellationToken ct)
    {
        if (!ModelState.IsValid) query = new BookQuery();

        var categories = await _books.GetCategoriesAsync(ct);
        var genre = categories.FirstOrDefault(c => c.Id == query.CategoryId)?.Name;
        var heading = (query.Q, genre) switch
        {
            ({ Length: > 0 } q, { } g) => $"\"{q}\" in {g}",
            ({ Length: > 0 } q, null) => $"Results for \"{q}\"",
            (_, { } g) => g,
            _ => query.Sort == BookSort.TopRated ? "Best rated books" : "All books",
        };

        return View(new BookListViewModel
        {
            Query = query,
            Results = await _books.SearchAsync(query, ct: ct),
            Categories = categories,
            Heading = heading,
        });
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id, CancellationToken ct) =>
        View(await _books.GetDetailsAsync(id, CurrentUserId, ct));

    // GET /Books/Mine
    public IActionResult Mine() => RedirectToAction("Profile", "Users", new { userName = User.Identity!.Name });

    public async Task<IActionResult> Create(CancellationToken ct) =>
        View(await WithCategoriesAsync(new BookFormViewModel(), ct));

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(ImageValidator.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Create(BookFormViewModel form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(await WithCategoriesAsync(form, ct));

        try
        {
            var id = await _books.CreateAsync(form, RequiredUserId, ct);
            TempData["Success"] = "Book added! Why not leave the first review?";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(await WithCategoriesAsync(form, ct));
        }
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var book = await _books.GetForEditAsync(id, RequiredUserId, ct);
        var form = new BookFormViewModel
        {
            Id = book.Id,
            Title = book.Title,
            Author = book.Author,
            Description = book.Description,
            Isbn = book.Isbn,
            PublishedYear = book.PublishedYear,
            CategoryIds = book.BookCategories.Select(bc => bc.CategoryId).ToList(),
            CurrentCoverUrl = book.CoverUrl,
        };
        return View(await WithCategoriesAsync(form, ct));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(ImageValidator.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, BookFormViewModel form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(await WithCategoriesAsync(form, ct));

        try
        {
            await _books.UpdateAsync(id, form, RequiredUserId, ct);
            TempData["Success"] = "Book updated.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(await WithCategoriesAsync(form, ct));
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _books.DeleteAsync(id, RequiredUserId, ct);
        TempData["Success"] = "Book deleted.";
        return RedirectToAction(nameof(Mine));
    }

    private async Task<BookFormViewModel> WithCategoriesAsync(BookFormViewModel form, CancellationToken ct)
    {
        var categories = await _books.GetCategoriesAsync(ct);
        form.AvailableCategories = categories.Select(c => new SelectListItem(c.Name, c.Id.ToString(), form.CategoryIds.Contains(c.Id)));
        return form;
    }
}
