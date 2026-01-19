// <copyright file="XmlTvCommonElement.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Models;

public record XmlTvCommonElement
{
    public XmlTvCommonElement()
    {
        Value = string.Empty;
    }

    public string Value { get; set; }
}