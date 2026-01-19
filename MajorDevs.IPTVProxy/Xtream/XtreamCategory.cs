// <copyright file="XtreamCategory.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Xtream;

using MajorDevs.IPTVProxy.JsonConverters;
using System.Text.Json.Serialization;

/// <summary>
/// Represents a live stream category from Xtream Codes API.
/// </summary>
public record XtreamCategory
{
    [JsonPropertyName("category_id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? CategoryId { get; set; }

    [JsonPropertyName("category_name")]
    public string? CategoryName { get; set; }

    [JsonPropertyName("parent_id")]
    [JsonConverter(typeof(FlexibleIntJsonConverter))]
    public int ParentId { get; set; }
}