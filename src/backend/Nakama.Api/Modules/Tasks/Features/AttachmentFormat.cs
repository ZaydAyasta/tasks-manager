using System.IO.Compression;

namespace Nakama.Api.Modules.Tasks.Features;

internal static class AttachmentFormat
{
    private static readonly Dictionary<string, string[]> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        ["application/pdf"] = [".pdf"],
        ["image/png"] = [".png"],
        ["image/jpeg"] = [".jpg", ".jpeg"],
        ["text/plain"] = [".txt"],
        ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"] = [".docx"],
        ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"] = [".xlsx"]
    };

    public static bool Accepts(string contentType, string extension) =>
        Allowed.TryGetValue(contentType, out var extensions) && extensions.Contains(extension);

    public static async Task<bool> MatchesAsync(Stream stream, string extension, CancellationToken ct)
    {
        if (extension == ".txt") return true;

        var header = new byte[8];
        var bytesRead = await stream.ReadAtLeastAsync(header, header.Length, false, ct);
        stream.Position = 0;
        return extension switch
        {
            ".pdf" => header.AsSpan(0, bytesRead).StartsWith("%PDF-"u8),
            ".png" => header.AsSpan(0, bytesRead).StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".jpg" or ".jpeg" => header.AsSpan(0, bytesRead).StartsWith(new byte[] { 255, 216, 255 }),
            ".docx" => IsOfficePackage(stream, "word/document.xml"),
            ".xlsx" => IsOfficePackage(stream, "xl/workbook.xml"),
            _ => false
        };
    }

    private static bool IsOfficePackage(Stream stream, string mainEntry)
    {
        try
        {
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            return archive.GetEntry("[Content_Types].xml") is not null && archive.GetEntry(mainEntry) is not null;
        }
        catch (InvalidDataException)
        {
            return false;
        }
        finally
        {
            stream.Position = 0;
        }
    }
}
