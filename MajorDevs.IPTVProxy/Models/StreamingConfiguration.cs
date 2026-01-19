// <copyright file="StreamingConfiguration.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

/// <summary>
/// Configuration for streaming behavior including buffer sizes, hardware acceleration, and stream sharing.
/// </summary>
public class StreamingConfiguration
{
    public StreamingConfiguration()
    {
        BufferSizeKB = 800;
        HardwareAcceleration = Constants.HardwareAcceleration.Auto;
        FfmpegReconnect = true;
        FfmpegReconnectDelayMax = 5;
        FfmpegTimeout = 10;
        EnableStreamSharing = true;
        SharedStreamIdleTimeoutSeconds = 30;
    }

    /// <summary>
    /// Stream buffer size in kilobytes. Default is 800KB.
    /// Larger buffers reduce system calls but increase memory usage.
    /// Range: 64KB - 8192KB (8MB).
    /// </summary>
    public int BufferSizeKB { get; set; }

    /// <summary>
    /// Hardware acceleration mode for FFmpeg.
    /// Options: auto, none, qsv, cuda, amf, videotoolbox, vaapi, d3d11va, vulkan
    /// Default is "auto" which attempts to detect available hardware.
    /// </summary>
    public string HardwareAcceleration { get; set; }

    /// <summary>
    /// Enable FFmpeg reconnection on stream failures.
    /// </summary>
    public bool FfmpegReconnect { get; set; }

    /// <summary>
    /// Maximum delay in seconds between FFmpeg reconnection attempts.
    /// </summary>
    public int FfmpegReconnectDelayMax { get; set; }

    /// <summary>
    /// FFmpeg connection timeout in seconds.
    /// </summary>
    public int FfmpegTimeout { get; set; }

    /// <summary>
    /// Enable stream sharing across multiple clients watching the same channel.
    /// When enabled, multiple clients requesting the same channel share a single
    /// FFmpeg process and upstream connection, reducing bandwidth and resource usage.
    /// Default is true.
    /// </summary>
    public bool EnableStreamSharing { get; set; }

    /// <summary>
    /// Seconds to keep a shared stream alive after the last subscriber disconnects.
    /// Allows quick rejoining without restarting the stream.
    /// Default is 30 seconds.
    /// </summary>
    public int SharedStreamIdleTimeoutSeconds { get; set; }

    /// <summary>
    /// Gets the buffer size in bytes, clamped to valid range.
    /// </summary>
    public int BufferSizeBytes => Math.Clamp(BufferSizeKB * 1024, Constants.Defaults.MinStreamBufferSize, Constants.Defaults.MaxStreamBufferSize);

    /// <summary>
    /// The detected hardware acceleration method (set at runtime).
    /// </summary>
    public string? DetectedHardwareAcceleration { get; set; }

    /// <summary>
    /// Whether hardware acceleration is available and enabled.
    /// </summary>
    public bool IsHardwareAccelerationEnabled => !string.IsNullOrEmpty(DetectedHardwareAcceleration) && DetectedHardwareAcceleration != Constants.HardwareAcceleration.None;
}