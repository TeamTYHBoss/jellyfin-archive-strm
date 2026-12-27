using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace JellyfinArchiveStrm.Services;

public record ArchiveItem(string Identifier, string Title, string? Year, string MediaType);
public record ArchiveFile(string Name, string Format, long Size);

public class ArchiveOrgClient
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(45) };

    public async Task<List<ArchiveItem>> SearchAsync(
        string query, int rows, CancellationToken ct)
    {
        var url = "https://archive.org/advancedsearch.php?q=" +
                  Uri.EscapeDataString(query) +
                  "&fl[]=identifier&fl[]=title&fl[]=year&fl[]=mediatype" +
                  $"&rows={Math.Clamp(rows, 1, 1000)}&page=1&output=json";

        await using var stream = await Http.GetStreamAsync(url, ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        var response = doc.RootElement.GetProperty("response");
        var items = new List<ArchiveItem>();
        foreach (var d in response.GetProperty("docs").EnumerateArray())
        {
            var id = GetString(d, "identifier");
            var title = GetString(d, "title");
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title)) continue;
            items.Add(new ArchiveItem(id, title, GetString(d, "year"), GetString(d, "mediatype")));
        }
        return items;
    }

    public async Task<List<ArchiveFile>> GetFilesAsync(string identifier, CancellationToken ct)
    {
        var url = "https://archive.org/metadata/" + Uri.EscapeDataString(identifier);
        await using var stream = await Http.GetStreamAsync(url, ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        var files = new List<ArchiveFile>();
        if (!doc.RootElement.TryGetProperty("files", out var arr)) return files;

        foreach (var f in arr.EnumerateArray())
        {
            var name = GetString(f, "name");
            var format = GetString(f, "format");
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(format)) continue;
            long.TryParse(GetString(f, "size"), out var size);
            files.Add(new ArchiveFile(name, format, size));
        }
        return files;
    }

    public static string DownloadUrl(string identifier, string fileName)
    {
        var encoded = string.Join("/", fileName.Split('/').Select(Uri.EscapeDataString));
        return $"https://archive.org/download/{Uri.EscapeDataString(identifier)}/{encoded}";
    }

    private static string GetString(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v)) return "";
        return v.ValueKind switch
        {
            JsonValueKind.String => v.GetString() ?? "",
            JsonValueKind.Array => v.EnumerateArray().FirstOrDefault().ToString(),
            _ => v.ToString()
        };
    }
}
