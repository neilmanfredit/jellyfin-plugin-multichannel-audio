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
    private int _activeStreams;

    public int ActiveStreamCount => _activeStreams;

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
        Interlocked.Increment(ref _activeStreams);

        process.Exited += (_, _) => Interlocked.Decrement(ref _activeStreams);
        process.EnableRaisingEvents = true;

        cancellationToken.Register(() =>
        {
            try { process.Kill(); } catch { /* already exited */ }
        });

        return (process, process.StandardOutput.BaseStream);
    }

    /// <summary>
    /// Probe the configured ffmpeg binary. Returns (path, version string) or throws if not found.
    /// </summary>
    public (string Path, string Version) ProbeFFmpeg()
    {
        var path = ResolveFFmpegPath();
        var psi = new ProcessStartInfo(path, "-version")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        using var proc = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start ffmpeg");
        var firstLine = proc.StandardOutput.ReadLine() ?? proc.StandardError.ReadLine() ?? string.Empty;
        proc.WaitForExit(3000);
        // first line is "ffmpeg version X.X.X ..."
        var version = firstLine.StartsWith("ffmpeg version", StringComparison.OrdinalIgnoreCase)
            ? firstLine.Split(' ')[2]
            : firstLine.Split(' ', 3).Length > 2 ? firstLine.Split(' ', 3)[2] : firstLine;
        return (path, version);
    }

    public string ResolveFFmpegPath()
    {
        var configured = Plugin.Instance?.Configuration.FfmpegPath;
        if (!string.IsNullOrWhiteSpace(configured))
            return configured;
        return System.Environment.GetEnvironmentVariable("JELLYFIN_FFMPEG") ?? "ffmpeg";
    }
}
