using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AudioDetector = Jellyfin.Plugin.MultiChannelAudio.Audio.AudioFormatDetector;
using JfAudio = MediaBrowser.Controller.Entities.Audio.Audio;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.MediaInfo;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MultiChannelAudio.Providers;

public sealed class MultiChannelAudioSourceProvider : IMediaSourceProvider
{
    private readonly ILogger<MultiChannelAudioSourceProvider> _logger;

    public MultiChannelAudioSourceProvider(ILogger<MultiChannelAudioSourceProvider> logger)
    {
        _logger = logger;
    }

    public Task<IEnumerable<MediaSourceInfo>> GetMediaSources(BaseItem item, CancellationToken cancellationToken)
    {
        if (Plugin.Instance is null || item is not JfAudio)
            return Task.FromResult<IEnumerable<MediaSourceInfo>>(Array.Empty<MediaSourceInfo>());

        var config = Plugin.Instance.Configuration;
        var sources = new List<MediaSourceInfo>();
        var existingSources = item.GetMediaSources(false);

        if (existingSources is null || existingSources.Count == 0)
            return Task.FromResult<IEnumerable<MediaSourceInfo>>(sources);

        foreach (var source in existingSources)
        {
            if (source.MediaStreams is null) continue;

            foreach (var stream in source.MediaStreams)
            {
                if (config.EnableTranscoding && AudioDetector.IsTranscodeCandidate(stream))
                {
                    _logger.LogDebug("MultiChannelAudio: injecting EAC3 source for {Name} ({Ch}ch {Codec})",
                        item.Name, stream.Channels, stream.Codec);
                    sources.Add(BuildEac3TranscodeSource(item, source, stream, config.Eac3BitrateKbps));
                    break;
                }

                if (config.EnablePassthrough && AudioDetector.IsPassthroughFormat(stream))
                {
                    _logger.LogDebug("MultiChannelAudio: injecting passthrough source for {Name} ({Codec})",
                        item.Name, stream.Codec);
                    sources.Add(BuildPassthroughSource(item, source, stream));
                    break;
                }
            }
        }

        return Task.FromResult<IEnumerable<MediaSourceInfo>>(sources);
    }

    public Task<ILiveStream> OpenMediaSource(string openToken, List<ILiveStream> currentLiveStreams, CancellationToken cancellationToken)
        => throw new NotSupportedException("MultiChannelAudio plugin does not support live streams.");

    private static MediaSourceInfo BuildEac3TranscodeSource(
        BaseItem item,
        MediaSourceInfo original,
        MediaStream audioStream,
        int bitrateKbps)
    {
        var eac3Stream = new MediaStream
        {
            Type = MediaStreamType.Audio,
            Codec = "eac3",
            Channels = audioStream.Channels,
            SampleRate = audioStream.SampleRate,
            BitRate = bitrateKbps * 1000,
            Index = 0,
            IsDefault = true,
            Title = $"EAC3 {audioStream.Channels}ch ({bitrateKbps}k) — MultiChannel Plugin",
        };

        return new MediaSourceInfo
        {
            Id = $"mca_eac3_{item.Id}",
            Name = $"EAC3 {audioStream.Channels}ch (MultiChannel Plugin)",
            Path = $"/MultiChannelAudio/stream/{item.Id}",
            Protocol = MediaProtocol.Http,
            Type = MediaSourceType.Default,
            Container = "matroska",
            IsRemote = false,
            SupportsDirectPlay = false,
            SupportsDirectStream = true,
            SupportsTranscoding = false,
            IsInfiniteStream = false,
            Bitrate = bitrateKbps * 1000,
            MediaStreams = [eac3Stream],
            DefaultAudioStreamIndex = 0,
        };
    }

    private static MediaSourceInfo BuildPassthroughSource(
        BaseItem item,
        MediaSourceInfo original,
        MediaStream audioStream)
    {
        var ptStream = new MediaStream
        {
            Type = MediaStreamType.Audio,
            Codec = audioStream.Codec,
            Channels = audioStream.Channels,
            SampleRate = audioStream.SampleRate,
            BitRate = audioStream.BitRate,
            Profile = audioStream.Profile,
            Index = 0,
            IsDefault = true,
            Title = $"{audioStream.Codec?.ToUpperInvariant()} {audioStream.Channels}ch — Passthrough (MultiChannel Plugin)",
        };

        return new MediaSourceInfo
        {
            Id = $"mca_passthrough_{item.Id}",
            Name = $"{audioStream.Codec?.ToUpperInvariant()} Passthrough (MultiChannel Plugin)",
            Path = $"/MultiChannelAudio/passthrough/{item.Id}",
            Protocol = MediaProtocol.Http,
            Type = MediaSourceType.Default,
            Container = System.IO.Path.GetExtension(original.Path)?.TrimStart('.') ?? "mka",
            IsRemote = false,
            SupportsDirectPlay = true,
            SupportsDirectStream = true,
            SupportsTranscoding = false,
            IsInfiniteStream = false,
            Bitrate = audioStream.BitRate,
            MediaStreams = [ptStream],
            DefaultAudioStreamIndex = 0,
        };
    }
}
