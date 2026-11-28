# Jellyfin MultiChannel Audio Plugin

A Jellyfin plugin that fixes multichannel music playback on Android TV and other clients that cannot output uncompressed PCM over HDMI (e.g. NVIDIA Shield, Fire TV).

## The problem

Android TV cannot bitstream raw PCM — no matter the app. When you play a multichannel FLAC or PCM music file (7.1, 5.1, etc.) Jellyfin sends uncompressed PCM, the Android OS intercepts it and downmixes to stereo. Your AVR sees 2.0.

Films work because they carry encoded bitstreams (TrueHD, DTS-X, EAC3) that Android TV passes through transparently. Music files don't.

## What this plugin does

**Transcoding mode** — for multichannel FLAC, PCM, ALAC, WAV:

- Injects an additional media source that streams the file through FFmpeg on the fly, encoding it to EAC3 (Dolby Digital Plus) in a Matroska container
- EAC3 supports up to 7.1 channels at up to 1536 kbps
- The Shield / Android TV passes EAC3 through to your AVR as a bitstream

**Passthrough mode** — for TrueHD, EAC3, DTS, DTS-HD MA files:

- Injects a direct HTTP source pointing at the original file
- Bypasses Jellyfin's transcoder entirely; the client streams the raw encoded audio

Both modes inject extra sources alongside the originals — your existing playback behaviour is unchanged unless you select the new source.

## Requirements

- Jellyfin 10.9+ or 12.0+
- FFmpeg accessible to the Jellyfin process (set `JELLYFIN_FFMPEG` env var, or `ffmpeg` on `PATH`)
- Clients that support EAC3 passthrough over HDMI (Shield Pro, Fire TV 4K, Apple TV 4K, etc.)

## Installation

### Via plugin repository (recommended)

1. In Jellyfin, go to **Dashboard → Plugins → Repositories**
2. Click **+** and add:
   ```
   https://raw.githubusercontent.com/neilmanfredit/jellyfin-plugin-multichannel-audio/main/manifest.json
   ```
3. Go to **Catalogue**, find **MultiChannel Audio**, install it
4. Restart Jellyfin

### Manual

Download the latest `jellyfin-plugin-multichannel-audio_vX.X.X.X.zip` from [Releases](https://github.com/neilmanfredit/jellyfin-plugin-multichannel-audio/releases), extract `Jellyfin.Plugin.MultiChannelAudio.dll`, and place it in:

```
/var/lib/jellyfin/plugins/MultiChannelAudio_1.0.0.0/
```

Restart Jellyfin.

## Configuration

**Dashboard → Plugins → MultiChannel Audio**

| Setting | Default | Description |
|---|---|---|
| Enable Transcoding | On | Inject EAC3 source for multichannel FLAC/PCM/ALAC/WAV |
| Enable Passthrough | On | Inject direct source for TrueHD/EAC3/DTS/DTS-HD files |
| EAC3 Bitrate (kbps) | 1536 | Output bitrate for EAC3 transcode. 1536k is the maximum for 7.1; use 640k for 5.1 |
| Min Channels for Transcode | 3 | Only transcode sources with at least this many channels |

## Supported formats

| Format | Mode | Notes |
|---|---|---|
| FLAC (multichannel) | Transcode → EAC3 | Most common — 7.1 FLAC Atmos music |
| PCM (s16le, s24le, s32le, f32le) | Transcode → EAC3 | Raw PCM from disc rips |
| ALAC | Transcode → EAC3 | Apple Lossless multichannel |
| WAV | Transcode → EAC3 | Uncompressed WAV |
| TrueHD / MLP | Passthrough | Dolby TrueHD (with Atmos object layer) |
| EAC3 | Passthrough | Dolby Digital Plus |
| DTS / DTS-HD MA | Passthrough | Direct bitstream |

## FFmpeg path

By default the plugin runs `ffmpeg` from `PATH`. To use a specific binary, set the `JELLYFIN_FFMPEG` environment variable before starting Jellyfin:

```bash
# /etc/systemd/system/jellyfin.service.d/override.conf
[Service]
Environment="JELLYFIN_FFMPEG=/usr/lib/jellyfin-ffmpeg/ffmpeg"
```

## How it works

1. `MultiChannelAudioSourceProvider` implements `IMediaSourceProvider` — Jellyfin calls this for every Audio item when building the source list
2. For transcode candidates it adds a source with `Path = /MultiChannelAudio/stream/{itemId}` and `Protocol = Http`
3. The client requests that URL; `AudioTranscodeController` resolves the item, verifies the file exists, and starts an FFmpeg subprocess piping EAC3/MKV to stdout
4. The response streams directly from FFmpeg's stdout — no temp files
5. When the client disconnects (or cancels), the `CancellationToken` kills the FFmpeg process

## License

MIT
