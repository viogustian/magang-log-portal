using System.Drawing;
using System.Windows.Forms;
using MagangLog.Desktop.Theme;
using Xunit;

namespace MagangLog.Desktop.Tests;

public class AppThemeTests
{
    public static IEnumerable<object[]> WcagAaPairs()
    {
        // Primary inks on neutral surfaces
        yield return new object[] { "InkPrimary on Canvas", AppTheme.InkPrimary, AppTheme.Canvas };
        yield return new object[] { "InkPrimary on Surface", AppTheme.InkPrimary, AppTheme.Surface };
        yield return new object[] { "InkPrimary on SurfaceSubtle", AppTheme.InkPrimary, AppTheme.SurfaceSubtle };
        yield return new object[] { "InkSecondary on Canvas", AppTheme.InkSecondary, AppTheme.Canvas };
        yield return new object[] { "InkSecondary on Surface", AppTheme.InkSecondary, AppTheme.Surface };
        yield return new object[] { "InkSecondary on SurfaceSubtle", AppTheme.InkSecondary, AppTheme.SurfaceSubtle };
        yield return new object[] { "InkMuted on Surface", AppTheme.InkMuted, AppTheme.Surface };
        yield return new object[] { "InkMuted on Canvas", AppTheme.InkMuted, AppTheme.Canvas };
        yield return new object[] { "InkMuted on SurfaceSubtle", AppTheme.InkMuted, AppTheme.SurfaceSubtle };

        // Core Deep Navy button states and soft background
        yield return new object[] { "OnPrimary on NavyPrimary", AppTheme.OnPrimary, AppTheme.NavyPrimary };
        yield return new object[] { "OnPrimary on NavyHover", AppTheme.OnPrimary, AppTheme.NavyHover };
        yield return new object[] { "OnPrimary on NavyPressed", AppTheme.OnPrimary, AppTheme.NavyPressed };
        yield return new object[] { "NavyPrimary on NavySoftBg", AppTheme.NavyPrimary, AppTheme.NavySoftBg };

        // Deliberate Forest Teal accent states
        yield return new object[] { "OnPrimary on TealAccent", AppTheme.OnPrimary, AppTheme.TealAccent };
        yield return new object[] { "OnPrimary on TealHover", AppTheme.OnPrimary, AppTheme.TealHover };
        yield return new object[] { "OnPrimary on TealPressed", AppTheme.OnPrimary, AppTheme.TealPressed };
        yield return new object[] { "TealAccent on Surface", AppTheme.TealAccent, AppTheme.Surface };

        // Semantic status pairs
        yield return new object[] { "Success Ink on Bg", AppTheme.Success.Ink, AppTheme.Success.Background };
        yield return new object[] { "Info Ink on Bg", AppTheme.Info.Ink, AppTheme.Info.Background };
        yield return new object[] { "Warning Ink on Bg", AppTheme.Warning.Ink, AppTheme.Warning.Background };
        yield return new object[] { "Danger Ink on Bg", AppTheme.Danger.Ink, AppTheme.Danger.Background };
        yield return new object[] { "DangerText on Canvas", AppTheme.DangerText, AppTheme.Canvas };
        yield return new object[] { "DangerText on Surface", AppTheme.DangerText, AppTheme.Surface };
        yield return new object[] { "DangerText on SurfaceSubtle", AppTheme.DangerText, AppTheme.SurfaceSubtle };
        yield return new object[] { "Neutral Ink on Bg", AppTheme.Neutral.Ink, AppTheme.Neutral.Background };
        yield return new object[] { "Disabled InkMuted on Neutral Bg", AppTheme.InkMuted, AppTheme.Neutral.Background };
    }

    [Theory]
    [MemberData(nameof(WcagAaPairs))]
    public void AllThemeColorPairs_MeetWcagAaContrast(string label, Color foreground, Color background)
    {
        double ratio = AppTheme.GetContrastRatio(foreground, background);
        Assert.True(
            ratio >= 4.5,
            $"Contrast pair '{label}' failed WCAG AA: {ratio:F2}:1 (expected >= 4.5:1)");
    }

    [Fact]
    public void TypographyScale_UsesSegoeUiWithExpectedHierarchy()
    {
        Font[] fonts =
        {
            AppTheme.Title,
            AppTheme.SectionHeading,
            AppTheme.CardTitle,
            AppTheme.Body,
            AppTheme.BodyCompact,
            AppTheme.Caption,
            AppTheme.CaptionBold
        };

        foreach (var font in fonts)
        {
            Assert.Equal("Segoe UI", font.Name);
        }

        Assert.True(AppTheme.Title.SizeInPoints > AppTheme.SectionHeading.SizeInPoints);
        Assert.True(AppTheme.SectionHeading.SizeInPoints > AppTheme.CardTitle.SizeInPoints);
        Assert.Equal(FontStyle.Bold, AppTheme.Title.Style);
        Assert.Equal(FontStyle.Bold, AppTheme.SectionHeading.Style);
        Assert.Equal(FontStyle.Bold, AppTheme.CardTitle.Style);
        Assert.Equal(FontStyle.Regular, AppTheme.Body.Style);
        Assert.Equal(FontStyle.Bold, AppTheme.CaptionBold.Style);
    }

    [Fact]
    public void ButtonHelpers_ApplyTokensHoverPressedAndDisabledStates()
    {
        using var primary = new Button { Text = "Lanjut" };
        AppTheme.StylePrimaryButton(primary);
        Assert.Equal(AppTheme.NavyPrimary, primary.BackColor);
        Assert.Equal(AppTheme.OnPrimary, primary.ForeColor);
        Assert.Equal(AppTheme.NavyHover, primary.FlatAppearance.MouseOverBackColor);
        Assert.Equal(AppTheme.NavyPressed, primary.FlatAppearance.MouseDownBackColor);
        Assert.Equal(Cursors.Hand, primary.Cursor);

        primary.Enabled = false;
        Assert.Equal(AppTheme.Neutral.Background, primary.BackColor);
        Assert.Equal(AppTheme.InkMuted, primary.ForeColor);
        Assert.Equal(Cursors.Default, primary.Cursor);

        using var accent = new Button { Text = "Setujui & Kirim ke Portal" };
        AppTheme.StyleAccentButton(accent);
        Assert.Equal(AppTheme.TealAccent, accent.BackColor);
        Assert.Equal(AppTheme.TealHover, accent.FlatAppearance.MouseOverBackColor);
        Assert.Equal(AppTheme.TealPressed, accent.FlatAppearance.MouseDownBackColor);

        using var secondary = new Button { Text = "Pengaturan" };
        AppTheme.StyleSecondaryButton(secondary);
        Assert.Equal(AppTheme.Surface, secondary.BackColor);
        Assert.Equal(AppTheme.InkPrimary, secondary.ForeColor);
        Assert.Equal(AppTheme.BorderStrong, secondary.FlatAppearance.BorderColor);

        using var iconBtn = new Button { Text = "<" };
        AppTheme.StyleIconButton(iconBtn, "Bulan sebelumnya");
        Assert.Equal("Bulan sebelumnya", iconBtn.AccessibleName);
        Assert.Equal(Cursors.Hand, iconBtn.Cursor);
    }

    [Fact]
    public void StatusPillAndCardHelpers_ApplyExpectedVisualTokens()
    {
        using var pill = new Label();
        AppTheme.StyleStatusPill(pill, AppTheme.Success, "Terkirim");
        Assert.Equal("Terkirim", pill.Text);
        Assert.Equal(AppTheme.Success.Background, pill.BackColor);
        Assert.Equal(AppTheme.Success.Ink, pill.ForeColor);
        Assert.Equal(AppTheme.CaptionBold, pill.Font);

        using var card = new Panel { Size = new Size(200, 80) };
        AppTheme.StyleSelectableCard(card, isSelected: false);
        Assert.Equal(AppTheme.Surface, card.BackColor);
        Assert.Equal(Cursors.Hand, card.Cursor);

        AppTheme.StyleSelectableCard(card, isSelected: true, isFocused: true);
        Assert.Equal(AppTheme.NavySoftBg, card.BackColor);

        card.Enabled = false;
        Assert.Equal(AppTheme.Neutral.Background, card.BackColor);
        Assert.Equal(AppTheme.InkMuted, card.ForeColor);
        Assert.Equal(Cursors.Default, card.Cursor);

        using var passive = new Panel();
        AppTheme.StyleSurfaceCard(passive, subtle: true);
        Assert.Equal(AppTheme.SurfaceSubtle, passive.BackColor);
        Assert.Equal(BorderStyle.FixedSingle, passive.BorderStyle);
    }
}
