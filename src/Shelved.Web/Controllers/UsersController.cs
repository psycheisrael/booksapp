using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shelved.Web.Data;
using Shelved.Web.Infrastructure;
using Shelved.Web.Models.Entities;
using Shelved.Web.Models.ViewModels;
using Shelved.Web.Services;

namespace Shelved.Web.Controllers;

public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly IBookService _books;
    private readonly ApplicationDbContext _db;

    public UsersController(UserManager<ApplicationUser> users, IBookService books, ApplicationDbContext db)
    {
        _users = users;
        _books = books;
        _db = db;
    }

    // GET /u/{userName}  – every book a member has posted (guests allowed)
    [HttpGet("/u/{userName}")]
    public async Task<IActionResult> Profile(string userName, int page = 1, CancellationToken ct = default)
    {
        var user = await _users.FindByNameAsync(userName) ?? throw new NotFoundException("User", userName);

        return View(new UserProfileViewModel
        {
            UserName = user.UserName!,
            DisplayName = user.DisplayName,
            JoinedAtUtc = user.JoinedAtUtc,
            BooksAdded = await _books.SearchAsync(new BookQuery { Sort = BookSort.Newest, Page = page }, user.Id, ct),
            ReviewCount = await _db.Reviews.CountAsync(r => r.UserId == user.Id, ct),
        });
    }
}
