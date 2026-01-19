// <copyright file="XtreamProvider.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Providers;

using MajorDevs.IPTVProxy.Interfaces;
using MajorDevs.IPTVProxy.Models;
using MajorDevs.IPTVProxy.Xtream;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;

/// <summary>
/// Provider for Xtream Codes API-based IPTV services.
/// </summary>
public partial class XtreamProvider : IProvider
{
    public XtreamProvider(ProviderConfiguration config, HttpClient httpClient)
    {
        Configuration = config;
        HttpClient = httpClient;

        // Validate required fields
        if (string.IsNullOrEmpty(config.Server))
        {
            throw new ArgumentException("Server is required for Xtream provider", nameof(config));
        }

        if (string.IsNullOrEmpty(config.Username))
        {
            throw new ArgumentException("Username is required for Xtream provider", nameof(config));
        }

        if (string.IsNullOrEmpty(config.Password))
        {
            throw new ArgumentException("Password is required for Xtream provider", nameof(config));
        }

        Client = new XtreamClient(httpClient, config.Server, config.Username, config.Password);
    }

    public string Name => Configuration?.Name ?? "Xtream";

    public string PlaylistUrl => Client.GetM3uUrl();

    public string EpgUrl => Client.GetXmltvUrl();

    public ProviderConfiguration? Configuration { get; init; }

    private HttpClient HttpClient { get; init; }

    private Dictionary<string, XtreamCategory>? CategoryCache { get; set; }

    private Regex? CompiledFilterRegex { get; set; }

    public string RegexKey() => Configuration?.FilterKey ?? Constants.M3UTags.GroupTitle;

    /// <summary>
    /// Gets the underlying XtreamClient for diagnostics.
    /// </summary>
    public XtreamClient Client { get; init; }

    /// <summary>
    /// Gets the playlist by fetching live streams from the Xtream API.
    /// </summary>
    public async Task<M3UPlaylist> GetPlaylistAsync()
    {
        M3UPlaylist playlist = new();

        // Load categories for group names
        List<XtreamCategory> categories = await Client.GetLiveCategoriesAsync();
        CategoryCache = categories.ToDictionary(c => c.CategoryId ?? string.Empty, category => category);

        // Get all live streams
        List<XtreamLiveStream> streams = await Client.GetLiveStreamsAsync();

        int lineNumber = 1;
        foreach (XtreamLiveStream stream in streams)
        {
            // Apply category filter if specified
            if (!string.IsNullOrEmpty(Configuration?.Filter) && !string.IsNullOrEmpty(stream.CategoryId))
            {
                string? categoryName = GetCategoryName(stream.CategoryId);
                if (categoryName != null && !FilterRegex().IsMatch(categoryName))
                {
                    continue;
                }
            }

            string streamUrl = Client.GetLiveStreamUrl(stream.StreamId);
            string? categoryName2 = GetCategoryName(stream.CategoryId);

            Dictionary<string, string> tags = new()
            {
                [Constants.M3UTags.TvgId] = stream.EpgChannelId ?? string.Empty,
                [Constants.M3UTags.TvgName] = stream.Name ?? string.Empty,
                [Constants.M3UTags.TvgLogo] = stream.StreamIcon ?? string.Empty,
                [Constants.M3UTags.GroupTitle] = categoryName2 ?? string.Empty,
                [Constants.M3UTags.TvgChno] = stream.Num.ToString(CultureInfo.InvariantCulture),
            };

            M3UTrack track = new()
            {
                Name = stream.Name ?? $"Channel {stream.StreamId}",
                Uri = new Uri(streamUrl),
                Tags = tags,
                Length = -1,
                LineNumber = lineNumber++,
                Raw = $"{Constants.M3UMarkers.ExtInf}-1 {Constants.M3UTags.TvgId}=\"{stream.EpgChannelId}\" {Constants.M3UTags.TvgName}=\"{stream.Name}\" {Constants.M3UTags.TvgLogo}=\"{stream.StreamIcon}\" {Constants.M3UTags.GroupTitle}=\"{categoryName2}\",{stream.Name}",
            };

            playlist.Tracks.Add(track);
        }

        // Optionally include VOD if configured
        if (Configuration?.VideoOnDemand == true)
        {
            List<XtreamVodStream> videoOnDemandStreams = await Client.GetVodStreamsAsync();

            foreach (XtreamVodStream videoOnDemand in videoOnDemandStreams)
            {
                string vodUrl = Client.GetVodStreamUrl(videoOnDemand.StreamId, videoOnDemand.ContainerExtension ?? Constants.StreamFormats.Mp4);

                Dictionary<string, string> tags = new()
                {
                    [Constants.M3UTags.TvgId] = string.Empty,
                    [Constants.M3UTags.TvgName] = videoOnDemand.Name ?? string.Empty,
                    [Constants.M3UTags.TvgLogo] = videoOnDemand.StreamIcon ?? string.Empty,
                    [Constants.M3UTags.GroupTitle] = "VOD",
                    [Constants.M3UTags.TvgChno] = string.Empty,
                };

                M3UTrack track = new()
                {
                    Name = videoOnDemand.Name ?? $"VOD {videoOnDemand.StreamId}",
                    Uri = new Uri(vodUrl),
                    Tags = tags,
                    Length = -1,
                    LineNumber = lineNumber++,
                    Raw = $"{Constants.M3UMarkers.ExtInf}-1 {Constants.M3UTags.TvgName}=\"{videoOnDemand.Name}\" {Constants.M3UTags.TvgLogo}=\"{videoOnDemand.StreamIcon}\" {Constants.M3UTags.GroupTitle}=\"VOD\",{videoOnDemand.Name}",
                };

                playlist.Tracks.Add(track);
            }
        }

        return playlist;
    }

    // Static cached serializer - thread-safe and reusable
    private static readonly System.Xml.Serialization.XmlSerializer XmlTvSerializer = new(typeof(XmlTvData));

    /// <summary>
    /// Gets the EPG data from the Xtream XMLTV endpoint.
    /// </summary>
    public async Task<XmlTvData> GetEpgAsync()
    {
        await using Stream stream = await HttpClient.GetStreamAsync(EpgUrl);
        using XmlReader xmlReader = XmlReader.Create(stream, new XmlReaderSettings { Async = true });
        return (XmlTvData?)XmlTvSerializer.Deserialize(xmlReader) ?? new XmlTvData();
    }

    public bool FilterTrack(M3UTrack track)
    {
        // If no filter is configured, accept all tracks
        if (string.IsNullOrEmpty(Configuration?.Filter) && (Configuration?.IncludeOnly == null || Configuration.IncludeOnly.Count == 0))
        {
            return true;
        }

        // If IncludeOnly is configured, check if the track matches
        if (Configuration.IncludeOnly?.Count > 0)
        {
            if (track.Tags.TryGetValue(Configuration.IncludeOnlyTag ?? Constants.M3UTags.GroupTitle, out string? tagValue))
            {
                return Configuration.IncludeOnly.Contains(tagValue);
            }

            // If IncludeOnly is set but tag is missing, exclude the track
            return false;
        }

        // If Filter regex is configured
        if (!string.IsNullOrEmpty(Configuration.Filter))
        {
            string filterKey = !string.IsNullOrEmpty(Configuration.FilterKey) ? Configuration.FilterKey : Constants.M3UTags.GroupTitle;

            if (Configuration.FilterRaw)
            {
                return FilterRegex().IsMatch(track.Raw ?? string.Empty);
            }

            if (!track.Tags.TryGetValue(filterKey, out string? value) || string.IsNullOrEmpty(value))
            {
                // If filter key is missing, include the track (don't filter it out)
                return true;
            }

            return FilterRegex().IsMatch(value);
        }

        return true;
    }

    public ProviderChannel? ParseTrack(M3UTrack track, Dictionary<string, XmlTvChannel>? channelMap = null)
    {
        string? channelValue = track.Tags.GetValueOrDefault(Constants.M3UTags.TvgChno);
        int channelNumber = int.TryParse(channelValue, out int number) ? number : 0;
        string name = track.Tags.GetValueOrDefault(Constants.M3UTags.TvgName) ?? track.Name;
        string? logo = track.Tags.GetValueOrDefault(Constants.M3UTags.TvgLogo);
        string streamUrl = track.Uri?.ToString() ?? string.Empty;

        // Extract stream ID from URL
        int streamId = ExtractStreamId(streamUrl);
        ProviderChannel channel = new()
        {
            Name = name,
            Logo = logo ?? string.Empty,
            Number = channelNumber,
            StreamID = streamId,
            StreamUrl = streamUrl,
            HD = HdRegex().IsMatch(name),
            StreamFormat = Constants.StreamFormats.Ts,
            Track = track,
            OnDemand = false,
        };

        // Match EPG
        string? epgId = track.Tags.GetValueOrDefault(Constants.M3UTags.TvgId);
        if (!string.IsNullOrEmpty(epgId) && channelMap?.TryGetValue(epgId, out XmlTvChannel? xmlChannel) == true)
        {
            channel.EpgMatch = epgId;
            channel.EpgChannel = xmlChannel;
        }

        return channel;
    }

    private static int ExtractStreamId(string url)
    {
        // Match patterns like /live/user/pass/12345.ts or /12345.ts
        Match match = StreamIdRegex().Match(url);
        return match.Success && int.TryParse(match.Groups[1].Value, out int id) ? id : 0;
    }

    [GeneratedRegex(@"hd|4k|uhd", RegexOptions.IgnoreCase)]
    private static partial Regex HdRegex();

    [GeneratedRegex(@"/(\d+)\.(ts|m3u8|mp4)", RegexOptions.IgnoreCase)]
    private static partial Regex StreamIdRegex();

    [GeneratedRegex(".*")]
    private static partial Regex NewCatchAllCompiledRegex();

    private string? GetCategoryName(string? categoryId) => string.IsNullOrEmpty(categoryId) || CategoryCache == null
            ? null
            : CategoryCache.TryGetValue(categoryId, out XtreamCategory? category)
            ? category.CategoryName
            : null;

    private Regex FilterRegex()
    {
        if (CompiledFilterRegex == null && !string.IsNullOrEmpty(Configuration?.Filter))
        {
            CompiledFilterRegex = new(Configuration.Filter, RegexOptions.IgnoreCase | RegexOptions.Compiled);
        }

        return CompiledFilterRegex ?? NewCatchAllCompiledRegex();
    }
}