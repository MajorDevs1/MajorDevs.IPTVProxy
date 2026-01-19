// <copyright file="EpgController.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Web.Controllers;

using MajorDevs.IPTVProxy;
using MajorDevs.IPTVProxy.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

/// <summary>
/// Controller for Electronic Program Guide (EPG) data.
/// Provides XMLTV-formatted guide data for use with Plex, Emby, Jellyfin, and other media servers.
/// </summary>
[ApiController]
[Tags("EPG")]
public class EpgController : ControllerBase
{
    private static readonly XmlSerializer XmlTvSerializer = new(typeof(XmlTvData));
    private static readonly XmlWriterSettings XmlSettings = new()
    {
        Indent = true,
        Encoding = Encoding.UTF8,
        Async = true,
    };

    public EpgController(Lineup lineup, ILogger<EpgController> logger)
    {
        Lineup = lineup;
        Logger = logger;
    }

    private Lineup Lineup { get; }

    private ILogger<EpgController> Logger { get; }

    /// <summary>
    /// Gets the Electronic Program Guide in XMLTV format.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Returns an XMLTV document containing channel information and program schedules.
    /// This endpoint is cached for 5 minutes to reduce load on upstream providers.
    /// </para>
    /// <para>
    /// Use this URL in your media server's EPG/Guide settings:
    /// - Plex: Settings ? Live TV &amp; DVR ? DVR Setup ? Guide
    /// - Emby: Live TV ? Guide Provider ? XMLTV
    /// - Jellyfin: Dashboard ? Live TV ? Guide Provider.
    /// </para>
    /// </remarks>
    /// <returns>XMLTV formatted EPG data.</returns>
    [HttpGet("/epg.xml")]
    [Produces(Constants.ContentTypes.Xml)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ResponseCache(Duration = 300, VaryByQueryKeys = ["*"])]
    public IActionResult GetEpgXml()
    {
        int channelCount = Lineup.Channels.Count;
        Logger.LogDebug("Generating EPG XML for {Count} channels", channelCount);

        XmlTvData epg = new()
        {
            GeneratorInfoName = "MajorDevs.IPTVProxy",
            GeneratorInfoURL = "https://github.com/MajorDevs/IPTVProxy",
            Channels = new(channelCount),
            Programmes = new(channelCount * 24),
        };

        foreach (HdHomeRunLineupItem item in Lineup.Channels.Values.OrderBy(c => c.GuideNumber))
        {
            if (item.ProviderChannel?.EpgChannel != null)
            {
                XmlTvChannel channel = item.ProviderChannel.EpgChannel with
                {
                    LCN = item.GuideNumber,
                };
                epg.Channels.Add(channel);

                if (item.ProviderChannel.EpgProgrammes != null)
                {
                    epg.Programmes.AddRange(item.ProviderChannel.EpgProgrammes);
                }
            }
        }

        epg.Channels = [.. epg.Channels.OrderBy(c => c.LCN)];

        using MemoryStream stream = new();
        using (XmlWriter writer = XmlWriter.Create(stream, XmlSettings))
        {
            XmlTvSerializer.Serialize(writer, epg);
        }

        string xml = Encoding.UTF8.GetString(stream.ToArray());

        int insertIndex = xml.IndexOf("?>", StringComparison.OrdinalIgnoreCase) + 2;
        xml = xml.Insert(insertIndex, "\n<!DOCTYPE tv SYSTEM \"xmltv.dtd\">");

        Logger.LogDebug("Generated EPG with {Channels} channels and {Programmes} programmes",
            epg.Channels.Count, epg.Programmes.Count);

        return Content(xml, Constants.ContentTypes.Xml, Encoding.UTF8);
    }
}