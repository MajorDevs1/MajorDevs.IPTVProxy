// <copyright file="IProvider.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.Interfaces;

using MajorDevs.IPTVProxy.Models;
using System.Threading.Tasks;

public interface IProvider
{
    string Name { get; }

    string PlaylistUrl { get; }

    string EpgUrl { get; }

    Task<M3UPlaylist> GetPlaylistAsync();

    Task<XmlTvData> GetEpgAsync();

    bool FilterTrack(M3UTrack track);

    ProviderChannel? ParseTrack(M3UTrack track, Dictionary<string, XmlTvChannel>? channelMap = null);

    string RegexKey();

    ProviderConfiguration? Configuration { get; }
}