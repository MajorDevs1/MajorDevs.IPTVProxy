// <copyright file="Constants.HardwareAcceleration.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy;

public static partial class Constants
{
    /// <summary>
    /// FFmpeg hardware acceleration options.
    /// </summary>
    public static class HardwareAcceleration
    {
        /// <summary>Intel Quick Sync Video (Windows/Linux)</summary>
        public const string Qsv = "qsv";

        /// <summary>NVIDIA NVENC/NVDEC (Windows/Linux)</summary>
        public const string Cuda = "cuda";

        /// <summary>AMD AMF (Windows)</summary>
        public const string Amf = "amf";

        /// <summary>VideoToolbox (macOS)</summary>
        public const string VideoToolbox = "videotoolbox";

        /// <summary>VA-API (Linux)</summary>
        public const string Vaapi = "vaapi";

        /// <summary>Direct3D 11 (Windows)</summary>
        public const string D3d11va = "d3d11va";

        /// <summary>Vulkan (Cross-platform)</summary>
        public const string Vulkan = "vulkan";

        /// <summary>Automatic detection</summary>
        public const string Auto = "auto";

        /// <summary>Disabled</summary>
        public const string None = "none";
    }
}
