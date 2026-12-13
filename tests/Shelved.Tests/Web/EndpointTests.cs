using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Shelved.Tests.Web;

public class EndpointTests : IClassFixture<ShelvedWebFactory>
{
    private readonly HttpClient _client;

    public EndpointTests(ShelvedWebFactory factory) =>
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    [Theory]
    [InlineData("/")]
    [InlineData("/Books")]
    [InlineData("/Books?sort=TopRated&categoryId=3&q=tolkien")]
    [InlineData("/Account/Login")]
    [InlineData("/Account/Register")]
    public async Task Guests_can_view_public_pages(string url)
    {
        var res = await _client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Theory]
    [InlineData("/Books/Create")]
    [InlineData("/Books/Mine")]
    [InlineData("/Reviews/Edit/1")]
    [InlineData("/api/openlibrary/search?q=dune")]
    public async Task Guests_are_sent_to_login_for_member_actions(string url)
    {
        var res = await _client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.StartsWith("/Account/Login", res.Headers.Location!.PathAndQuery, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Missing_book_renders_friendly_404()
    {
        var res = await _client.GetAsync("/Books/Details/424242");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        Assert.Contains("on our shelves", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Posting_without_antiforgery_token_is_rejected()
    {
        var res = await _client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["UserNameOrEmail"] = "x", ["Password"] = "y",
        }));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }
}
