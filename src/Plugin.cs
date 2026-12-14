using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace GoldfishGallery;

public sealed class Plugin(IApplicationPaths paths, IXmlSerializer serializer)
    : BasePlugin<BasePluginConfiguration>(paths, serializer), IHasWebPages
{
    public IEnumerable<PluginPageInfo> GetPages()
    {
        yield return new PluginPageInfo
        {
            Name = "GoldfishGallery",
            EmbeddedResourcePath = "GoldfishGallery.Web.manage.html"
        };
    }

    public override Guid Id => new("c732ccac-25d7-4e01-8b16-3c45fe120962");
    public override string Name => "Goldfish Avatar Gallery";
    public override string Description => "Choose a goldfish avatar in Jellyfin Web.";
}
