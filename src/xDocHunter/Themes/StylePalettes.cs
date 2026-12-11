using System.Windows;
using System.Windows.Media;

namespace xDocHunter.Themes;

public enum UiStyle
{
    Swiss,
    Cobalt,
    WarmStudio
}

public sealed record UiStyleInfo(UiStyle Style, string Name, string Description, string Swatch1, string Swatch2, string Swatch3);

/// <summary>
/// Builds frozen palette overlay <see cref="ResourceDictionary"/> instances for each
/// <see cref="UiStyle"/> in Light and Dark modes. Overrides the base theme brushes cleanly
/// via MergedDictionaries[1] without duplicating control templates.
/// </summary>
public static class StylePalettes
{
    public static IReadOnlyList<UiStyleInfo> AllStyles { get; } =
    [
        new(UiStyle.Swiss,      "Swiss Precision",    "Minimalist · Cyan",        "#F8FAFC", "#0E9AAA", "#0F172A"),
        new(UiStyle.Cobalt,     "Cobalt & Amber",     "Navy rail · Cobalt",       "#131F35", "#2563EB", "#F59E0B"),
        new(UiStyle.WarmStudio, "Warm Studio & Teal", "Warm stone · Teal",        "#F4F1EA", "#0F766E", "#C2410C"),
    ];

    public static ResourceDictionary CreateOverlay(UiStyle style, bool isDark)
    {
        var dict = new ResourceDictionary();
        switch (style)
        {
            case UiStyle.Cobalt:
                PopulateCobalt(dict, isDark);
                break;
            case UiStyle.WarmStudio:
                PopulateWarmStudio(dict, isDark);
                break;
            default:
                PopulateSwiss(dict, isDark);
                break;
        }
        return dict;
    }

    private static void PopulateSwiss(ResourceDictionary d, bool dark)
    {
        if (!dark)
        {
            SetCore(d,
                bg: "#F8FAFC", surface: "#FFFFFF", card: "#FFFFFF", cardHover: "#F1F5F9",
                input: "#FFFFFF", fg: "#0F172A", muted: "#475569", subtle: "#64748B",
                border: "#E2E8F0", borderStrong: "#CBD5E1",
                primary: "#0E9AAA", primaryHover: "#0B8290", primarySoft: "#E0F7FA", primaryFg: "#FFFFFF",
                secondary: "#F1F5F9", secondaryHover: "#E2E8F0",
                accent: "#6D28D9", altRow: "#F8FAFC", headerRow: "#F4F7FA");

            SetExtras(d,
                warm: "#0E9AAA", warmFg: "#FFFFFF", warmSoft: "#E0F7FA", warmInk: "#0B7A88",
                railBg: "#F4F7FA", railEl: "#FFFFFF", railHover: "#F1F5F9", railBorder: "#E2E8F0",
                railFg: "#0F172A", railMuted: "#64748B", railFollowBg: "#E0F7FA", railFollowBorder: "#0E9AAA", railFollowText: "#0F172A",
                codeBg: "#E2E8F0", codeFg: "#334155", docBg: "#E2E8F0", docFg: "#334155",
                markupBg: "#E2E8F0", markupFg: "#334155", binBg: "#E2E8F0", binFg: "#475569",
                folderBg: "#E0F7FA", folderFg: "#0B7A88");
        }
        else
        {
            SetCore(d,
                bg: "#090E17", surface: "#0F1624", card: "#0F1624", cardHover: "#172135",
                input: "#090E17", fg: "#E5E7EB", muted: "#CBD5E1", subtle: "#94A3B8",
                border: "#1C263B", borderStrong: "#2A3854",
                primary: "#22D3EE", primaryHover: "#06B6D4", primarySoft: "#0E3A44", primaryFg: "#08121E",
                secondary: "#162033", secondaryHover: "#1E2B44",
                accent: "#A78BFA", altRow: "#0D1422", headerRow: "#0C121E");

            SetExtras(d,
                warm: "#22D3EE", warmFg: "#08121E", warmSoft: "#0E3A44", warmInk: "#22D3EE",
                railBg: "#0C121E", railEl: "#0F1624", railHover: "#172135", railBorder: "#1C263B",
                railFg: "#E5E7EB", railMuted: "#94A3B8", railFollowBg: "#0E3A44", railFollowBorder: "#22D3EE", railFollowText: "#E5E7EB",
                codeBg: "#162033", codeFg: "#CBD5E1", docBg: "#162033", docFg: "#CBD5E1",
                markupBg: "#162033", markupFg: "#CBD5E1", binBg: "#162033", binFg: "#94A3B8",
                folderBg: "#0E3A44", folderFg: "#22D3EE");
        }
    }

    private static void PopulateCobalt(ResourceDictionary d, bool dark)
    {
        if (!dark)
        {
            SetCore(d,
                bg: "#F3F6FB", surface: "#FFFFFF", card: "#FFFFFF", cardHover: "#EEF3FA",
                input: "#F3F6FB", fg: "#0F172A", muted: "#334155", subtle: "#64748B",
                border: "#E2E8F0", borderStrong: "#CBD5E1",
                primary: "#2563EB", primaryHover: "#1D4ED8", primarySoft: "#DBEAFE", primaryFg: "#FFFFFF",
                secondary: "#EEF3FA", secondaryHover: "#E2E8F0",
                accent: "#7C3AED", altRow: "#F8FAFD", headerRow: "#F8FAFD");

            SetExtras(d,
                warm: "#D97706", warmFg: "#FFFFFF", warmSoft: "#FEF3C7", warmInk: "#92400E",
                railBg: "#131F35", railEl: "#1B2B47", railHover: "#233659", railBorder: "#2A3B5C",
                railFg: "#F1F5F9", railMuted: "#94A3B8", railFollowBg: "#332A16", railFollowBorder: "#F59E0B", railFollowText: "#FCD34D",
                codeBg: "#DBEAFE", codeFg: "#1E40AF", docBg: "#FEF3C7", docFg: "#92400E",
                markupBg: "#DBEAFE", markupFg: "#1E40AF", binBg: "#EDE9FE", binFg: "#6D28D9",
                folderBg: "#CCFBF1", folderFg: "#0F766E");
        }
        else
        {
            SetCore(d,
                bg: "#0D1526", surface: "#111B30", card: "#111B30", cardHover: "#192642",
                input: "#0D1526", fg: "#F1F5F9", muted: "#CBD5E1", subtle: "#94A3B8",
                border: "#1E2C47", borderStrong: "#2C3F63",
                primary: "#3B82F6", primaryHover: "#60A5FA", primarySoft: "#1B3057", primaryFg: "#FFFFFF",
                secondary: "#18243E", secondaryHover: "#213152",
                accent: "#A78BFA", altRow: "#0F182B", headerRow: "#0E1729");

            SetExtras(d,
                warm: "#FBBF24", warmFg: "#0F172A", warmSoft: "#362C12", warmInk: "#FDE68A",
                railBg: "#0A1120", railEl: "#121D33", railHover: "#1A2844", railBorder: "#1E2C47",
                railFg: "#F1F5F9", railMuted: "#94A3B8", railFollowBg: "#332A12", railFollowBorder: "#FBBF24", railFollowText: "#FDE68A",
                codeBg: "#1B3057", codeFg: "#93C5FD", docBg: "#362C12", docFg: "#FDE68A",
                markupBg: "#1B3057", markupFg: "#93C5FD", binBg: "#2C1D4E", binFg: "#C4B5FD",
                folderBg: "#113834", folderFg: "#5EEAD4");
        }
    }

    private static void PopulateWarmStudio(ResourceDictionary d, bool dark)
    {
        if (!dark)
        {
            SetCore(d,
                bg: "#F4F1EA", surface: "#FFFDF9", card: "#FFFDF9", cardHover: "#EAE5DA",
                input: "#F4F1EA", fg: "#1C1917", muted: "#44403C", subtle: "#78716C",
                border: "#E3DDD0", borderStrong: "#CCC3B2",
                primary: "#0F766E", primaryHover: "#0D5F59", primarySoft: "#CCFBF1", primaryFg: "#FFFFFF",
                secondary: "#EFECE3", secondaryHover: "#E5DFD2",
                accent: "#C2410C", altRow: "#FAF7F0", headerRow: "#EFECE3");

            SetExtras(d,
                warm: "#C2410C", warmFg: "#FFFFFF", warmSoft: "#FFEDD5", warmInk: "#9A3412",
                railBg: "#FFFDF9", railEl: "#EFECE3", railHover: "#EAE5DA", railBorder: "#E3DDD0",
                railFg: "#1C1917", railMuted: "#78716C", railFollowBg: "#CCFBF1", railFollowBorder: "#0F766E", railFollowText: "#115E59",
                codeBg: "#E0E7FF", codeFg: "#4338CA", docBg: "#DCFCE7", docFg: "#15803D",
                markupBg: "#FFEDD5", markupFg: "#9A3412", binBg: "#F3E8FF", binFg: "#7E22CE",
                folderBg: "#CCFBF1", folderFg: "#115E59");
        }
        else
        {
            SetCore(d,
                bg: "#141210", surface: "#1C1917", card: "#1C1917", cardHover: "#292420",
                input: "#141210", fg: "#F5F5F4", muted: "#D6D3D1", subtle: "#A8A29E",
                border: "#2E2924", borderStrong: "#443C35",
                primary: "#2DD4BF", primaryHover: "#14B8A6", primarySoft: "#113834", primaryFg: "#0D1917",
                secondary: "#26211D", secondaryHover: "#332C26",
                accent: "#FB923C", altRow: "#181512", headerRow: "#221E1B");

            SetExtras(d,
                warm: "#FB923C", warmFg: "#141210", warmSoft: "#382315", warmInk: "#FDBA74",
                railBg: "#1C1917", railEl: "#221E1B", railHover: "#292420", railBorder: "#2E2924",
                railFg: "#F5F5F4", railMuted: "#A8A29E", railFollowBg: "#113834", railFollowBorder: "#2DD4BF", railFollowText: "#5EEAD4",
                codeBg: "#252B4A", codeFg: "#A5B4FC", docBg: "#153624", docFg: "#86EFAC",
                markupBg: "#382315", markupFg: "#FDBA74", binBg: "#321C47", binFg: "#D8B4FE",
                folderBg: "#113834", folderFg: "#5EEAD4");
        }
    }

    private static void SetCore(
        ResourceDictionary d,
        string bg, string surface, string card, string cardHover, string input,
        string fg, string muted, string subtle, string border, string borderStrong,
        string primary, string primaryHover, string primarySoft, string primaryFg,
        string secondary, string secondaryHover, string accent, string altRow, string headerRow)
    {
        d["BackgroundBrush"]         = Brush(bg);
        d["SurfaceBrush"]            = Brush(surface);
        d["CardBrush"]               = Brush(card);
        d["CardHoverBrush"]          = Brush(cardHover);
        d["InputBrush"]              = Brush(input);
        d["ForegroundBrush"]         = Brush(fg);
        d["MutedBrush"]              = Brush(muted);
        d["SubtleBrush"]             = Brush(subtle);
        d["BorderBrush"]             = Brush(border);
        d["BorderStrongBrush"]       = Brush(borderStrong);
        d["PrimaryBrush"]            = Brush(primary);
        d["PrimaryHoverBrush"]       = Brush(primaryHover);
        d["PrimarySoftBrush"]        = Brush(primarySoft);
        d["PrimaryForegroundBrush"]  = Brush(primaryFg);
        d["SecondaryBrush"]          = Brush(secondary);
        d["SecondaryHoverBrush"]     = Brush(secondaryHover);
        d["AccentBrush"]             = Brush(accent);
        d["AlternatingRowBrush"]     = Brush(altRow);
        d["HeaderRowBrush"]          = Brush(headerRow);
    }

    private static void SetExtras(
        ResourceDictionary d,
        string warm, string warmFg, string warmSoft, string warmInk,
        string railBg, string railEl, string railHover, string railBorder,
        string railFg, string railMuted, string railFollowBg, string railFollowBorder, string railFollowText,
        string codeBg, string codeFg, string docBg, string docFg,
        string markupBg, string markupFg, string binBg, string binFg,
        string folderBg, string folderFg)
    {
        d["WarmAccentBrush"]           = Brush(warm);
        d["WarmAccentForegroundBrush"] = Brush(warmFg);
        d["WarmAccentSoftBrush"]       = Brush(warmSoft);
        d["WarmAccentInkBrush"]    = Brush(warmInk);
        d["RailBackgroundBrush"]   = Brush(railBg);
        d["RailElevatedBrush"]     = Brush(railEl);
        d["RailHoverBrush"]        = Brush(railHover);
        d["RailBorderBrush"]       = Brush(railBorder);
        d["RailForegroundBrush"]   = Brush(railFg);
        d["RailMutedBrush"]        = Brush(railMuted);
        d["RailFollowBgBrush"]     = Brush(railFollowBg);
        d["RailFollowBorderBrush"] = Brush(railFollowBorder);
        d["RailFollowTextBrush"]   = Brush(railFollowText);
        d["BadgeCodeBg"]           = Brush(codeBg);
        d["BadgeCodeFg"]           = Brush(codeFg);
        d["BadgeDocBg"]            = Brush(docBg);
        d["BadgeDocFg"]            = Brush(docFg);
        d["BadgeMarkupBg"]         = Brush(markupBg);
        d["BadgeMarkupFg"]         = Brush(markupFg);
        d["BadgeBinBg"]            = Brush(binBg);
        d["BadgeBinFg"]            = Brush(binFg);
        d["BadgeFolderBg"]         = Brush(folderBg);
        d["BadgeFolderFg"]         = Brush(folderFg);
    }

    private static SolidColorBrush Brush(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
}
