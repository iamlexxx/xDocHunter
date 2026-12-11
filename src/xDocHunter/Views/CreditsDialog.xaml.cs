using System.Windows;
using System.Windows.Input;
using System.Windows.Navigation;

namespace xDocHunter.Views;

public partial class CreditsDialog : Window
{
    private sealed record SpecItem(string Label, string Value);
    private sealed record CreditItem(string Name, string Usage, string Url, string License);

    private static readonly SpecItem[] Specs =
    [
        new("Runtime & UI", ".NET 8.0 / WPF (Self-Contained, win-x64)"),
        new("Index Storage", "SQLite (WAL Mode + FTS5 Unicode61)"),
        new("Text Extraction", "PDF, DOCX, XLSX, PPTX & 40+ Plain-Text Formats"),
        new("Built-in Viewer", "Microsoft Edge WebView2 (Read-Only)"),
        new("Safety Model", "Strictly Read-Only (No File Modification)"),
        new("Author & License", "Lex (@iamlexxx) · MIT Open Source License"),
    ];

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

    public CreditsDialog()
    {
        InitializeComponent();
        SpecsList.ItemsSource = Specs;
        CreditsList.ItemsSource = Credits;
        FooterText.Text = $"© {DateTime.Now.Year} Lex · MIT Open Source License";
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

    private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        AboutDialog.OpenExternalUrl(e.Uri.AbsoluteUri);
        e.Handled = true;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
