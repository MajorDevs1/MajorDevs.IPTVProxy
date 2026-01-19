// <copyright file="ConvertibleBooleanJsonConverter.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.JsonConverters;

using System;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// Converts a boolean to/from "0" or "1" as a string for HDHomeRun compatibility.
/// </summary>
public sealed class ConvertibleBooleanJsonConverter : JsonConverter<bool>
{
    public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            string? value = reader.GetString();
            return value == "1" || value?.Equals("true", StringComparison.OrdinalIgnoreCase) == true;
        }

        return reader.TokenType == JsonTokenType.Number
            ? reader.GetInt32() == 1
            : reader.TokenType == JsonTokenType.True || (reader.TokenType == JsonTokenType.False && false);
    }

    public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) => writer.WriteStringValue(value ? "1" : "0");
}