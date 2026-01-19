// <copyright file="XtreamLiveStream.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Xtream;

using MajorDevs.IPTVProxy.JsonConverters;
using System.Text.Json.Serialization;

/// <summary>
/// Represents a live stream from Xtream Codes API.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "While not a dotnet stream, this does in-fact represent a type of stream.")]
public record XtreamLiveStream
{
    [JsonPropertyName("num")]
    [JsonConverter(typeof(FlexibleIntJsonConverter))]
    public int Num { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("stream_type")]
    public string? StreamType { get; set; }

    [JsonPropertyName("stream_id")]
    [JsonConverter(typeof(FlexibleIntJsonConverter))]
    public int StreamId { get; set; }

    [JsonPropertyName("stream_icon")]
    public string? StreamIcon { get; set; }

    [JsonPropertyName("epg_channel_id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? EpgChannelId { get; set; }

    [JsonPropertyName("added")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Added { get; set; }

    [JsonPropertyName("is_adult")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? IsAdult { get; set; }

    [JsonPropertyName("category_id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? CategoryId { get; set; }

    [JsonPropertyName("category_ids")]
    public List<int>? CategoryIds { get; set; }

    [JsonPropertyName("custom_sid")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? CustomSid { get; set; }

    [JsonPropertyName("tv_archive")]
    [JsonConverter(typeof(FlexibleIntJsonConverter))]
    public int TvArchive { get; set; }

    [JsonPropertyName("direct_source")]
    public string? DirectSource { get; set; }

    [JsonPropertyName("tv_archive_duration")]
    [JsonConverter(typeof(FlexibleIntJsonConverter))]
    public int TvArchiveDuration { get; set; }
}