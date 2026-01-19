// <copyright file="SharedStreamStatus.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Streaming;
/// <summary>
/// Status information for a shared stream.
/// </summary>
public sealed record SharedStreamStatus
{
    public int ChannelId { get; init; }

    public required string StreamKey { get; init; }

    public int SubscriberCount { get; init; }

    public bool IsActive { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime LastSubscriberJoinedAt { get; init; }

    public long TotalBytesStreamed { get; init; }

    public int UptimeSeconds { get; init; }
}