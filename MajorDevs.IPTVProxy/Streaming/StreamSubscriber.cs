// <copyright file="StreamSubscriber.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Streaming;

using System.Threading.Channels;

/// <summary>
/// Represents a client subscription to a shared stream.
/// Uses a channel for backpressure handling.
/// </summary>
public sealed class StreamSubscriber : IDisposable
{
    private Channel<ReadOnlyMemory<byte>> Channel { get; init; }

    private int _disposed;

    internal StreamSubscriber(string clientId, SharedStream stream)
    {
        ClientId = clientId;
        Stream = stream;
        SubscribedAt = DateTime.UtcNow;

        // Bounded channel with dropping oldest to prevent memory issues
        Channel = System.Threading.Channels.Channel.CreateBounded<ReadOnlyMemory<byte>>(new BoundedChannelOptions(100)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false,
        });
    }

    public string ClientId { get; }

    public SharedStream Stream { get; }

    public DateTime SubscribedAt { get; }

    public bool IsDisposed => _disposed == 1;

    /// <summary>
    /// Reads the next chunk of data from the stream.
    /// </summary>
    public async ValueTask<ReadOnlyMemory<byte>> ReadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await Channel.Reader.ReadAsync(cancellationToken);
        }
        catch (ChannelClosedException)
        {
            return ReadOnlyMemory<byte>.Empty;
        }
    }

    /// <summary>
    /// Attempts to read data without blocking.
    /// </summary>
    public bool TryRead(out ReadOnlyMemory<byte> data) => Channel.Reader.TryRead(out data);

    /// <summary>
    /// Gets a reader for async enumeration.
    /// </summary>
    public ChannelReader<ReadOnlyMemory<byte>> Reader => Channel.Reader;

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        _ = Channel.Writer.TryComplete();
        Stream.Unsubscribe(ClientId);
    }

    /// <summary>
    /// Writes data to this subscriber's buffer.
    /// </summary>
    internal async ValueTask WriteAsync(ReadOnlyMemory<byte> data)
    {
        if (_disposed == 1)
        {
            return;
        }

        try
        {
            // Copy the data since the original buffer will be reused
            byte[] copy = data.ToArray();
            await Channel.Writer.WriteAsync(copy);
        }
        catch (ChannelClosedException)
        {
            // Subscriber was disposed
        }
    }
}