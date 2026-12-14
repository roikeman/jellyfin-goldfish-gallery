using System.Text.Json;
using System.Text.Json.Serialization;
using MediaBrowser.Common.Configuration;

namespace GoldfishGallery;

public sealed record AvatarInfo(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("hebrewName")] string? HebrewName);

internal sealed class AvatarStore(IApplicationPaths paths)
{
    private static readonly object Gate = new();
    private static readonly AvatarInfo[] BuiltIn =
    [
        new("batman", "Batman", "באטמן"),
        new("harry-potter", "Harry Potter", "הארי פוטר"),
        new("astronaut", "Astronaut", "אסטרונאוט"),
        new("pirate", "Pirate captain", "קפטן פיראטים"),
        new("detective", "Detective", "בלש"),
        new("samurai", "Samurai", "סמוראי"),
        new("chef", "Chef", "שף"),
        new("dj", "DJ", "די־ג׳יי")
    ];

    private string DirectoryPath => Path.Combine(paths.DataPath, "goldfish-gallery");
    private string CustomPath(string id) => Path.Combine(DirectoryPath, id + ".json");
    private string RemovedPath(string id) => Path.Combine(DirectoryPath, id + ".removed");

    public AvatarInfo[] List()
    {
        lock (Gate)
        {
            var custom = Directory.Exists(DirectoryPath)
                ? Directory.EnumerateFiles(DirectoryPath, "*.json").Order().Select(Read).Select(avatar => avatar.Info)
                : Enumerable.Empty<AvatarInfo>();
            return BuiltIn.Where(avatar => !File.Exists(RemovedPath(avatar.Id))).Concat(custom).ToArray();
        }
    }

    public Stream? Open(string id)
    {
        lock (Gate)
        {
            if (BuiltIn.Any(avatar => avatar.Id == id) && !File.Exists(RemovedPath(id)))
            {
                return typeof(AvatarStore).Assembly.GetManifestResourceStream($"GoldfishGallery.Web.avatars.{id}.jpg");
            }

            return Guid.TryParseExact(id, "N", out _) && File.Exists(CustomPath(id))
                ? new MemoryStream(Read(CustomPath(id)).Jpeg, writable: false)
                : null;
        }
    }

    public AvatarInfo? Add(string name, string? hebrewName, byte[] jpeg)
    {
        lock (Gate)
        {
            Directory.CreateDirectory(DirectoryPath);
            if (Directory.EnumerateFiles(DirectoryPath, "*.json").Take(64).Count() == 64) return null;

            var info = new AvatarInfo(Guid.NewGuid().ToString("N"), name, hebrewName);
            string temporary = Path.Combine(DirectoryPath, info.Id + ".tmp");
            try
            {
                File.WriteAllBytes(temporary, JsonSerializer.SerializeToUtf8Bytes(new StoredAvatar(info, jpeg)));
                File.Move(temporary, CustomPath(info.Id));
                return info;
            }
            finally
            {
                File.Delete(temporary);
            }
        }
    }

    public bool Remove(string id)
    {
        lock (Gate)
        {
            if (BuiltIn.Any(avatar => avatar.Id == id))
            {
                Directory.CreateDirectory(DirectoryPath);
                using var marker = File.Open(RemovedPath(id), FileMode.OpenOrCreate);
                return true;
            }

            if (!Guid.TryParseExact(id, "N", out _) || !File.Exists(CustomPath(id))) return false;
            File.Delete(CustomPath(id));
            return true;
        }
    }

    private static StoredAvatar Read(string path) =>
        JsonSerializer.Deserialize<StoredAvatar>(File.ReadAllBytes(path))
        ?? throw new IOException("Invalid stored avatar.");

    private sealed record StoredAvatar(AvatarInfo Info, byte[] Jpeg);
}
