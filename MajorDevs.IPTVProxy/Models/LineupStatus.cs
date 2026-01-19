// <copyright file="LineupStatus.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

using MajorDevs.IPTVProxy.JsonConverters;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using System.Xml.Serialization;

public record LineupStatus
{
    [JsonConverter(typeof(ConvertibleBooleanJsonConverter))]
    public bool ScanInProgress { get; set; }

    [XmlIgnore]
    [JsonIgnore]
    public int ScanInProgressXml
    {
        get => ScanInProgress ? 1 : 0;
        set => ScanInProgress = value == 1;
    }

    [JsonConverter(typeof(ConvertibleBooleanJsonConverter))]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? ScanPossible { get; set; }

    [XmlIgnore]
    [JsonIgnore]
    public int? ScanPossibleXml
    {
        get => ScanPossible is null ? null : ScanPossible.Value ? 1 : 0;
        set => ScanPossible = value is null ? null : value.Value == 1;
    }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Source { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? SourceList { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Progress { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Found { get; set; }
}