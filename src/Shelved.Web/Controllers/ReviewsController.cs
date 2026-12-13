using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shelved.Web.Infrastructure;
using Shelved.Web.Models.ViewModels;
using Shelved.Web.Services;

namespace Shelved.Web.Controllers;

[Authorize]
public class ReviewsController : Controller
{
    private readonly IReviewService _reviews;

    public ReviewsController(IReviewService reviews) => _reviews = reviews;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new ForbiddenException();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReviewFormViewModel form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToBook(form.BookId);
        }

        try
        {
            await _reviews.AddAsync(form, UserId, ct);
            TempData["Success"] = "Thanks for your review!";
        }
        catch (BusinessRuleException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToBook(form.BookId);
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var review = await _reviews.GetForEditAsync(id, UserId, ct);
        return View(new ReviewFormViewModel
        {
            Id = review.Id,
            BookId = review.BookId,
            BookTitle = review.Book?.Title,
            Rating = review.Rating,
            Comment = review.Comment,
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ReviewFormViewModel form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(form);

        await _reviews.UpdateAsync(id, form, UserId, ct);
        TempData["Success"] = "Review updated.";
        return RedirectToBook(form.BookId);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var bookId = await _reviews.DeleteAsync(id, UserId, ct);
        TempData["Success"] = "Review deleted.";
        return RedirectToBook(bookId);
    }

    private IActionResult RedirectToBook(int bookId) =>
        Redirect(Url.Action("Details", "Books", new { id = bookId }) + "#reviews");
}
