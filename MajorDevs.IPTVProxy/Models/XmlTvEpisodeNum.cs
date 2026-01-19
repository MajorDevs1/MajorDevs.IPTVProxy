// <copyright file="XmlTvEpisodeNum.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

public record XmlTvEpisodeNum
{
    public XmlTvEpisodeNum()
    {
        System = string.Empty;
        Value = string.Empty;
    }

    public string System { get; set; }

    public string Value { get; set; }
}