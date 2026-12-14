using MediaBrowser.Common.Api;
using MediaBrowser.Common.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SkiaSharp;

namespace GoldfishGallery;

[ApiController]
[Route("GoldfishGallery")]
public sealed class GalleryController(IApplicationPaths paths) : ControllerBase
{
    private const int MaxUpload = 5 * 1024 * 1024;
    private readonly AvatarStore _store = new(paths);

    [AllowAnonymous]
    [HttpGet("gallery.js")]
    [ResponseCache(Duration = 300)]
    public IActionResult Script() => Resource("gallery.js", "text/javascript");

    [AllowAnonymous]
    [HttpGet("gallery.css")]
    [ResponseCache(Duration = 300)]
    public IActionResult Styles() => Resource("gallery.css", "text/css");

    [Authorize]
    [HttpGet("avatars")]
    [ResponseCache(NoStore = true)]
    public AvatarInfo[] List() => _store.List();

    [Authorize]
    [HttpGet("avatars/{id}.jpg")]
    [ResponseCache(NoStore = true)]
    public IActionResult Avatar(string id)
    {
        var stream = _store.Open(id);
        return stream is null ? NotFound() : File(stream, "image/jpeg");
    }

    [Authorize(Policy = Policies.RequiresElevation)]
    [HttpPost("avatars")]
    [RequestSizeLimit(MaxUpload + 16 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUpload)]
    public IActionResult Add([FromForm] string name, [FromForm] string? hebrewName, IFormFile image)
    {
        name = name.Trim();
        hebrewName = hebrewName?.Trim();
        if (name.Length is < 1 or > 80 || hebrewName?.Length > 80 || image.Length is < 1 or > MaxUpload)
        {
            return BadRequest("Enter a name up to 80 characters and an image up to 5 MB.");
        }

        using var input = image.OpenReadStream();
        using var codec = SKCodec.Create(input);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp)
            || codec.Info.Width is < 1 or > 4096 || codec.Info.Height is < 1 or > 4096)
        {
            return BadRequest("Choose a JPEG, PNG or WebP image up to 4096 pixels on each side.");
        }

        using var source = new SKBitmap(codec.Info.WithColorType(SKColorType.Rgba8888));
        if (codec.GetPixels(source.Info, source.GetPixels()) != SKCodecResult.Success)
        {
            return BadRequest("The image could not be decoded.");
        }

        const int size = 320;
        int side = Math.Min(source.Width, source.Height);
        int x = (source.Width - side) / 2;
        int y = (source.Height - side) / 2;
        using var output = new SKBitmap(size, size, SKColorType.Rgba8888, SKAlphaType.Opaque);
        using var canvas = new SKCanvas(output);
        canvas.Clear(SKColors.White);
        using var bitmap = SKImage.FromBitmap(source);
        canvas.DrawImage(bitmap, new SKRect(x, y, x + side, y + side), new SKRect(0, 0, size, size),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None));
        canvas.Flush();
        using var jpeg = output.Encode(SKEncodedImageFormat.Jpeg, 88);
        var avatar = _store.Add(name, hebrewName, jpeg.ToArray());
        return avatar is null ? Conflict("The gallery already has 64 uploaded images.") : StatusCode(201, avatar);
    }

    [Authorize(Policy = Policies.RequiresElevation)]
    [HttpDelete("avatars/{id}")]
    public IActionResult Remove(string id) => _store.Remove(id) ? NoContent() : NotFound();

    private IActionResult Resource(string name, string mimeType)
    {
        var stream = typeof(GalleryController).Assembly.GetManifestResourceStream($"GoldfishGallery.Web.{name}");
        return stream is null ? NotFound() : File(stream, mimeType);
    }
}
