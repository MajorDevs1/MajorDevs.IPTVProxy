// <copyright file="UpnpVersion.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

using System.Xml.Serialization;

public record UpnpVersion
{
    [XmlElement("major")]
    public int Major { get; set; }

    [XmlElement("minor")]
    public int Minor { get; set; }
}