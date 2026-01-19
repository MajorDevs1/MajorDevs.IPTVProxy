// <copyright file="IntToStringJsonConverter.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.JsonConverters;

using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// Converts an integer to/from a JSON string (e.g., 10000 becomes "10000").
/// Required for HDHomeRun compatibility where GuideNumber must be a string.
/// </summary>
public class IntToStringJsonConverter : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            string? stringValue = reader.GetString();
            if (int.TryParse(stringValue, out int value))
            {
                return value;
            }
        }
        else if (reader.TokenType == JsonTokenType.Number)
        {
            return reader.GetInt32();
        }

        return 0;
    }

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
}