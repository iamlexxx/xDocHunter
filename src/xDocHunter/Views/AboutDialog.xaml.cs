using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;

namespace xDocHunter.Views;

public partial class AboutDialog : Window
{
    private const string RepoUrl = "https://github.com/iamlexxx/xDocHunter";
    // Update check URL — host a JSON file with {"version":"1.x.x","description":"What's new"} at this address to enable updates.
    private const string UpdateCheckUrl = "https://raw.githubusercontent.com/iamlexxx/xDocHunter/main/version.json";

    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(8) };
    private static readonly Version _current = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0);

    public AboutDialog()
    {
        InitializeComponent();
        var versionLabel = $"v{_current.Major}.{_current.Minor}.{_current.Build}";
        VersionText.Text = $"Installed version: {versionLabel}";
        FooterText.Text = $"© {DateTime.Now.Year} Lex · MIT License · {versionLabel}";
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
            Close();
    }

    private void OpenRepo_Click(object sender, RoutedEventArgs e) => OpenExternalUrl(RepoUrl);

    private void OpenCredits_Click(object sender, RoutedEventArgs e)
    {
        new CreditsDialog { Owner = this }.ShowDialog();
    }

    internal static void OpenExternalUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            return;

        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
            // Ignore shell launch errors if no default browser is configured.
        }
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
                        ? $"New version v{latest.Major}.{latest.Minor}.{latest.Build} is available!"
                        : $"New version v{latest.Major}.{latest.Minor}.{latest.Build} is available! — {notes}";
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
