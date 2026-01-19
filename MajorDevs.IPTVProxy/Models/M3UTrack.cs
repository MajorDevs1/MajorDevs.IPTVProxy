// <copyright file="M3UTrack.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

using System;
using System.Collections.Generic;

public record M3UTrack
{
    private static readonly Uri EmptyUri = new("about:blank");

    public M3UTrack()
    {
        Name = string.Empty;
        Uri = EmptyUri;
        Raw = string.Empty;
        Tags = [];
    }

    public string Name { get; set; }

    public Uri? Uri { get; set; }

    public string Raw { get; set; }

    public Dictionary<string, string> Tags { get; set; }

    public double Length { get; set; }

    public int LineNumber { get; set; }
}