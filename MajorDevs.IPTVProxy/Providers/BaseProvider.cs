// <copyright file="BaseProvider.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Providers;

using MajorDevs.IPTVProxy.Interfaces;
using MajorDevs.IPTVProxy.M3U;
using MajorDevs.IPTVProxy.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Serialization;

public abstract class BaseProvider : IProvider
{
    // Static cached serializer - thread-safe and reusable
    private static readonly XmlSerializer XmlTvSerializer = new(typeof(XmlTvData));

    // Cache directory for playlist/EPG files
    private static readonly string CacheDirectory = Path.Combine(AppContext.BaseDirectory, "cache");

    // Cache duration (1 hour default)
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);

    // Compiled regex for filter - cached per provider instance
    private Regex? CachedFilterRegex { get; set; }

    protected BaseProvider(ProviderConfiguration config, HttpClient httpClient)
    {
        Config = config;
        HttpClient = httpClient;
    }

    public abstract string Name { get; }

    public abstract string PlaylistUrl { get; }

    public abstract string EpgUrl { get; }

    public ProviderConfiguration Configuration => Config;

    public virtual string RegexKey() => Config.RegexKey;

    protected ProviderConfiguration Config { get; }

    protected HttpClient HttpClient { get; }

    /// <summary>
    /// Clears the cache for this provider.
    /// </summary>
    public static void ClearCache()
    {
        try
        {
            if (Directory.Exists(CacheDirectory))
            {
                Directory.Delete(CacheDirectory, recursive: true);
            }
        }
        catch
        {
            // Ignore cleanup failures
        }
    }

    public abstract ProviderChannel? ParseTrack(M3UTrack track, Dictionary<string, XmlTvChannel>? channelMap);

    public virtual XmlTvProgramme ProcessProgramme(XmlTvProgramme programme) => programme;

    public async Task<M3UPlaylist> GetPlaylistAsync()
    {
        string content;

        // Try to use cache if enabled
        if (Config.CacheFiles)
        {
            string? cached = await GetCachedContentAsync(PlaylistUrl, "m3u");
            if (cached != null)
            {
                Debug.WriteLine($"Using cached playlist for {Name}");
                string[] cachedLines = cached.Split('\n');
                return M3UParser.Parse(cachedLines);
            }
        }

        using HttpResponseMessage response = await HttpClient.GetAsync(PlaylistUrl, HttpCompletionOption.ResponseHeadersRead);
        _ = response.EnsureSuccessStatusCode();

        Stream stream = await response.Content.ReadAsStreamAsync();

        if (PlaylistUrl.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) || response.Content.Headers.ContentEncoding.Contains("gzip"))
        {
            stream = new GZipStream(stream, CompressionMode.Decompress);
        }

        using StreamReader reader = new(stream, Encoding.UTF8);
        content = await reader.ReadToEndAsync();

        // Save to cache if enabled
        if (Config.CacheFiles)
        {
            await SaveToCacheAsync(PlaylistUrl, content, "m3u");
        }

        string[] playListLines = content.Split('\n');
        return M3UParser.Parse(playListLines);
    }

    public async Task<XmlTvData> GetEpgAsync()
    {
        // Try to use cache if enabled
        if (Config.CacheFiles)
        {
            string? cached = await GetCachedContentAsync(EpgUrl, "xml");
            if (cached != null)
            {
                Debug.WriteLine($"Using cached EPG for {Name}");
                using StringReader stringReader = new(cached);
                using XmlReader xmlReader = XmlReader.Create(stringReader);
                return ((XmlTvData?)XmlTvSerializer.Deserialize(xmlReader)) ?? new();
            }
        }

        using HttpResponseMessage response = await HttpClient.GetAsync(EpgUrl, HttpCompletionOption.ResponseHeadersRead);
        _ = response.EnsureSuccessStatusCode();

        Stream stream = await response.Content.ReadAsStreamAsync();

        // Check for gzip compression
        if (EpgUrl.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) ||
            response.Content.Headers.ContentEncoding.Contains("gzip"))
        {
            stream = new GZipStream(stream, CompressionMode.Decompress);
        }

        // Read content for caching
        if (Config.CacheFiles)
        {
            using StreamReader reader = new(stream, Encoding.UTF8);
            string content = await reader.ReadToEndAsync();
            await SaveToCacheAsync(EpgUrl, content, "xml");

            using StringReader stringReader = new(content);
            using XmlReader xmlReader = XmlReader.Create(stringReader);
            return ((XmlTvData?)XmlTvSerializer.Deserialize(xmlReader)) ?? new();
        }

        using XmlReader xmlReader2 = XmlReader.Create(stream);
        return ((XmlTvData?)XmlTvSerializer.Deserialize(xmlReader2)) ?? new();
    }

    public bool FilterTrack(M3UTrack track)
    {
        if (string.IsNullOrEmpty(Config.Filter) && (Config.IncludeOnly == null || Config.IncludeOnly.Count == 0))
        {
            return true;
        }

        if (Config.IncludeOnly?.Count > 0 && track.Tags.TryGetValue(Config.IncludeOnlyTag, out string? tagValue))
        {
            return Config.IncludeOnly.Contains(tagValue);
        }

        // Use cached regex or compile once
        if (CachedFilterRegex == null && !string.IsNullOrEmpty(Config.Filter))
        {
            try
            {
                CachedFilterRegex = new Regex(Config.Filter, RegexOptions.IgnoreCase | RegexOptions.Compiled);
            }
            catch (ArgumentException exception)
            {
                Debug.WriteLine($"Invalid regex pattern '{Config.Filter}': {exception.Message}");
                return false;
            }
        }

        if (CachedFilterRegex == null)
        {
            return true;
        }

        if (Config.FilterRaw)
        {
            return CachedFilterRegex.IsMatch(track.Raw);
        }

        string filterKey = !string.IsNullOrEmpty(Config.FilterKey) ? Config.FilterKey : Config.RegexKey;
        if (!track.Tags.TryGetValue(filterKey, out string? value) || string.IsNullOrEmpty(value))
        {
            // Silently skip tracks without the filter key - this is normal for large playlists
            return false;
        }

        return CachedFilterRegex.IsMatch(value);
    }

    /// <summary>
    /// Gets cached content if it exists and is not expired.
    /// </summary>
    private static async Task<string?> GetCachedContentAsync(string url, string extension)
    {
        try
        {
            string cacheFile = GetCacheFilePath(url, extension);

            if (!File.Exists(cacheFile))
            {
                return null;
            }

            FileInfo fileInfo = new(cacheFile);
            if (DateTime.UtcNow - fileInfo.LastWriteTimeUtc > CacheDuration)
            {
                // Cache expired
                return null;
            }

            return await File.ReadAllTextAsync(cacheFile);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Saves content to the cache.
    /// </summary>
    private static async Task SaveToCacheAsync(string url, string content, string extension)
    {
        try
        {
            _ = Directory.CreateDirectory(CacheDirectory);
            string cacheFile = GetCacheFilePath(url, extension);
            await File.WriteAllTextAsync(cacheFile, content);
        }
        catch
        {
            // Ignore cache write failures
        }
    }

    /// <summary>
    /// Gets the cache file path for a URL.
    /// </summary>
    private static string GetCacheFilePath(string url, string extension)
    {
        // Create a hash of the URL for the filename
        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(url));
        string hash = Convert.ToHexString(hashBytes)[..16]; // First 16 chars of hash
        return Path.Combine(CacheDirectory, $"{hash}.{extension}");
    }
}