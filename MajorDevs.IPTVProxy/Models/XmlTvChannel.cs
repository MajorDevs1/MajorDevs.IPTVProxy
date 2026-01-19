// <copyright file="XmlTvChannel.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

using System.Collections.Generic;
using System.Xml.Serialization;

public record XmlTvChannel
{
    public XmlTvChannel()
    {
        Id = string.Empty;
        DisplayName = string.Empty;
        Icons = [];
    }

    [XmlAttribute("id")]
    public string Id { get; set; }

    [XmlIgnore]
    public int LCN { get; set; }

    [XmlElement("display-name")]
    public string DisplayName { get; set; }

    [XmlElement("icon")]
    public List<XmlTvIcon> Icons { get; set; }
}