using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.MultiChannelAudio.Audio;

public static class AudioFormatDetector
{
    private static readonly string[] PassthroughCodecs = ["truehd", "eac3", "dts", "mlp"];
    private static readonly string[] TranscodeSourceCodecs = ["flac", "pcm_s16le", "pcm_s24le", "pcm_s32le", "pcm_f32le", "alac", "wav"];

    public static bool IsPassthroughFormat(MediaStream stream)
        => stream.Type == MediaStreamType.Audio
            && PassthroughCodecs.Contains((stream.Codec ?? string.Empty).ToLowerInvariant());

    public static bool IsTranscodeCandidate(MediaStream stream)
        => stream.Type == MediaStreamType.Audio
            && (stream.Channels ?? 0) >= (Plugin.Instance?.Configuration.MinChannelsForTranscode ?? 3)
            && TranscodeSourceCodecs.Contains((stream.Codec ?? string.Empty).ToLowerInvariant());

    public static bool IsAtmosOrSpatial(MediaStream stream)
    {
        var profile = (stream.Profile ?? string.Empty).ToLowerInvariant();
        var codec = (stream.Codec ?? string.Empty).ToLowerInvariant();
        return codec is "truehd" || profile.Contains("atmos") || profile.Contains("dolby");
    }
}
