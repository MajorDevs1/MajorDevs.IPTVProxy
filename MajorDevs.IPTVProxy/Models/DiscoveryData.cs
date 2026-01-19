// <copyright file="DiscoveryData.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

using System.Text.Json.Serialization;

public record DiscoveryData
{
    private const string DeviceType = "urn:schemas-upnp-org:device:MediaServer:1";

    public DiscoveryData()
    {
        FriendlyName = string.Empty;
        Manufacturer = string.Empty;
        ModelNumber = string.Empty;
        FirmwareName = string.Empty;
        TunerCount = 1;
        FirmwareVersion = string.Empty;
        DeviceID = string.Empty;
        DeviceAuth = string.Empty;
        BaseURL = string.Empty;
        LineupURL = string.Empty;
    }

    [JsonPropertyName("FriendlyName")]
    public string FriendlyName { get; set; }

    [JsonPropertyName("Manufacturer")]
    public string Manufacturer { get; set; }

    [JsonPropertyName("ModelNumber")]
    public string ModelNumber { get; set; }

    [JsonPropertyName("FirmwareName")]
    public string FirmwareName { get; set; }

    [JsonPropertyName("TunerCount")]
    public int TunerCount { get; set; }

    [JsonPropertyName("FirmwareVersion")]
    public string FirmwareVersion { get; set; }

    [JsonPropertyName("DeviceID")]
    public string DeviceID { get; set; }

    [JsonPropertyName("DeviceAuth")]
    public string DeviceAuth { get; set; }

    [JsonPropertyName("BaseURL")]
    public string BaseURL { get; set; }

    [JsonPropertyName("LineupURL")]
    public string LineupURL { get; set; }

    /// <summary>
    /// Converts this discovery data to a UPNP representation for device.xml.
    /// </summary>
    public UPNP ToUpnp() => new()
    {
        SpecVersion = new UpnpVersion { Major = 1, Minor = 0 },
        URLBase = BaseURL,
        Device = new UpnpDevice
        {
            DeviceType = DeviceType,
            FriendlyName = FriendlyName,
            Manufacturer = Manufacturer,
            ModelName = ModelNumber,
            ModelNumber = ModelNumber,
            UDN = $"uuid:{DeviceID}",
        },
    };
}