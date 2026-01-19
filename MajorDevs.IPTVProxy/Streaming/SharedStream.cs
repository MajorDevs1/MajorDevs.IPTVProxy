// <copyright file="SharedStream.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Streaming;

using System.Collections.Concurrent;
using System.Diagnostics;

/// <summary>
/// Represents an active stream that can be shared among multiple clients.
/// Uses a broadcast pattern where FFmpeg writes to a central buffer and
/// all subscribers read from it.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "While this is not a dotnet stream, it is in-fact a representation of a video stream.")]
public sealed class SharedStream : IAsyncDisposable
{
    private ConcurrentDictionary<string, StreamSubscriber> Subscribers { get; init; }

    private CancellationTokenSource CancellationTokenSource { get; init; }

    private Lock Lock { get; init; }

    private Process? FfmpegProcess { get; set; }

    private Task? ReaderTask { get; set; }

    private int _disposed;

    public SharedStream(int channelId, string streamUrl, string streamKey)
    {
        ChannelId = channelId;
        StreamUrl = streamUrl;
        StreamKey = streamKey;
        CreatedAt = DateTime.UtcNow;
        Subscribers = [];
        CancellationTokenSource = new();
        Lock = new();
    }

    /// <summary>
    /// The channel ID being streamed.
    /// </summary>
    public int ChannelId { get; }

    /// <summary>
    /// The original stream URL.
    /// </summary>
    public string StreamUrl { get; }

    /// <summary>
    /// Unique key for this stream (typically channelId or URL hash).
    /// </summary>
    public string StreamKey { get; }

    /// <summary>
    /// When the stream was created.
    /// </summary>
    public DateTime CreatedAt { get; }

    /// <summary>
    /// When the last subscriber joined.
    /// </summary>
    public DateTime LastSubscriberJoinedAt { get; private set; }

    /// <summary>
    /// Current number of active subscribers.
    /// </summary>
    public int SubscriberCount => Subscribers.Count;

    /// <summary>
    /// Whether the stream is currently active.
    /// </summary>
    public bool IsActive => FfmpegProcess?.HasExited == false;

    /// <summary>
    /// Total bytes streamed since creation.
    /// </summary>
    public long TotalBytesStreamed { get; private set; }

    /// <summary>
    /// Gets the cancellation token for this stream.
    /// </summary>
    public CancellationToken CancellationToken => CancellationTokenSource.Token;

    /// <summary>
    /// Starts the FFmpeg process for this stream.
    /// </summary>
    public void Start(Process ffmpegProcess, int bufferSize)
    {
        lock (Lock)
        {
            if (FfmpegProcess != null)
            {
                throw new InvalidOperationException("Stream already started");
            }

            FfmpegProcess = ffmpegProcess;
            ReaderTask = ReadFromFfmpegAsync(bufferSize);
        }
    }

    /// <summary>
    /// Subscribes a client to this stream.
    /// </summary>
    /// <returns>A subscriber that can read stream data.</returns>
    public StreamSubscriber Subscribe(string clientId)
    {
        StreamSubscriber subscriber = new(clientId, this);

        if (!Subscribers.TryAdd(clientId, subscriber))
        {
            subscriber.Dispose();
            throw new InvalidOperationException($"Client {clientId} is already subscribed");
        }

        LastSubscriberJoinedAt = DateTime.UtcNow;
        return subscriber;
    }

    /// <summary>
    /// Unsubscribes a client from this stream.
    /// </summary>
    public void Unsubscribe(string clientId)
    {
        if (Subscribers.TryRemove(clientId, out StreamSubscriber? subscriber))
        {
            subscriber.Dispose();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        // Cancel the stream
        await CancellationTokenSource.CancelAsync();

        // Dispose all subscribers
        foreach (StreamSubscriber subscriber in Subscribers.Values)
        {
            subscriber.Dispose();
        }

        Subscribers.Clear();

        // Kill FFmpeg process
        if (FfmpegProcess?.HasExited == false)
        {
            try
            {
                FfmpegProcess.Kill(entireProcessTree: true);
            }
            catch
            {
                // Ignore errors during cleanup
            }
        }

        // Wait for reader task to complete
        if (ReaderTask != null)
        {
            try
            {
                await ReaderTask.WaitAsync(TimeSpan.FromSeconds(5));
            }
            catch
            {
                // Timeout or error, continue cleanup
            }
        }

        FfmpegProcess?.Dispose();
        CancellationTokenSource.Dispose();
    }

    /// <summary>
    /// Broadcasts data to all subscribers.
    /// </summary>
    internal async ValueTask BroadcastAsync(ReadOnlyMemory<byte> data)
    {
        TotalBytesStreamed += data.Length;

        // Write to all subscribers in parallel
        List<Task> writeTasks = new(Subscribers.Count);

        foreach (StreamSubscriber subscriber in Subscribers.Values)
        {
            if (!subscriber.IsDisposed)
            {
                writeTasks.Add(subscriber.WriteAsync(data).AsTask());
            }
        }

        if (writeTasks.Count > 0)
        {
            try
            {
                await Task.WhenAll(writeTasks);
            }
            catch
            {
                // Individual subscriber failures are handled in WriteAsync
            }
        }
    }

    private async Task ReadFromFfmpegAsync(int bufferSize)
    {
        if (FfmpegProcess == null)
        {
            return;
        }

        byte[] buffer = new byte[bufferSize];
        Stream stdout = FfmpegProcess.StandardOutput.BaseStream;

        try
        {
            int bytesRead;
            while (!CancellationTokenSource.Token.IsCancellationRequested &&
                   (bytesRead = await stdout.ReadAsync(buffer, CancellationTokenSource.Token)) > 0)
            {
                await BroadcastAsync(buffer.AsMemory(0, bytesRead));
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when stream is stopped
        }
        catch
        {
            // Stream ended or error occurred
        }
    }
}