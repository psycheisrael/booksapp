using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Shelved.Web.Services;

namespace Shelved.Tests.Services;

public class OpenLibraryClientTests
{
    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;
        public Uri? LastUri { get; private set; }
        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            LastUri = request.RequestUri;
            return Task.FromResult(_respond(request));
        }
    }

    private static (OpenLibraryClient client, StubHandler handler) Create(HttpStatusCode status, string json)
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://openlibrary.org/") };
        return (new OpenLibraryClient(http, NullLogger<OpenLibraryClient>.Instance), handler);
    }

    [Fact]
    public async Task Search_maps_results_and_builds_cover_urls()
    {
        const string json = """
        { "docs": [
            { "key": "/works/OL27482W", "title": "The Hobbit", "author_name": ["J.R.R. Tolkien"],
              "first_publish_year": 1937, "isbn": ["0261102214", "9780261102217"], "cover_i": 14627509,
              "subject": ["Fantasy fiction", "Dragons"] },
            { "key": "/works/OL1W", "title": "No cover" },
            { "title": "Missing key is skipped" }
        ] }
        """;
        var (client, handler) = Create(HttpStatusCode.OK, json);

        var results = await client.SearchAsync("the hobbit & co");

        Assert.Equal(2, results.Count);
        var hobbit = results[0];
        Assert.Equal("J.R.R. Tolkien", hobbit.Author);
        Assert.Equal(1937, hobbit.FirstPublishYear);
        Assert.Equal("9780261102217", hobbit.Isbn); // prefers ISBN-13
        Assert.Equal("https://covers.openlibrary.org/b/id/14627509-L.jpg", hobbit.CoverUrl);
        Assert.Null(results[1].CoverUrl);
        Assert.Contains("q=the%20hobbit%20%26%20co", handler.LastUri!.AbsoluteUri); // query is URL-encoded
    }

    [Fact]
    public async Task Search_returns_empty_when_api_fails()
    {
        var (client, _) = Create(HttpStatusCode.ServiceUnavailable, "oops");
        Assert.Empty(await client.SearchAsync("anything"));
    }

    [Theory]
    [InlineData("""{ "description": "Plain text" }""", "Plain text")]
    [InlineData("""{ "description": { "type": "/type/text", "value": "Typed text" } }""", "Typed text")]
    [InlineData("""{ "title": "No description" }""", null)]
    public async Task GetDescription_handles_both_open_library_shapes(string json, string? expected)
    {
        var (client, _) = Create(HttpStatusCode.OK, json);
        Assert.Equal(expected, await client.GetDescriptionAsync("/works/OL1W"));
    }
}
