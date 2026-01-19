// <copyright file="XtreamClient.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Xtream;

using Microsoft.Extensions.Logging;
using System.Net.Http.Json;

/// <summary>
/// Client for interacting with the Xtream Codes API.
/// Uses pooled HTTP connections for efficiency.
/// </summary>
public class XtreamClient
{
    /// <summary>
    /// Initializes a new instance of the <see cref="XtreamClient"/> class.
    /// Creates a new XtreamClient using a provided HttpClient (for DI/pooling).
    /// </summary>
    public XtreamClient(HttpClient httpClient, string server, string username, string password, ILogger<XtreamClient>? logger = null)
    {
        HttpClient = httpClient;
        Logger = logger;
        Username = username;
        Password = password;

        // Normalize server URL
        string baseUrl = server.TrimEnd('/');
        if (!baseUrl.StartsWith(Constants.Schemes.Http, StringComparison.OrdinalIgnoreCase) &&
            !baseUrl.StartsWith(Constants.Schemes.Https, StringComparison.OrdinalIgnoreCase))
        {
            baseUrl = $"{Constants.Schemes.Http}{baseUrl}";
        }

        BaseUrl = baseUrl;
    }

    /// <summary>
    /// Gets the base URL for the Xtream server.
    /// </summary>
    public string BaseUrl { get; init; }

    /// <summary>
    /// Gets the username for authentication.
    /// </summary>
    public string Username { get; init; }

    /// <summary>
    /// Gets the password for authentication.
    /// </summary>
    public string Password { get; init; }

    /// <summary>
    /// Authenticates and gets user/server info.
    /// </summary>
    public async Task<XtreamUserInfo?> GetUserInfoAsync(CancellationToken cancellationToken = default)
    {
        string url = BuildApiUrl();
        Logger?.LogDebug("Getting user info from {Url}", url);

        try
        {
            return await HttpClient.GetFromJsonAsync<XtreamUserInfo>(url, cancellationToken);
        }
        catch (Exception exception)
        {
            Logger?.LogError(exception, "Failed to get user info");
            return null;
        }
    }

    /// <summary>
    /// Gets all live stream categories.
    /// </summary>
    public async Task<List<XtreamCategory>> GetLiveCategoriesAsync(CancellationToken cancellationToken = default)
    {
        string url = BuildApiUrl(Constants.XtreamActions.GetLiveCategories);
        Logger?.LogDebug("Getting live categories from {Url}", url);

        try
        {
            return await HttpClient.GetFromJsonAsync<List<XtreamCategory>>(url, cancellationToken) ?? [];
        }
        catch (Exception exception)
        {
            Logger?.LogError(exception, "Failed to get live categories");
            return [];
        }
    }

    /// <summary>
    /// Gets all live streams, optionally filtered by category.
    /// </summary>
    public async Task<List<XtreamLiveStream>> GetLiveStreamsAsync(string? categoryId = null, CancellationToken cancellationToken = default)
    {
        string url = BuildApiUrl(Constants.XtreamActions.GetLiveStreams, categoryId);
        Logger?.LogDebug("Getting live streams from {Url}", url);

        try
        {
            return await HttpClient.GetFromJsonAsync<List<XtreamLiveStream>>(url, cancellationToken) ?? [];
        }
        catch (Exception exception)
        {
            Logger?.LogError(exception, "Failed to get live streams");
            return [];
        }
    }

    /// <summary>
    /// Gets all VOD categories.
    /// </summary>
    public async Task<List<XtreamCategory>> GetVodCategoriesAsync(CancellationToken cancellationToken = default)
    {
        string url = BuildApiUrl(Constants.XtreamActions.GetVodCategories);
        Logger?.LogDebug("Getting VOD categories from {Url}", url);

        try
        {
            return await HttpClient.GetFromJsonAsync<List<XtreamCategory>>(url, cancellationToken) ?? [];
        }
        catch (Exception exception)
        {
            Logger?.LogError(exception, "Failed to get VOD categories");
            return [];
        }
    }

    /// <summary>
    /// Gets all VOD streams, optionally filtered by category.
    /// </summary>
    public async Task<List<XtreamVodStream>> GetVodStreamsAsync(string? categoryId = null, CancellationToken cancellationToken = default)
    {
        string url = BuildApiUrl(Constants.XtreamActions.GetVodStreams, categoryId);
        Logger?.LogDebug("Getting VOD streams from {Url}", url);

        try
        {
            return await HttpClient.GetFromJsonAsync<List<XtreamVodStream>>(url, cancellationToken) ?? [];
        }
        catch (Exception exception)
        {
            Logger?.LogError(exception, "Failed to get VOD streams");
            return [];
        }
    }

    /// <summary>
    /// Gets all series categories.
    /// </summary>
    public async Task<List<XtreamCategory>> GetSeriesCategoriesAsync(CancellationToken cancellationToken = default)
    {
        string url = BuildApiUrl(Constants.XtreamActions.GetSeriesCategories);
        Logger?.LogDebug("Getting series categories from {Url}", url);

        try
        {
            return await HttpClient.GetFromJsonAsync<List<XtreamCategory>>(url, cancellationToken) ?? [];
        }
        catch (Exception exception)
        {
            Logger?.LogError(exception, "Failed to get series categories");
            return [];
        }
    }

    /// <summary>
    /// Gets all series, optionally filtered by category.
    /// </summary>
    public async Task<List<XtreamSeries>> GetSeriesAsync(string? categoryId = null, CancellationToken cancellationToken = default)
    {
        string url = BuildApiUrl(Constants.XtreamActions.GetSeries, categoryId);
        Logger?.LogDebug("Getting series from {Url}", url);

        try
        {
            return await HttpClient.GetFromJsonAsync<List<XtreamSeries>>(url, cancellationToken) ?? [];
        }
        catch (Exception exception)
        {
            Logger?.LogError(exception, "Failed to get series");
            return [];
        }
    }

    /// <summary>
    /// Builds the URL for a live stream.
    /// </summary>
    public string GetLiveStreamUrl(int streamId, string extension = Constants.StreamFormats.Ts) =>
        $"{BaseUrl}{Constants.XtreamEndpoints.Live}/{Username}/{Password}/{streamId}.{extension}";

    /// <summary>
    /// Builds the URL for a VOD stream.
    /// </summary>
    public string GetVodStreamUrl(int streamId, string extension = Constants.StreamFormats.Mp4) =>
        $"{BaseUrl}{Constants.XtreamEndpoints.Movie}/{Username}/{Password}/{streamId}.{extension}";

    /// <summary>
    /// Gets the M3U playlist URL.
    /// </summary>
    public string GetM3uUrl(string type = "m3u_plus", string output = Constants.StreamFormats.Ts) =>
        $"{BaseUrl}{Constants.XtreamEndpoints.GetPlaylist}?username={Username}&password={Password}&type={type}&output={output}";

    /// <summary>
    /// Gets the XMLTV EPG URL.
    /// </summary>
    public string GetXmltvUrl() =>
        $"{BaseUrl}{Constants.XtreamEndpoints.Xmltv}?username={Username}&password={Password}";

    private HttpClient HttpClient { get; init; }

    private ILogger<XtreamClient>? Logger { get; init; }

    private string BuildApiUrl(string? action = null, string? categoryId = null)
    {
        string url = $"{BaseUrl}{Constants.XtreamEndpoints.PlayerApi}?username={Username}&password={Password}";

        if (!string.IsNullOrEmpty(action))
        {
            url += $"&action={action}";
        }

        if (!string.IsNullOrEmpty(categoryId))
        {
            url += $"&category_id={categoryId}";
        }

        return url;
    }
}