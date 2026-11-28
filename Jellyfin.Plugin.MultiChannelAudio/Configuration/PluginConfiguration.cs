using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.MultiChannelAudio.Configuration;

public sealed class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>EAC3 output bitrate in kbps for 7.1 sources. Default 1536.</summary>
    public int Eac3BitrateKbps { get; set; } = 1536;

    /// <summary>Minimum channel count to trigger EAC3 transcoding (default 3).</summary>
    public int MinChannelsForTranscode { get; set; } = 3;

    /// <summary>Enable on-the-fly EAC3 transcoding for multichannel PCM/FLAC.</summary>
    public bool EnableTranscoding { get; set; } = true;

    /// <summary>Enable direct passthrough source injection for TrueHD/EAC3/DTS-HD music files.</summary>
    public bool EnablePassthrough { get; set; } = true;
}
