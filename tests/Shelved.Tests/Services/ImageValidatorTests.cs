using Shelved.Web.Infrastructure;
using Shelved.Web.Services;

namespace Shelved.Tests.Services;

public class ImageValidatorTests
{
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0 };
    private static readonly byte[] Jpg = { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0 };

    [Theory]
    [InlineData("cover.png", ".png")]
    [InlineData("COVER.PNG", ".png")]
    public void Accepts_real_png(string name, string expectedExt) =>
        Assert.Equal(expectedExt, ImageValidator.Validate(name, Png.Length, new MemoryStream(Png)));

    [Fact]
    public void Jpeg_extension_is_normalised() =>
        Assert.Equal(".jpg", ImageValidator.Validate("a.jpeg", Jpg.Length, new MemoryStream(Jpg)));

    [Fact]
    public void Rejects_renamed_non_image()
    {
        var text = "<html>not an image</html>"u8.ToArray();
        var ex = Assert.Throws<BusinessRuleException>(() => ImageValidator.Validate("cover.jpg", text.Length, new MemoryStream(text)));
        Assert.Contains("valid image", ex.Message);
    }

    [Fact]
    public void Rejects_disallowed_extension() =>
        Assert.Throws<BusinessRuleException>(() => ImageValidator.Validate("cover.svg", Png.Length, new MemoryStream(Png)));

    [Fact]
    public void Rejects_files_over_2mb() =>
        Assert.Throws<BusinessRuleException>(() => ImageValidator.Validate("cover.png", ImageValidator.MaxBytes + 1, new MemoryStream(Png)));
}
