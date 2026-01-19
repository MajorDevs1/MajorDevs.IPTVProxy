// <copyright file="StreamController.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Web.Controllers;

using MajorDevs.IPTVProxy;
using MajorDevs.IPTVProxy.FFmpeg;
using MajorDevs.IPTVProxy.Models;
using MajorDevs.IPTVProxy.Streaming;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Globalization;

/// <summary>
/// Controller for streaming live TV channels and managing stream proxying.
/// Supports stream sharing where multiple clients watching the same channel
/// share a single upstream connection.
/// </summary>
[ApiController]
[Tags("Streaming")]
public class StreamController : ControllerBase
{
    public StreamController(
        Lineup lineup,
        FfmpegManager ffmpegManager,
        StreamingConfiguration streamingConfig,
        SharedStreamManager sharedStreamManager,
        ILogger<StreamController> logger)
    {
        Lineup = lineup;
        FfmpegManager = ffmpegManager;
        StreamingConfig = streamingConfig;
        SharedStreamManager = sharedStreamManager;
        Logger = logger;
    }

    private Lineup Lineup { get; }

    private FfmpegManager FfmpegManager { get; }

    private StreamingConfiguration StreamingConfig { get; }

    private SharedStreamManager SharedStreamManager { get; }

    private ILogger<StreamController> Logger { get; }

    /// <summary>
    /// Stream a channel by its channel number.
    /// When stream sharing is enabled, multiple clients requesting the same channel
    /// will share a single upstream connection.
    /// </summary>
    /// <param name="channelId">The channel number to stream.</param>
    /// <response code="200">Stream started successfully.</response>
    /// <response code="404">Channel not found.</response>
    /// <response code="503">All tuners are busy.</response>
    [HttpGet("/auto/v{channelId:int}")]
    [Produces(Constants.ContentTypes.MpegTs)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task StreamChannel(int channelId)
    {
        if (!Lineup.Channels.TryGetValue(channelId, out HdHomeRunLineupItem? channel))
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            await Response.WriteAsync($"Unknown channel number {channelId}");
            return;
        }

        // Try to allocate a stream from a provider (load balancing)
        string originalStreamUrl;
        StreamAllocation? allocation = null;

        if (channel.Sources.Count > 1)
        {
            // Multiple sources available - use load balancing
            allocation = Lineup.StreamAllocator.AllocateStream();

            if (allocation == null)
            {
                Logger.LogWarning("All tuners are busy for channel {ChannelId}", channelId);
                Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                await Response.WriteAsync("All tuners are busy. Please try again later.");
                return;
            }

            // Find the stream URL for the allocated provider
            ChannelSource? source = channel.Sources.FirstOrDefault(s => s.ProviderName == allocation.ProviderName);
            originalStreamUrl = source?.OriginalStreamUrl
                ?? channel.Sources[0].OriginalStreamUrl;

            Logger.LogInformation("Allocated stream from provider {Provider} for channel {ChannelId}",
                allocation.ProviderName, channelId);
        }
        else
        {
            // Single source - use it directly
            originalStreamUrl = channel.ProviderChannel?.OriginalStreamUrl
                ?? channel.Sources.FirstOrDefault()?.OriginalStreamUrl
                ?? channel.ProviderChannel?.Track?.Uri?.ToString()
                ?? channel.Url;
        }

        Logger.LogInformation("Serving channel {ChannelId} ({ChannelName})", channelId, channel.GuideName);

        try
        {
            // Generate unique client ID for this request
            string clientId = $"{HttpContext.Connection.Id}-{Guid.NewGuid():N}";

            // Try to use shared streaming first
            if (StreamingConfig.EnableStreamSharing && Lineup.FfmpegEnabled && FfmpegManager.IsAvailable())
            {
                StreamSubscriber? subscriber = await SharedStreamManager.GetOrCreateStreamAsync(
                    channelId, originalStreamUrl, clientId, HttpContext.RequestAborted);

                if (subscriber != null)
                {
                    await StreamFromSharedAsync(subscriber, channelId.ToString(CultureInfo.InvariantCulture));
                    return;
                }
            }

            // Fall back to dedicated stream
            await StreamWithFfmpeg(originalStreamUrl, channelId.ToString(CultureInfo.InvariantCulture));
        }
        finally
        {
            // Release the stream allocation when done
            allocation?.Dispose();
        }
    }

    /// <summary>
    /// Gets the current tuner allocation status.
    /// </summary>
    /// <returns>Tuner status including active streams and available capacity.</returns>
    [HttpGet("/tuners/status")]
    [Produces(Constants.ContentTypes.Json)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetTunerStatus() => Ok(new
    {
        Lineup.StreamAllocator.TotalTuners,
        ActiveStreams = Lineup.StreamAllocator.ActiveStreamCount,
        Lineup.StreamAllocator.AvailableStreams,
        Providers = Lineup.StreamAllocator.GetStatus(),
    });

    /// <summary>
    /// Gets the current streaming configuration.
    /// </summary>
    /// <returns>Streaming settings including buffer size, hardware acceleration, and sharing status.</returns>
    [HttpGet("/streaming/config")]
    [Produces(Constants.ContentTypes.Json)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetStreamingConfig() => Ok(new
    {
        StreamingConfig.BufferSizeKB,
        StreamingConfig.BufferSizeBytes,
        StreamingConfig.HardwareAcceleration,
        StreamingConfig.DetectedHardwareAcceleration,
        StreamingConfig.IsHardwareAccelerationEnabled,
        StreamingConfig.FfmpegReconnect,
        StreamingConfig.FfmpegReconnectDelayMax,
        StreamingConfig.FfmpegTimeout,
        FfmpegAvailable = FfmpegManager.IsAvailable(),
        FfmpegManager.FfmpegPath,
        StreamingConfig.EnableStreamSharing,
        StreamingConfig.SharedStreamIdleTimeoutSeconds,
    });

    /// <summary>
    /// Gets status of all active shared streams.
    /// </summary>
    /// <returns>List of active shared streams with subscriber counts.</returns>
    [HttpGet("/streaming/shared")]
    [Produces(Constants.ContentTypes.Json)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetSharedStreams() => Ok(new
    {
        StreamSharingEnabled = StreamingConfig.EnableStreamSharing,
        ActiveStreams = SharedStreamManager.ActiveStreamCount,
        TotalSubscribers = SharedStreamManager.TotalSubscriberCount,
        Streams = SharedStreamManager.GetStatus(),
    });

    /// <summary>
    /// Stops a specific shared stream by its key.
    /// </summary>
    /// <param name="streamKey">The stream key to stop.</param>
    [HttpDelete("/streaming/shared/{streamKey}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> StopSharedStream(string streamKey)
    {
        await SharedStreamManager.StopStreamAsync(streamKey);
        return Ok(new { Message = $"Stream {streamKey} stopped" });
    }

    /// <summary>
    /// Proxies a stream URL - useful for hiding credentials.
    /// </summary>
    /// <param name="url">The URL-encoded stream URL to proxy.</param>
    /// <param name="provider">Optional provider index for tracking.</param>
    [HttpGet("/stream/proxy")]
    [Produces(Constants.ContentTypes.MpegTs)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task ProxyStream([FromQuery] string url, [FromQuery] int provider = 0)
    {
        if (string.IsNullOrEmpty(url))
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            await Response.WriteAsync("URL is required");
            return;
        }

        string decodedUrl = Uri.UnescapeDataString(url);
        Logger.LogInformation("Proxying stream from provider {Provider}: {Url}", provider, decodedUrl);

        // Try to allocate a stream from the specified provider for load balancing
        StreamAllocation? allocation = null;

        if (Lineup.StreamAllocator.TotalTuners > 0)
        {
            allocation = Lineup.StreamAllocator.AllocateStream();

            if (allocation == null)
            {
                Logger.LogWarning("All tuners are busy for proxy stream");
                Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                await Response.WriteAsync("All tuners are busy. Please try again later.");
                return;
            }

            Logger.LogDebug("Allocated stream from provider {Provider}", allocation.ProviderName);
        }

        try
        {
            await StreamWithFfmpeg(decodedUrl, $"proxy-{provider}");
        }
        finally
        {
            allocation?.Dispose();
        }
    }

    /// <summary>
    /// Test endpoint to verify FFmpeg streaming works.
    /// </summary>
    /// <param name="url">The stream URL to test.</param>
    [HttpGet("/stream/test")]
    [Produces(Constants.ContentTypes.MpegTs)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task TestStream([FromQuery] string url)
    {
        if (string.IsNullOrEmpty(url))
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            await Response.WriteAsync("URL is required. Usage: /stream/test?url=<stream-url>");
            return;
        }

        Logger.LogInformation("Testing stream from {Url}", url);
        await StreamWithFfmpeg(url, "test");
    }

    /// <summary>
    /// Streams from a shared stream to the client.
    /// </summary>
    private async Task StreamFromSharedAsync(StreamSubscriber subscriber, string streamId)
    {
        Logger.LogInformation(
            "Client {ClientId} streaming channel {StreamId} via shared stream ({Subscribers} subscribers)",
            subscriber.ClientId, streamId, subscriber.Stream.SubscriberCount);

        // Set response headers for streaming
        Response.ContentType = Constants.ContentTypes.MpegTs;
        Response.Headers.CacheControl = "no-cache, no-store";
        Response.Headers.Connection = "keep-alive";

        try
        {
            CancellationToken cancellationToken = HttpContext.RequestAborted;

            await foreach (ReadOnlyMemory<byte> data in subscriber.Reader.ReadAllAsync(cancellationToken))
            {
                await Response.Body.WriteAsync(data, cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            Logger.LogInformation("Shared stream client {ClientId} cancelled", subscriber.ClientId);
        }
        catch (IOException exception) when (exception.Message.Contains("aborted"))
        {
            Logger.LogDebug("Shared stream client {ClientId} connection aborted", subscriber.ClientId);
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Error streaming to client {ClientId}", subscriber.ClientId);
        }
        finally
        {
            subscriber.Dispose();
            Logger.LogInformation(
                "Client {ClientId} disconnected from shared stream {StreamId} ({Subscribers} remaining)",
                subscriber.ClientId, streamId, subscriber.Stream.SubscriberCount);
        }
    }

    /// <summary>
    /// Streams directly from FFmpeg (dedicated stream per client).
    /// </summary>
    private async Task StreamWithFfmpeg(string streamUrl, string streamId)
    {
        // If ffmpeg is not enabled, redirect to the original stream
        if (!Lineup.FfmpegEnabled)
        {
            Logger.LogDebug("FFmpeg disabled, redirecting to {Url}", streamUrl);
            Response.Redirect(streamUrl, permanent: false);
            return;
        }

        // Check if ffmpeg is available
        if (!FfmpegManager.IsAvailable())
        {
            Logger.LogWarning("FFmpeg is enabled but not available, falling back to redirect");
            Response.Redirect(streamUrl, permanent: false);
            return;
        }

        Logger.LogInformation("Streaming {StreamId} with dedicated FFmpeg from {Url}", streamId, streamUrl);

        // Set response headers for streaming
        Response.ContentType = Constants.ContentTypes.MpegTs;
        Response.Headers.CacheControl = "no-cache, no-store";
        Response.Headers.Connection = "keep-alive";

        // Build ffmpeg arguments from configuration
        string ffmpegArgs = FfmpegManager.BuildStreamingArgs(streamUrl, StreamingConfig);

        Logger.LogDebug("FFmpeg command: {Path} {Args}", FfmpegManager.FfmpegPath, ffmpegArgs);

        ProcessStartInfo processStartInfo = new()
        {
            FileName = FfmpegManager.FfmpegPath,
            Arguments = ffmpegArgs,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using Process? ffmpeg = Process.Start(processStartInfo);
        if (ffmpeg == null)
        {
            Logger.LogError("Failed to start FFmpeg process");
            Response.StatusCode = StatusCodes.Status500InternalServerError;
            await Response.WriteAsync("Failed to start stream");
            return;
        }

        // Log stderr in background
        _ = LogFfmpegStderrAsync(ffmpeg, streamId);

        try
        {
            CancellationToken cancellationToken = HttpContext.RequestAborted;

            // Use configurable buffer for streaming performance
            byte[] buffer = new byte[StreamingConfig.BufferSizeBytes];
            Stream stdout = ffmpeg.StandardOutput.BaseStream;

            Logger.LogDebug("Streaming with buffer size: {BufferSize} bytes", StreamingConfig.BufferSizeBytes);

            int bytesRead;
            while ((bytesRead = await stdout.ReadAsync(buffer, cancellationToken)) > 0)
            {
                await Response.Body.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            Logger.LogInformation("Stream {StreamId} cancelled by client", streamId);
        }
        catch (IOException exception) when (exception.Message.Contains("aborted"))
        {
            Logger.LogDebug("Stream {StreamId} connection aborted", streamId);
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Error streaming {StreamId}", streamId);
        }
        finally
        {
            Logger.LogInformation("Stopped streaming {StreamId}", streamId);
            if (!ffmpeg.HasExited)
            {
                try
                {
                    ffmpeg.Kill(entireProcessTree: true);
                }
                catch (Exception exception)
                {
                    Logger.LogDebug(exception, "Error killing FFmpeg process");
                }
            }
        }
    }

    private async Task LogFfmpegStderrAsync(Process ffmpeg, string streamId)
    {
        try
        {
            using StreamReader stderr = ffmpeg.StandardError;
            string? line;
            while ((line = await stderr.ReadLineAsync()) != null)
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    // Log errors as warnings, other messages as debug
                    if (line.Contains("error", StringComparison.OrdinalIgnoreCase) ||
                        line.Contains("failed", StringComparison.OrdinalIgnoreCase))
                    {
                        Logger.LogWarning("FFmpeg [{StreamId}]: {Line}", streamId, line);
                    }
                    else
                    {
                        Logger.LogDebug("FFmpeg [{StreamId}]: {Line}", streamId, line);
                    }
                }
            }
        }
        catch (Exception exception)
        {
            Logger.LogDebug(exception, "Error reading FFmpeg stderr");
        }
    }
}