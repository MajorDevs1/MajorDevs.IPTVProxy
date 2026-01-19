// <copyright file="Lineup.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

using MajorDevs.IPTVProxy.Interfaces;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public class Lineup
{
    /// <summary>
    /// Thread-safe counter for channel number assignment during parallel processing.
    /// Must be a field (not property) for Interlocked operations.
    /// </summary>
    private int _currentChannelNumber;

    public Lineup()
    {
        AssignedChannelNumber = 10000;
        BaseUrl = string.Empty;
        Sources = [];
        Channels = new();
        StreamAllocator = new StreamAllocator();
    }

    public bool Scanning { get; private set; }

    public int ScanProgress { get; private set; }

    public string? CurrentScanningProvider { get; private set; }

    public int FoundChannels => Channels.Count;

    public bool FfmpegEnabled { get; set; }

    public int AssignedChannelNumber { get; set; }

    public bool UseXmlTvChannelNumbers { get; set; }

    public string BaseUrl { get; set; }

    public List<IProvider> Sources { get; init; }

    /// <summary>
    /// Thread-safe channel storage.
    /// </summary>
    public ConcurrentDictionary<int, HdHomeRunLineupItem> Channels { get; init; }

    /// <summary>
    /// Manages stream allocation across multiple providers for load balancing.
    /// </summary>
    public StreamAllocator StreamAllocator { get; init; }

    /// <summary>
    /// Gets the total number of available tuners across all providers.
    /// </summary>
    public int TotalTuners => StreamAllocator.TotalTuners > 0 ? StreamAllocator.TotalTuners : Sources.Count;

    /// <summary>
    /// Maximum number of channels to load. 0 = unlimited.
    /// Set via IPTV:MaxChannels in config. Default is 0 (unlimited).
    /// </summary>
    public int MaxChannels { get; set; }

    /// <summary>
    /// Cancellation token source for the current scan operation.
    /// </summary>
    private CancellationTokenSource? ScanCancellationTokenSource { get; set; }

    public LineupStatus GetStatus()
    {
        if (Scanning)
        {
            // Build source list from configured providers
            List<string> sourceNames = [.. Sources.Select(s => s.Name)];
            return new()
            {
                ScanInProgress = true,
                Progress = ScanProgress,
                Found = FoundChannels,
                Source = CurrentScanningProvider ?? "Scanning...",
                SourceList = sourceNames.Count > 0 ? sourceNames : ["Cable"],
            };
        }

        // Build source list from configured providers for idle status
        List<string> configuredSources = [.. Sources.Select(s => s.Name)];
        return new()
        {
            ScanInProgress = false,
            ScanPossible = true,
            Source = configuredSources.Count > 0 ? configuredSources[0] : "Cable",
            SourceList = configuredSources.Count > 0 ? configuredSources : ["Cable"],
        };
    }

    public async Task ScanAsync(CancellationToken cancellationToken = default)
    {
        // Cancel any existing scan
        ScanCancellationTokenSource?.Cancel();
        ScanCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        CancellationToken token = ScanCancellationTokenSource.Token;
        Scanning = true;
        ScanProgress = 0;
        CurrentScanningProvider = null;
        Channels.Clear();

        // Reset channel number assignment for each scan (thread-safe)
        _currentChannelNumber = AssignedChannelNumber - 1; // -1 because Interlocked.Increment returns incremented value

        // Track channels by name for merging across providers
        ConcurrentDictionary<string, HdHomeRunLineupItem> channelsByName = new(StringComparer.OrdinalIgnoreCase);

        // Collect all items before sorting/favorites processing
        ConcurrentBag<(HdHomeRunLineupItem Item, IProvider Provider)> allItems = [];

        // Separate primary and merge providers
        List<IProvider> primaryProviders = [.. Sources.Where(provider => !(provider.Configuration?.MergeChannels ?? false))];
        List<IProvider> mergeProviders = [.. Sources.Where(provider => provider.Configuration?.MergeChannels ?? false)];

        int totalProviders = Sources.Count;
        int processedProviders = 0;

        try
        {
            // Phase 1: Process primary providers in parallel
            CurrentScanningProvider = "Primary providers (parallel)";
            ParallelOptions parallelOptions = new()
            {
                MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, primaryProviders.Count),
                CancellationToken = token,
            };

            await Parallel.ForEachAsync(primaryProviders, parallelOptions, async (provider, cancellationToken) =>
            {
                (List<HdHomeRunLineupItem> items, Exception? error) = await ProcessProviderAsync(provider, cancellationToken);
                if (error != null)
                {
                    return;
                }

                foreach (HdHomeRunLineupItem item in items)
                {
                    item.Sources.Add(new ChannelSource
                    {
                        ProviderName = provider.Name,
                        OriginalStreamUrl = item.ProviderChannel.OriginalStreamUrl,
                    });

                    allItems.Add((item, provider));
                }

                int completed = Interlocked.Increment(ref processedProviders);
                ScanProgress = (int)((double)completed / totalProviders * 80); // Reserve 20% for sorting/favorites
            });

            // Phase 2: Apply sorting and favorites, then assign channel numbers
            CurrentScanningProvider = "Sorting and organizing channels";
            List<(HdHomeRunLineupItem Item, IProvider Provider)> sortedItems = ApplySortingAndFavorites(allItems);

            // Assign channel numbers in sorted order
            foreach ((HdHomeRunLineupItem item, IProvider provider) in sortedItems)
            {
                token.ThrowIfCancellationRequested();

                // Check max channels limit
                if (MaxChannels > 0 && Channels.Count >= MaxChannels)
                {
                    break;
                }

                // Assign channel number if not using XMLTV numbers or no number assigned
                if (!UseXmlTvChannelNumbers || item.GuideNumber == 0)
                {
                    int newNumber = Interlocked.Increment(ref _currentChannelNumber);
                    item.GuideNumber = newNumber;

                    // Update the stream URL with new channel number
                    if (item.ProviderChannel != null && !string.IsNullOrEmpty(BaseUrl))
                    {
                        item.ProviderChannel.StreamUrl = $"http://{BaseUrl}/auto/v{newNumber}";
                        item.Url = item.ProviderChannel.StreamUrl;
                    }
                }

                // Thread-safe add to both dictionaries
                Channels[item.GuideNumber] = item;
                channelsByName[item.GuideName] = item;
            }

            ScanProgress = 90;

            // Phase 3: Process merge providers sequentially (they depend on primary channels)
            foreach (IProvider provider in mergeProviders)
            {
                token.ThrowIfCancellationRequested();
                CurrentScanningProvider = provider.Name;

                (List<HdHomeRunLineupItem> items, Exception? error) = await ProcessProviderAsync(provider, token);
                if (error != null)
                {
                    continue;
                }

                foreach (HdHomeRunLineupItem item in items)
                {
                    // For merge providers, only add as additional source if channel exists
                    if (channelsByName.TryGetValue(item.GuideName, out HdHomeRunLineupItem? existing))
                    {
                        // Thread-safe add to sources list
                        lock (existing.Sources)
                        {
                            existing.Sources.Add(new ChannelSource
                            {
                                ProviderName = provider.Name,
                                OriginalStreamUrl = item.ProviderChannel.OriginalStreamUrl,
                            });
                        }
                    }
                }

                processedProviders++;
                ScanProgress = 90 + (int)((double)(processedProviders - primaryProviders.Count) / mergeProviders.Count * 10);
            }
        }
        finally
        {
            ScanProgress = 100;
            CurrentScanningProvider = null;
            Scanning = false;
        }
    }

    /// <summary>
    /// Cancels the current scan operation if one is in progress.
    /// </summary>
    public void CancelScan() => ScanCancellationTokenSource?.Cancel();

    /// <summary>
    /// Safely fetches EPG data, returning empty data on failure.
    /// </summary>
    private static async Task<XmlTvData> FetchEpgSafeAsync(IProvider provider)
    {
        try
        {
            return await provider.GetEpgAsync();
        }
        catch
        {
            // EPG is optional
            return new XmlTvData();
        }
    }

    /// <summary>
    /// Applies sorting by SortKey and pins favorites to the top.
    /// </summary>
    private List<(HdHomeRunLineupItem Item, IProvider Provider)> ApplySortingAndFavorites(
        ConcurrentBag<(HdHomeRunLineupItem Item, IProvider Provider)> items)
    {
        List<(HdHomeRunLineupItem Item, IProvider Provider)> itemList = [.. items];

        // Collect all favorites from all providers
        HashSet<string> allFavorites = new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, string> favoriteTagByProvider = [];

        foreach (IProvider provider in Sources)
        {
            if (provider.Configuration?.Favorites?.Count > 0)
            {
                foreach (string fav in provider.Configuration.Favorites)
                {
                    _ = allFavorites.Add(fav);
                }

                if (!string.IsNullOrEmpty(provider.Configuration.FavoriteTag))
                {
                    favoriteTagByProvider[provider.Name] = provider.Configuration.FavoriteTag;
                }
            }
        }

        // Get sort configuration from first provider that has it
        string? sortKey = null;
        bool sortReverse = false;

        foreach (IProvider provider in Sources)
        {
            if (!string.IsNullOrEmpty(provider.Configuration?.SortKey))
            {
                sortKey = provider.Configuration.SortKey;
                sortReverse = provider.Configuration.SortReverse;
                break;
            }
        }

        // Helper to check if an item is a favorite
        bool IsFavorite((HdHomeRunLineupItem Item, IProvider Provider) tuple)
        {
            // Check by name
            if (allFavorites.Contains(tuple.Item.GuideName))
            {
                return true;
            }

            // Check by tag value if FavoriteTag is specified
            return favoriteTagByProvider.TryGetValue(tuple.Provider.Name, out string? favTag) &&
                !string.IsNullOrEmpty(favTag) &&
                tuple.Item.ProviderChannel?.Track?.Tags?.TryGetValue(favTag, out string? tagValue) == true &&
                allFavorites.Contains(tagValue ?? string.Empty);
        }

        // Helper to get sort value
        string GetSortValue((HdHomeRunLineupItem Item, IProvider Provider) tuple)
        {
            if (string.IsNullOrEmpty(sortKey))
            {
                return tuple.Item.GuideName;
            }

            // Try to get the tag value
            if (tuple.Item.ProviderChannel?.Track?.Tags?.TryGetValue(sortKey, out string? value) == true)
            {
                return value ?? tuple.Item.GuideName;
            }

            // Special sort keys
            return sortKey.ToLowerInvariant() switch
            {
                "name" => tuple.Item.GuideName,
                "number" or "channel" => tuple.Item.ProviderChannel?.Number.ToString("D5", CultureInfo.InvariantCulture) ?? "99999",
                "group" or "group-title" => tuple.Item.ProviderChannel?.Track?.Tags?.GetValueOrDefault(Constants.M3UTags.GroupTitle) ?? string.Empty,
                _ => tuple.Item.GuideName,
            };
        }

        // Sort: favorites first, then by sort key
        IOrderedEnumerable<(HdHomeRunLineupItem Item, IProvider Provider)> sorted = itemList.OrderByDescending(IsFavorite); // Favorites first

        if (!string.IsNullOrEmpty(sortKey))
        {
            sorted = sortReverse
                ? sorted.ThenByDescending(GetSortValue)
                : sorted.ThenBy(GetSortValue);
        }
        else
        {
            // Default sort by name
            sorted = sorted.ThenBy(t => t.Item.GuideName);
        }

        return [.. sorted];
    }

    private async Task<(List<HdHomeRunLineupItem> HdHomeRunLineupItems, Exception? Exception)> ProcessProviderAsync(IProvider provider, CancellationToken cancellationToken = default)
    {
        try
        {
            // Fetch playlist and EPG in parallel - they're independent operations
            Task<M3UPlaylist> playlistTask = provider.GetPlaylistAsync();
            Task<XmlTvData> epgTask = FetchEpgSafeAsync(provider);

            // Wait for both to complete
            await Task.WhenAll(playlistTask, epgTask);

            M3UPlaylist playlist = playlistTask.Result;
            XmlTvData? epg = epgTask.Result;

            // Build lookup dictionaries
            Dictionary<string, XmlTvChannel> channelMap = new(StringComparer.Ordinal);
            Dictionary<string, List<XmlTvProgramme>> programmeMap = new(StringComparer.Ordinal);

            if (epg?.Channels != null)
            {
                foreach (XmlTvChannel channel in epg.Channels)
                {
                    if (!string.IsNullOrEmpty(channel.Id))
                    {
                        channelMap[channel.Id] = channel;
                    }
                }
            }

            if (epg?.Programmes != null)
            {
                foreach (XmlTvProgramme program in epg.Programmes)
                {
                    if (string.IsNullOrEmpty(program.Channel))
                    {
                        continue;
                    }

                    if (!programmeMap.TryGetValue(program.Channel, out List<XmlTvProgramme>? list))
                    {
                        list = new(16);
                        programmeMap[program.Channel] = list;
                    }

                    list.Add(program);
                }
            }

            // Pre-size based on expected tracks after filtering (estimate 20% pass filter)
            List<HdHomeRunLineupItem> items = new(Math.Max(playlist.Tracks.Count / 5, 100));

            foreach (M3UTrack track in playlist.Tracks)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!provider.FilterTrack(track))
                {
                    continue;
                }

                ProviderChannel? channel = provider.ParseTrack(track, channelMap);
                if (channel == null)
                {
                    continue;
                }

                // Store original channel number from provider (will be reassigned after sorting)
                int originalNumber = channel.Number;
                if (UseXmlTvChannelNumbers && originalNumber > 0)
                {
                    // Keep the original number for now
                }
                else
                {
                    // Will be assigned after sorting
                    channel.Number = 0;
                }

                // Merge EPG data
                if (!string.IsNullOrEmpty(channel.EpgMatch) && programmeMap.TryGetValue(channel.EpgMatch, out List<XmlTvProgramme>? programmes))
                {
                    channel.EpgProgrammes = programmes;
                }

                // Store original URL
                channel.OriginalStreamUrl = channel.StreamUrl;

                items.Add(new HdHomeRunLineupItem(channel));
            }

            return (items, null);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            return ([], exception);
        }
    }
}