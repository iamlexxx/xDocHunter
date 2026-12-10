using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Navigation;

namespace xDocHunter.Views;

public partial class AboutDialog : Window
{
    private sealed record CreditItem(string Name, string Usage, string Url, string License);

    // Update check URL — host a JSON file with {"version":"1.x.x","description":"What's new"} at this address to enable updates.
    private const string UpdateCheckUrl = "https://raw.githubusercontent.com/iamlexxx/xDocHunter/main/version.json";

    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(8) };
    private static readonly Version _current = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0);

    private static readonly CreditItem[] Credits =
    [
        new(".NET 8 & WPF", "Core application runtime, BCL & Windows desktop UI framework", "https://github.com/dotnet/runtime", "MIT"),
        new("CommunityToolkit.Mvvm (8.4.0)", "MVVM source-generated observable properties & commands", "https://github.com/CommunityToolkit/dotnet", "MIT"),
        new("Microsoft.Data.Sqlite (9.0.0)", "Local SQLite database provider (WAL + FTS5)", "https://github.com/dotnet/efcore", "MIT"),
        new("SQLitePCLRaw & SQLite (2.1.10)", "Native e_sqlite3 bindings & SQLite engine", "https://github.com/ericsink/SQLitePCL.raw", "Apache-2.0 / Public Domain"),
        new("PdfPig (0.1.14)", "PDF text extraction for content indexing", "https://github.com/UglyToad/PdfPig", "Apache-2.0"),
        new("DocumentFormat.OpenXml (3.2.0)", "DOCX, XLSX, and PPTX text extraction", "https://github.com/dotnet/Open-XML-SDK", "MIT"),
        new("Microsoft.Web.WebView2 (1.0.2903.40)", "Embedded read-only PDF viewer control", "https://developer.microsoft.com/en-us/microsoft-edge/webview2/", "BSD-3-Clause"),
        new("Inter", "Bundled UI typeface", "https://github.com/rsms/inter", "SIL OFL 1.1"),
        new("JetBrains Mono", "Bundled monospace typeface for paths & badges", "https://github.com/JetBrains/JetBrainsMono", "SIL OFL 1.1"),
        new("xUnit & Microsoft.NET.Test.Sdk", "Automated test suite (dev/test only)", "https://github.com/xunit/xunit", "Apache-2.0 / MIT"),
        new("PDF & Office Open XML", "Document standards parsed during content indexing", "https://www.iso.org/standard/75839.html", "Open Standards"),
    ];

    public AboutDialog()
    {
        InitializeComponent();
        VersionText.Text = $"Version {_current.Major}.{_current.Minor}.{_current.Build}";
        CopyrightText.Text = $"© {DateTime.Now.Year} Lex · MIT Open Source License";
        CreditsList.ItemsSource = Credits;
    }

    private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        if (e.Uri is not { Scheme: "https" })
            return;

        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
            // Ignore shell launch errors if no default browser is configured.
        }
        e.Handled = true;
    }

    private async void CheckUpdate_Click(object sender, RoutedEventArgs e)
    {
        CheckUpdateButton.IsEnabled = false;
        UpdateStatusText.Text = "Checking for updates…";
        UpdateStatusText.Foreground = FindResource("SubtleBrush") as System.Windows.Media.Brush;

        try
        {
            var json = await _http.GetStringAsync(UpdateCheckUrl);
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("version", out var vProp)
                && Version.TryParse(vProp.GetString(), out var latest))
            {
                if (latest > _current)
                {
                    var notes = doc.RootElement.TryGetProperty("description", out var dProp)
                        ? dProp.GetString() : null;
                    UpdateStatusText.Text = string.IsNullOrWhiteSpace(notes)
                        ? $"New version {latest.Major}.{latest.Minor}.{latest.Build} is available!"
                        : $"New version {latest.Major}.{latest.Minor}.{latest.Build} is available! — {notes}";
                    UpdateStatusText.Foreground = FindResource("PrimaryBrush") as System.Windows.Media.Brush;
                }
                else
                {
                    UpdateStatusText.Text = "You're up to date.";
                    UpdateStatusText.Foreground = FindResource("SubtleBrush") as System.Windows.Media.Brush;
                }
            }
            else
            {
                UpdateStatusText.Text = "Could not read version info.";
            }
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            UpdateStatusText.Text = "Update info not found. Check back later.";
        }
        catch
        {
            UpdateStatusText.Text = "Unable to check — no connection or server unavailable.";
        }
        finally
        {
            CheckUpdateButton.IsEnabled = true;
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
