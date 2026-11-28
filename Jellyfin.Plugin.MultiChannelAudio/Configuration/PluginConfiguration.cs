using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.MultiChannelAudio.Configuration;

public sealed class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>EAC3 output bitrate in kbps. 1536 = 7.1 max, 640 = 5.1 standard.</summary>
    public int Eac3BitrateKbps { get; set; } = 1536;

    /// <summary>Minimum channel count to trigger EAC3 transcoding (default 3).</summary>
    public int MinChannelsForTranscode { get; set; } = 3;

    /// <summary>Enable on-the-fly EAC3 transcoding for multichannel PCM/FLAC.</summary>
    public bool EnableTranscoding { get; set; } = true;

    /// <summary>Enable direct passthrough source injection for TrueHD/EAC3/DTS-HD music files.</summary>
    public bool EnablePassthrough { get; set; } = true;

    /// <summary>
    /// Explicit path to the ffmpeg binary. Leave empty to use the JELLYFIN_FFMPEG
    /// environment variable, or fall back to 'ffmpeg' on PATH.
    /// </summary>
    public string FfmpegPath { get; set; } = string.Empty;
}
