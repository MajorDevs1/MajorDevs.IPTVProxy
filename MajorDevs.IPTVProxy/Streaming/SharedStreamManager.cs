// <copyright file="SharedStreamManager.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Streaming;

using MajorDevs.IPTVProxy.FFmpeg;
using MajorDevs.IPTVProxy.Models;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Diagnostics;

/// <summary>
/// Manages shared streams across multiple clients.
/// When stream sharing is enabled, multiple clients requesting the same channel
/// will share a single FFmpeg process and upstream connection.
/// </summary>
public sealed class SharedStreamManager : IAsyncDisposable
{
    private ConcurrentDictionary<string, SharedStream> ActiveStreams { get; init; }

    private SemaphoreSlim CreateLock { get; init; }

    private Timer CleanupTimer { get; init; }

    private int _disposed;

    public SharedStreamManager(FfmpegManager ffmpegManager, StreamingConfiguration streamingConfig, ILogger<SharedStreamManager> logger)
    {
        ActiveStreams = [];
        CreateLock = new(1, 1);
        FfmpegManager = ffmpegManager;
        StreamingConfig = streamingConfig;
        Logger = logger;

        // Cleanup idle streams every 30 seconds
        CleanupTimer = new Timer(CleanupIdleStreams, null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
    }

    /// <summary>
    /// Gets the number of active shared streams.
    /// </summary>
    public int ActiveStreamCount => ActiveStreams.Count;

    /// <summary>
    /// Gets the total number of subscribers across all streams.
    /// </summary>
    public int TotalSubscriberCount => ActiveStreams.Values.Sum(s => s.SubscriberCount);

    /// <summary>
    /// Gets or creates a shared stream for the specified channel.
    /// </summary>
    /// <param name="channelId">The channel ID.</param>
    /// <param name="streamUrl">The stream URL.</param>
    /// <param name="clientId">Unique identifier for this client.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A subscriber to the shared stream, or null if sharing is disabled.</returns>
    public async Task<StreamSubscriber?> GetOrCreateStreamAsync(int channelId, string streamUrl, string clientId, CancellationToken cancellationToken = default)
    {
        if (!StreamingConfig.EnableStreamSharing)
        {
            return null;
        }

        string streamKey = GetStreamKey(channelId);

        // Fast path: stream already exists
        if (ActiveStreams.TryGetValue(streamKey, out SharedStream? existingStream) && existingStream.IsActive)
        {
            Logger.LogInformation(
                "Client {ClientId} joining existing stream for channel {ChannelId} ({SubscriberCount} subscribers)",
                clientId, channelId, existingStream.SubscriberCount + 1);

            return existingStream.Subscribe(clientId);
        }

        // Slow path: need to create stream
        await CreateLock.WaitAsync(cancellationToken);
        try
        {
            // Double-check after acquiring lock
            if (ActiveStreams.TryGetValue(streamKey, out existingStream) && existingStream.IsActive)
            {
                return existingStream.Subscribe(clientId);
            }

            // Remove old stream if it exists but is not active
            if (existingStream != null)
            {
                _ = ActiveStreams.TryRemove(streamKey, out _);
                await existingStream.DisposeAsync();
            }

            // Create new shared stream
            SharedStream newStream = await CreateStreamAsync(channelId, streamUrl, streamKey);

            if (!ActiveStreams.TryAdd(streamKey, newStream))
            {
                // Race condition - another thread created it first
                await newStream.DisposeAsync();

                return ActiveStreams.TryGetValue(streamKey, out existingStream)
                    ? existingStream.Subscribe(clientId)
                    : throw new InvalidOperationException("Failed to create or get shared stream");
            }

            Logger.LogInformation(
                "Created new shared stream for channel {ChannelId}, client {ClientId} is first subscriber",
                channelId, clientId);

            return newStream.Subscribe(clientId);
        }
        finally
        {
            _ = CreateLock.Release();
        }
    }

    /// <summary>
    /// Gets an existing shared stream without creating a new one.
    /// </summary>
    public SharedStream? GetStream(int channelId)
    {
        string streamKey = GetStreamKey(channelId);
        return ActiveStreams.TryGetValue(streamKey, out SharedStream? stream) ? stream : null;
    }

    /// <summary>
    /// Gets status information for all active streams.
    /// </summary>
    public List<SharedStreamStatus> GetStatus() => [.. ActiveStreams.Values.Select(s => new SharedStreamStatus
        {
            ChannelId = s.ChannelId,
            StreamKey = s.StreamKey,
            SubscriberCount = s.SubscriberCount,
            IsActive = s.IsActive,
            CreatedAt = s.CreatedAt,
            LastSubscriberJoinedAt = s.LastSubscriberJoinedAt,
            TotalBytesStreamed = s.TotalBytesStreamed,
            UptimeSeconds = (int)(DateTime.UtcNow - s.CreatedAt).TotalSeconds,
        })];

    /// <summary>
    /// Stops a specific shared stream.
    /// </summary>
    public async Task StopStreamAsync(string streamKey)
    {
        if (ActiveStreams.TryRemove(streamKey, out SharedStream? stream))
        {
            Logger.LogInformation("Stopping shared stream {StreamKey}", streamKey);
            await stream.DisposeAsync();
        }
    }

    /// <summary>
    /// Stops all shared streams.
    /// </summary>
    public async Task StopAllStreamsAsync()
    {
        Logger.LogInformation("Stopping all {Count} shared streams", ActiveStreams.Count);

        List<Task> disposeTasks = [];

        foreach (string key in ActiveStreams.Keys.ToList())
        {
            if (ActiveStreams.TryRemove(key, out SharedStream? stream))
            {
                disposeTasks.Add(stream.DisposeAsync().AsTask());
            }
        }

        await Task.WhenAll(disposeTasks);
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        await CleanupTimer.DisposeAsync();
        await StopAllStreamsAsync();
        CreateLock.Dispose();
    }

    private FfmpegManager FfmpegManager { get; }

    private StreamingConfiguration StreamingConfig { get; }

    private ILogger<SharedStreamManager> Logger { get; }

    private static string GetStreamKey(int channelId) =>

        // Use channel ID as primary key for sharing
        // This means all clients watching the same channel share the stream
        $"channel-{channelId}";

    private async Task<SharedStream> CreateStreamAsync(int channelId, string streamUrl, string streamKey)
    {
        SharedStream stream = new(channelId, streamUrl, streamKey);

        try
        {
            // Build FFmpeg arguments
            string ffmpegArgs = FfmpegManager.BuildStreamingArgs(streamUrl, StreamingConfig);

            ProcessStartInfo processStartInfo = new()
            {
                FileName = FfmpegManager.FfmpegPath,
                Arguments = ffmpegArgs,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            Process? ffmpeg = Process.Start(processStartInfo) ?? throw new InvalidOperationException("Failed to start FFmpeg process");

            // Start background task to log stderr
            _ = LogFfmpegStderrAsync(ffmpeg, streamKey);

            // Start the stream
            stream.Start(ffmpeg, StreamingConfig.BufferSizeBytes);

            Logger.LogDebug("Started FFmpeg for shared stream {StreamKey}: {Args}", streamKey, ffmpegArgs);

            return stream;
        }
        catch
        {
            await stream.DisposeAsync();
            throw;
        }
    }

    private async Task LogFfmpegStderrAsync(Process ffmpeg, string streamKey)
    {
        try
        {
            using StreamReader stderr = ffmpeg.StandardError;
            string? line;
            while ((line = await stderr.ReadLineAsync()) != null)
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    if (line.Contains("error", StringComparison.OrdinalIgnoreCase) ||
                        line.Contains("failed", StringComparison.OrdinalIgnoreCase))
                    {
                        Logger.LogWarning("FFmpeg [{StreamKey}]: {Line}", streamKey, line);
                    }
                    else
                    {
                        Logger.LogDebug("FFmpeg [{StreamKey}]: {Line}", streamKey, line);
                    }
                }
            }
        }
        catch
        {
            // Ignore errors reading stderr
        }
    }

    private void CleanupIdleStreams(object? state)
    {
        TimeSpan idleTimeout = TimeSpan.FromSeconds(StreamingConfig.SharedStreamIdleTimeoutSeconds);

        foreach (KeyValuePair<string, SharedStream> kvp in ActiveStreams)
        {
            SharedStream stream = kvp.Value;

            // Remove streams with no subscribers that have been idle
            if (stream.SubscriberCount == 0)
            {
                TimeSpan idleTime = DateTime.UtcNow - stream.LastSubscriberJoinedAt;

                if (idleTime > idleTimeout)
                {
                    Logger.LogInformation(
                        "Removing idle shared stream {StreamKey} (idle for {IdleSeconds}s)",
                        kvp.Key, (int)idleTime.TotalSeconds);

                    if (ActiveStreams.TryRemove(kvp.Key, out SharedStream? removed))
                    {
                        _ = Task.Run(async () => await removed.DisposeAsync());
                    }
                }
            }

            // Remove streams that are no longer active
            if (!stream.IsActive && stream.SubscriberCount == 0)
            {
                Logger.LogDebug("Removing inactive shared stream {StreamKey}", kvp.Key);

                if (ActiveStreams.TryRemove(kvp.Key, out SharedStream? removed))
                {
                    _ = Task.Run(async () => await removed.DisposeAsync());
                }
            }
        }
    }
}