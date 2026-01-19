// <copyright file="XmlTvProgramme.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

using System;
using System.Collections.Generic;
using System.Xml.Serialization;

public record XmlTvProgramme
{
    public XmlTvProgramme()
    {
        EpisodeNums = [];
        Titles = [];
        Descriptions = [];
        Keywords = [];
        Ratings = [];
        Icons = [];
        Channel = string.Empty;
        Start = string.Empty;
        Stop = string.Empty;
    }

    [XmlAttribute("channel")]
    public string Channel { get; set; }

    [XmlAttribute("start")]
    public string Start { get; set; }

    [XmlAttribute("stop")]
    public string Stop { get; set; }

    [XmlIgnore]
    public DateTime Date { get; set; }

    [XmlElement("episode-num")]
    public List<XmlTvEpisodeNum> EpisodeNums { get; set; }

    [XmlElement("title")]
    public List<XmlTvCommonElement> Titles { get; set; }

    [XmlElement("desc")]
    public List<XmlTvCommonElement> Descriptions { get; set; }

    [XmlElement("keyword")]
    public List<XmlTvCommonElement> Keywords { get; set; }

    [XmlElement("rating")]
    public List<XmlTvRating> Ratings { get; set; }

    [XmlElement("icon")]
    public List<XmlTvIcon> Icons { get; set; }
}