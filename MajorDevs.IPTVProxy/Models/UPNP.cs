// <copyright file="UPNP.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

using System.Xml.Serialization;

[XmlRoot(ElementName = "root", Namespace = "urn:schemas-upnp-org:device-1-0")]
public record UPNP
{
    public UPNP()
    {
        SpecVersion = new();
        Device = new();
        URLBase = string.Empty;
    }

    [XmlElement("specVersion")]
    public UpnpVersion SpecVersion { get; set; }

    [XmlElement("URLBase")]
    public string URLBase { get; set; }

    [XmlElement("device")]
    public UpnpDevice Device { get; set; }
}