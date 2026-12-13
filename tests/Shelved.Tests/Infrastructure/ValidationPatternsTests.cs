using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Shelved.Web.Infrastructure;
using Shelved.Web.Models.ViewModels;

namespace Shelved.Tests.Infrastructure;

public class ValidationPatternsTests
{
    [Theory]
    [InlineData("978-0-261-10221-7", "9780261102217")] // ISBN-13 with hyphens
    [InlineData("0261102214", "0261102214")]           // ISBN-10
    [InlineData("0-8044-2957-X", "080442957X")]         // ISBN-10 with X check digit
    [InlineData("978 0 14 044913 6", "9780140449136")] // spaces
    public void NormalizeIsbn_accepts_valid_isbns(string input, string expected) =>
        Assert.Equal(expected, ValidationPatterns.NormalizeIsbn(input));

    [Theory]
    [InlineData("9780261102218")] // bad checksum
    [InlineData("12345")]
    [InlineData("97802611022X7")]
    [InlineData("abcdefghij")]
    public void NormalizeIsbn_rejects_invalid_isbns(string input) =>
        Assert.Null(ValidationPatterns.NormalizeIsbn(input));

    [Theory]
    [InlineData("book_worm", true)]
    [InlineData("a.b-c", true)]
    [InlineData("ab", false)]
    [InlineData("has space", false)]
    [InlineData("<script>", false)]
    public void UserName_pattern(string value, bool valid) =>
        Assert.Equal(valid, Regex.IsMatch(value, ValidationPatterns.UserName));

    [Theory]
    [InlineData("Passw0rd", true)]
    [InlineData("password1", false)] // no upper-case
    [InlineData("PASSWORD1", false)] // no lower-case
    [InlineData("Password", false)]  // no digit
    [InlineData("Pa1", false)]       // too short
    public void Password_pattern(string value, bool valid) =>
        Assert.Equal(valid, Regex.IsMatch(value, ValidationPatterns.Password));

    [Theory]
    [InlineData("J.R.R. Tolkien", true)]
    [InlineData("Ngũgĩ wa Thiong'o", true)]
    [InlineData("Gabriel García Márquez", true)]
    [InlineData("<b>Evil</b>", false)]
    [InlineData("1984", false)]
    public void PersonName_pattern(string value, bool valid) =>
        Assert.Equal(valid, Regex.IsMatch(value, ValidationPatterns.PersonName));

    [Theory]
    [InlineData("https://covers.openlibrary.org/b/id/8406786-L.jpg", true)]
    [InlineData("https://evil.example/b/id/8406786-L.jpg", false)]
    [InlineData("javascript:alert(1)", false)]
    public void Only_open_library_cover_urls_are_allowed(string value, bool valid) =>
        Assert.Equal(valid, Regex.IsMatch(value, ValidationPatterns.OpenLibraryCoverUrl));

    [Fact]
    public void BookForm_validation_reports_every_bad_field()
    {
        var form = new BookFormViewModel { Title = "", Author = "<x>", Isbn = "123", PublishedYear = 1200 };
        var results = new List<ValidationResult>();

        Validator.TryValidateObject(form, new ValidationContext(form), results, validateAllProperties: true);

        var fields = results.SelectMany(r => r.MemberNames).ToHashSet();
        Assert.Contains(nameof(form.Title), fields);
        Assert.Contains(nameof(form.Author), fields);
        Assert.Contains(nameof(form.Isbn), fields);
        Assert.Contains(nameof(form.PublishedYear), fields);
        Assert.Contains(nameof(form.CategoryIds), fields);
    }
}
