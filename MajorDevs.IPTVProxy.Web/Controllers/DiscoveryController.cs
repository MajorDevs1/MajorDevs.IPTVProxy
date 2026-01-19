// <copyright file="DiscoveryController.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Web.Controllers;

using MajorDevs.IPTVProxy;
using MajorDevs.IPTVProxy.Models;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Controller for HDHomeRun device discovery and identification.
/// These endpoints allow Plex, Emby, and Jellyfin to detect the virtual tuner.
/// </summary>
[ApiController]
[Route("/")]
[Tags("Discovery")]
public class DiscoveryController : ControllerBase
{
    public DiscoveryController(DiscoveryData discoveryData)
    {
        DiscoveryData = discoveryData ?? throw new ArgumentNullException(nameof(discoveryData));
    }

    private DiscoveryData DiscoveryData { get; }

    /// <summary>
    /// Gets the device description in UPnP/XML format.
    /// </summary>
    /// <remarks>
    /// This is the primary discovery endpoint used by media servers
    /// to identify the device as an HDHomeRun tuner.
    /// </remarks>
    /// <returns>UPnP device description XML.</returns>
    [HttpGet("")]
    [Produces(Constants.ContentTypes.Xml)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ResponseCache(Duration = 300)]
    public IActionResult GetDeviceXml() => Ok(DiscoveryData.ToUpnp());

    /// <summary>
    /// Gets the device description in UPnP/XML format (alias).
    /// </summary>
    /// <returns>UPnP device description XML.</returns>
    [HttpGet("device.xml")]
    [Produces(Constants.ContentTypes.Xml)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ResponseCache(Duration = 300)]
    public IActionResult GetDeviceXmlAlias() => GetDeviceXml();

    /// <summary>
    /// Gets the HDHomeRun discovery information in JSON format.
    /// </summary>
    /// <remarks>
    /// Returns device identification information used by Plex and other
    /// media servers to configure the tuner.
    /// </remarks>
    /// <returns>Device discovery information.</returns>
    [HttpGet("discover.json")]
    [Produces(Constants.ContentTypes.Json)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ResponseCache(Duration = 60)]
    public IActionResult GetDiscoveryJson() => Ok(DiscoveryData);

    /// <summary>
    /// Gets detailed debug information about the device configuration.
    /// </summary>
    /// <returns>Debug information including tuner count and URLs.</returns>
    [HttpGet("discover-debug.json")]
    [Produces(Constants.ContentTypes.Json)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetDiscoveryDebug() => Ok(new
    {
        DiscoveryData.TunerCount,
        DiscoveryData.FriendlyName,
        DiscoveryData.DeviceID,
        DiscoveryData.BaseURL,
        DiscoveryData.LineupURL,
        DiscoveryData.Manufacturer,
        DiscoveryData.ModelNumber,
        DiscoveryData.FirmwareName,
        DiscoveryData.FirmwareVersion,
    });
}