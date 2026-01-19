# IPTV Proxy

A high-performance IPTV proxy that emulates an HDHomeRun tuner, allowing Plex, Emby, Jellyfin, and other media servers to use IPTV sources as live TV. Inspired by "Telly".

## Features

- **HDHomeRun Emulation** - Appears as a native tuner to media servers
- **Multi-Provider Support** - Xtream Codes API and M3U playlists
- **Stream Sharing** - Multiple clients watching the same channel share one upstream connection
- **Load Balancing** - Distribute streams across multiple provider accounts
- **Channel Merging** - Combine channels from multiple sources
- **EPG Support** - XMLTV electronic program guide integration
- **FFmpeg Transcoding** - Optional stream remuxing for compatibility
- **Hardware Acceleration** - Auto-detects NVIDIA CUDA, Intel QSV, AMD AMF, VA-API
- **Auto-Discovery** - SSDP broadcast for automatic detection
- **Swagger API Documentation** - Interactive API explorer at `/swagger`
- **Cross-Platform** - Windows, Linux, macOS, Docker

## Quick Start

### 1. Download

Download the latest release for your platform from the [Releases](../../releases) page.

### 2. Configure

Edit `appsettings.json` to add your IPTV sources:

```json
{
  "Sources": [
    {
      "Name": "My IPTV",
      "Provider": "Xtream",
      "Server": "http://your-server.com:port",
      "Username": "your-username",
      "Password": "your-password",
      "MaxStreams": 2
    }
  ]
}
```

### 3. Run

```bash
# Windows
IPTVProxy.exe

# Linux/macOS
./IPTVProxy
```

### 4. Add to Plex/Emby/Jellyfin

The proxy will be auto-discovered, or manually add:
- **Tuner URL**: `http://localhost:6077`
- **EPG URL**: `http://localhost:6077/epg.xml`

### 5. Explore the API

Visit `http://localhost:6077/swagger` to see all available endpoints.

## Configuration

### IPTV Settings

| Setting | Default | Description |
|---------|---------|-------------|
| `IPTV:Streams` | 0 | Override total tuner count (0 = auto from sources) |
| `IPTV:Starting-Channel` | 10000 | Starting channel number |
| `IPTV:FFMpeg` | true | Enable FFmpeg for stream remuxing |
| `IPTV:AutoDownloadFFMpeg` | true | Auto-download FFmpeg if not found |
| `IPTV:MaxChannels` | 0 | Limit channels loaded (0 = unlimited) |
| `IPTV:AutoScan` | true | Scan channels on startup |

### Streaming Settings

| Setting | Default | Description |
|---------|---------|-------------|
| `Streaming:BufferSizeKB` | 800 | Stream buffer size in KB (64-8192) |
| `Streaming:HardwareAcceleration` | auto | Hardware accel: auto, none, cuda, qsv, vaapi, videotoolbox, d3d11va, amf, vulkan |
| `Streaming:FfmpegReconnect` | true | Enable FFmpeg reconnection on stream failures |
| `Streaming:FfmpegReconnectDelayMax` | 5 | Max seconds between reconnection attempts |
| `Streaming:FfmpegTimeout` | 10 | FFmpeg connection timeout in seconds |
| `Streaming:EnableStreamSharing` | true | Share streams between clients watching the same channel |
| `Streaming:SharedStreamIdleTimeoutSeconds` | 30 | Seconds to keep idle shared streams alive |

### Web Settings

| Setting | Default | Description |
|---------|---------|-------------|
| `Web:Listen-Address` | 0.0.0.0:6077 | Address to bind to |
| `Web:Base-Address` | localhost:6077 | External address for URLs |

### Provider Configuration

#### Common Options

| Option | Default | Description |
|--------|---------|-------------|
| `Name` | required | Display name for the provider |
| `Provider` | required | Type: `Xtream` or `Custom` |
| `MaxStreams` | 1 | Maximum concurrent streams |
| `Priority` | 0 | Load balancing priority (lower = preferred) |
| `MergeChannels` | false | Merge into existing channels instead of adding new |
| `CacheFiles` | false | Cache playlist/EPG locally (1 hour) |

#### Xtream Codes

```json
{
  "Name": "Provider Name",
  "Provider": "Xtream",
  "Server": "http://server:port",
  "Username": "user",
  "Password": "pass",
  "MaxStreams": 2,
  "Priority": 0,
  "VideoOnDemand": false,
  "CacheFiles": true
}
```

#### M3U/Custom

```json
{
  "Name": "Provider Name",
  "Provider": "Custom",
  "M3U": "http://example.com/playlist.m3u",
  "EPG": "http://example.com/epg.xml",
  "MaxStreams": 1,
  "Udpxy": "192.168.1.100:4022",
  "NameKey": "tvg-name",
  "LogoKey": "tvg-logo",
  "ChannelNumberKey": "tvg-chno",
  "EPGMatchKey": "tvg-id"
}
```

### Filtering

Filter channels using regex patterns:

| Option | Description |
|--------|-------------|
| `Filter` | Regex pattern to match |
| `FilterKey` | Tag to filter on (default: `group-title`) |
| `FilterRaw` | Match against raw EXTINF line |
| `IncludeOnly` | List of exact values to include |
| `IncludeOnlyTag` | Tag for IncludeOnly matching |

### Sorting

Control channel order in the lineup:

| Option | Default | Description |
|--------|---------|-------------|
| `SortKey` | `name` | Sort by: `name`, `number`, `group-title`, or any M3U tag |
| `SortReverse` | false | Reverse the sort order |

```json
{
  "SortKey": "group-title",
  "SortReverse": false
}
```

### Favorites

Pin favorite channels to the top of the lineup:

| Option | Description |
|--------|-------------|
| `Favorites` | List of channel names to pin to top |
| `FavoriteTag` | Tag to match against (default: channel name) |

```json
{
  "Favorites": ["BBC One", "CNN", "ESPN"],
  "FavoriteTag": "tvg-name"
}
```

### Priority-Based Load Balancing

When using multiple providers, set `Priority` to control which provider is used first:

```json
{
  "Sources": [
    {
      "Name": "Primary Provider",
      "Priority": 0,
      "MaxStreams": 2
    },
    {
      "Name": "Backup Provider", 
      "Priority": 1,
      "MaxStreams": 1
    }
  ]
}
```

- Lower priority values are preferred
- Providers with same priority are load-balanced by available capacity
- Higher priority providers are only used when lower ones are at capacity

## Stream Sharing

When multiple clients request the same channel, they share a single FFmpeg process and upstream connection:

```
???????????     ???????????????     ????????????????     ????????????
? Client1 ???????             ?     ?              ?     ?          ?
???????????     ? IPTV Proxy  ???????    FFmpeg    ??????? Provider ?
? Client2 ???????  (sharing)  ?     ?  (1 process) ?     ?(1 stream)?
???????????     ?             ?     ?              ?     ?          ?
? Client3 ???????             ?     ?              ?     ?          ?
???????????     ???????????????     ????????????????     ????????????
```

**Benefits:**
- Reduces upstream bandwidth usage
- Fewer concurrent connections to provider
- Lower CPU usage (single FFmpeg process)
- Faster channel changes for subsequent viewers

**Monitor shared streams:**
```bash
curl http://localhost:6077/streaming/shared
```

**Disable if needed:**
```json
{
  "Streaming": {
    "EnableStreamSharing": false
  }
}
```

## Hardware Acceleration

The proxy automatically detects available hardware acceleration:

| Platform | Supported Methods |
|----------|------------------|
| Windows | D3D11VA, CUDA (NVIDIA), QSV (Intel), Vulkan |
| Linux | VA-API, CUDA (NVIDIA), QSV (Intel), Vulkan |
| macOS | VideoToolbox |

To force a specific method or disable:
```json
{
  "Streaming": {
    "HardwareAcceleration": "cuda"  // or "none" to disable
  }
}
```

Check detected acceleration via `/streaming/config` endpoint.

## API Endpoints

| Endpoint | Description |
|----------|-------------|
| `/swagger` | **Interactive API documentation** |
| `/lineup.json` | Channel lineup (JSON) |
| `/lineup.xml` | Channel lineup (XML) |
| `/lineup.m3u` | Channel lineup (M3U) |
| `/epg.xml` | Electronic Program Guide |
| `/discover.json` | HDHomeRun discovery |
| `/lineup_status.json` | Scan status |
| `/lineup.post?scan=start` | Start channel scan |
| `/lineup.post?scan=abort` | Cancel channel scan |
| `/health` | Health check |
| `/tuners/status` | Tuner allocation status |
| `/streaming/config` | Streaming configuration and hardware acceleration |
| `/streaming/shared` | Active shared streams and subscriber counts |
| `/auto/v{channel}` | Stream a channel |
| `/debug.json` | Debug information |

## Docker

```yaml
version: '3.8'
services:
  iptvproxy:
    image: iptvproxy:latest
    ports:
      - "6077:6077"
    volumes:
      - ./appsettings.json:/app/appsettings.json:ro
    restart: unless-stopped
    # For hardware acceleration, add device passthrough:
    # devices:
    #   - /dev/dri:/dev/dri  # VA-API (Intel/AMD)
    # deploy:
    #   resources:
    #     reservations:
    #       devices:
    #         - capabilities: [gpu]  # NVIDIA CUDA
```

## Building from Source

```bash
# Clone
git clone https://github.com/yourusername/iptvproxy.git
cd iptvproxy

# Build
dotnet build

# Run
dotnet run --project MajorDevs.IPTVProxy.Web

# Publish (self-contained)
dotnet publish -c Release -r win-x64 --self-contained
dotnet publish -c Release -r linux-x64 --self-contained
dotnet publish -c Release -r osx-arm64 --self-contained
```

## Requirements

- .NET 10 Runtime (or use self-contained build)
- FFmpeg (optional, auto-downloaded if enabled)

## Performance

- **Stream sharing** - Multiple viewers share one upstream connection
- **Parallel provider scanning** - Multiple sources scan simultaneously
- **Connection pooling** - Efficient HTTP connection reuse
- **Response caching** - Reduced load for repeated requests
- **Configurable buffer sizes** - Tune for your system (64KB - 8MB)
- **Hardware acceleration** - Reduce CPU usage with GPU decoding
- **Span-based parsing** - Low-allocation M3U parsing
- **Thread-safe operations** - Lock-free where possible

## License

**Non-Commercial License** - This software is free for personal and non-commercial use.

- ? Personal use
- ? Educational use
- ? Non-commercial projects
- ? Commercial use (contact for licensing)

See [LICENSE](LICENSE) for full details.

## Acknowledgments

- Inspired by [telly](https://github.com/tellytv/telly)
- HDHomeRun protocol by Silicondust

---

Copyright (c) 2025-2026 MajorDevs. All rights reserved.