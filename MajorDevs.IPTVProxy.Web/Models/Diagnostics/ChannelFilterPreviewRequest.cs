// <copyright file="ChannelFilterPreviewRequest.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Web.Models.Diagnostics;

/// <summary>
/// Request payload for previewing provider channel filter results.
/// </summary>
public sealed record ChannelFilterPreviewRequest
{
    public ChannelFilterPreviewRequest()
    {
        SampleLimit = 25;
        TagSummaryLimit = 15;
    }

    public string? Filter { get; set; }

    public string? FilterKey { get; set; }

    public bool? FilterRaw { get; set; }

    public List<string>? IncludeOnly { get; set; }

    public string? IncludeOnlyTag { get; set; }

    public int SampleLimit { get; set; }

    public int TagSummaryLimit { get; set; }
}
