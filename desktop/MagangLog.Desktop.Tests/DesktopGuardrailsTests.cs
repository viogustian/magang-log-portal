using System.Text.RegularExpressions;
using MagangLog.Desktop.Theme;
using Xunit;

namespace MagangLog.Desktop.Tests;

/// <summary>
/// Automated static guardrails enforcing DESIGN.md, antislop rules, and complete Gemini API removal
/// across desktop production code.
/// </summary>
public class DesktopGuardrailsTests
{
    private static readonly Regex EmDashRegex = new("\u2014", RegexOptions.Compiled);
    private static readonly Regex EmojiRegex = new(
        @"[\u2139\u23F0\u23F3\u2600-\u27BF\u2B50\u2B55]|[\uD83C-\uDBFF][\uDC00-\uDFFF]",
        RegexOptions.Compiled);
    private static readonly Regex RawColorRegex = new(
        @"\bColor\.(LightGreen|LightGoldenrodYellow|LightGray|LightCoral|Red)\b",
        RegexOptions.Compiled);

    private static readonly string[] ForbiddenGeminiTokens =
    [
        "GEMINI_API_KEY",
        "TestGemini",
        "GeminiCredentialsCard",
        "/api/setup/test-gemini",
        "/api/setup/gemini-models",
        "/api/setup/delete-gemini-key"
    ];

    private static string GetDesktopProductionDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "desktop", "MagangLog.Desktop");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate desktop/MagangLog.Desktop directory from test base path.");
    }

    private static IEnumerable<(string RelativePath, string Content)> EnumerateProductionCsFiles()
    {
        var root = GetDesktopProductionDir();
        foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.StartsWith($"bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) ||
                relative.StartsWith($"obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            yield return (relative, File.ReadAllText(file));
        }
    }

    [Fact]
    public void ProductionCode_ContainsNoEmDashes()
    {
        var violations = new List<string>();
        foreach (var (rel, content) in EnumerateProductionCsFiles())
        {
            if (EmDashRegex.IsMatch(content))
            {
                violations.Add(rel);
            }
        }
        Assert.Empty(violations);
    }

    [Fact]
    public void ProductionCode_ContainsNoDecorativeEmojis()
    {
        var violations = new List<string>();
        foreach (var (rel, content) in EnumerateProductionCsFiles())
        {
            if (EmojiRegex.IsMatch(content))
            {
                violations.Add(rel);
            }
        }
        Assert.Empty(violations);
    }

    [Fact]
    public void ProductionCode_ContainsNoRawWinFormsColors()
    {
        var violations = new List<string>();
        foreach (var (rel, content) in EnumerateProductionCsFiles())
        {
            var match = RawColorRegex.Match(content);
            if (match.Success)
            {
                violations.Add($"{rel}: {match.Value}");
            }
        }
        Assert.Empty(violations);
    }

    [Fact]
    public void ProductionCode_ContainsNoLegacyGeminiReferences()
    {
        var violations = new List<string>();
        foreach (var (rel, content) in EnumerateProductionCsFiles())
        {
            foreach (var token in ForbiddenGeminiTokens)
            {
                if (content.Contains(token, StringComparison.OrdinalIgnoreCase))
                {
                    violations.Add($"{rel}: {token}");
                }
            }
        }
        Assert.Empty(violations);
    }

    [Fact]
    public void AppTheme_AllSemanticAndCorePairsMeetWcagAA()
    {
        var pairs = new (string Name, Color Fg, Color Bg)[]
        {
            ("InkPrimary on Canvas", AppTheme.InkPrimary, AppTheme.Canvas),
            ("InkPrimary on Surface", AppTheme.InkPrimary, AppTheme.Surface),
            ("InkPrimary on SurfaceSubtle", AppTheme.InkPrimary, AppTheme.SurfaceSubtle),
            ("InkSecondary on Canvas", AppTheme.InkSecondary, AppTheme.Canvas),
            ("InkSecondary on Surface", AppTheme.InkSecondary, AppTheme.Surface),
            ("InkSecondary on SurfaceSubtle", AppTheme.InkSecondary, AppTheme.SurfaceSubtle),
            ("InkMuted on Canvas", AppTheme.InkMuted, AppTheme.Canvas),
            ("InkMuted on Surface", AppTheme.InkMuted, AppTheme.Surface),
            ("InkMuted on SurfaceSubtle", AppTheme.InkMuted, AppTheme.SurfaceSubtle),
            ("OnPrimary on NavyPrimary", AppTheme.OnPrimary, AppTheme.NavyPrimary),
            ("OnPrimary on NavyHover", AppTheme.OnPrimary, AppTheme.NavyHover),
            ("OnPrimary on NavyPressed", AppTheme.OnPrimary, AppTheme.NavyPressed),
            ("NavyPrimary on NavySoftBg", AppTheme.NavyPrimary, AppTheme.NavySoftBg),
            ("InkPrimary on NavySoftBg", AppTheme.InkPrimary, AppTheme.NavySoftBg),
            ("OnPrimary on TealAccent", AppTheme.OnPrimary, AppTheme.TealAccent),
            ("OnPrimary on TealHover", AppTheme.OnPrimary, AppTheme.TealHover),
            ("OnPrimary on TealPressed", AppTheme.OnPrimary, AppTheme.TealPressed),
            ("Success Ink on Bg", AppTheme.Success.Ink, AppTheme.Success.Background),
            ("Info Ink on Bg", AppTheme.Info.Ink, AppTheme.Info.Background),
            ("Warning Ink on Bg", AppTheme.Warning.Ink, AppTheme.Warning.Background),
            ("Danger Ink on Bg", AppTheme.Danger.Ink, AppTheme.Danger.Background),
            ("DangerText on Canvas", AppTheme.DangerText, AppTheme.Canvas),
            ("DangerText on Surface", AppTheme.DangerText, AppTheme.Surface),
            ("Neutral Ink on Bg", AppTheme.Neutral.Ink, AppTheme.Neutral.Background),
            ("InkMuted on Neutral", AppTheme.InkMuted, AppTheme.Neutral.Background),
            ("InkPrimary on Border", AppTheme.InkPrimary, AppTheme.Border),
            ("InkSecondary on Border", AppTheme.InkSecondary, AppTheme.Border)
        };

        foreach (var (name, fg, bg) in pairs)
        {
            var ratio = AppTheme.GetContrastRatio(fg, bg);
            Assert.True(ratio >= 4.5, $"{name} contrast ratio {ratio:F2}:1 is below WCAG AA 4.5:1.");
        }
    }
}
