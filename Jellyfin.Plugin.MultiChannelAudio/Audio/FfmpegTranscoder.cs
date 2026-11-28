using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Common.Configuration;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MultiChannelAudio.Audio;

public sealed class FfmpegTranscoder
{
    private readonly IApplicationPaths _appPaths;
    private readonly ILogger<FfmpegTranscoder> _logger;

    public FfmpegTranscoder(IApplicationPaths appPaths, ILogger<FfmpegTranscoder> logger)
    {
        _appPaths = appPaths;
        _logger = logger;
    }

    /// <summary>
    /// Start an FFmpeg process transcoding <paramref name="inputPath"/> to EAC3
    /// and return its stdout stream. Caller must dispose the process.
    /// </summary>
    public (Process Process, Stream Output) StartEac3Stream(string inputPath, int bitrateKbps, CancellationToken cancellationToken)
    {
        var ffmpeg = ResolveFFmpegPath();

        _logger.LogInformation("MultiChannelAudio: transcoding {Path} → EAC3 {Bitrate}k", inputPath, bitrateKbps);

        var psi = new ProcessStartInfo(ffmpeg)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = false,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        // Use ArgumentList (not string interpolation) so paths with special chars can't inject args
        foreach (var arg in new[] { "-hide_banner", "-loglevel", "error", "-i", inputPath,
                                     "-c:a", "eac3", "-b:a", $"{bitrateKbps}k", "-f", "matroska", "pipe:1" })
            psi.ArgumentList.Add(arg);

        var process = new Process { StartInfo = psi };
        process.Start();

        cancellationToken.Register(() =>
        {
            try { process.Kill(); } catch { /* already exited */ }
        });

        return (process, process.StandardOutput.BaseStream);
    }

    private string ResolveFFmpegPath()
    {
        // Jellyfin stores the configured ffmpeg path; fall back to PATH
        var configured = System.Environment.GetEnvironmentVariable("JELLYFIN_FFMPEG") ?? "ffmpeg";
        return configured;
    }
}
