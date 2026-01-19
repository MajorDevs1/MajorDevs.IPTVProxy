// <copyright file="Constants.Defaults.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy;

public static partial class Constants
{
    /// <summary>
    /// Default configuration values.
    /// </summary>
    public static class Defaults
    {
        public const int StartingChannel = 10000;
        public const int MaxStreamsPerProvider = 1;
        public const int SsdpBroadcastIntervalSeconds = 30;
        public const int ScanDelaySeconds = 2;
        public const string ListenAddress = "0.0.0.0:6077";
        public const string BaseAddress = "localhost:6077";

        /// <summary>
        /// Default stream buffer size in bytes (800KB).
        /// Larger buffers reduce syscalls but increase memory usage.
        /// </summary>
        public const int StreamBufferSize = 819200;

        /// <summary>
        /// Minimum allowed buffer size (64KB).
        /// </summary>
        public const int MinStreamBufferSize = 65536;

        /// <summary>
        /// Maximum allowed buffer size (8MB).
        /// </summary>
        public const int MaxStreamBufferSize = 8388608;
    }
}