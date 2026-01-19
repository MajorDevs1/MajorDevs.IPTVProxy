// <copyright file="LineupXmlContainer.cs" company="MajorDevs">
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
/// XML container for lineup data.
/// </summary>
[System.Xml.Serialization.XmlRoot("Lineup")]
public class LineupXmlContainer
{
    public LineupXmlContainer()
    {
        Programs = [];
    }

    /// <summary>
    /// List of programs/channels in the lineup.
    /// </summary>
    [System.Xml.Serialization.XmlElement("Program")]
    public List<HdHomeRunLineupItem> Programs { get; set; }
}