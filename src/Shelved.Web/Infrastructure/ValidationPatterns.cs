using System.Text.RegularExpressions;

namespace Shelved.Web.Infrastructure;

/// <summary>Central place for every regex used in input validation.</summary>
public static partial class ValidationPatterns
{
    /// <summary>3–30 chars: letters, digits, dot, underscore, hyphen.</summary>
    public const string UserName = @"^[A-Za-z0-9._-]{3,30}$";

    /// <summary>2–50 chars: letters (any language), digits, space, apostrophe, dot, hyphen, underscore.</summary>
    public const string DisplayName = @"^[\p{L}\p{N} .'_-]{2,50}$";

    /// <summary>At least 8 chars with an upper-case letter, a lower-case letter and a digit.</summary>
    public const string Password = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,100}$";

    /// <summary>Author names: letters (incl. accents), spaces and common punctuation such as "J.R.R. Tolkien" or "Ngũgĩ wa Thiong'o".</summary>
    public const string PersonName = @"^[\p{L}\p{M}][\p{L}\p{M} .,'&-]{1,149}$";

    /// <summary>ISBN-10 or ISBN-13, hyphens/spaces allowed (checksum is verified separately).</summary>
    public const string Isbn = @"^(?:[0-9][0-9 -]{8,15}[0-9Xx])$";

    /// <summary>Only Open Library cover images may be stored as external cover URLs.</summary>
    public const string OpenLibraryCoverUrl = @"^https://covers\.openlibrary\.org/b/(?:id|isbn|olid)/[A-Za-z0-9-]+-[SML]\.jpg$";

    /// <summary>Open Library work keys look like /works/OL45804W.</summary>
    public const string OpenLibraryWorkKey = @"^/works/OL\d+W$";

    [GeneratedRegex(@"[\s-]")]
    private static partial Regex IsbnSeparators();

    /// <summary>Strips separators and returns the bare ISBN, or null if it is not a valid ISBN-10/13 (checksum included).</summary>
    public static string? NormalizeIsbn(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var isbn = IsbnSeparators().Replace(raw, string.Empty).ToUpperInvariant();

        return isbn.Length switch
        {
            10 when IsValidIsbn10(isbn) => isbn,
            13 when IsValidIsbn13(isbn) => isbn,
            _ => null
        };
    }

    private static bool IsValidIsbn10(string isbn)
    {
        var sum = 0;
        for (var i = 0; i < 10; i++)
        {
            var c = isbn[i];
            int digit;
            if (char.IsDigit(c)) digit = c - '0';
            else if (c == 'X' && i == 9) digit = 10;
            else return false;
            sum += digit * (10 - i);
        }
        return sum % 11 == 0;
    }

    private static bool IsValidIsbn13(string isbn)
    {
        if (!isbn.All(char.IsDigit)) return false;
        var sum = 0;
        for (var i = 0; i < 13; i++)
            sum += (isbn[i] - '0') * (i % 2 == 0 ? 1 : 3);
        return sum % 10 == 0;
    }
}
