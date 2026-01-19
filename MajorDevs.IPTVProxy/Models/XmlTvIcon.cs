// <copyright file="XmlTvIcon.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

using System.Xml.Serialization;

public record XmlTvIcon
{
    public XmlTvIcon()
    {
        Source = string.Empty;
    }

    [XmlAttribute("src")]
    public string Source { get; set; }

    [XmlAttribute("width")]
    public int Width { get; set; }

    [XmlAttribute("height")]
    public int Height { get; set; }

    public bool ShouldSerializeWidth() => Width > 0;

    public bool ShouldSerializeHeight() => Height > 0;
}