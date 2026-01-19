// <copyright file="CustomProvider.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Providers;

using MajorDevs.IPTVProxy.Extensions;
using MajorDevs.IPTVProxy.Interfaces;
using MajorDevs.IPTVProxy.Models;
using System.Globalization;
using System.Net;

public class CustomProvider : BaseProvider, IProvider
{
    public CustomProvider(ProviderConfiguration config, HttpClient httpClient)
        : base(config, httpClient)
    {
    }

    public override string Name => Config.Name;

    public override string PlaylistUrl => Config.M3U;

    public override string EpgUrl => Config.EPG;

    public override string RegexKey() => Config.FilterKey;

    public override ProviderChannel? ParseTrack(M3UTrack track, Dictionary<string, XmlTvChannel>? channelMap = null)
    {
        string? channelValue = track.Tags.GetValueOrDefault(Config.ChannelNumberKey ?? "tvg-chno");
        int channelNumber = int.TryParse(channelValue, out int number) ? number : 0;

        string name = track.Tags.GetValueOrDefault(Config.NameKey ?? string.Empty) ?? track.Name;
        string? logo = track.Tags.GetValueOrDefault(Config.LogoKey ?? string.Empty) ?? track.Tags.GetValueOrDefault("tvg-logo");

        string streamUrl = track.Uri?.ToString() ?? string.Empty;
        int streamId = channelNumber;

        ProviderChannel channel = new()
        {
            Name = name,
            Logo = logo ?? string.Empty,
            Number = channelNumber,
            StreamID = streamId,
            StreamUrl = streamUrl,
            HD = track.Name.ToLower(CultureInfo.InvariantCulture).Contains("hd", StringComparison.OrdinalIgnoreCase),
            StreamFormat = "Unknown",
            Track = track,
            OnDemand = false,
        };

        // Handle multicast via Udpxy
        if (!string.IsNullOrEmpty(Config.Udpxy) && Uri.TryCreate(streamUrl, UriKind.Absolute, out Uri? uri))
        {
            if (IPAddress.TryParse(uri.Host, out IPAddress? ip) && ip.IsMulticast())
            {
                channel.StreamUrl = $"http://{Config.Udpxy}/udp/{uri.Host}/";
            }
        }

        string? epgId = track.Tags.GetValueOrDefault(Config.EPGMatchKey ?? string.Empty) ?? track.Tags.GetValueOrDefault("tvg-id");
        if (!string.IsNullOrEmpty(epgId) && channelMap?.TryGetValue(epgId, out XmlTvChannel? xmlChannel) == true)
        {
            channel.EpgMatch = epgId;
            channel.EpgChannel = xmlChannel;
        }

        return channel;
    }
}