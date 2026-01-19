// <copyright file="ChannelSource.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

/// <summary>
/// Represents a source provider for a channel.
/// </summary>
public record ChannelSource
{
    public required string ProviderName { get; init; }

    public required string OriginalStreamUrl { get; init; }
}