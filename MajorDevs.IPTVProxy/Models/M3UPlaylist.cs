// <copyright file="M3UPlaylist.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

using System.Collections.Generic;

public record M3UPlaylist
{
    public M3UPlaylist()
    {
        Tracks = [];
    }

    public List<M3UTrack> Tracks { get; set; }
}