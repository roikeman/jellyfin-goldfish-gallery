using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GoldfishGallery;

[ApiController]
[Route("GoldfishGallery")]
public sealed class GalleryController : ControllerBase
{
    private static readonly HashSet<string> Avatars = new(StringComparer.Ordinal)
    {
        "batman", "harry-potter", "astronaut", "pirate", "detective", "samurai", "chef", "dj"
    };

    [AllowAnonymous]
    [HttpGet("gallery.js")]
    [ResponseCache(Duration = 300)]
    public IActionResult Script() => Resource("gallery.js", "text/javascript");

    [AllowAnonymous]
    [HttpGet("gallery.css")]
    [ResponseCache(Duration = 300)]
    public IActionResult Styles() => Resource("gallery.css", "text/css");

    [Authorize]
    [HttpGet("avatars/{id}.jpg")]
    [ResponseCache(Duration = 86400, Location = ResponseCacheLocation.Client)]
    public IActionResult Avatar(string id)
    {
        return Avatars.Contains(id) ? Resource($"avatars.{id}.jpg", "image/jpeg") : NotFound();
    }

    private IActionResult Resource(string name, string mimeType)
    {
        var stream = typeof(GalleryController).Assembly.GetManifestResourceStream($"GoldfishGallery.Web.{name}");
        return stream is null ? NotFound() : File(stream, mimeType);
    }
}
