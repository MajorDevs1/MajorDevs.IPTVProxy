// <copyright file="ChannelScanStartupService.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Web;

using MajorDevs.IPTVProxy.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

/// <summary>
/// Background service that scans for channels on application startup.
/// </summary>
public class ChannelScanStartupService : BackgroundService
{
    private Lineup Lineup { get; init; }

    private ILogger<ChannelScanStartupService> Logger { get; init; }

    private bool AutoScanEnabled { get; init; }

    private int ScanDelaySeconds { get; init; }

    public ChannelScanStartupService(Lineup lineup, ILogger<ChannelScanStartupService> logger, bool autoScanEnabled = true, int scanDelaySeconds = 2)
    {
        Lineup = lineup;
        Logger = logger;
        AutoScanEnabled = autoScanEnabled;
        ScanDelaySeconds = scanDelaySeconds;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!AutoScanEnabled)
        {
            Logger.LogInformation("Auto-scan on startup is disabled");
            return;
        }

        if (Lineup.Sources.Count == 0)
        {
            Logger.LogWarning("No sources configured, skipping auto-scan");
            return;
        }

        // Wait a bit for the application to fully start
        Logger.LogInformation("Auto-scan will start in {Delay} seconds...", ScanDelaySeconds);
        await Task.Delay(TimeSpan.FromSeconds(ScanDelaySeconds), stoppingToken);

        if (stoppingToken.IsCancellationRequested)
        {
            return;
        }

        Logger.LogInformation("Starting auto-scan for {Count} source(s)...", Lineup.Sources.Count);

        try
        {
            await Lineup.ScanAsync(stoppingToken);
            Logger.LogInformation("Auto-scan completed. Found {Count} channels", Lineup.Channels.Count);
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Auto-scan failed");
        }
    }
}