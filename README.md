<div align="center">
  <img src="src/xDocHunter/Assets/Icons/app-icon.png" alt="xDocHunter Logo" width="140" />
  <h1>xDocHunter</h1>
  <p>A WPF desktop app (.NET 8, win-x64) for indexing and searching files by <strong>name</strong> or <strong>content</strong>.</p>
</div>

It extracts text from PDFs, Office documents, code files, and 40+ plain-text formats, then stores everything in a local SQLite index for fast full-text search.

## Features

- **Filename mode** — fast scan, search by file name and path
- **Content mode** — extracts and indexes text from PDFs, DOCX, XLSX, PPTX, and 40+ formats
- Save and load indexes as `.nfindex` (SQLite) or `.nfindex.json`
- Built-in PDF viewer (WebView2)
- Dark and light themes
- Folder tree sidebar, file-type presets, custom extension filters

## Build & Run

```bash
# Build
dotnet build src/xDocHunter/xDocHunter.csproj

# Run
dotnet run --project src/xDocHunter/xDocHunter.csproj

# Publish self-contained single-file exe
dotnet publish src/xDocHunter/xDocHunter.csproj -c Release
```

## Tech Stack

- .NET 8 / WPF (win-x64)
- SQLite with WAL + FTS5 (`Microsoft.Data.Sqlite`)
- MVVM via `CommunityToolkit.Mvvm`
- PDF extraction: `PdfPig`
- Office extraction: `DocumentFormat.OpenXml`
- PDF viewer: `Microsoft.Web.WebView2`

---

## Author & Developer

- **Lead Developer**: **Lex**
- **GitHub**: [@iamlexxx](https://github.com/iamlexxx)
- **Official Repository**: [https://github.com/iamlexxx/xDocHunter](https://github.com/iamlexxx/xDocHunter)

---

## Credits & Open-Source Acknowledgments

While the shipping `xDocHunter` desktop executable bundles a self-contained .NET 8 / WPF runtime for Windows (`win-x64`) along with the NuGet packages and fonts listed below, this project builds upon the following open-source projects, tooling, and open standards:

| Project / Standard | Usage | Repository / Source | License |
|---|---|---|---|
| **.NET 8 & WPF** | Core application runtime, BCL & Windows desktop UI framework | [dotnet/runtime](https://github.com/dotnet/runtime) / [dotnet/wpf](https://github.com/dotnet/wpf) | MIT License |
| **CommunityToolkit.Mvvm** (`8.4.0`) | MVVM source-generated observable properties & commands | [CommunityToolkit/dotnet](https://github.com/CommunityToolkit/dotnet) | MIT License |
| **Microsoft.Data.Sqlite** (`9.0.0`) | Local SQLite database provider (WAL + FTS5) | [dotnet/efcore](https://github.com/dotnet/efcore) | MIT License |
| **SQLitePCLRaw & SQLite** (`2.1.10`) | Native `e_sqlite3` bindings & SQLite engine *(transitive via `Microsoft.Data.Sqlite`)* | [ericsink/SQLitePCL.raw](https://github.com/ericsink/SQLitePCL.raw) / [sqlite.org](https://www.sqlite.org/) | Apache-2.0 / Public Domain |
| **PdfPig** (`0.1.14`) | PDF text extraction for content indexing | [UglyToad/PdfPig](https://github.com/UglyToad/PdfPig) | Apache-2.0 |
| **DocumentFormat.OpenXml** (`3.2.0`) | DOCX, XLSX, and PPTX text extraction *(includes `System.IO.Packaging`)* | [dotnet/Open-XML-SDK](https://github.com/dotnet/Open-XML-SDK) | MIT License |
| **Microsoft.Web.WebView2** (`1.0.2903.40`) | Embedded read-only PDF viewer control | [Microsoft Edge WebView2](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) | BSD-3-Clause *(see notices)* |
| **Inter** | Bundled UI typeface | [rsms/inter](https://github.com/rsms/inter) | SIL OFL 1.1 |
| **JetBrains Mono** | Bundled monospace typeface for paths & mode badges | [JetBrains/JetBrainsMono](https://github.com/JetBrains/JetBrainsMono) | SIL OFL 1.1 |
| **xUnit & Microsoft.NET.Test.Sdk** | Automated test suite in [`tests/`](tests/) *(dev/test only)* | [xunit/xunit](https://github.com/xunit/xunit) / [microsoft/vstest](https://github.com/microsoft/vstest) | Apache-2.0 / MIT |
| **PDF & Office Open XML** | Document formats parsed during content indexing | ISO 32000 / ECMA-376 | Open Standards |

See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for full upstream copyright statements, license texts, and required notices.

---

## License & Disclaimer

This project is open source and licensed under the [MIT License](LICENSE).

> **Disclaimer:** This software is shared freely as open source and is provided **"AS IS"** without warranty of any kind. **Use it at your own risk** — the author is not liable for any system issues, indexing inaccuracies, missed search results, data loss, or damages resulting from running this software on your device.
