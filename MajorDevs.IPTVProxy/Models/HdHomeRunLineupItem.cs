// <copyright file="HdHomeRunLineupItem.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

using MajorDevs.IPTVProxy.JsonConverters;
using System.Text.Json.Serialization;
using System.Xml.Serialization;

public record HdHomeRunLineupItem
{
    [XmlElement("GuideNumber")]
    [JsonPropertyName("GuideNumber")]
    [JsonConverter(typeof(IntToStringJsonConverter))]
    public int GuideNumber { get; set; }

    [XmlElement("GuideName")]
    [JsonPropertyName("GuideName")]
    public string GuideName { get; set; }

    [XmlElement("URL")]
    [JsonPropertyName("URL")]
    public string Url { get; set; }

    [JsonConverter(typeof(ConvertibleBooleanJsonConverter))]
    public bool HD { get; set; }

    [JsonConverter(typeof(ConvertibleBooleanJsonConverter))]
    public bool Favorite { get; set; }

    [JsonConverter(typeof(ConvertibleBooleanJsonConverter))]
    public bool DRM { get; set; }

    [XmlIgnore]
    [JsonIgnore]
    public ProviderChannel ProviderChannel { get; set; }

    /// <summary>
    /// List of provider sources that can serve this channel (for load balancing).
    /// Each entry contains the provider name and the original stream URL.
    /// </summary>
    [XmlIgnore]
    [JsonIgnore]
    public List<ChannelSource> Sources { get; set; } = [];

    public HdHomeRunLineupItem()
    {
        GuideName = string.Empty;
        Url = string.Empty;
        ProviderChannel = new();
    }

    public HdHomeRunLineupItem(ProviderChannel channel)
    {
        GuideNumber = channel.Number;
        GuideName = channel.Name;
        Url = channel.StreamUrl;
        HD = channel.HD;
        Favorite = channel.Favorite;
        DRM = false;
        ProviderChannel = channel;
    }
}