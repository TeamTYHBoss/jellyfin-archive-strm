using System;
using System.IO;
using System.Text.RegularExpressions;

namespace JellyfinArchiveStrm.Services;

public static class StrmWriter
{
    private static readonly Regex YearRegex = new(@"\b(19|20)\d{2}\b", RegexOptions.Compiled);
    private static readonly Regex EpisodeRegex = new(@"(?i)\bS(\d{1,2})[ ._-]?E(\d{1,3})\b", RegexOptions.Compiled);

    public static string WriteMovie(string root, string title, string? year, string url, bool overwrite)
    {
        var clean = Sanitize(title);
        int? y = int.TryParse(year, out var parsed) ? parsed : null;
        if (y is null)
        {
            var m = YearRegex.Match(clean);
            if (m.Success) y = int.Parse(m.Value);
        }
        var folder = y is null ? clean : $"{clean} ({y})";
        var dir = Path.Combine(root, "Movies", folder);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, folder + ".strm");
        Write(path, url, overwrite);
        return path;
    }

    public static string? WriteEpisode(string root, string showTitle, string fileName, string url, bool overwrite)
    {
        var match = EpisodeRegex.Match(fileName);
        if (!match.Success) match = EpisodeRegex.Match(showTitle);
        if (!match.Success) return null;

        var season = int.Parse(match.Groups[1].Value);
        var episode = int.Parse(match.Groups[2].Value);
        var show = Sanitize(showTitle);
        var dir = Path.Combine(root, "TV", show, $"Season {season:00}");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"{show} S{season:00}E{episode:00}.strm");
        Write(path, url, overwrite);
        return path;
    }

    public static string WriteSong(string root, string artist, string album, string track, string url, bool overwrite)
    {
        var dir = Path.Combine(root, "Music", Sanitize(artist), Sanitize(album));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, Sanitize(track) + ".strm");
        Write(path, url, overwrite);
        return path;
    }

    public static bool IsVideo(string format) =>
        format.Contains("MPEG4", StringComparison.OrdinalIgnoreCase) ||
        format.Contains("h.264", StringComparison.OrdinalIgnoreCase) ||
        format.Contains("Matroska", StringComparison.OrdinalIgnoreCase) ||
        format.Contains("WebM", StringComparison.OrdinalIgnoreCase) ||
        format.Contains("Ogg Video", StringComparison.OrdinalIgnoreCase);

    public static bool IsAudio(string format) =>
        format.Contains("MP3", StringComparison.OrdinalIgnoreCase) ||
        format.Contains("FLAC", StringComparison.OrdinalIgnoreCase) ||
        format.Contains("Ogg Vorbis", StringComparison.OrdinalIgnoreCase) ||
        format.Contains("WAVE", StringComparison.OrdinalIgnoreCase);

    private static void Write(string path, string url, bool overwrite)
    {
        if (!overwrite && File.Exists(path)) return;
        var temp = path + ".tmp";
        File.WriteAllText(temp, url.Trim() + Environment.NewLine);
        File.Move(temp, path, true);
    }

    private static string Sanitize(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, ' ');
        var clean = Regex.Replace(name, @"\s+", " ").Trim();
        return string.IsNullOrWhiteSpace(clean) ? "Unknown" : clean;
    }
}
