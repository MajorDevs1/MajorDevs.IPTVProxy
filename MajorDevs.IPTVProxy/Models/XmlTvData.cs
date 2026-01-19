// <copyright file="XmlTvData.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

using System.Collections.Generic;
using System.Xml.Serialization;

[XmlRoot("tv")]
public record XmlTvData
{
    public XmlTvData()
    {
        Channels = [];
        Programmes = [];
        Date = string.Empty;
        SourceInfoURL = string.Empty;
        SourceInfoName = string.Empty;
        SourceDataURL = string.Empty;
        GeneratorInfoName = string.Empty;
        GeneratorInfoURL = string.Empty;
    }

    [XmlElement("channel")]
    public List<XmlTvChannel> Channels { get; set; }

    [XmlElement("programme")]
    public List<XmlTvProgramme> Programmes { get; set; }

    [XmlAttribute("date")]
    public string Date { get; set; }

    [XmlAttribute("source-info-url")]
    public string SourceInfoURL { get; set; }

    [XmlAttribute("source-info-name")]
    public string SourceInfoName { get; set; }

    [XmlAttribute("source-data-url")]
    public string SourceDataURL { get; set; }

    [XmlAttribute("generator-info-name")]
    public string GeneratorInfoName { get; set; }

    [XmlAttribute("generator-info-url")]
    public string GeneratorInfoURL { get; set; }
}