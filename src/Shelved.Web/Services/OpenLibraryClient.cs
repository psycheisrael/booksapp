using System.Text.Json;
using System.Text.Json.Serialization;

namespace Shelved.Web.Services;

public record OpenLibraryBook(
    string Key,
    string Title,
    string? Author,
    int? FirstPublishYear,
    string? Isbn,
    string? CoverUrl,
    IReadOnlyList<string> Subjects);

public interface IOpenLibraryClient
{
    Task<IReadOnlyList<OpenLibraryBook>> SearchAsync(string query, int limit = 8, CancellationToken ct = default);
    Task<string?> GetDescriptionAsync(string workKey, CancellationToken ct = default);
}

/// <summary>
/// Typed HttpClient for the free Open Library API (https://openlibrary.org/developers/api). No key needed.
/// Failures are logged and degrade to "no results" so the site keeps working if the API is down.
/// </summary>
public class OpenLibraryClient : IOpenLibraryClient
{
    public const string CoverBaseUrl = "https://covers.openlibrary.org/b/id/";
    private const string SearchFields = "key,title,author_name,first_publish_year,isbn,cover_i,subject";

    private readonly HttpClient _http;
    private readonly ILogger<OpenLibraryClient> _logger;

    public OpenLibraryClient(HttpClient http, ILogger<OpenLibraryClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<IReadOnlyList<OpenLibraryBook>> SearchAsync(string query, int limit = 8, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query)) return Array.Empty<OpenLibraryBook>();
        limit = Math.Clamp(limit, 1, 20);

        var url = $"search.json?q={Uri.EscapeDataString(query.Trim())}&limit={limit}&fields={SearchFields}";
        try
        {
            var result = await _http.GetFromJsonAsync<SearchResponse>(url, ct);
            return result?.Docs
                .Where(d => !string.IsNullOrWhiteSpace(d.Key) && !string.IsNullOrWhiteSpace(d.Title))
                .Select(d => new OpenLibraryBook(
                    d.Key!,
                    d.Title!,
                    d.AuthorName?.FirstOrDefault(),
                    d.FirstPublishYear,
                    PickIsbn(d.Isbn),
                    d.CoverId is > 0 ? $"{CoverBaseUrl}{d.CoverId}-L.jpg" : null,
                    d.Subject?.Take(8).ToList() ?? new List<string>()))
                .ToList() ?? new List<OpenLibraryBook>();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException)
        {
            _logger.LogWarning(ex, "Open Library search failed for {Query}", query);
            return Array.Empty<OpenLibraryBook>();
        }
    }

    public async Task<string?> GetDescriptionAsync(string workKey, CancellationToken ct = default)
    {
        try
        {
            using var doc = JsonDocument.Parse(await _http.GetStringAsync($"{workKey.TrimStart('/')}.json", ct));
            if (!doc.RootElement.TryGetProperty("description", out var desc)) return null;

            // Open Library returns either a plain string or { "type": "/type/text", "value": "..." }.
            return desc.ValueKind switch
            {
                JsonValueKind.String => desc.GetString(),
                JsonValueKind.Object when desc.TryGetProperty("value", out var v) => v.GetString(),
                _ => null
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Open Library description lookup failed for {WorkKey}", workKey);
            return null;
        }
    }

    /// <summary>Prefer a 13-digit ISBN; fall back to the first one listed.</summary>
    private static string? PickIsbn(List<string>? isbns) =>
        isbns?.FirstOrDefault(i => i.Length == 13) ?? isbns?.FirstOrDefault();

    private sealed class SearchResponse
    {
        [JsonPropertyName("docs")] public List<SearchDoc> Docs { get; set; } = new();
    }

    private sealed class SearchDoc
    {
        [JsonPropertyName("key")] public string? Key { get; set; }
        [JsonPropertyName("title")] public string? Title { get; set; }
        [JsonPropertyName("author_name")] public List<string>? AuthorName { get; set; }
        [JsonPropertyName("first_publish_year")] public int? FirstPublishYear { get; set; }
        [JsonPropertyName("isbn")] public List<string>? Isbn { get; set; }
        [JsonPropertyName("cover_i")] public int? CoverId { get; set; }
        [JsonPropertyName("subject")] public List<string>? Subject { get; set; }
    }
}
