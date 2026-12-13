using System.Runtime.Loader;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace GoldfishGallery;

public sealed class RegisterGallery(ILogger<RegisterGallery> logger) : IScheduledTask
{
    public string Name => "Register Goldfish Avatar Gallery";
    public string Key => "GoldfishGallery.Register";
    public string Description => "Load the profile gallery into Jellyfin Web using File Transformation.";
    public string Category => "Startup Services";

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        yield return new TaskTriggerInfo { Type = TaskTriggerInfoType.StartupTrigger };
    }

    public Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = typeof(RegisterGallery).Assembly;
        var transformation = AssemblyLoadContext.All.SelectMany(context => context.Assemblies)
            .FirstOrDefault(a => a.GetName().Name == "Jellyfin.Plugin.FileTransformation");
        var register = transformation?.GetType("Jellyfin.Plugin.FileTransformation.PluginInterface")
            ?.GetMethod("RegisterTransformation");
        if (register is null)
        {
            logger.LogWarning("Goldfish Avatar Gallery requires File Transformation 3.x");
            return Task.CompletedTask;
        }

        register.Invoke(null, [new JObject
        {
            ["id"] = "6ee57754-1de3-4162-93d2-269b4cd2490a",
            // File Transformation prefers the exact-path pipeline over regex matches.
            ["fileNamePattern"] = "index.html",
            ["callbackAssembly"] = assembly.FullName,
            ["callbackClass"] = typeof(RegisterGallery).FullName,
            ["callbackMethod"] = nameof(TransformIndex)
        }]);
        progress.Report(100);
        return Task.CompletedTask;
    }

    public static string TransformIndex(JObject input)
    {
        string html = input.Value<string>("contents") ?? string.Empty;
        if (html.Contains("goldfish-gallery-script", StringComparison.Ordinal))
        {
            return html;
        }

        int head = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
        if (head < 0)
        {
            return html;
        }

        string version = typeof(RegisterGallery).Assembly.GetName().Version!.ToString();
        string resources = $"<link rel=\"stylesheet\" href=\"../GoldfishGallery/gallery.css?v={version}\">"
            + $"<script id=\"goldfish-gallery-script\" defer src=\"../GoldfishGallery/gallery.js?v={version}\"></script>";
        return html.Insert(head, resources);
    }
}
