using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shelved.Web.Infrastructure;
using Shelved.Web.Services;
using System.Text.RegularExpressions;

namespace Shelved.Web.Controllers;

/// <summary>JSON endpoints used by the "Add book" page to autofill details and covers.</summary>
[ApiController]
[Authorize]
[Route("api/openlibrary")]
[EnableRateLimiting("openlibrary")]
public class OpenLibraryController : ControllerBase
{
    private readonly IOpenLibraryClient _client;

    public OpenLibraryController(IOpenLibraryClient client) => _client = client;

    // GET /api/openlibrary/search?q=the+hobbit
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? q, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length < 2 || q.Length > 100)
            return BadRequest(new { error = "Search must be 2–100 characters." });

        return Ok(await _client.SearchAsync(q, 8, ct));
    }

    // GET /api/openlibrary/description?key=/works/OL27448W
    [HttpGet("description")]
    public async Task<IActionResult> Description([FromQuery] string? key, CancellationToken ct)
    {
        if (key is null || !Regex.IsMatch(key, ValidationPatterns.OpenLibraryWorkKey, RegexOptions.None, TimeSpan.FromMilliseconds(100)))
            return BadRequest(new { error = "Invalid work key." });

        return Ok(new { description = await _client.GetDescriptionAsync(key, ct) });
    }
}
