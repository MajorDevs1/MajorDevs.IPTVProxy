// <copyright file="ProviderConfiguration.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

using System.Collections.Generic;

public record ProviderConfiguration
{
    public ProviderConfiguration()
    {
        Name = string.Empty;
        Provider = string.Empty;
        Username = string.Empty;
        Password = string.Empty;
        Server = string.Empty;
        M3U = string.Empty;
        EPG = string.Empty;
        Udpxy = string.Empty;
        RegexKey = string.Empty;
        Filter = string.Empty;
        FilterKey = string.Empty;
        SortKey = string.Empty;
        Favorites = [];
        FavoriteTag = string.Empty;
        IncludeOnly = [];
        IncludeOnlyTag = string.Empty;
        NameKey = string.Empty;
        LogoKey = string.Empty;
        ChannelNumberKey = string.Empty;
        EPGMatchKey = string.Empty;
        MaxStreams = 1;
    }

    // Common properties
    public string Name { get; set; }

    public string Provider { get; set; }

    /// <summary>
    /// Maximum number of simultaneous streams this provider supports.
    /// Used for load balancing across multiple providers.
    /// </summary>
    public int MaxStreams { get; set; }

    /// <summary>
    /// Priority for load balancing (lower = higher priority).
    /// Providers with same priority are load-balanced evenly.
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// If true, this provider's channels will be merged with other providers
    /// instead of being added as separate channels.
    /// </summary>
    public bool MergeChannels { get; set; }

    // Xtream-specific properties
    public string Server { get; set; }

    public string Username { get; set; }

    public string Password { get; set; }

    // Custom provider properties
    public string M3U { get; set; }

    public string EPG { get; set; }

    public string Udpxy { get; set; }

    // Content options
    public bool VideoOnDemand { get; set; }

    // Filter options
    public string RegexKey { get; set; }

    public string Filter { get; set; }

    public string FilterKey { get; set; }

    public bool FilterRaw { get; set; }

    // Sort options
    public string SortKey { get; set; }

    public bool SortReverse { get; set; }

    // Favorites
    public List<string> Favorites { get; set; }

    public string FavoriteTag { get; set; }

    // Include only specific groups
    public List<string> IncludeOnly { get; set; }

    public string IncludeOnlyTag { get; set; }

    // Caching
    public bool CacheFiles { get; set; }

    // Field mapping for M3U parsing
    public string NameKey { get; set; }

    public string LogoKey { get; set; }

    public string ChannelNumberKey { get; set; }

    public string EPGMatchKey { get; set; }
}