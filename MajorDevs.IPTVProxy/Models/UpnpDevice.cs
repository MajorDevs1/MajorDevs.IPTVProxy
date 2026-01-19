// <copyright file="UpnpDevice.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

using System.Xml.Serialization;

public record UpnpDevice
{
    public UpnpDevice()
    {
        DeviceType = string.Empty;
        FriendlyName = string.Empty;
        Manufacturer = string.Empty;
        ModelName = string.Empty;
        ModelNumber = string.Empty;
        SerialNumber = string.Empty;
        UDN = string.Empty;
    }

    [XmlElement("deviceType")]
    public string DeviceType { get; set; }

    [XmlElement("friendlyName")]
    public string FriendlyName { get; set; }

    [XmlElement("manufacturer")]
    public string Manufacturer { get; set; }

    [XmlElement("modelName")]
    public string ModelName { get; set; }

    [XmlElement("modelNumber")]
    public string ModelNumber { get; set; }

    [XmlElement("serialNumber")]
    public string SerialNumber { get; set; }

    [XmlElement("UDN")]
    public string UDN { get; set; }
}