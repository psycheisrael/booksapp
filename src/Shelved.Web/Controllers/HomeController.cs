using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Shelved.Web.Models.ViewModels;
using Shelved.Web.Services;

namespace Shelved.Web.Controllers;

public class HomeController : Controller
{
    private readonly IBookService _books;

    public HomeController(IBookService books) => _books = books;

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewBag.TopRated = await _books.SearchAsync(new BookQuery { Sort = BookSort.TopRated }, ct: ct);
        ViewBag.Newest = await _books.SearchAsync(new BookQuery { Sort = BookSort.Newest }, ct: ct);
        return View();
    }

    [Route("/error")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

    [Route("/status/{code:int}")]
    public IActionResult Status(int code)
    {
        Response.StatusCode = code;
        return View("Error", new ErrorViewModel { StatusCode = code, RequestId = HttpContext.TraceIdentifier });
    }
}
