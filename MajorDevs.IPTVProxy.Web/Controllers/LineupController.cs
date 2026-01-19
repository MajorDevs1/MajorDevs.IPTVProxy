// <copyright file="LineupController.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Web.Controllers;

using MajorDevs.IPTVProxy;
using MajorDevs.IPTVProxy.Interfaces;
using MajorDevs.IPTVProxy.Models;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Text;

/// <summary>
/// Controller for managing the channel lineup, scanning, and playlist generation.
/// </summary>
[ApiController]
[Route("lineup")]
[Tags("Lineup")]
public class LineupController : ControllerBase
{
    public LineupController(Lineup lineup, IHttpClientFactory httpClientFactory, ILogger<LineupController> logger)
    {
        Lineup = lineup;
        HttpClientFactory = httpClientFactory;
        Logger = logger;
    }

    private Lineup Lineup { get; }

    private IHttpClientFactory HttpClientFactory { get; }

    private ILogger<LineupController> Logger { get; }

    /// <summary>
    /// Gets the current lineup scan status.
    /// </summary>
    /// <returns>Scan status including progress and found channels.</returns>
    [HttpGet("status.json")]
    [HttpGet("/lineup_status.json")]
    [Produces(Constants.ContentTypes.Json)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetStatus() => Ok(Lineup.GetStatus());

    /// <summary>
    /// Controls lineup scanning operations.
    /// </summary>
    /// <param name="scan">The scan command: "start" to begin scanning or "abort" to cancel.</param>
    /// <returns>Status message indicating the action taken.</returns>
    [HttpPost("post")]
    [HttpGet("post")]
    [HttpPost("/lineup.post")]
    [HttpGet("/lineup.post")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult PostScan([FromQuery] string scan) => scan switch
    {
        "start" => Ok(RunLineupScan()),
        "abort" => Ok(AbortLineupScan()),
        _ => BadRequest($"{scan} is not a valid scan command"),
    };

    /// <summary>
    /// Gets the channel lineup in JSON format (HDHomeRun compatible).
    /// </summary>
    /// <returns>List of channels with URLs and metadata.</returns>
    [HttpGet("json")]
    [HttpGet("/lineup.json")]
    [Produces(Constants.ContentTypes.Json)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ResponseCache(Duration = 30, VaryByQueryKeys = ["*"])]
    public IActionResult GetLineupJson()
    {
        List<HdHomeRunLineupItem> channels = [.. Lineup.Channels.Values.OrderBy(c => c.GuideNumber)];
        Logger.LogDebug("Returning {Count} channels", channels.Count);
        return Ok(channels);
    }

    /// <summary>
    /// Gets the channel lineup in XML format.
    /// </summary>
    /// <returns>XML document containing the channel lineup.</returns>
    [HttpGet("xml")]
    [HttpGet("/lineup.xml")]
    [Produces(Constants.ContentTypes.Xml)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ResponseCache(Duration = 30, VaryByQueryKeys = ["*"])]
    public IActionResult GetLineupXml()
    {
        List<HdHomeRunLineupItem> channels = [.. Lineup.Channels.Values.OrderBy(c => c.GuideNumber)];
        return Ok(new LineupXmlContainer { Programs = channels });
    }

    /// <summary>
    /// Gets the channel lineup as an M3U playlist.
    /// </summary>
    /// <param name="useProxy">Whether to use proxy URLs (true) or original stream URLs (false).</param>
    /// <returns>M3U playlist file.</returns>
    [HttpGet("m3u")]
    [HttpGet("/lineup.m3u")]
    [Produces(Constants.ContentTypes.M3U)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetLineupM3u([FromQuery] bool useProxy = true)
    {
        StringBuilder stringBuilder = new();
        _ = stringBuilder.AppendLine(Constants.M3UMarkers.ExtM3U);

        foreach (HdHomeRunLineupItem channel in Lineup.Channels.Values.OrderBy(c => c.GuideNumber))
        {
            // Get the stream URL - either proxy or original
            string streamUrl = useProxy
                ? channel.Url
                : (channel.ProviderChannel?.OriginalStreamUrl ?? channel.Url);

            // Build EXTINF line
            string logo = channel.ProviderChannel?.Logo ?? string.Empty;
            string groupTitle = channel.ProviderChannel?.Track?.Tags?.GetValueOrDefault(Constants.M3UTags.GroupTitle) ?? string.Empty;
            string tvgId = channel.ProviderChannel?.EpgMatch ?? string.Empty;

            _ = stringBuilder.AppendLine(CultureInfo.InvariantCulture, $"{Constants.M3UMarkers.ExtInf}-1 {Constants.M3UTags.TvgId}=\"{tvgId}\" {Constants.M3UTags.TvgName}=\"{channel.GuideName}\" {Constants.M3UTags.TvgLogo}=\"{logo}\" {Constants.M3UTags.TvgChno}=\"{channel.GuideNumber}\" {Constants.M3UTags.GroupTitle}=\"{groupTitle}\",{channel.GuideName}")
            .AppendLine(streamUrl);
        }

        return Content(stringBuilder.ToString(), Constants.ContentTypes.M3U);
    }

    /// <summary>
    /// Gets the channel lineup as an M3U8 playlist (alias for M3U).
    /// </summary>
    /// <param name="useProxy">Whether to use proxy URLs (true) or original stream URLs (false).</param>
    /// <returns>M3U8 playlist file.</returns>
    [HttpGet("m3u8")]
    [HttpGet("/lineup.m3u8")]
    [Produces(Constants.ContentTypes.M3U8)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetLineupM3u8([FromQuery] bool useProxy = true) => GetLineupM3u(useProxy);

    /// <summary>
    /// Gets debug information about the lineup configuration and state.
    /// </summary>
    /// <returns>Debug information including sources, channels, and tuner status.</returns>
    [HttpGet("/debug.json")]
    [Produces(Constants.ContentTypes.Json)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetDebugJson() => Ok(new
    {
        Lineup.Scanning,
        Lineup.ScanProgress,
        Lineup.CurrentScanningProvider,
        Lineup.FoundChannels,
        Lineup.FfmpegEnabled,
        Lineup.AssignedChannelNumber,
        Lineup.UseXmlTvChannelNumbers,
        Lineup.BaseUrl,
        SourceCount = Lineup.Sources.Count,
        Sources = Lineup.Sources.Select(source => new { source.Name, Type = source.GetType().Name }),
        ChannelCount = Lineup.Channels.Count,
        TunerStatus = Lineup.StreamAllocator.GetStatus(),
    });

    /// <summary>
    /// Gets the raw M3U playlist directly from a provider.
    /// </summary>
    /// <param name="providerIndex">Zero-based index of the provider.</param>
    /// <returns>Raw M3U content from the provider.</returns>
    [HttpGet("raw.m3u")]
    [HttpGet("/raw.m3u")]
    [Produces(Constants.ContentTypes.M3U)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRawM3u([FromQuery] int providerIndex = 0)
    {
        if (providerIndex >= Lineup.Sources.Count)
        {
            return NotFound($"No provider found at index {providerIndex}");
        }

        IProvider provider = Lineup.Sources[providerIndex];
        string m3uUrl = provider.PlaylistUrl;

        if (string.IsNullOrEmpty(m3uUrl))
        {
            return BadRequest("Provider does not have a playlist URL");
        }

        try
        {
            HttpClient client = HttpClientFactory.CreateClient(Constants.HttpClients.General);
            string content = await client.GetStringAsync(m3uUrl);
            return Content(content, Constants.ContentTypes.M3U);
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Failed to fetch raw M3U from provider {Name}", provider.Name);
            return StatusCode(500, $"Failed to fetch M3U: {exception.Message}");
        }
    }

    /// <summary>
    /// Gets the raw M3U8 playlist directly from a provider (alias for raw.m3u).
    /// </summary>
    /// <param name="providerIndex">Zero-based index of the provider.</param>
    /// <returns>Raw M3U content from the provider.</returns>
    [HttpGet("raw.m3u8")]
    [HttpGet("/raw.m3u8")]
    [Produces(Constants.ContentTypes.M3U8)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetRawM3u8([FromQuery] int providerIndex = 0) => GetRawM3u(providerIndex);

    /// <summary>
    /// Gets a proxied M3U playlist with stream URLs rewritten to use the proxy.
    /// </summary>
    /// <param name="providerIndex">Zero-based index of the provider.</param>
    /// <param name="rewriteUrls">Whether to rewrite stream URLs to use the proxy.</param>
    /// <returns>M3U playlist with optionally rewritten URLs.</returns>
    [HttpGet("proxy.m3u")]
    [HttpGet("/proxy.m3u")]
    [Produces(Constants.ContentTypes.M3U)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProxiedM3u([FromQuery] int providerIndex = 0, [FromQuery] bool rewriteUrls = true)
    {
        if (providerIndex >= Lineup.Sources.Count)
        {
            return NotFound($"No provider found at index {providerIndex}");
        }

        IProvider provider = Lineup.Sources[providerIndex];
        string m3uUrl = provider.PlaylistUrl;

        if (string.IsNullOrEmpty(m3uUrl))
        {
            return BadRequest("Provider does not have a playlist URL");
        }

        try
        {
            HttpClient client = HttpClientFactory.CreateClient(Constants.HttpClients.General);
            string content = await client.GetStringAsync(m3uUrl);

            if (rewriteUrls)
            {
                content = RewriteM3uUrls(content, providerIndex);
            }

            return Content(content, Constants.ContentTypes.M3U);
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Failed to fetch M3U from provider {Name}", provider.Name);
            return StatusCode(500, $"Failed to fetch M3U: {exception.Message}");
        }
    }

    private string RewriteM3uUrls(string m3uContent, int providerIndex)
    {
        StringBuilder stringBuilder = new();
        string[] lines = m3uContent.Split('\n');

        string baseUrl = $"{Constants.Schemes.Http}{Lineup.BaseUrl}";

        foreach (string line in lines)
        {
            string trimmedLine = line.Trim();

            // If it's a URL line (not a comment/tag)
            if (!string.IsNullOrEmpty(trimmedLine) &&
                !trimmedLine.StartsWith('#') &&
                (trimmedLine.StartsWith(Constants.Schemes.Http, StringComparison.OrdinalIgnoreCase) ||
                 trimmedLine.StartsWith(Constants.Schemes.Https, StringComparison.OrdinalIgnoreCase)))
            {
                // Rewrite to our proxy endpoint
                string encodedUrl = Uri.EscapeDataString(trimmedLine);
                _ = stringBuilder.AppendLine(CultureInfo.InvariantCulture, $"{baseUrl}/stream/proxy?url={encodedUrl}&provider={providerIndex}");
            }
            else
            {
                _ = stringBuilder.AppendLine(line);
            }
        }

        return stringBuilder.ToString();
    }

    private string AbortLineupScan()
    {
        Logger.LogInformation("Aborting lineup scan");
        Lineup.CancelScan();
        return "Scan aborted";
    }

    private string RunLineupScan()
    {
        Logger.LogInformation("Starting lineup scan with {Count} sources", Lineup.Sources.Count);
        _ = Task.Run(async () =>
        {
            try
            {
                await Lineup.ScanAsync();
                Logger.LogInformation("Scan completed. Found {Count} channels", Lineup.Channels.Count);
            }
            catch (OperationCanceledException)
            {
                Logger.LogInformation("Scan was cancelled");
            }
            catch (Exception exception)
            {
                Logger.LogError(exception, "Scan failed");
            }
        });
        return "Scan started";
    }
}