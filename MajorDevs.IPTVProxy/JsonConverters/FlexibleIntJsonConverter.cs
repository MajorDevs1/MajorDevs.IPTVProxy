// <copyright file="FlexibleIntJsonConverter.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.JsonConverters;

using System;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// Converts between JSON numbers/strings and int, handling both formats.
/// Some Xtream APIs return numbers as strings, others as actual numbers.
/// </summary>
public class FlexibleIntJsonConverter : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
    {
        JsonTokenType.Number => reader.GetInt32(),
        JsonTokenType.String when int.TryParse(reader.GetString(), out int value) => value,
        JsonTokenType.String => 0,
        JsonTokenType.Null => 0,
        _ => 0,
    };

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options) => writer.WriteNumberValue(value);
}