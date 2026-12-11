using CommunityToolkit.Mvvm.ComponentModel;

namespace xDocHunter.Models;

public sealed class FileEntry
{
    public long Id { get; set; }
    public required string FullPath { get; init; }
    public required string Name { get; init; }
    public required string Directory { get; init; }
    public required string Extension { get; init; }
    public long SizeBytes { get; init; }
    public DateTime ModifiedUtc { get; init; }
    public bool IsDirectory { get; init; }
    public string Content { get; init; } = string.Empty;

    public string FullPathDisplay { get; set; } = string.Empty;
    public string DirectoryDisplay { get; set; } = string.Empty;
    public string LocationDisplay => string.IsNullOrEmpty(DirectoryDisplay) ? Directory : DirectoryDisplay;
    public string TypeDisplay => IsDirectory ? "Folder" : Extension;
    public string SizeDisplay => IsDirectory ? "" : FormatSize(SizeBytes);
    public string ModifiedDisplay => ModifiedUtc == default ? "" : ModifiedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm");

    public string ExtensionCategory
    {
        get
        {
            if (IsDirectory) return "folder";
            return Extension.ToLowerInvariant() switch
            {
                ".cs" or ".py" or ".js" or ".ts" or ".jsx" or ".tsx" or ".cpp" or ".c" or ".h"
                    or ".java" or ".go" or ".rs" or ".rb" or ".php" or ".sql" or ".sh" or ".ps1" => "code",
                ".xaml" or ".html" or ".htm" or ".xml" or ".css" or ".svg" or ".json" or ".yaml" or ".yml" => "markup",
                ".md" or ".txt" or ".pdf" or ".doc" or ".docx" or ".xls" or ".xlsx" or ".ppt" or ".pptx" or ".csv" or ".rtf" => "doc",
                ".dll" or ".exe" or ".zip" or ".7z" or ".rar" or ".tar" or ".gz" => "bin",
                _ => "other"
            };
        }
    }

    private static string FormatSize(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double size = bytes;
        int unit = 0;
        while (size >= 1024 && unit < units.Length - 1) { size /= 1024; unit++; }
        return $"{size:0.##} {units[unit]}";
    }
}

public sealed record ScanProgress(int FilesScanned, string CurrentDirectory);
public sealed record ImportProgress(int Imported, int Total)
{
    public double Percent => Total > 0 ? (double)Imported / Total * 100 : 0;
};

public sealed partial class ExtensionFilter : ObservableObject
{
    public required string Extension { get; init; }
    public int Count { get; init; }
    [ObservableProperty] private bool _isSelected;

    public bool IsFolder => Extension == Services.Database.FolderSentinel;
    public string DisplayName => IsFolder ? "Folders" : Extension;
    public string Display => $"{DisplayName}  ({Count:N0})";
    public string Category => IsFolder ? "folder" : Extension.ToLowerInvariant() switch
    {
        ".cs" or ".py" or ".js" or ".ts" or ".cpp" or ".c" or ".h" or ".java" or ".go" or ".rs" => "code",
        ".xaml" or ".html" or ".htm" or ".xml" or ".css" or ".json" => "markup",
        ".md" or ".txt" or ".pdf" or ".doc" or ".docx" or ".xls" or ".xlsx" or ".ppt" or ".pptx" => "doc",
        ".dll" or ".exe" or ".zip" => "bin",
        _ => "other"
    };
}
