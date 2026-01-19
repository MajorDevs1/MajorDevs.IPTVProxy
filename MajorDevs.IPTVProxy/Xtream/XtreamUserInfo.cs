// <copyright file="XtreamUserInfo.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Xtream;

using System.Text.Json.Serialization;

/// <summary>
/// Response from the Xtream Codes player_api.php endpoint.
/// </summary>
public record XtreamUserInfo
{
    [JsonPropertyName("user_info")]
    public XtreamUser? UserInfo { get; set; }

    [JsonPropertyName("server_info")]
    public XtreamServerInfo? ServerInfo { get; set; }
}