using System;
using System.Linq;
using System.Net.Mime;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.MultiChannelAudio.Audio;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MultiChannelAudio.Controllers;

[ApiController]
[Route("MultiChannelAudio")]
public sealed class AudioTranscodeController : ControllerBase
{
    private readonly ILibraryManager _libraryManager;
    private readonly FfmpegTranscoder _transcoder;
    private readonly ILogger<AudioTranscodeController> _logger;

    public AudioTranscodeController(
        ILibraryManager libraryManager,
        FfmpegTranscoder transcoder,
        ILogger<AudioTranscodeController> logger)
    {
        _libraryManager = libraryManager;
        _transcoder = transcoder;
        _logger = logger;
    }

    /// <summary>
    /// Stream a multichannel audio item transcoded to EAC3/Matroska on-the-fly.
    /// </summary>
    [HttpGet("stream/{itemId}")]
    [Produces("video/x-matroska")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> StreamEac3(
        [FromRoute] Guid itemId,
        CancellationToken cancellationToken)
    {
        var item = _libraryManager.GetItemById(itemId);
        if (item is null)
            return NotFound();

        var mediaSource = item.GetMediaSources(false)?[0];
        if (mediaSource is null)
            return NotFound();

        var inputPath = mediaSource.Path;
        if (string.IsNullOrEmpty(inputPath) || !System.IO.File.Exists(inputPath))
        {
            _logger.LogWarning("MultiChannelAudio: file not found: {Path}", inputPath);
            return NotFound();
        }

        // Verify there is actually a multichannel audio stream
        var audioStream = mediaSource.MediaStreams?.FirstOrDefault(s =>
            s.Type == MediaStreamType.Audio && (s.Channels ?? 0) >= (Plugin.Instance?.Configuration.MinChannelsForTranscode ?? 3));

        if (audioStream is null)
            return BadRequest("No multichannel audio stream found.");

        var bitrate = Plugin.Instance?.Configuration.Eac3BitrateKbps ?? 1536;
        var (process, output) = _transcoder.StartEac3Stream(inputPath, bitrate, cancellationToken);

        Response.OnCompleted(() =>
        {
            try { process.Kill(); } catch { /* already exited */ }
            process.Dispose();
            return Task.CompletedTask;
        });

        return new FileStreamResult(output, "video/x-matroska")
        {
            EnableRangeProcessing = false,
        };
    }

    /// <summary>
    /// Direct passthrough stream for already-encoded TrueHD/EAC3/DTS-HD music files.
    /// </summary>
    [HttpGet("passthrough/{itemId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult StreamPassthrough([FromRoute] Guid itemId)
    {
        var item = _libraryManager.GetItemById(itemId);
        if (item is null)
            return NotFound();

        var mediaSource = item.GetMediaSources(false)?[0];
        var path = mediaSource?.Path;
        if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path))
            return NotFound();

        var ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
        var contentType = ext switch
        {
            ".mka" => "video/x-matroska",
            ".truehd" => "audio/x-truehd",
            ".eac3" => "audio/eac3",
            ".dts" => "audio/x-dts",
            _ => MediaTypeNames.Application.Octet,
        };

        return PhysicalFile(path, contentType, enableRangeProcessing: true);
    }
}
