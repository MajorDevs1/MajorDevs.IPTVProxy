// <copyright file="SsdpBroadcastService.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.SSDP;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public class SsdpBroadcastService : BackgroundService
{
    private ILogger<SsdpBroadcastService> Logger { get; init; }

    private string DeviceName { get; init; }

    private string DeviceUuid { get; init; }

    private string Location { get; init; }

    private bool Enabled { get; init; }

    private int BroadcastIntervalSeconds { get; init; }

    private IPEndPoint MulticastEndpoint { get; init; }

    private UdpClient? UdpClient { get; set; }

    private byte[]? NotifyMessageBytes { get; set; }

    public SsdpBroadcastService(
        ILogger<SsdpBroadcastService> logger,
        IConfiguration config)
    {
        Logger = logger;
        DeviceName = config["Discovery:Device-Friendly-Name"] ?? config["DiscoveryData:FriendlyName"] ?? "telly";
        DeviceUuid = config["Discovery:Device-UUID"] ?? config["DiscoveryData:DeviceID"] ?? "12345678";
        Location = $"http://{config["Web:Base-Address"] ?? "localhost:6077"}/device.xml";
        MulticastEndpoint = new(IPAddress.Parse("239.255.255.250"), 1900);
        string? intervalValue = config["Discovery:SSDP-Interval"];
        BroadcastIntervalSeconds = int.TryParse(intervalValue, out int interval) ? interval : 30;

        string? ssdpValue = config["Discovery:SSDP"];
        Enabled = string.IsNullOrEmpty(ssdpValue) || (bool.TryParse(ssdpValue, out bool enabled) && enabled);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        // Send byebye message before stopping
        if (UdpClient != null && NotifyMessageBytes != null)
        {
            try
            {
                byte[] byebyeBytes = Encoding.UTF8.GetBytes(BuildByeByeMessage());
                _ = await UdpClient.SendAsync(byebyeBytes, byebyeBytes.Length, MulticastEndpoint);
                Logger.LogDebug("SSDP byebye sent");
            }
            catch
            {
                // Ignore errors during shutdown
            }
        }

        await base.StopAsync(cancellationToken);
    }

    public override void Dispose()
    {
        UdpClient?.Close();
        UdpClient?.Dispose();
        base.Dispose();
        GC.SuppressFinalize(this);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!Enabled)
        {
            Logger.LogInformation("SSDP broadcaster is disabled");
            return;
        }

        // Yield to allow the rest of the app to start
        await Task.Yield();

        Logger.LogInformation("Starting SSDP broadcaster (interval: {Interval}s)", BroadcastIntervalSeconds);

        // Pre-build the message bytes once
        NotifyMessageBytes = Encoding.UTF8.GetBytes(BuildNotifyMessage());

        try
        {
            UdpClient = new UdpClient
            {
                ExclusiveAddressUse = false,
            };
            UdpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            UdpClient.JoinMulticastGroup(MulticastEndpoint.Address);
            Logger.LogDebug("Joined SSDP multicast group");
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Failed to initialize SSDP multicast. SSDP broadcasting disabled");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _ = await UdpClient.SendAsync(NotifyMessageBytes, NotifyMessageBytes.Length, MulticastEndpoint);
                Logger.LogDebug("SSDP NOTIFY sent for {DeviceName}", DeviceName);
            }
            catch (ObjectDisposedException)
            {
                // Socket was disposed during shutdown
                break;
            }
            catch (Exception exception)
            {
                Logger.LogWarning(exception, "Error sending SSDP NOTIFY");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(BroadcastIntervalSeconds), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        Logger.LogInformation("SSDP broadcaster stopped");
    }

    private string BuildNotifyMessage() =>
$@"NOTIFY * HTTP/1.1
HOST: 239.255.255.250:1900
CACHE-CONTROL: max-age=1800
LOCATION: {Location}
NT: upnp:rootdevice
NTS: ssdp:alive
SERVER: Custom/1.0 UPnP/1.0 IPTVProxy/1.0
USN: uuid:{DeviceUuid}::upnp:rootdevice

";

    private string BuildByeByeMessage() =>
$@"NOTIFY * HTTP/1.1
HOST: 239.255.255.250:1900
NT: upnp:rootdevice
NTS: ssdp:byebye
USN: uuid:{DeviceUuid}::upnp:rootdevice

";
}