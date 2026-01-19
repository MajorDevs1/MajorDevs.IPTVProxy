// <copyright file="Constants.HttpClients.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy;

public static partial class Constants
{
    /// <summary>
    /// HTTP client names for IHttpClientFactory.
    /// </summary>
    public static class HttpClients
    {
        public const string Xtream = "Xtream";
        public const string General = "General";
        public const string FfmpegDownload = "FfmpegDownload";
    }
}