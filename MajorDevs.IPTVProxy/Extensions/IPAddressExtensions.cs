// <copyright file="IPAddressExtensions.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Extensions;

using System.Net;

internal static class IPAddressExtensions
{
    public static bool IsMulticast(this IPAddress ipAddress) =>
        (ipAddress.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork &&
         ipAddress.GetAddressBytes()[0] >= 224 &&
         ipAddress.GetAddressBytes()[0] <= 239) ||
        ipAddress.IsIPv6Multicast;
}