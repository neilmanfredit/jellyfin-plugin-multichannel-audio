using System;
using System.Collections.Generic;
using Jellyfin.Plugin.MultiChannelAudio.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.MultiChannelAudio;

public sealed class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public static Plugin? Instance { get; private set; }

    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    public override string Name => "MultiChannel Audio";
    public override Guid Id => Guid.Parse("a3f7e2d1-5b4c-4e8f-9a6d-1c0b7f3e8d2a");
    public override string Description => "On-the-fly EAC3 transcoding for multichannel FLAC/PCM music, and direct passthrough for TrueHD/EAC3 audio files.";

    public IEnumerable<PluginPageInfo> GetPages() =>
    [
        new PluginPageInfo
        {
            Name = "multichannelconfig",
            DisplayName = "MultiChannel Audio",
            EmbeddedResourcePath = $"{GetType().Namespace}.Web.configpage.html",
            EnableInMainMenu = true,
        },
    ];
}
