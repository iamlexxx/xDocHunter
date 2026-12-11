using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using xDocHunter.Models;
using xDocHunter.Services;
using xDocHunter.Views;

namespace xDocHunter.ViewModels;

public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly FileScanner _scanner = new();
    private readonly Database _db;
    private CancellationTokenSource? _scanCts;
    private string? _loadedNfindexPath;
    private string? _nfindexRootPath;
    private readonly Dictionary<string, FolderNode> _folderNodesByPath = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<FolderNode, FolderNode> _folderParents = new();
    private FolderNode? _highlightedFolder;

    [ObservableProperty] private string? _rootPath;
    [ObservableProperty] private string? _indexedRootPath;
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _statusText = "Ready.";
    [ObservableProperty] private bool _isScanning;
    [ObservableProperty] private int _filesScanned;
    [ObservableProperty] private long _indexedCount;
    [ObservableProperty] private long _totalSize;
    [ObservableProperty] private double _scanDurationSeconds;
    [ObservableProperty] private bool _hasResults;
    [ObservableProperty] private bool _hasNoResults = true;
    [ObservableProperty] private bool _showWelcome = true;
    [ObservableProperty] private bool _showMain;
    [ObservableProperty] private bool _isImporting;
    [ObservableProperty] private double _importPercent;
    [ObservableProperty] private string _importStatusText = string.Empty;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _showTree = true;
    [ObservableProperty] private SearchMode _currentSearchMode = ThemeManager.DefaultSearchMode;

    public string SearchModeDisplay => CurrentSearchMode == SearchMode.Content ? "CONTENT" : "FILENAME";
    public bool IsFilenameMode => CurrentSearchMode == SearchMode.Filename;
    public bool IsContentMode => CurrentSearchMode == SearchMode.Content;
    public string SearchPlaceholder => CurrentSearchMode == SearchMode.Content
        ? "Search indexed file contents & names… (Ctrl+F)"
        : "Search indexed files by name… (Ctrl+F)";
    public string SearchModeTooltip => CurrentSearchMode == SearchMode.Content
        ? "Content mode — click to switch to Filename mode"
        : "Filename mode — click to switch to Content mode";

    partial void OnCurrentSearchModeChanged(SearchMode value)
    {
        OnPropertyChanged(nameof(SearchModeDisplay));
        OnPropertyChanged(nameof(IsFilenameMode));
        OnPropertyChanged(nameof(IsContentMode));
        OnPropertyChanged(nameof(SearchPlaceholder));
        OnPropertyChanged(nameof(SearchModeTooltip));
    }

    public ObservableCollection<FileEntry> Results { get; } = new();
    public ObservableCollection<FolderNode> FolderTree { get; } = new();
    public ObservableCollection<ExtensionFilter> ExtensionFilters { get; } = new();
    public ObservableCollection<ExtensionFilter> QuickExtensionFilters { get; } = new();
    public ObservableCollection<RecentIndexFile> RecentFiles { get; } = new();

    public bool HasRecentFiles => RecentFiles.Count > 0;
    public string RecentCountDisplay => RecentFiles.Count == 1 ? "1 saved" : $"{RecentFiles.Count} saved";
    public bool ShowWelcomeRecent => !IsScanning && !IsImporting && HasRecentFiles;
    public bool ShowWelcomeEmpty => !IsScanning && !IsImporting && !HasRecentFiles;
    public bool IsIndexFromFile => _loadedNfindexPath != null;
    public string SaveButtonLabel => IsIndexFromFile ? "Update Index" : "Save Index";

    [ObservableProperty] private FolderNode? _selectedFolder;
    [ObservableProperty] private string? _filterFolderPath;
    [ObservableProperty] private string _extensionFilterDisplay = string.Empty;
    [ObservableProperty] private FileEntry? _selectedResult;
    [ObservableProperty] private string _highlightedFolderName = string.Empty;

    public bool HasHighlightedFolder => !string.IsNullOrEmpty(HighlightedFolderName);
    partial void OnHighlightedFolderNameChanged(string value) => OnPropertyChanged(nameof(HasHighlightedFolder));

    public bool HasSelectedResult => SelectedResult is not null;
    public string SelectedResultPathOrStatus => SelectedResult?.FullPath ?? StatusText;
    public string SelectedResultDirectoryCrumbs
    {
        get
        {
            if (SelectedResult is null) return string.Empty;
            var dir = SelectedResult.IsDirectory
                ? SelectedResult.Directory
                : SelectedResult.Directory;
            if (string.IsNullOrWhiteSpace(dir)) return string.Empty;
            var parts = dir.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 0 ? string.Empty : string.Join("  ›  ", parts) + "  ›  ";
        }
    }
    public string SelectedResultNameDisplay => SelectedResult?.Name ?? "Select a file or folder to inspect or open";

    partial void OnSelectedResultChanged(FileEntry? value)
    {
        OnPropertyChanged(nameof(HasSelectedResult));
        OnPropertyChanged(nameof(SelectedResultPathOrStatus));
        OnPropertyChanged(nameof(SelectedResultDirectoryCrumbs));
        OnPropertyChanged(nameof(SelectedResultNameDisplay));
    }

    partial void OnStatusTextChanged(string value)
    {
        if (SelectedResult is null)
            OnPropertyChanged(nameof(SelectedResultPathOrStatus));
    }

    public bool HasSearchText => !string.IsNullOrEmpty(SearchText);
    public int ActiveFilterCount => ExtensionFilters.Count(e => e.IsSelected);
    public bool HasExtensionFilter => ActiveFilterCount > 0;
    public string FilterButtonLabel => ActiveFilterCount > 0 ? $"Filter ({ActiveFilterCount})" : "Filter";
    public string ResultsCountDisplay => IndexedCount == 0 ? string.Empty : $"Showing {Results.Count:N0} of {IndexedCount:N0}";
    public string ConciseCountDisplay => IndexedCount == 0
        ? string.Empty
        : Results.Count == IndexedCount ? $"{IndexedCount:N0} shown" : $"{Results.Count:N0} of {IndexedCount:N0} shown";

    public bool HasFolderFilter => !string.IsNullOrEmpty(FilterFolderPath);
    partial void OnFilterFolderPathChanged(string? value) => OnPropertyChanged(nameof(HasFolderFilter));

    public MainViewModel() : this(new Database()) { }

    public MainViewModel(Database db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        Results.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(ResultsCountDisplay));
            OnPropertyChanged(nameof(ConciseCountDisplay));
        };
        FolderTree.CollectionChanged += (_, e) =>
        {
            if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset)
            {
                ClearHighlightedFolder();
                _folderNodesByPath.Clear();
                _folderParents.Clear();
            }
        };
        RecentFiles.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasRecentFiles));
            OnPropertyChanged(nameof(RecentCountDisplay));
            OnPropertyChanged(nameof(ShowWelcomeRecent));
            OnPropertyChanged(nameof(ShowWelcomeEmpty));
        };
        IndexedCount = _db.Count();
        TotalSize = _db.TotalSize();
        BuildFolderTree();
        BuildExtensionFilters();
        RefreshRecentFiles();
    }

    private void RefreshRecentFiles()
    {
        RecentFiles.Clear();
        foreach (var r in ThemeManager.RecentFiles)
            RecentFiles.Add(r);
        OnPropertyChanged(nameof(HasRecentFiles));
    }

    private void SetLoadedNfindex(string? filePath, string? rootPath)
    {
        _loadedNfindexPath = filePath;
        _nfindexRootPath = rootPath;
        OnPropertyChanged(nameof(IsIndexFromFile));
        OnPropertyChanged(nameof(SaveButtonLabel));
    }

    public string TotalSizeDisplay => FormatSize(TotalSize);
    public string ScanDurationDisplay => ScanDurationSeconds > 0 ? $"{ScanDurationSeconds:0.0}s" : "—";
    public string RootDisplay => string.IsNullOrWhiteSpace(IndexedRootPath) ? "—" : IndexedRootPath!;

    private static string FormatSize(long bytes)
    {
        if (bytes <= 0) return "0 B";
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double size = bytes;
        int u = 0;
        while (size >= 1024 && u < units.Length - 1) { size /= 1024; u++; }
        return $"{size:0.##} {units[u]}";
    }

    partial void OnIndexedCountChanged(long value) => OnPropertyChanged(nameof(ResultsCountDisplay));
    partial void OnTotalSizeChanged(long value) => OnPropertyChanged(nameof(TotalSizeDisplay));
    partial void OnScanDurationSecondsChanged(double value) => OnPropertyChanged(nameof(ScanDurationDisplay));
    partial void OnIndexedRootPathChanged(string? value) => OnPropertyChanged(nameof(RootDisplay));

    private void TransitionToMain()
    {
        ShowWelcome = false;
        ShowMain = true;
    }

    [RelayCommand]
    private void PickFolder()
    {
        var dlg = new OpenFolderDialog { Title = "Choose a folder to scan" };
        if (dlg.ShowDialog() == true)
            RootPath = dlg.FolderName;
    }

    [RelayCommand]
    private async Task ScanAsync()
    {
        var folderDlg = new OpenFolderDialog { Title = "Choose a folder to scan" };
        if (folderDlg.ShowDialog() != true) return;
        RootPath = folderDlg.FolderName;

        var dialog = new ScanOptionsDialog(CurrentSearchMode) { Owner = Application.Current.MainWindow };
        if (dialog.ShowDialog() != true || dialog.Result is null) return;
        await ExecuteFolderScanAsync(folderDlg.FolderName, dialog.Result);
    }

    private async Task ExecuteFolderScanAsync(string rootPath, ScanFilterOptions filter)
    {
        RootPath = rootPath;
        CurrentSearchMode = filter.Mode;

        _scanCts = new CancellationTokenSource();
        IsScanning = true;
        IsBusy = true;
        FilesScanned = 0;
        ScanDurationSeconds = 0;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var modeLabel = filter.Mode == SearchMode.Content ? "content" : "filename";
        StatusText = filter.ScanAll
            ? $"Scanning {rootPath} ({modeLabel} mode)..."
            : $"Scanning {rootPath} ({filter.AllowedExtensions.Count} extensions, {modeLabel} mode)...";

        try
        {
            SetLoadedNfindex(null, null);
            _db.ClearAll();

            var progress = new Progress<ScanProgress>(p =>
            {
                FilesScanned = p.FilesScanned;
                var action = filter.Mode == SearchMode.Content ? "Scanning & extracting text" : "Scanning";
                StatusText = $"{action}...  {p.CurrentDirectory}";
            });

            await Task.Run(async () =>
            {
                var batch = new List<FileEntry>(capacity: 1000);
                await foreach (var entry in _scanner.ScanAsync(rootPath, filter, progress, _scanCts.Token))
                {
                    batch.Add(entry);
                    if (batch.Count >= 1000)
                    {
                        await _db.InsertBatchAsync(batch, _scanCts.Token);
                        batch.Clear();
                    }
                }
                if (batch.Count > 0)
                    await _db.InsertBatchAsync(batch, _scanCts.Token);
            });

            sw.Stop();
            ScanDurationSeconds = sw.Elapsed.TotalSeconds;
            IndexedCount = _db.Count();
            TotalSize = _db.TotalSize();
            IndexedRootPath = rootPath;
            BuildFolderTree();
            BuildExtensionFilters();
            TransitionToMain();
            StatusText = $"Done. Indexed {IndexedCount:N0} items in {ScanDurationSeconds:0.0}s.";
            RefreshResults();
        }
        catch (OperationCanceledException)
        {
            StatusText = "Scan cancelled.";
        }
        catch (Exception ex)
        {
            StatusText = "Error: " + ex.Message;
        }
        finally
        {
            IsScanning = false;
            IsBusy = false;
            _scanCts?.Dispose();
            _scanCts = null;
        }
    }

    [RelayCommand]
    private Task SetSearchModeAsync(SearchMode targetMode)
        => CurrentSearchMode == targetMode ? Task.CompletedTask : ToggleSearchModeAsync();

    [RelayCommand]
    private async Task ToggleSearchModeAsync()
    {
        if (IsBusy || IsScanning || IsImporting) return;

        if (CurrentSearchMode == SearchMode.Content)
        {
            CurrentSearchMode = SearchMode.Filename;
            RefreshResults();
            StatusText = $"Filename mode — {Results.Count:N0} shown  •  {IndexedCount:N0} indexed";
            return;
        }

        if (_db.HasExtractedContent())
        {
            CurrentSearchMode = SearchMode.Content;
            RefreshResults();
            StatusText = $"Content mode — {Results.Count:N0} shown  •  {IndexedCount:N0} indexed";
            return;
        }

        var rescanRoot = !string.IsNullOrEmpty(_nfindexRootPath) ? _nfindexRootPath : IndexedRootPath;
        if (!string.IsNullOrEmpty(rescanRoot) && Directory.Exists(rescanRoot))
        {
            var confirm = new ConfirmDialog(
                title: "Switch to Content Mode",
                message: "The current index only contains filenames (no extracted file contents). Re-scan this folder in Content mode so you can search inside documents?",
                detailPath: rescanRoot,
                confirmText: "Re-scan")
            {
                Owner = Application.Current.MainWindow
            };

            if (confirm.ShowDialog() != true) return;

            var dialog = new ScanOptionsDialog(SearchMode.Content) { Owner = Application.Current.MainWindow };
            if (dialog.ShowDialog() != true || dialog.Result is null) return;
            await ExecuteFolderScanAsync(rescanRoot, dialog.Result);
            return;
        }

        StatusText = "This index was built in Filename mode and has no extracted text to search.";
    }

    [RelayCommand]
    private void Cancel() => _scanCts?.Cancel();

    [RelayCommand]
    private void Clear()
    {
        try
        {
            _db.ClearAll();
            Results.Clear();
            SelectedResult = null;
            ClearHighlightedFolder();
            FolderTree.Clear();
            _folderNodesByPath.Clear();
            _folderParents.Clear();
            ExtensionFilters.Clear();
            QuickExtensionFilters.Clear();
            ExtensionFilterDisplay = string.Empty;
            FilterFolderPath = null;
            IndexedCount = 0;
            TotalSize = 0;
            ScanDurationSeconds = 0;
            IndexedRootPath = null;
            SetLoadedNfindex(null, null);
            SearchText = string.Empty;
            HasResults = false;
            HasNoResults = true;
            ShowMain = false;
            ShowWelcome = true;
            OnPropertyChanged(nameof(ActiveFilterCount));
            OnPropertyChanged(nameof(HasExtensionFilter));
            OnPropertyChanged(nameof(FilterButtonLabel));
            OnPropertyChanged(nameof(ResultsCountDisplay));
            StatusText = "Index cleared.";
        }
        catch (Exception ex) { StatusText = "Clear failed: " + ex.Message; }
    }

    [RelayCommand]
    private void Refresh()
    {
        SearchText = string.Empty;
        FilterFolderPath = null;
        RefreshResults();
        StatusText = $"Refreshed. {Results.Count:N0} shown  •  {IndexedCount:N0} indexed.";
    }

    [RelayCommand]
    private void ClearSearch() => SearchText = string.Empty;

    [RelayCommand]
    private void ToggleTree() => ShowTree = !ShowTree;

    [RelayCommand]
    private async Task SaveIndexJsonAsync()
    {
        if (IndexedCount == 0) { StatusText = "Nothing to save — index is empty."; return; }

        var dlg = new SaveFileDialog
        {
            Title = "Save index as JSON",
            Filter = "Index JSON (*.nfindex.json)|*.nfindex.json|JSON (*.json)|*.json|All Files (*.*)|*.*",
            DefaultExt = ".nfindex.json",
            FileName = (System.IO.Path.GetFileName(IndexedRootPath?.TrimEnd('\\', '/')) ?? "index") + ".nfindex.json"
        };
        if (dlg.ShowDialog() != true) return;

        IsBusy = true;
        StatusText = "Saving JSON...";
        try
        {
            await _db.SaveAsJsonAsync(dlg.FileName, IndexedRootPath, ScanDurationSeconds);
            StatusText = $"Saved {IndexedCount:N0} items to {System.IO.Path.GetFileName(dlg.FileName)}";
        }
        catch (Exception ex) { StatusText = "Save failed: " + ex.Message; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task SaveIndexSqliteAsync()
    {
        if (IndexedCount == 0) { StatusText = "Nothing to save — index is empty."; return; }

        var dlg = new SaveFileDialog
        {
            Title = "Save index as SQLite (.nfindex)",
            Filter = "Name Finder Index (*.nfindex)|*.nfindex|SQLite (*.db;*.sqlite)|*.db;*.sqlite|All Files (*.*)|*.*",
            DefaultExt = ".nfindex",
            FileName = (System.IO.Path.GetFileName(IndexedRootPath?.TrimEnd('\\', '/')) ?? "index") + ".nfindex"
        };
        if (dlg.ShowDialog() != true) return;

        IsBusy = true;
        StatusText = "Saving SQLite...";
        try
        {
            await _db.SaveAsSqliteAsync(dlg.FileName, IndexedRootPath, ScanDurationSeconds, CurrentSearchMode);
            StatusText = $"Saved {IndexedCount:N0} items to {System.IO.Path.GetFileName(dlg.FileName)}";
        }
        catch (Exception ex) { StatusText = "Save failed: " + ex.Message; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task UpdateIndexAsync()
    {
        if (string.IsNullOrEmpty(_loadedNfindexPath) || string.IsNullOrEmpty(_nfindexRootPath))
        {
            StatusText = "No index loaded to update.";
            return;
        }

        if (!Directory.Exists(_nfindexRootPath))
        {
            StatusText = $"Root path no longer exists: {_nfindexRootPath}";
            return;
        }

        var optsDlg = new ScanOptionsDialog(CurrentSearchMode)
        {
            Owner = Application.Current.MainWindow
        };
        if (optsDlg.ShowDialog() != true || optsDlg.Result is null) return;
        var updateFilter = optsDlg.Result;
        CurrentSearchMode = updateFilter.Mode;

        _scanCts = new CancellationTokenSource();
        IsScanning = true;
        IsBusy = true;
        FilesScanned = 0;
        ScanDurationSeconds = 0;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var rootPath = _nfindexRootPath;
        var loadedPath = _loadedNfindexPath;
        var scannedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var modeLabel = updateFilter.Mode == SearchMode.Content ? "content" : "filename";
        StatusText = $"Updating index for {rootPath}...";

        try
        {
            var progress = new Progress<ScanProgress>(p =>
            {
                FilesScanned = p.FilesScanned;
                var action = updateFilter.Mode == SearchMode.Content ? "Scanning & extracting text" : "Scanning";
                StatusText = $"{action}...  {p.CurrentDirectory}";
            });
            await Task.Run(async () =>
            {
                var batch = new List<FileEntry>(1000);
                await foreach (var entry in _scanner.ScanAsync(rootPath, updateFilter, progress, _scanCts.Token))
                {
                    scannedPaths.Add(entry.FullPath);
                    batch.Add(entry);
                    if (batch.Count >= 1000)
                    {
                        await _db.InsertBatchAsync(batch, _scanCts.Token);
                        batch.Clear();
                    }
                }
                if (batch.Count > 0)
                    await _db.InsertBatchAsync(batch, _scanCts.Token);
            });

            await Task.Run(() => _db.DeletePathsNotIn(scannedPaths));

            sw.Stop();
            ScanDurationSeconds = sw.Elapsed.TotalSeconds;
            IndexedCount = _db.Count();
            TotalSize = _db.TotalSize();
            BuildFolderTree();
            BuildExtensionFilters();

            StatusText = "Saving updated index...";
            await _db.SaveAsSqliteAsync(loadedPath, rootPath, ScanDurationSeconds, CurrentSearchMode);

            StatusText = $"Updated. {IndexedCount:N0} items in {ScanDurationSeconds:0.0}s. ({modeLabel} mode)";
            RefreshResults();
        }
        catch (OperationCanceledException)
        {
            StatusText = "Update cancelled.";
        }
        catch (Exception ex)
        {
            StatusText = "Update failed: " + ex.Message;
        }
        finally
        {
            IsScanning = false;
            IsBusy = false;
            _scanCts?.Dispose();
            _scanCts = null;
        }
    }

    [RelayCommand]
    private void FindDuplicates() => StatusText = "Find Duplicates — coming soon.";

    [RelayCommand]
    private void FileStats() => StatusText = "File Stats — coming soon.";

    [RelayCommand]
    private void OpenSettings()
    {
        var dlg = new SettingsDialog { Owner = Application.Current.MainWindow };
        dlg.ShowDialog();
        OnPropertyChanged(nameof(SearchPlaceholder));
        RefreshResults();
    }

    [RelayCommand]
    private void OpenAbout()
    {
        new AboutDialog { Owner = Application.Current.MainWindow }.ShowDialog();
    }

    [RelayCommand]
    private async Task ImportNfindexAsync()
    {
        var dlg = new OpenFileDialog
        {
            Title = "Import .nfindex file",
            Filter = "Name Finder Index (*.nfindex)|*.nfindex|All Files (*.*)|*.*",
            DefaultExt = ".nfindex"
        };
        if (dlg.ShowDialog() != true) return;
        await DoImportAsync(dlg.FileName);
    }

    [RelayCommand]
    private async Task OpenRecentAsync(RecentIndexFile item)
    {
        if (!File.Exists(item.Path))
        {
            StatusText = $"File not found: {item.Path}";
            return;
        }
        await DoImportAsync(item.Path);
    }

    private async Task DoImportAsync(string filePath)
    {
        _scanCts = new CancellationTokenSource();
        IsImporting = true;
        IsBusy = true;
        ImportPercent = 0;
        var fileName = System.IO.Path.GetFileName(filePath);

        var (totalFiles, _) = _db.GetNfindexInfo(filePath);
        ImportStatusText = $"Importing {fileName}  •  0 / {totalFiles:N0}";
        StatusText = ImportStatusText;

        try
        {
            _db.ClearAll();

            var progress = new Progress<ImportProgress>(p =>
            {
                ImportPercent = p.Percent;
                ImportStatusText = $"Importing {fileName}  •  {p.Imported:N0} / {p.Total:N0}";
                StatusText = ImportStatusText;
            });

            var (count, mode) = await _db.ImportNfindexAsync(filePath, progress, _scanCts.Token);
            CurrentSearchMode = mode;
            IndexedCount = _db.Count();
            TotalSize = _db.TotalSize();
            IndexedRootPath = fileName;
            SetLoadedNfindex(filePath, _db.GetNfindexRootPath(filePath));
            BuildFolderTree();
            BuildExtensionFilters();
            ThemeManager.AddRecentFile(filePath);
            RefreshRecentFiles();
            TransitionToMain();
            ImportPercent = 100;
            var modeLabel = mode == SearchMode.Content ? "content" : "filename";
            StatusText = $"Imported {count:N0} items from {fileName} ({modeLabel} mode)";
            RefreshResults();
        }
        catch (OperationCanceledException)
        {
            StatusText = "Import cancelled.";
        }
        catch (Exception ex)
        {
            StatusText = "Import failed: " + ex.Message;
        }
        finally
        {
            IsImporting = false;
            IsBusy = false;
            _scanCts?.Dispose();
            _scanCts = null;
        }
    }

    [RelayCommand]
    private void Search() => RefreshResults();

    [RelayCommand]
    private void OpenFile(FileEntry? entry)
    {
        if (entry is null) return;

        // Open PDFs in the built-in read-only viewer when enabled.
        if (!entry.IsDirectory
            && ThemeManager.UseBuiltInPdfViewer
            && string.Equals(entry.Extension, ".pdf", StringComparison.OrdinalIgnoreCase)
            && File.Exists(entry.FullPath))
        {
            try
            {
                var viewer = new PdfViewerWindow(entry.FullPath)
                {
                    Owner = Application.Current.MainWindow
                };
                viewer.Show();
                return;
            }
            catch (Exception ex)
            {
                StatusText = "Built-in PDF viewer failed, opening externally: " + ex.Message;
                // Fall through to shell execute below.
            }
        }

        try
        {
            var psi = new ProcessStartInfo(entry.FullPath) { UseShellExecute = true };
            Process.Start(psi);
        }
        catch (Exception ex) { StatusText = "Open failed: " + ex.Message; }
    }

    [RelayCommand]
    private void RevealInExplorer(FileEntry? entry)
    {
        if (entry is null) return;
        try
        {
            if (entry.IsDirectory && Directory.Exists(entry.FullPath))
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{entry.FullPath}\"") { UseShellExecute = true });
            else if (File.Exists(entry.FullPath))
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{entry.FullPath}\"") { UseShellExecute = true });
        }
        catch (Exception ex) { StatusText = "Reveal failed: " + ex.Message; }
    }

    [RelayCommand]
    private void CopyPath(FileEntry? entry)
    {
        if (entry is null) return;
        Clipboard.SetText(entry.FullPath);
        StatusText = "Path copied: " + entry.FullPath;
    }

    partial void OnSearchTextChanged(string value)
    {
        OnPropertyChanged(nameof(HasSearchText));
        RefreshResults();
    }

    partial void OnIsScanningChanged(bool value)
    {
        ScanCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(ShowWelcomeRecent));
        OnPropertyChanged(nameof(ShowWelcomeEmpty));
    }
    partial void OnIsImportingChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowWelcomeRecent));
        OnPropertyChanged(nameof(ShowWelcomeEmpty));
    }
    partial void OnRootPathChanged(string? value) => ScanCommand.NotifyCanExecuteChanged();

    private void RefreshResults()
    {
        var selectedExts = ExtensionFilters.Where(e => e.IsSelected).Select(e => e.Extension).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var list = _db.Search(SearchText, FilterFolderPath, selectedExts.Count > 0 ? selectedExts : null, limit: 5000,
            mode: CurrentSearchMode);

        var trimEnabled = ThemeManager.TrimPathEnabled;
        var trimValue = ThemeManager.TrimPathValue;
        var rootNormalized = !string.IsNullOrWhiteSpace(IndexedRootPath) && Path.IsPathRooted(IndexedRootPath)
            ? NormalizeDirPath(IndexedRootPath!)
            : null;

        Results.Clear();
        foreach (var item in list)
        {
            item.FullPathDisplay = trimEnabled && !string.IsNullOrEmpty(trimValue)
                ? item.FullPath.Replace(trimValue, "", StringComparison.OrdinalIgnoreCase)
                : item.FullPath;
            item.DirectoryDisplay = ComputeDirectoryDisplay(item.Directory, trimEnabled, trimValue, rootNormalized);
            Results.Add(item);
        }
        HasResults = Results.Count > 0;
        HasNoResults = Results.Count == 0;
        OnPropertyChanged(nameof(ResultsCountDisplay));
        OnPropertyChanged(nameof(ConciseCountDisplay));
        if (!IsScanning)
            StatusText = $"{Results.Count:N0} shown  •  {IndexedCount:N0} indexed";
    }

    private static string ComputeDirectoryDisplay(string directory, bool trimEnabled, string trimValue, string? rootNormalized)
    {
        if (trimEnabled && !string.IsNullOrEmpty(trimValue))
            return directory.Replace(trimValue, "", StringComparison.OrdinalIgnoreCase);

        if (!string.IsNullOrEmpty(rootNormalized))
        {
            var dirNorm = NormalizeDirPath(directory);
            if (string.Equals(dirNorm, rootNormalized, StringComparison.OrdinalIgnoreCase))
                return ".";
            var prefix = rootNormalized.EndsWith(Path.DirectorySeparatorChar)
                ? rootNormalized
                : rootNormalized + Path.DirectorySeparatorChar;
            if (dirNorm.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return dirNorm[prefix.Length..];
        }

        return directory;
    }

    [RelayCommand]
    private void SelectFolder(FolderNode? node)
    {
        ClearHighlightedFolder();
        if (node is null)
        {
            FilterFolderPath = null;
        }
        else
        {
            FilterFolderPath = node.Path;
            node.IsSelected = true;
        }
        RefreshResults();
    }

    public void ClearHighlightedFolder()
    {
        if (_highlightedFolder is not null)
        {
            _highlightedFolder.IsHighlighted = false;
            _highlightedFolder = null;
        }
        HighlightedFolderName = string.Empty;
    }

    public IReadOnlyList<FolderNode> LocateFolderForEntry(FileEntry? entry)
    {
        SelectedResult = entry;
        ClearHighlightedFolder();
        if (entry is null || FolderTree.Count == 0)
            return Array.Empty<FolderNode>();

        var target = FindBestFolderNode(entry.IsDirectory ? entry.FullPath : entry.Directory);
        if (target is null && entry.IsDirectory && !string.IsNullOrWhiteSpace(entry.Directory))
            target = FindBestFolderNode(entry.Directory);

        if (target is null)
            return Array.Empty<FolderNode>();

        var chain = BuildChainToNode(target);
        for (int i = 0; i < chain.Count - 1; i++)
            chain[i].IsExpanded = true;

        target.IsHighlighted = true;
        _highlightedFolder = target;
        HighlightedFolderName = target.Name;
        return chain;
    }

    private FolderNode? FindBestFolderNode(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;

        var current = NormalizeDirPath(path);
        while (!string.IsNullOrEmpty(current))
        {
            if (_folderNodesByPath.TryGetValue(current, out var node))
                return node;

            var parent = Path.GetDirectoryName(current);
            if (string.IsNullOrEmpty(parent) || string.Equals(parent, current, StringComparison.OrdinalIgnoreCase))
                break;
            current = NormalizeDirPath(parent);
        }

        // Fallback when FolderTree was populated outside BuildFolderTree (e.g. unit/render harness).
        var targetNorm = NormalizeDirPath(path);
        return FindNodeRecursive(FolderTree, targetNorm);
    }

    private static FolderNode? FindNodeRecursive(IEnumerable<FolderNode> nodes, string normalizedPath)
    {
        foreach (var node in nodes)
        {
            if (string.Equals(NormalizeDirPath(node.Path), normalizedPath, StringComparison.OrdinalIgnoreCase))
                return node;
            var child = FindNodeRecursive(node.Children, normalizedPath);
            if (child is not null) return child;
        }
        return null;
    }

    private List<FolderNode> BuildChainToNode(FolderNode target)
    {
        if (_folderParents.Count > 0 || FolderTree.Contains(target))
        {
            var chain = new List<FolderNode>();
            var cur = target;
            while (cur is not null)
            {
                chain.Add(cur);
                if (!_folderParents.TryGetValue(cur, out cur))
                    break;
            }
            chain.Reverse();
            if (chain.Count > 0 && FolderTree.Contains(chain[0]))
                return chain;
        }

        var fallback = new List<FolderNode>();
        TryBuildPathRecursive(FolderTree, target, fallback);
        return fallback;
    }

    private static bool TryBuildPathRecursive(IEnumerable<FolderNode> nodes, FolderNode target, List<FolderNode> path)
    {
        foreach (var node in nodes)
        {
            path.Add(node);
            if (ReferenceEquals(node, target) || TryBuildPathRecursive(node.Children, target, path))
                return true;
            path.RemoveAt(path.Count - 1);
        }
        return false;
    }

    private static string NormalizeDirPath(string path)
    {
        var trimmed = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return trimmed.Length == 2 && trimmed[1] == ':' ? trimmed + Path.DirectorySeparatorChar : trimmed;
    }

    [RelayCommand]
    private void ClearFolderFilter()
    {
        FilterFolderPath = null;
        if (SelectedFolder is { } sf) sf.IsSelected = false;
        SelectedFolder = null;
        RefreshResults();
    }

    [RelayCommand]
    private void ApplyExtensionFilter()
    {
        OnPropertyChanged(nameof(ActiveFilterCount));
        OnPropertyChanged(nameof(HasExtensionFilter));
        OnPropertyChanged(nameof(FilterButtonLabel));
        var selected = ExtensionFilters.Where(e => e.IsSelected).ToList();
        ExtensionFilterDisplay = selected.Count == 0
            ? string.Empty
            : string.Join(", ", selected.Take(5).Select(e => e.DisplayName)) + (selected.Count > 5 ? $" +{selected.Count - 5}" : "");
        RefreshResults();
    }

    [RelayCommand]
    private void ClearExtensionFilter()
    {
        foreach (var ef in ExtensionFilters) ef.IsSelected = false;
        ExtensionFilterDisplay = string.Empty;
        OnPropertyChanged(nameof(ActiveFilterCount));
        OnPropertyChanged(nameof(HasExtensionFilter));
        OnPropertyChanged(nameof(FilterButtonLabel));
        RefreshResults();
    }

    [RelayCommand]
    private void ToggleQuickFilter(ExtensionFilter? filter)
    {
        if (filter is null) return;
        filter.IsSelected = !filter.IsSelected;
        ApplyExtensionFilter();
    }

    private void BuildExtensionFilters()
    {
        ExtensionFilters.Clear();
        QuickExtensionFilters.Clear();
        foreach (var (ext, count) in _db.GetDistinctExtensions())
        {
            var ef = new ExtensionFilter { Extension = ext, Count = count };
            ExtensionFilters.Add(ef);
            if (QuickExtensionFilters.Count < 5)
                QuickExtensionFilters.Add(ef);
        }
        ExtensionFilterDisplay = string.Empty;
        OnPropertyChanged(nameof(ActiveFilterCount));
        OnPropertyChanged(nameof(HasExtensionFilter));
        OnPropertyChanged(nameof(FilterButtonLabel));
    }

    private void BuildFolderTree()
    {
        ClearHighlightedFolder();
        FolderTree.Clear();
        _folderNodesByPath.Clear();
        _folderParents.Clear();
        var aggregates = _db.GetDirectoryAggregates();
        if (aggregates.Count == 0) return;

        var nodes = _folderNodesByPath;

        FolderNode GetOrCreate(string path)
        {
            var key = NormalizeDirPath(path);
            if (nodes.TryGetValue(key, out var n)) return n;
            var name = Path.GetFileName(key);
            if (string.IsNullOrEmpty(name)) name = key; // drive root like "C:\"
            n = new FolderNode { Path = key, Name = name };
            nodes[key] = n;
            return n;
        }

        foreach (var (dir, fileCount, totalSize) in aggregates)
        {
            var node = GetOrCreate(dir);
            node.FileCount += fileCount;
            node.TotalSize += totalSize;

            // Walk up to the root, linking parents.
            var current = NormalizeDirPath(dir);
            while (true)
            {
                var parent = Path.GetDirectoryName(current);
                if (string.IsNullOrEmpty(parent) || parent == current) break;
                var parentNode = GetOrCreate(parent);
                var childNode = nodes[current];
                if (!parentNode.Children.Contains(childNode))
                {
                    parentNode.Children.Add(childNode);
                    _folderParents[childNode] = parentNode;
                }
                current = parent;
            }
        }

        // Aggregate counts/sizes from descendants up to ancestors.
        var roots = nodes.Values
            .Where(n => !nodes.Values.Any(p => p.Children.Contains(n)))
            .ToList();

        foreach (var root in roots)
        {
            Aggregate(root);
            SortRecursive(root);
            if (ThemeManager.ExpandTreeOnLoad)
                ExpandAll(root);
            else
                root.IsExpanded = true;
        }

        // If there is exactly one root with one child, auto-expand the child too.
        roots.Sort((a, b) => string.Compare(a.Path, b.Path, StringComparison.OrdinalIgnoreCase));
        foreach (var r in roots) FolderTree.Add(r);
    }

    private static (int count, long size) Aggregate(FolderNode node)
    {
        int count = node.FileCount;
        long size = node.TotalSize;
        foreach (var child in node.Children)
        {
            var (cCount, cSize) = Aggregate(child);
            count += cCount;
            size += cSize;
        }
        node.FileCount = count;
        node.TotalSize = size;
        return (count, size);
    }

    private static void SortRecursive(FolderNode node)
    {
        var sorted = node.Children.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
        node.Children.Clear();
        foreach (var c in sorted)
        {
            node.Children.Add(c);
            SortRecursive(c);
        }
    }

    private static void ExpandAll(FolderNode node)
    {
        node.IsExpanded = true;
        foreach (var c in node.Children) ExpandAll(c);
    }

    public void Dispose() => _db.Dispose();
}
