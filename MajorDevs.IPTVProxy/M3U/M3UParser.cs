// <copyright file="M3UParser.cs" company="MajorDevs">
// Copyright (c) MajorDevs. All rights reserved.
// Licensed under the Non-Commercial License. See LICENSE file for details.
// </copyright>

namespace MajorDevs.IPTVProxy.M3U;

using MajorDevs.IPTVProxy.Models;
using System.Globalization;
using System.Text.RegularExpressions;

/// <summary>
/// Provides methods for parsing M3U playlists from text input.
/// </summary>
/// <remarks>The M3UParser class supports efficient parsing of both large and small M3U playlists. It offers
/// static methods to parse playlists from arrays of lines or from a <see cref="ReadOnlyMemory{Char}"/> for zero-copy scenarios. This
/// class is thread-safe for concurrent use, as it does not maintain any internal state.</remarks>
public partial class M3UParser
{
    private static readonly Regex ExtInfRegex = ExtInfRegexCompiled();
    private static readonly Regex TagRegex = TagRegexCompiled();

    /// <summary>
    /// Parses M3U playlist from lines.
    /// Uses memory-efficient patterns for large playlists.
    /// </summary>
    public static M3UPlaylist Parse(string[] lines)
    {
        if (lines.Length == 0 || !lines[0].AsSpan().Trim().StartsWith(Constants.M3UMarkers.ExtM3U, StringComparison.OrdinalIgnoreCase))
        {
            throw new FormatException("Malformed M3U provided");
        }

        // Pre-allocate based on estimated track count (roughly 1 track per 2 lines)
        int estimatedTracks = Math.Max(lines.Length / 2, 100);
        M3UPlaylist playlist = new() { Tracks = new(estimatedTracks) };
        M3UTrack? currentTrack = null;

        for (int iteration = 0; iteration < lines.Length; iteration++)
        {
            ReadOnlySpan<char> lineSpan = lines[iteration].AsSpan().Trim();

            // Skip empty lines
            if (lineSpan.IsEmpty)
            {
                continue;
            }

            // Check for EXTINF line
            if (lineSpan.StartsWith(Constants.M3UMarkers.ExtInf, StringComparison.OrdinalIgnoreCase))
            {
                string line = lineSpan.ToString();
                Match match = ExtInfRegex.Match(line);
                if (!match.Success)
                {
                    continue;
                }

                // Parse duration efficiently
                double duration = double.TryParse(match.Groups[1].ValueSpan, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : -1;
                string title = match.Groups[2].Value;

                // Parse tags
                MatchCollection tagMatches = TagRegex.Matches(line);
                Dictionary<string, string> tags = new(tagMatches.Count, StringComparer.OrdinalIgnoreCase);
                foreach (Match tagMatch in tagMatches)
                {
                    string key = tagMatch.Groups[1].Value.ToLowerInvariant();
                    tags[key] = tagMatch.Groups[2].Value;
                }

                currentTrack = new M3UTrack
                {
                    Length = duration,
                    Name = title,
                    Tags = tags,
                    Raw = line,
                    LineNumber = iteration + 1,
                };

                playlist.Tracks.Add(currentTrack);
            }
            else if (currentTrack != null && !lineSpan.StartsWith("#"))
            {
                // URL line - skip comment lines (start with #)
                string line = lineSpan.ToString();
                if (Uri.TryCreate(line, UriKind.Absolute, out Uri? uri))
                {
                    currentTrack.Uri = uri;
                    currentTrack = null; // Reset for next track
                }
            }
        }

        return playlist;
    }

    /// <summary>
    /// Parses M3U playlist from a ReadOnlyMemory for zero-copy scenarios.
    /// </summary>
    public static M3UPlaylist Parse(ReadOnlyMemory<char> content)
    {
        // Split on newlines efficiently
        List<string> lines = new(1000);
        ReadOnlySpan<char> remaining = content.Span;
        while (!remaining.IsEmpty)
        {
            int newlineIndex = remaining.IndexOfAny('\r', '\n');
            if (newlineIndex == -1)
            {
                lines.Add(remaining.ToString());
                break;
            }

            lines.Add(remaining[..newlineIndex].ToString());
            remaining = remaining[(newlineIndex + 1)..];

            // Handle \r\n
            if (!remaining.IsEmpty && remaining[0] == '\n')
            {
                remaining = remaining[1..];
            }
        }

        return Parse([.. lines]);
    }

    [GeneratedRegex(@"([\w\-]+)=""([^""]*)""", RegexOptions.Compiled | RegexOptions.Singleline)]
    private static partial Regex TagRegexCompiled();

    [GeneratedRegex(@"#EXTINF:(-?\d+\.?\d*)\s*[,\s]+(.*)", RegexOptions.Compiled | RegexOptions.Singleline)]
    private static partial Regex ExtInfRegexCompiled();
}