// <copyright file="ProviderStreamStatus.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

/// <summary>
/// Status information for a provider's stream allocation.
/// </summary>
public sealed record ProviderStreamStatus
{
    public required string Name { get; init; }

    public required string BaseUrl { get; init; }

    public int MaxStreams { get; init; }

    public int ActiveStreams { get; init; }

    public int AvailableStreams { get; init; }

    /// <summary>
    /// Priority for load balancing. Lower values = higher priority.
    /// </summary>
    public int Priority { get; init; }
}