// <copyright file="XtreamSeries.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Xtream;

using MajorDevs.IPTVProxy.JsonConverters;
using System.Text.Json.Serialization;

/// <summary>
/// Represents a series from Xtream Codes API.
/// </summary>
public record XtreamSeries
{
    [JsonPropertyName("num")]
    [JsonConverter(typeof(FlexibleIntJsonConverter))]
    public int Num { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("series_id")]
    [JsonConverter(typeof(FlexibleIntJsonConverter))]
    public int SeriesId { get; set; }

    [JsonPropertyName("cover")]
    public string? Cover { get; set; }

    [JsonPropertyName("plot")]
    public string? Plot { get; set; }

    [JsonPropertyName("cast")]
    public string? Cast { get; set; }

    [JsonPropertyName("director")]
    public string? Director { get; set; }

    [JsonPropertyName("genre")]
    public string? Genre { get; set; }

    [JsonPropertyName("releaseDate")]
    public string? ReleaseDate { get; set; }

    [JsonPropertyName("last_modified")]
    public string? LastModified { get; set; }

    [JsonPropertyName("rating")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Rating { get; set; }

    [JsonPropertyName("rating_5based")]
    public double Rating5Based { get; set; }

    [JsonPropertyName("backdrop_path")]
    public List<string>? BackdropPath { get; set; }

    [JsonPropertyName("youtube_trailer")]
    public string? YoutubeTrailer { get; set; }

    [JsonPropertyName("episode_run_time")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? EpisodeRunTime { get; set; }

    [JsonPropertyName("category_id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? CategoryId { get; set; }
}