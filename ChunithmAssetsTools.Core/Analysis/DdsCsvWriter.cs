using System.Text;

namespace ChunithmAssetsTools.Core.Analysis;

/// <summary>Writes the manifest.csv format produced by the original analyzer.</summary>
public static class DdsCsvWriter
{
    public const string Header = "\"相对路径\",\"编码方式\",\"分辨率\",\"Mipmap级别\",\"大小(字节)\"";

    /// <summary>Writes records to a UTF-8 CSV file (with BOM for Excel compatibility).</summary>
    public static string Write(string path, IEnumerable<DdsAnalysisRecord> records)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, Build(records), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        return Path.GetFullPath(path);
    }

    /// <summary>Builds the CSV text using CRLF line endings.</summary>
    public static string Build(IEnumerable<DdsAnalysisRecord> records)
    {
        var builder = new StringBuilder();
        builder.Append(Header).Append("\r\n");

        foreach (var record in records)
        {
            builder.Append('"').Append(Escape(record.RelativePath)).Append("\",");
            builder.Append('"').Append(Escape(record.Encoding)).Append("\",");
            builder.Append('"').Append(record.Resolution).Append("\",");
            builder.Append(record.MipmapLevels).Append(',');
            builder.Append(record.FileSizeBytes);
            builder.Append("\r\n");
        }

        return builder.ToString();
    }

    private static string Escape(string field)
    {
        return field.Replace("\"", "\"\"", StringComparison.Ordinal);
    }
}
