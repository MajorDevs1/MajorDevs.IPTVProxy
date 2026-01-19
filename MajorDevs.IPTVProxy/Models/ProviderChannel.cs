// <copyright file="ProviderChannel.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

public record ProviderChannel
{
    public ProviderChannel()
    {
        Name = string.Empty;
        StreamUrl = string.Empty;
        OriginalStreamUrl = string.Empty;
        Logo = string.Empty;
        EpgMatch = string.Empty;
        Quality = string.Empty;
        StreamFormat = string.Empty;
        Track = new();
        EpgProgrammes = [];
    }

    public int Number { get; set; }

    public string Name { get; set; }

    public string StreamUrl { get; set; }

    public string OriginalStreamUrl { get; set; }

    public bool HD { get; set; }

    public bool Favorite { get; set; }

    public string Logo { get; set; }

    public XmlTvChannel? EpgChannel { get; set; }

    public string EpgMatch { get; set; }

    public List<XmlTvProgramme> EpgProgrammes { get; set; }

    public int StreamID { get; set; } // Extracted from URL if needed

    public string Quality { get; set; }

    public bool OnDemand { get; set; }

    public string StreamFormat { get; set; }

    public M3UTrack Track { get; set; }
}