// <copyright file="ChannelFilterPreviewResponse.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Web.Models.Diagnostics;

/// <summary>
/// Filter preview results for a provider playlist.
/// </summary>
public sealed record ChannelFilterPreviewResponse
{
    public ChannelFilterPreviewResponse()
    {
        Provider = string.Empty;
        ProviderType = string.Empty;
        EffectiveConfiguration = new ChannelFilterPreviewConfiguration();
        SampledPassedChannels = [];
        SampledExcludedChannels = [];
        TagSummary = [];
    }

    public string Provider { get; set; }

    public string ProviderType { get; set; }

    public int TotalTracks { get; set; }

    public int PassedTracks { get; set; }

    public int FilteredTracks { get; set; }

    public ChannelFilterPreviewConfiguration EffectiveConfiguration { get; set; }

    public List<ChannelFilterPreviewChannelSample> SampledPassedChannels { get; set; }

    public List<ChannelFilterPreviewChannelSample> SampledExcludedChannels { get; set; }

    public List<ChannelFilterPreviewTagSummary> TagSummary { get; set; }
}

/// <summary>
/// Effective filter configuration used for preview.
/// </summary>
public sealed record ChannelFilterPreviewConfiguration
{
    public ChannelFilterPreviewConfiguration()
    {
        Filter = string.Empty;
        FilterKey = string.Empty;
        IncludeOnly = [];
        IncludeOnlyTag = string.Empty;
        TagSummaryKey = string.Empty;
    }

    public string Filter { get; set; }

    public string FilterKey { get; set; }

    public bool FilterRaw { get; set; }

    public List<string> IncludeOnly { get; set; }

    public string IncludeOnlyTag { get; set; }

    public string TagSummaryKey { get; set; }
}

/// <summary>
/// Sample channel entry from the preview results.
/// </summary>
public sealed record ChannelFilterPreviewChannelSample
{
    public ChannelFilterPreviewChannelSample()
    {
        Name = string.Empty;
        StreamUrl = string.Empty;
        Tags = [];
    }

    public string Name { get; set; }

    public string StreamUrl { get; set; }

    public Dictionary<string, string> Tags { get; set; }

    public string? ParsedName { get; set; }

    public int? ParsedNumber { get; set; }
}

/// <summary>
/// Distinct tag value counts from the preview playlist.
/// </summary>
public sealed record ChannelFilterPreviewTagSummary
{
    public ChannelFilterPreviewTagSummary()
    {
        Value = string.Empty;
    }

    public string Value { get; set; }

    public int Count { get; set; }
}
