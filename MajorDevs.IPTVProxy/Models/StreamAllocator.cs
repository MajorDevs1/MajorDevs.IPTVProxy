// <copyright file="StreamAllocator.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

/// <summary>
/// Tracks stream allocation across multiple providers for load balancing.
/// Supports priority-based allocation where lower priority values are preferred.
/// </summary>
public class StreamAllocator
{
    public StreamAllocator()
    {
        SyncLock = new Lock();
        Providers = [];
    }

    private Lock SyncLock { get; init; }

    private Dictionary<string, ProviderStreamInfo> Providers { get; init; }

    /// <summary>
    /// Registers a provider with its maximum stream capacity and priority.
    /// </summary>
    /// <param name="providerName">Unique name of the provider.</param>
    /// <param name="maxStreams">Maximum concurrent streams this provider supports.</param>
    /// <param name="baseUrl">Base URL of the provider.</param>
    /// <param name="priority">Priority for load balancing (lower = higher priority). Default is 0.</param>
    public void RegisterProvider(string providerName, int maxStreams, string baseUrl, int priority = 0)
    {
        lock (SyncLock)
        {
            Providers[providerName] = new ProviderStreamInfo
            {
                Name = providerName,
                MaxStreams = maxStreams,
                BaseUrl = baseUrl,
                Priority = priority,
                ActiveStreams = 0,
            };
        }
    }

    /// <summary>
    /// Gets the total number of tuners (sum of all provider max streams).
    /// </summary>
    public int TotalTuners
    {
        get
        {
            lock (SyncLock)
            {
                return Providers.Values.Sum(provider => provider.MaxStreams);
            }
        }
    }

    /// <summary>
    /// Gets the number of currently active streams across all providers.
    /// </summary>
    public int ActiveStreamCount
    {
        get
        {
            lock (SyncLock)
            {
                return Providers.Values.Sum(provider => provider.ActiveStreams);
            }
        }
    }

    /// <summary>
    /// Gets the number of available streams across all providers.
    /// </summary>
    public int AvailableStreams => TotalTuners - ActiveStreamCount;

    /// <summary>
    /// Attempts to allocate a stream using priority-based load balancing.
    /// Prefers providers with lower priority values, then least-loaded within same priority.
    /// Returns the provider info and a release action, or null if all providers are at capacity.
    /// </summary>
    public StreamAllocation? AllocateStream()
    {
        lock (SyncLock)
        {
            // Find best provider: lowest priority first, then most available capacity
            ProviderStreamInfo? bestProvider = null;
            int bestPriority = int.MaxValue;
            int bestAvailable = -1;

            foreach (ProviderStreamInfo provider in Providers.Values)
            {
                int available = provider.MaxStreams - provider.ActiveStreams;
                if (available <= 0)
                {
                    continue; // Provider at capacity
                }

                // Prefer lower priority, then more available streams
                if (provider.Priority < bestPriority ||
                    (provider.Priority == bestPriority && available > bestAvailable))
                {
                    bestPriority = provider.Priority;
                    bestAvailable = available;
                    bestProvider = provider;
                }
            }

            if (bestProvider == null)
            {
                return null; // All providers at capacity
            }

            bestProvider.ActiveStreams++;
            string providerName = bestProvider.Name;

            return new StreamAllocation
            {
                ProviderName = providerName,
                BaseUrl = bestProvider.BaseUrl,
                Release = () => ReleaseStream(providerName),
            };
        }
    }

    /// <summary>
    /// Attempts to allocate a stream from a specific provider.
    /// </summary>
    public StreamAllocation? AllocateStreamFromProvider(string providerName)
    {
        lock (SyncLock)
        {
            if (!Providers.TryGetValue(providerName, out ProviderStreamInfo? provider))
            {
                return null;
            }

            if (provider.ActiveStreams >= provider.MaxStreams)
            {
                return null;
            }

            provider.ActiveStreams++;

            return new StreamAllocation
            {
                ProviderName = providerName,
                BaseUrl = provider.BaseUrl,
                Release = () => ReleaseStream(providerName),
            };
        }
    }

    /// <summary>
    /// Releases a stream back to the specified provider.
    /// </summary>
    public void ReleaseStream(string providerName)
    {
        lock (SyncLock)
        {
            if (Providers.TryGetValue(providerName, out ProviderStreamInfo? info) && info.ActiveStreams > 0)
            {
                info.ActiveStreams--;
            }
        }
    }

    /// <summary>
    /// Gets status information for all providers, ordered by priority.
    /// </summary>
    public List<ProviderStreamStatus> GetStatus()
    {
        lock (SyncLock)
        {
            return [.. Providers.Values
                .OrderBy(provider => provider.Priority)
                .ThenBy(provider => provider.Name)
                .Select(provider => new ProviderStreamStatus
                {
                    Name = provider.Name,
                    MaxStreams = provider.MaxStreams,
                    ActiveStreams = provider.ActiveStreams,
                    AvailableStreams = provider.MaxStreams - provider.ActiveStreams,
                    Priority = provider.Priority,
                    BaseUrl = provider.BaseUrl,
                })];
        }
    }

    private sealed class ProviderStreamInfo
    {
        public required string Name { get; set; }

        public required string BaseUrl { get; set; }

        public int MaxStreams { get; set; }

        public int ActiveStreams { get; set; }

        /// <summary>
        /// Priority for load balancing. Lower values = higher priority.
        /// </summary>
        public int Priority { get; set; }
    }
}