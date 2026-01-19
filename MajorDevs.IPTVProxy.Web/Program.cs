// <copyright file="Program.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Web;

using MajorDevs.IPTVProxy;
using MajorDevs.IPTVProxy.FFmpeg;
using MajorDevs.IPTVProxy.Interfaces;
using MajorDevs.IPTVProxy.Models;
using MajorDevs.IPTVProxy.Providers;
using MajorDevs.IPTVProxy.SSDP;
using MajorDevs.IPTVProxy.Streaming;
using Microsoft.Extensions.FileProviders;
using System.Net;

public class Program
{
    private const string UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36";

    public static void Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        // Enable running as a Windows Service or Linux systemd service
        _ = builder.Host.UseWindowsService();
        _ = builder.Host.UseSystemd();

        // Configure Kestrel to listen on the specified address
        string listenAddress = builder.Configuration.GetValue<string>("Web:Listen-Address") ?? Constants.Defaults.ListenAddress;
        _ = builder.WebHost.UseUrls($"http://{listenAddress}");

        // Add services to the container.
        _ = builder.Services.AddControllers();
        _ = builder.Services.AddCors();
        _ = builder.Services.AddResponseCaching();
        _ = builder.Services.AddOutputCache();

        // Configure HttpClient with connection pooling
        _ = builder.Services.AddHttpClient(Constants.HttpClients.Xtream, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(60);
            client.DefaultRequestHeaders.Add("User-Agent", UserAgent);
        })
        .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
            MaxConnectionsPerServer = 10,
            EnableMultipleHttp2Connections = true,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
        });

        // Add a general-purpose HttpClient for other uses
        _ = builder.Services.AddHttpClient(Constants.HttpClients.General, client =>
        {
            client.Timeout = TimeSpan.FromMinutes(2);
            client.DefaultRequestHeaders.Add("User-Agent", UserAgent);
        })
        .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
            MaxConnectionsPerServer = 5,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
        });

        // Add HttpClient for FFmpeg downloads (longer timeout for large files)
        _ = builder.Services.AddHttpClient(Constants.HttpClients.FfmpegDownload, client =>
        {
            client.Timeout = TimeSpan.FromMinutes(10);
            client.DefaultRequestHeaders.Add("User-Agent", "IPTVProxy/1.0");
        })
        .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(10),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(5),
            MaxConnectionsPerServer = 2,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
        });

        // Check if FFmpeg is enabled
        bool ffmpegEnabled = builder.Configuration.GetValue<bool>("IPTV:FFMpeg");
        bool autoDownloadFfmpeg = builder.Configuration.GetValue("IPTV:AutoDownloadFFMpeg", true);

        // Load streaming configuration
        StreamingConfiguration streamingConfig = builder.Configuration.GetSection("Streaming").Get<StreamingConfiguration>() ?? new();
        _ = builder.Services.AddSingleton(streamingConfig);

        // Load source configurations
        List<ProviderConfiguration> sources = builder.Configuration.GetSection("Sources").Get<List<ProviderConfiguration>>() ?? [];

        // Register Lineup as singleton with factory to access IHttpClientFactory
        _ = builder.Services.AddSingleton(serviceProvider =>
        {
            IHttpClientFactory httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
            HttpClient xtreamHttpClient = httpClientFactory.CreateClient(Constants.HttpClients.Xtream);

            Lineup lineup = new()
            {
                FfmpegEnabled = ffmpegEnabled,
                UseXmlTvChannelNumbers = builder.Configuration.GetValue<bool>("IPTV:XMLTV-Channels"),
                AssignedChannelNumber = builder.Configuration.GetValue("IPTV:Starting-Channel", Constants.Defaults.StartingChannel),
                MaxChannels = builder.Configuration.GetValue("IPTV:MaxChannels", 0),
                BaseUrl = builder.Configuration.GetValue<string>("Web:Base-Address") ?? Constants.Defaults.BaseAddress,
            };

            foreach (ProviderConfiguration sourceConfig in sources)
            {
                IProvider? provider = CreateProvider(sourceConfig, xtreamHttpClient);
                if (provider != null)
                {
                    lineup.Sources.Add(provider);

                    // Register provider with stream allocator for load balancing
                    int maxStreams = sourceConfig.MaxStreams > 0 ? sourceConfig.MaxStreams : Constants.Defaults.MaxStreamsPerProvider;
                    string baseUrl = sourceConfig.Server ?? sourceConfig.M3U ?? sourceConfig.Name;
                    lineup.StreamAllocator.RegisterProvider(sourceConfig.Name, maxStreams, baseUrl, sourceConfig.Priority);
                }
            }

            return lineup;
        });

        // Load configuration
        DiscoveryData discoveryDataSection = builder.Configuration.GetSection("DiscoveryData").Get<DiscoveryData>() ?? new();

        // Calculate total tuners from sources
        int totalTunersFromConfig = sources.Sum(sources => sources.MaxStreams > 0 ? sources.MaxStreams : Constants.Defaults.MaxStreamsPerProvider);
        int configuredStreams = builder.Configuration.GetValue("IPTV:Streams", 0);
        discoveryDataSection.TunerCount = configuredStreams > 0 ? configuredStreams : (totalTunersFromConfig > 0 ? totalTunersFromConfig : 1);

        _ = builder.Services.AddSingleton(discoveryDataSection);

        // Register FFmpeg manager and startup service
        _ = builder.Services.AddSingleton<FfmpegManager>();
        if (ffmpegEnabled && autoDownloadFfmpeg)
        {
            _ = builder.Services.AddSingleton(serviceProvider => new FfmpegStartupService(
                serviceProvider.GetRequiredService<FfmpegManager>(),
                serviceProvider.GetRequiredService<StreamingConfiguration>(),
                serviceProvider.GetRequiredService<ILogger<FfmpegStartupService>>(),
                ffmpegEnabled));
            _ = builder.Services.AddHostedService(sp => sp.GetRequiredService<FfmpegStartupService>());
        }

        // Register shared stream manager for stream sharing
        _ = builder.Services.AddSingleton<SharedStreamManager>();

        // Register channel scan startup service
        bool autoScanOnStartup = builder.Configuration.GetValue("IPTV:AutoScan", true);
        int scanDelaySeconds = builder.Configuration.GetValue("IPTV:ScanDelaySeconds", Constants.Defaults.ScanDelaySeconds);
        _ = builder.Services.AddHostedService(servicePovider => new ChannelScanStartupService(
            servicePovider.GetRequiredService<Lineup>(),
            servicePovider.GetRequiredService<ILogger<ChannelScanStartupService>>(),
            autoScanOnStartup,
            scanDelaySeconds));

        // Add health checks
        _ = builder.Services.AddHealthChecks();

        // Add OpenAPI/Swagger using NSwag
        _ = builder.Services.AddEndpointsApiExplorer();
        _ = builder.Services.AddOpenApiDocument(config =>
        {
            config.Title = "IPTV Proxy API";
            config.Version = "v1";
            config.Description = "HDHomeRun-compatible IPTV proxy for Plex, Emby, Jellyfin and other media servers.";
        });

        _ = builder.Services.AddOpenApi();
        _ = builder.Services.AddHostedService<SsdpBroadcastService>();
        _ = builder.Services.AddMvc().AddXmlSerializerFormatters();

        WebApplication application = builder.Build();

        _ = application.UseCors(policy => policy
            .AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader());
        _ = application.UseResponseCaching();
        _ = application.UseRouting();

        // Enable OpenAPI/Swagger UI
        _ = application.UseOpenApi();
        _ = application.UseSwaggerUi(options =>
        {
            options.Path = "/swagger";
            options.DocumentTitle = "IPTV Proxy API";
        });

        // Configure the HTTP request pipeline.
        if (application.Environment.IsDevelopment())
        {
            _ = application.MapOpenApi();
        }

        _ = application.UseAuthorization();

        _ = application.MapControllers();
        _ = application.MapHealthChecks("/health");

        // Serve static files for frontend if available
        string frontendPath = Path.Combine(builder.Environment.ContentRootPath, "frontend/dist/telly-fe");
        if (Directory.Exists(frontendPath))
        {
            _ = application.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new PhysicalFileProvider(frontendPath),
                RequestPath = "/manage",
            });
        }

        // Detect hardware acceleration after FFmpeg is available
        FfmpegManager ffmpegManager = application.Services.GetRequiredService<FfmpegManager>();
        if (ffmpegEnabled && ffmpegManager.IsAvailable())
        {
            _ = ffmpegManager.DetectHardwareAcceleration(streamingConfig);
        }

        // Log startup info
        ILogger<Program> logger = application.Services.GetRequiredService<ILogger<Program>>();
        Lineup lineup = application.Services.GetRequiredService<Lineup>();
        string baseAddress = builder.Configuration.GetValue<string>("Web:Base-Address") ?? Constants.Defaults.BaseAddress;

        logger.LogInformation("IPTVProxy is live and on the air!");
        logger.LogInformation("Broadcasting from http://{BaseAddress}/", baseAddress);
        logger.LogInformation("API Documentation: http://{BaseAddress}/swagger", baseAddress);
        logger.LogInformation("EPG URL: http://{BaseAddress}/epg.xml", baseAddress);
        logger.LogInformation("Lineup JSON: http://{BaseAddress}/lineup.json", baseAddress);
        logger.LogInformation("Loaded {SourceCount} source(s) with {TunerCount} total tuners", lineup.Sources.Count, discoveryDataSection.TunerCount);
        logger.LogInformation("FFmpeg: {Status}", ffmpegEnabled ? "Enabled (auto-download: " + autoDownloadFfmpeg + ")" : "Disabled");

        if (ffmpegEnabled && streamingConfig.IsHardwareAccelerationEnabled)
        {
            logger.LogInformation("Hardware Acceleration: {Method}", streamingConfig.DetectedHardwareAcceleration);
        }

        logger.LogInformation("Stream Buffer: {Size} KB", streamingConfig.BufferSizeKB);
        logger.LogInformation("Stream Sharing: {Status}", streamingConfig.EnableStreamSharing ? "Enabled" : "Disabled");

        application.Run();
    }

    /// <summary>
    /// Creates a provider based on the configuration.
    /// </summary>
    private static IProvider? CreateProvider(ProviderConfiguration config, HttpClient httpClient)
    {
        string providerType = config.Provider?.ToLowerInvariant() ?? "custom";

        return providerType switch
        {
            "xtream" or "xtream-codes" or "xtreamcodes" => CreateXtreamProvider(config, httpClient),
            "custom" or _ => CreateCustomProvider(config, httpClient),
        };
    }

    private static XtreamProvider? CreateXtreamProvider(ProviderConfiguration config, HttpClient httpClient)
    {
        if (string.IsNullOrEmpty(config.Server) ||
            string.IsNullOrEmpty(config.Username) ||
            string.IsNullOrEmpty(config.Password))
        {
            System.Diagnostics.Debug.WriteLine($"Skipping Xtream provider '{config.Name}': Server, Username, and Password are required");
            return null;
        }

        return new XtreamProvider(config, httpClient);
    }

    private static CustomProvider? CreateCustomProvider(ProviderConfiguration config, HttpClient httpClient)
    {
        if (string.IsNullOrEmpty(config.M3U))
        {
            System.Diagnostics.Debug.WriteLine($"Skipping Custom provider '{config.Name}': M3U URL is required");
            return null;
        }

        return new CustomProvider(config, httpClient);
    }
}