// <copyright file="DiagnosticsController.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Web.Controllers;

using MajorDevs.IPTVProxy;
using MajorDevs.IPTVProxy.Interfaces;
using MajorDevs.IPTVProxy.Models;
using MajorDevs.IPTVProxy.Providers;
using MajorDevs.IPTVProxy.Web.Models.Diagnostics;
using MajorDevs.IPTVProxy.Xtream;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

/// <summary>
/// Diagnostic controller for troubleshooting Xtream and provider issues.
/// </summary>
[ApiController]
[Route("diag")]
public class DiagnosticsController : ControllerBase
{
    private Lineup Lineup { get; init; }

    private IHttpClientFactory HttpClientFactory { get; init; }

    private ILogger<DiagnosticsController> Logger { get; init; }

    public DiagnosticsController(Lineup lineup, IHttpClientFactory httpClientFactory, ILogger<DiagnosticsController> logger)
    {
        Lineup = lineup;
        HttpClientFactory = httpClientFactory;
        Logger = logger;
    }

    /// <summary>
    /// Lists all configured providers.
    /// </summary>
    [HttpGet("providers")]
    public IActionResult GetProviders()
    {
        var providers = Lineup.Sources.Select((source, index) => new
        {
            Index = index,
            source.Name,
            Type = source.GetType().Name,
            source.PlaylistUrl,
            source.EpgUrl,
            MaxStreams = source.Configuration?.MaxStreams ?? 1,
            MergeChannels = source.Configuration?.MergeChannels ?? false,
        }).ToList();

        return Ok(new
        {
            providers.Count,
            Lineup.StreamAllocator.TotalTuners,
            Providers = providers,
        });
    }

    /// <summary>
    /// Gets user info for ALL configured Xtream providers.
    /// </summary>
    [HttpGet("xtream/allusers")]
    public async Task<IActionResult> GetAllXtreamUserInfo()
    {
        List<XtreamProvider> xtreamProviders = [.. Lineup.Sources.OfType<XtreamProvider>()];

        if (xtreamProviders.Count == 0)
        {
            return NotFound("No Xtream providers configured");
        }

        List<object> results = [];

        foreach (XtreamProvider provider in xtreamProviders)
        {
            try
            {
                XtreamUserInfo? userInfo = await provider.Client.GetUserInfoAsync();

                results.Add(new
                {
                    Provider = provider.Name,
                    provider.Configuration?.Server,
                    provider.Configuration?.Username,
                    MaxStreams = provider.Configuration?.MaxStreams ?? 1,
                    Status = userInfo?.UserInfo?.Status ?? "Unknown",
                    userInfo?.UserInfo?.Auth,
                    userInfo?.UserInfo?.ExpDate,
                    ActiveConnections = userInfo?.UserInfo?.ActiveCons,
                    userInfo?.UserInfo?.MaxConnections,
                    userInfo?.UserInfo?.IsTrial,
                    userInfo?.UserInfo?.Message,
                    userInfo?.ServerInfo,
                    Success = userInfo != null,
                });
            }
            catch (Exception exception)
            {
                results.Add(new
                {
                    Provider = provider.Name,
                    provider.Configuration?.Server,
                    provider.Configuration?.Username,
                    Success = false,
                    Error = exception.Message,
                });
            }
        }

        return Ok(new
        {
            TotalProviders = xtreamProviders.Count,
            Providers = results,
        });
    }

    /// <summary>
    /// Tests an Xtream provider by fetching user info.
    /// </summary>
    [HttpGet("xtream/userinfo")]
    public async Task<IActionResult> GetXtreamUserInfo([FromQuery] int providerIndex = 0)
    {
        XtreamProvider? xtreamProvider = GetXtreamProvider(providerIndex);
        if (xtreamProvider == null)
        {
            return NotFound($"No Xtream provider found at index {providerIndex}. Use /diag/xtream/allusers to see all providers.");
        }

        XtreamUserInfo? userInfo = await xtreamProvider.Client.GetUserInfoAsync();

        return Ok(new
        {
            Provider = xtreamProvider.Name,
            xtreamProvider.Configuration?.Server,
            UserInfo = userInfo,
        });
    }

    /// <summary>
    /// Gets live categories from an Xtream provider.
    /// </summary>
    [HttpGet("xtream/categories")]
    public async Task<IActionResult> GetXtreamCategories([FromQuery] int providerIndex = 0)
    {
        XtreamProvider? xtreamProvider = GetXtreamProvider(providerIndex);
        if (xtreamProvider == null)
        {
            return NotFound($"No Xtream provider found at index {providerIndex}");
        }

        List<XtreamCategory> categories = await xtreamProvider.Client.GetLiveCategoriesAsync();

        return Ok(new
        {
            Provider = xtreamProvider.Name,
            categories.Count,
            Categories = categories,
        });
    }

    /// <summary>
    /// Gets live streams from an Xtream provider.
    /// </summary>
    [HttpGet("xtream/streams")]
    public async Task<IActionResult> GetXtreamStreams([FromQuery] int providerIndex = 0, [FromQuery] string? categoryId = null, [FromQuery] int limit = 50)
    {
        XtreamProvider? xtreamProvider = GetXtreamProvider(providerIndex);
        if (xtreamProvider == null)
        {
            return NotFound($"No Xtream provider found at index {providerIndex}");
        }

        List<XtreamLiveStream> streams = await xtreamProvider.Client.GetLiveStreamsAsync(categoryId);

        return Ok(new
        {
            Provider = xtreamProvider.Name,
            TotalCount = streams.Count,
            Showing = Math.Min(limit, streams.Count),
            Streams = streams.Take(limit).Select(stream => new
            {
                stream.StreamId,
                stream.Name,
                stream.CategoryId,
                stream.EpgChannelId,
                stream.StreamIcon,
                stream.Num,
                StreamUrl = xtreamProvider.Client.GetLiveStreamUrl(stream.StreamId),
            }),
        });
    }

    /// <summary>
    /// Tests fetching the playlist from a provider.
    /// </summary>
    [HttpGet("provider/playlist")]
    public async Task<IActionResult> GetProviderPlaylist([FromQuery] int providerIndex = 0, [FromQuery] int limit = 50)
    {
        if (providerIndex >= Lineup.Sources.Count)
        {
            return NotFound($"No provider found at index {providerIndex}");
        }

        IProvider provider = Lineup.Sources[providerIndex];

        try
        {
            Logger.LogInformation("Fetching playlist from provider: {Name}", provider.Name);
            M3UPlaylist playlist = await provider.GetPlaylistAsync();

            return Ok(new
            {
                Provider = provider.Name,
                TotalTracks = playlist.Tracks.Count,
                Showing = Math.Min(limit, playlist.Tracks.Count),
                Tracks = playlist.Tracks.Take(limit).Select(track => new
                {
                    track.Name,
                    track.Uri,
                    track.Tags,
                    track.LineNumber,
                }),
            });
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Error fetching playlist from provider: {Name}", provider.Name);
            return StatusCode(500, new
            {
                Provider = provider.Name,
                Error = exception.Message,
                exception.StackTrace,
            });
        }
    }

    /// <summary>
    /// Tests the M3U URL directly for an Xtream provider.
    /// </summary>
    [HttpGet("xtream/m3u")]
    public async Task<IActionResult> GetXtreamM3u([FromQuery] int providerIndex = 0, [FromQuery] int previewLines = 50)
    {
        XtreamProvider? xtreamProvider = GetXtreamProvider(providerIndex);
        if (xtreamProvider == null)
        {
            return NotFound($"No Xtream provider found at index {providerIndex}");
        }

        string m3uUrl = xtreamProvider.PlaylistUrl;

        try
        {
            HttpClient httpClient = HttpClientFactory.CreateClient(Constants.HttpClients.General);
            Logger.LogInformation("Fetching M3U from: {Url}", m3uUrl);

            string response = await httpClient.GetStringAsync(m3uUrl);
            string[] lines = response.Split('\n');
            int channelCount = lines.Count(l => l.TrimStart().StartsWith(Constants.M3UMarkers.ExtInf, StringComparison.OrdinalIgnoreCase));

            return Ok(new
            {
                Provider = xtreamProvider.Name,
                M3uUrl = m3uUrl,
                TotalLines = lines.Length,
                ChannelCount = channelCount,
                IsEmpty = string.IsNullOrWhiteSpace(response),
                StartsWithExtM3U = response.TrimStart().StartsWith(Constants.M3UMarkers.ExtM3U, StringComparison.OrdinalIgnoreCase),
                PreviewLines = lines.Take(previewLines).ToList(),
                ContentLength = response.Length,
            });
        }
        catch (Exception exception)
        {
            return StatusCode(500, new
            {
                Provider = xtreamProvider.Name,
                M3uUrl = m3uUrl,
                Error = exception.Message,
            });
        }
    }

    /// <summary>
    /// Raw test of Xtream API endpoints.
    /// </summary>
    [HttpGet("xtream/raw")]
    public async Task<IActionResult> GetXtreamRaw([FromQuery] string server, [FromQuery] string username, [FromQuery] string password, [FromQuery] string action = Constants.XtreamActions.GetLiveStreams)
    {
        HttpClient httpClient = HttpClientFactory.CreateClient(Constants.HttpClients.Xtream);

        string baseUrl = server.TrimEnd('/');
        if (!baseUrl.StartsWith(Constants.Schemes.Http, StringComparison.OrdinalIgnoreCase) &&
            !baseUrl.StartsWith(Constants.Schemes.Https, StringComparison.OrdinalIgnoreCase))
        {
            baseUrl = $"{Constants.Schemes.Http}{baseUrl}";
        }

        string url = $"{baseUrl}{Constants.XtreamEndpoints.PlayerApi}?username={username}&password={password}&action={action}";

        try
        {
            Logger.LogInformation("Making raw Xtream request to: {Url}", url);
            string response = await httpClient.GetStringAsync(url);

            // Try to determine if it's valid JSON
            bool isJson = response.TrimStart().StartsWith('[') || response.TrimStart().StartsWith('{');

            return Ok(new
            {
                Url = url,
                IsJson = isJson,
                ContentLength = response.Length,
                Preview = response.Length > 2000 ? response[..2000] + "..." : response,
            });
        }
        catch (Exception exception)
        {
            return StatusCode(500, new
            {
                Url = url,
                Error = exception.Message,
            });
        }
    }

    /// <summary>
    /// Raw test of M3U URL.
    /// </summary>
    [HttpGet("m3u/raw")]
    public async Task<IActionResult> GetM3uRaw([FromQuery] string url, [FromQuery] int previewLines = 100)
    {
        try
        {
            HttpClient httpClient = HttpClientFactory.CreateClient(Constants.HttpClients.General);
            Logger.LogInformation("Fetching M3U from: {Url}", url);

            string response = await httpClient.GetStringAsync(url);
            string[] lines = response.Split('\n');
            int channelCount = lines.Count(l => l.TrimStart().StartsWith(Constants.M3UMarkers.ExtInf, StringComparison.OrdinalIgnoreCase));

            return Ok(new
            {
                Url = url,
                TotalLines = lines.Length,
                ChannelCount = channelCount,
                IsEmpty = string.IsNullOrWhiteSpace(response),
                StartsWithExtM3U = response.TrimStart().StartsWith(Constants.M3UMarkers.ExtM3U, StringComparison.OrdinalIgnoreCase),
                ContentLength = response.Length,
                PreviewLines = lines.Take(previewLines).ToList(),
            });
        }
        catch (Exception exception)
        {
            return StatusCode(500, new
            {
                Url = url,
                Error = exception.Message,
            });
        }
    }

    /// <summary>
    /// Summary of all provider health.
    /// </summary>
    [HttpGet("health")]
    public async Task<IActionResult> GetHealthSummary()
    {
        HttpClient httpClient = HttpClientFactory.CreateClient("General");
        List<object> results = [];

        foreach (IProvider provider in Lineup.Sources)
        {
            Dictionary<string, object> health = new()
            {
                ["Name"] = provider.Name,
                ["Type"] = provider.GetType().Name,
            };

            try
            {
                if (provider is XtreamProvider xtreamProvider)
                {
                    XtreamUserInfo? userInfo = await xtreamProvider.Client.GetUserInfoAsync();
                    health["AccountStatus"] = userInfo?.UserInfo?.Status ?? "Unknown";
                    health["Authenticated"] = userInfo?.UserInfo?.Auth == 1;
                    health["ActiveConnections"] = userInfo?.UserInfo?.ActiveCons ?? "0";
                    health["MaxConnections"] = userInfo?.UserInfo?.MaxConnections ?? "?";
                    health["ExpiryDate"] = userInfo?.UserInfo?.ExpDate ?? "Unknown";
                    health["Healthy"] = userInfo?.UserInfo?.Auth == 1;
                }
                else
                {
                    // For custom providers, just check if playlist URL is accessible
                    HttpResponseMessage response = await httpClient.GetAsync(provider.PlaylistUrl, HttpCompletionOption.ResponseHeadersRead);
                    health["PlaylistAccessible"] = response.IsSuccessStatusCode;
                    health["Healthy"] = response.IsSuccessStatusCode;
                }
            }
            catch (Exception exception)
            {
                health["Healthy"] = false;
                health["Error"] = exception.Message;
            }

            results.Add(health);
        }

        bool allHealthy = results.All(result => ((Dictionary<string, object>)result).TryGetValue("Healthy", out object? healthy) && healthy is true);

        return Ok(new
        {
            OverallHealthy = allHealthy,
            TotalProviders = Lineup.Sources.Count,
            Lineup.StreamAllocator.TotalTuners,
            ActiveStreams = Lineup.StreamAllocator.ActiveStreamCount,
            ChannelsLoaded = Lineup.Channels.Count,
            Providers = results,
        });
    }

    /// <summary>
    /// Runs a diagnostic scan and returns detailed results.
    /// </summary>
    [HttpGet("xtream/testscan")]
    public async Task<IActionResult> TestScan([FromQuery] int providerIndex = 0, [FromQuery] int limit = 20)
    {
        if (providerIndex >= Lineup.Sources.Count)
        {
            return NotFound($"No provider found at index {providerIndex}. Total providers: {Lineup.Sources.Count}");
        }

        IProvider provider = Lineup.Sources[providerIndex];

        try
        {
            Logger.LogInformation("Running test scan for provider: {Name}", provider.Name);

            // Step 1: Get playlist
            M3UPlaylist playlist = await provider.GetPlaylistAsync();
            Logger.LogInformation("Got {Count} tracks from playlist", playlist.Tracks.Count);

            // Step 2: Test filtering
            int filteredCount = 0;
            int passedCount = 0;
            List<object> sampleTracks = [];
            foreach (M3UTrack track in playlist.Tracks.Take(limit * 2))
            {
                bool passed = provider.FilterTrack(track);
                if (passed)
                {
                    passedCount++;
                    if (sampleTracks.Count < limit)
                    {
                        ProviderChannel? channel = provider.ParseTrack(track, null);
                        sampleTracks.Add(new
                        {
                            track.Name,
                            track.Uri,
                            track.Tags,
                            FilterPassed = true,
                            ParsedChannel = channel != null ? new
                            {
                                channel.Name,
                                channel.Number,
                                channel.StreamUrl,
                                channel.HD,
                            }
                            : null,
                        });
                    }
                }
                else
                {
                    filteredCount++;
                }
            }

            return Ok(new
            {
                Provider = provider.Name,
                ProviderType = provider.GetType().Name,
                TotalTracksFromPlaylist = playlist.Tracks.Count,
                SampleSize = Math.Min(limit * 2, playlist.Tracks.Count),
                FilteredOut = filteredCount,
                PassedFilter = passedCount,
                Configuration = new
                {
                    provider.Configuration?.Filter,
                    provider.Configuration?.FilterKey,
                    provider.Configuration?.FilterRaw,
                    provider.Configuration?.IncludeOnly,
                    provider.Configuration?.IncludeOnlyTag,
                },
                SampleTracks = sampleTracks,
            });
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Test scan failed for provider: {Name}", provider.Name);
            return StatusCode(500, new
            {
                Provider = provider.Name,
                Error = exception.Message,
                exception.StackTrace,
                InnerException = exception.InnerException?.Message,
            });
        }
    }

    /// <summary>
    /// Previews how a provider playlist would be filtered with the supplied configuration overrides.
    /// </summary>
    [HttpPost("providers/{providerIndex:int}/filter-preview")]
    public async Task<IActionResult> PreviewFilter([FromRoute] int providerIndex, [FromBody] ChannelFilterPreviewRequest? request = null)
    {
        if (providerIndex < 0 || providerIndex >= Lineup.Sources.Count)
        {
            return NotFound($"No provider found at index {providerIndex}. Total providers: {Lineup.Sources.Count}");
        }

        IProvider provider = Lineup.Sources[providerIndex];
        ProviderConfiguration? configuration = provider.Configuration;
        if (configuration == null)
        {
            return BadRequest("Provider has no configuration");
        }

        int sampleLimit = Math.Clamp(request?.SampleLimit ?? 25, 1, 100);
        int tagSummaryLimit = Math.Clamp(request?.TagSummaryLimit ?? 15, 1, 100);

        try
        {
            ProviderConfiguration playlistConfiguration = CreateUnfilteredConfiguration(configuration);
            ProviderConfiguration effectiveConfiguration = ApplyPreviewOverrides(configuration, request);

            IProvider? playlistProvider = CreatePreviewProvider(provider, playlistConfiguration);
            IProvider? filterProvider = CreatePreviewProvider(provider, effectiveConfiguration);
            if (playlistProvider == null || filterProvider == null)
            {
                return BadRequest($"Provider type '{provider.GetType().Name}' is not supported by the filter preview endpoint.");
            }

            M3UPlaylist playlist = await playlistProvider.GetPlaylistAsync();
            string tagSummaryKey = GetTagSummaryKey(filterProvider, effectiveConfiguration);
            Dictionary<string, int> tagSummaryCounts = new(StringComparer.OrdinalIgnoreCase);
            List<ChannelFilterPreviewChannelSample> sampledPassedChannels = [];
            List<ChannelFilterPreviewChannelSample> sampledExcludedChannels = [];
            int passedTracks = 0;
            int filteredTracks = 0;

            foreach (M3UTrack track in playlist.Tracks)
            {
                string? tagValue = GetTrackTagValue(track, tagSummaryKey);
                if (!string.IsNullOrWhiteSpace(tagValue))
                {
                    tagSummaryCounts[tagValue] = tagSummaryCounts.TryGetValue(tagValue, out int currentCount)
                        ? currentCount + 1
                        : 1;
                }

                bool passed = filterProvider.FilterTrack(track);
                if (passed)
                {
                    passedTracks++;
                    if (sampledPassedChannels.Count < sampleLimit)
                    {
                        sampledPassedChannels.Add(CreateChannelSample(filterProvider, track));
                    }
                }
                else
                {
                    filteredTracks++;
                    if (sampledExcludedChannels.Count < sampleLimit)
                    {
                        sampledExcludedChannels.Add(CreateChannelSample(filterProvider, track));
                    }
                }
            }

            ChannelFilterPreviewResponse response = new()
            {
                Provider = provider.Name,
                ProviderType = provider.GetType().Name,
                TotalTracks = playlist.Tracks.Count,
                PassedTracks = passedTracks,
                FilteredTracks = filteredTracks,
                EffectiveConfiguration = new ChannelFilterPreviewConfiguration
                {
                    Filter = effectiveConfiguration.Filter,
                    FilterKey = effectiveConfiguration.FilterKey,
                    FilterRaw = effectiveConfiguration.FilterRaw,
                    IncludeOnly = [.. effectiveConfiguration.IncludeOnly],
                    IncludeOnlyTag = effectiveConfiguration.IncludeOnlyTag,
                    TagSummaryKey = tagSummaryKey,
                },
                SampledPassedChannels = sampledPassedChannels,
                SampledExcludedChannels = sampledExcludedChannels,
                TagSummary = tagSummaryCounts
                    .OrderByDescending(entry => entry.Value)
                    .ThenBy(entry => entry.Key, StringComparer.OrdinalIgnoreCase)
                    .Take(tagSummaryLimit)
                    .Select(entry => new ChannelFilterPreviewTagSummary
                    {
                        Value = entry.Key,
                        Count = entry.Value,
                    })
                    .ToList(),
            };

            return Ok(response);
        }
        catch (ArgumentException exception)
        {
            Logger.LogWarning(exception, "Filter preview rejected for provider {Name}", provider.Name);
            return BadRequest(new
            {
                Provider = provider.Name,
                Error = exception.Message,
            });
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Filter preview failed for provider {Name}", provider.Name);
            return StatusCode(500, new
            {
                Provider = provider.Name,
                Error = exception.Message,
                InnerException = exception.InnerException?.Message,
            });
        }
    }

    /// <summary>
    /// Raw test of Xtream API for a configured provider (no JSON parsing).
    /// </summary>
    [HttpGet("xtream/rawtest")]
    public async Task<IActionResult> GetXtreamRawTest([FromQuery] int providerIndex = 0, [FromQuery] string action = "get_live_streams")
    {
        XtreamProvider? xtreamProvider = GetXtreamProvider(providerIndex);
        if (xtreamProvider == null)
        {
            return NotFound($"No Xtream provider found at index {providerIndex}");
        }

        ProviderConfiguration? config = xtreamProvider.Configuration;
        if (config == null)
        {
            return BadRequest("Provider has no configuration");
        }

        string baseUrl = config.Server?.TrimEnd('/') ?? string.Empty;
        if (!baseUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !baseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            baseUrl = $"http://{baseUrl}";
        }

        string url = $"{baseUrl}/player_api.php?username={config.Username}&password={config.Password}&action={action}";

        try
        {
            HttpClient httpClient = HttpClientFactory.CreateClient("Xtream");

            Logger.LogInformation("Making raw Xtream request to: {Url}", url);

            HttpResponseMessage response = await httpClient.GetAsync(url);
            string content = await response.Content.ReadAsStringAsync();

            // Try to parse as JSON to check validity
            bool isValidJson = false;
            int itemCount = 0;
            string? parseError = null;

            try
            {
                if (content.TrimStart().StartsWith('['))
                {
                    JsonElement items = JsonSerializer.Deserialize<JsonElement>(content);
                    itemCount = items.GetArrayLength();
                    isValidJson = true;
                }
                else if (content.TrimStart().StartsWith('{'))
                {
                    isValidJson = true;
                    itemCount = 1;
                }
            }
            catch (Exception exception)
            {
                parseError = exception.Message;
            }

            // Try to deserialize as XtreamLiveStream list
            List<XtreamLiveStream>? streams = null;
            string? deserializeError = null;
            try
            {
                streams = JsonSerializer.Deserialize<List<XtreamLiveStream>>(content);
            }
            catch (Exception exception)
            {
                deserializeError = exception.Message;
            }

            return Ok(new
            {
                Provider = xtreamProvider.Name,
                config.Server,
                config.Username,
                Action = action,
                Url = url,
                HttpStatus = (int)response.StatusCode,
                HttpStatusText = response.StatusCode.ToString(),
                ContentLength = content.Length,
                IsValidJson = isValidJson,
                JsonItemCount = itemCount,
                JsonParseError = parseError,
                DeserializedStreamCount = streams?.Count ?? 0,
                DeserializeError = deserializeError,
                FirstStream = streams?.FirstOrDefault(),
                ContentPreview = content.Length > 2000 ? content[..2000] + "..." : content,
            });
        }
        catch (Exception exception)
        {
            return StatusCode(500, new
            {
                Provider = xtreamProvider.Name,
                Url = url,
                Error = exception.Message,
                InnerError = exception.InnerException?.Message,
            });
        }
    }

    /// <summary>
    /// Gets all categories from an Xtream provider with channel counts.
    /// </summary>
    [HttpGet("xtream/categorylist")]
    public async Task<IActionResult> GetXtreamCategoryList([FromQuery] int providerIndex = 0)
    {
        XtreamProvider? xtreamProvider = GetXtreamProvider(providerIndex);
        if (xtreamProvider == null)
        {
            return NotFound($"No Xtream provider found at index {providerIndex}");
        }

        // Get categories
        List<XtreamCategory> categories = await xtreamProvider.Client.GetLiveCategoriesAsync();

        // Get all streams to count per category
        List<XtreamLiveStream> streams = await xtreamProvider.Client.GetLiveStreamsAsync();

        // Count channels per category
        Dictionary<string, int> categoryCounts = streams
            .GroupBy(stream => stream.CategoryId ?? string.Empty)
            .ToDictionary(group => group.Key, group => group.Count());

        return Ok(new
        {
            Provider = xtreamProvider.Name,
            TotalCategories = categories.Count,
            TotalChannels = streams.Count,
            Categories = categories
            .OrderBy(c => c.CategoryName)
            .Select(c => new
            {
                c.CategoryId,
                c.CategoryName,
                ChannelCount = categoryCounts.GetValueOrDefault(c.CategoryId ?? string.Empty, 0),
            })
            .ToList(),
        });
    }

    private static ProviderConfiguration CloneProviderConfiguration(ProviderConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        return configuration with
        {
            Favorites = [.. configuration.Favorites],
            IncludeOnly = [.. configuration.IncludeOnly],
        };
    }

    private static ProviderConfiguration CreateUnfilteredConfiguration(ProviderConfiguration configuration)
    {
        ProviderConfiguration unfilteredConfiguration = CloneProviderConfiguration(configuration);
        unfilteredConfiguration.Filter = string.Empty;
        unfilteredConfiguration.FilterKey = string.Empty;
        unfilteredConfiguration.FilterRaw = false;
        unfilteredConfiguration.IncludeOnly = [];
        unfilteredConfiguration.IncludeOnlyTag = string.Empty;
        return unfilteredConfiguration;
    }

    private static ProviderConfiguration ApplyPreviewOverrides(ProviderConfiguration configuration, ChannelFilterPreviewRequest? request)
    {
        ProviderConfiguration effectiveConfiguration = CloneProviderConfiguration(configuration);
        if (request == null)
        {
            return effectiveConfiguration;
        }

        if (request.Filter != null)
        {
            effectiveConfiguration.Filter = request.Filter.Trim();
        }

        if (request.FilterKey != null)
        {
            effectiveConfiguration.FilterKey = request.FilterKey.Trim();
        }

        if (request.FilterRaw.HasValue)
        {
            effectiveConfiguration.FilterRaw = request.FilterRaw.Value;
        }

        if (request.IncludeOnly != null)
        {
            effectiveConfiguration.IncludeOnly = request.IncludeOnly
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        if (request.IncludeOnlyTag != null)
        {
            effectiveConfiguration.IncludeOnlyTag = request.IncludeOnlyTag.Trim();
        }

        return effectiveConfiguration;
    }

    private IProvider? CreatePreviewProvider(IProvider provider, ProviderConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(configuration);

        HttpClient httpClient = provider switch
        {
            XtreamProvider => HttpClientFactory.CreateClient(Constants.HttpClients.Xtream),
            _ => HttpClientFactory.CreateClient(Constants.HttpClients.General),
        };

        return provider switch
        {
            XtreamProvider => new XtreamProvider(configuration, httpClient),
            CustomProvider => new CustomProvider(configuration, httpClient),
            _ => null,
        };
    }

    private static string GetTagSummaryKey(IProvider provider, ProviderConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(configuration);

        if (configuration.IncludeOnly.Count > 0)
        {
            return string.IsNullOrWhiteSpace(configuration.IncludeOnlyTag)
                ? Constants.M3UTags.GroupTitle
                : configuration.IncludeOnlyTag;
        }

        if (!string.IsNullOrWhiteSpace(configuration.FilterKey))
        {
            return configuration.FilterKey;
        }

        string providerRegexKey = provider.RegexKey();
        return string.IsNullOrWhiteSpace(providerRegexKey)
            ? Constants.M3UTags.GroupTitle
            : providerRegexKey;
    }

    private static string? GetTrackTagValue(M3UTrack track, string tagKey)
    {
        ArgumentNullException.ThrowIfNull(track);

        if (string.IsNullOrWhiteSpace(tagKey))
        {
            return null;
        }

        return track.Tags.TryGetValue(tagKey, out string? value)
            ? value
            : null;
    }

    private static ChannelFilterPreviewChannelSample CreateChannelSample(IProvider provider, M3UTrack track)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(track);

        ProviderChannel? parsedChannel = provider.ParseTrack(track, null);
        return new ChannelFilterPreviewChannelSample
        {
            Name = track.Name,
            StreamUrl = track.Uri?.ToString() ?? string.Empty,
            Tags = new Dictionary<string, string>(track.Tags, StringComparer.OrdinalIgnoreCase),
            ParsedName = parsedChannel?.Name,
            ParsedNumber = parsedChannel?.Number,
        };
    }

    private XtreamProvider? GetXtreamProvider(int index)
    {
        List<XtreamProvider> xtreamProviders = [.. Lineup.Sources.OfType<XtreamProvider>()];
        return index < xtreamProviders.Count ? xtreamProviders[index] : null;
    }
}
