// <copyright file="Constants.ContentTypes.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy;

/// <summary>
/// A static class containing common constants used across the IPTV Proxy application.
/// </summary>
public static partial class Constants
{
    /// <summary>
    /// Content/MIME types.
    /// </summary>
    public static class ContentTypes
    {
        public const string M3U = "audio/x-mpegurl";
        public const string M3U8 = "application/x-mpegURL";
        public const string Xml = "application/xml";
        public const string Json = "application/json";
        public const string MpegTs = "video/MP2T";
    }
}