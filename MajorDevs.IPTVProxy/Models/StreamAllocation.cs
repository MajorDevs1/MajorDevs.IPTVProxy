// <copyright file="StreamAllocation.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

/// <summary>
/// Represents an allocated stream with release capability.
/// </summary>
public sealed class StreamAllocation : IDisposable
{
    public required string ProviderName { get; init; }

    public required string BaseUrl { get; init; }

    public required Action Release { get; init; }

    private int _disposed;

    public void Dispose()
    {
        // Thread-safe dispose using Interlocked
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            Release();
        }
    }
}