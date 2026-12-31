using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace MagangLog.Desktop.Theme;

/// <summary>
/// Paired background and foreground ink colors for a semantic status surface.
/// </summary>
public readonly record struct StatusColorPair(Color Background, Color Ink);

/// <summary>
/// Centralized Editorial Civic Workbench design tokens and WinForms styling helpers
/// derived from DESIGN.md. Fixed Editorial Light mode (ENERGY 1 / RHYTHM 2 / MOTION 1).
/// </summary>
public static class AppTheme
{
    public const string FontFamilyName = "Segoe UI";

    // Neutrals
    public static readonly Color Canvas = ColorTranslator.FromHtml("#F6F5F1");
    public static readonly Color Surface = ColorTranslator.FromHtml("#FFFFFF");
    public static readonly Color SurfaceSubtle = ColorTranslator.FromHtml("#EFECE6");
    public static readonly Color Border = ColorTranslator.FromHtml("#D6D1C7");
    public static readonly Color BorderStrong = ColorTranslator.FromHtml("#A8A093");
    public static readonly Color InkPrimary = ColorTranslator.FromHtml("#161C24");
    public static readonly Color InkSecondary = ColorTranslator.FromHtml("#47525E");
    public static readonly Color InkMuted = ColorTranslator.FromHtml("#596470");
    public static readonly Color OnPrimary = Surface;

    // Core color: Deep Navy
    public static readonly Color NavyPrimary = ColorTranslator.FromHtml("#0F2547");
    public static readonly Color NavyHover = ColorTranslator.FromHtml("#183663");
    public static readonly Color NavyPressed = ColorTranslator.FromHtml("#0A1A33");
    public static readonly Color NavySoftBg = ColorTranslator.FromHtml("#E8EEF7");

    // Deliberate accent: Forest Teal
    public static readonly Color TealAccent = ColorTranslator.FromHtml("#0F766E");
    public static readonly Color TealHover = ColorTranslator.FromHtml("#0B5C56");
    public static readonly Color TealPressed = ColorTranslator.FromHtml("#084742");

    // Semantic status tints (functional compliance states only)
    public static readonly StatusColorPair Success = new(
        ColorTranslator.FromHtml("#E3F2EA"),
        ColorTranslator.FromHtml("#14532D"));

    public static readonly StatusColorPair Info = new(
        NavySoftBg,
        NavyPrimary);

    public static readonly StatusColorPair Warning = new(
        ColorTranslator.FromHtml("#FAF0D7"),
        ColorTranslator.FromHtml("#7C4A03"));

    public static readonly StatusColorPair Danger = new(
        ColorTranslator.FromHtml("#FCE8E8"),
        ColorTranslator.FromHtml("#991B1B"));

    public static readonly Color DangerText = ColorTranslator.FromHtml("#B42318");

    public static readonly StatusColorPair Neutral = new(
        ColorTranslator.FromHtml("#EAE7E1"),
        ColorTranslator.FromHtml("#3F4852"));

    // Spacing scale (8px base grid)
    public const int SpaceXs = 4;
    public const int SpaceSm = 8;
    public const int SpaceMd = 12;
    public const int SpaceLg = 16;
    public const int SpaceXl = 24;

    // Centralized Segoe UI typography scale (shared immutable instances)
    public static readonly Font Title = new(FontFamilyName, 13f, FontStyle.Bold, GraphicsUnit.Point);
    public static readonly Font SectionHeading = new(FontFamilyName, 11f, FontStyle.Bold, GraphicsUnit.Point);
    public static readonly Font CardTitle = new(FontFamilyName, 9.5f, FontStyle.Bold, GraphicsUnit.Point);
    public static readonly Font Body = new(FontFamilyName, 9.5f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font BodyCompact = new(FontFamilyName, 9f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font Caption = new(FontFamilyName, 8.5f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font CaptionBold = new(FontFamilyName, 8.5f, FontStyle.Bold, GraphicsUnit.Point);

    private sealed class ButtonVisualState
    {
        public Color BackColor { get; set; }
        public Color ForeColor { get; set; }
        public Color BorderColor { get; set; }
        public int BaseBorderSize { get; set; }
        public Color FocusBorderColor { get; set; }
        public bool HandlersAttached { get; set; }
        public bool IsFocused { get; set; }
    }

    private sealed class CardVisualState
    {
        public bool IsSelected { get; set; }
        public bool IsFocused { get; set; }
        public bool IsHovered { get; set; }
        public bool IsPressed { get; set; }
        public bool HandlersAttached { get; set; }
    }

    private static readonly ConditionalWeakTable<Button, ButtonVisualState> ButtonStates = new();
    private static readonly ConditionalWeakTable<Panel, CardVisualState> CardStates = new();

    /// <summary>
    /// Computes WCAG 2.1 relative luminance for an sRGB color.
    /// </summary>
    public static double GetRelativeLuminance(Color color)
    {
        static double Channel(byte value)
        {
            double srgb = value / 255.0;
            return srgb <= 0.03928
                ? srgb / 12.92
                : Math.Pow((srgb + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(color.R))
               + (0.7152 * Channel(color.G))
               + (0.0722 * Channel(color.B));
    }

    /// <summary>
    /// Computes WCAG 2.1 contrast ratio between foreground and background colors.
    /// </summary>
    public static double GetContrastRatio(Color foreground, Color background)
    {
        double l1 = GetRelativeLuminance(foreground);
        double l2 = GetRelativeLuminance(background);
        double lighter = Math.Max(l1, l2);
        double darker = Math.Min(l1, l2);
        return (lighter + 0.05) / (darker + 0.05);
    }

    /// <summary>
    /// Applies base Editorial Civic Workbench canvas styling to a form.
    /// </summary>
    public static void StyleForm(Form form)
    {
        ArgumentNullException.ThrowIfNull(form);
        form.BackColor = Canvas;
        form.ForeColor = InkPrimary;
        form.Font = Body;
    }

    /// <summary>
    /// Styles a primary Deep Navy workflow button with hover, pressed, disabled, and focus states.
    /// </summary>
    public static void StylePrimaryButton(Button button)
    {
        ArgumentNullException.ThrowIfNull(button);
        ApplyButtonTheme(
            button,
            font: CardTitle,
            backColor: NavyPrimary,
            foreColor: OnPrimary,
            borderColor: NavyPrimary,
            hoverColor: NavyHover,
            pressedColor: NavyPressed,
            baseBorderSize: 0,
            focusBorderColor: OnPrimary);
    }

    /// <summary>
    /// Styles a peak commitment Forest Teal action button (e.g. submission or login launch).
    /// </summary>
    public static void StyleAccentButton(Button button)
    {
        ArgumentNullException.ThrowIfNull(button);
        ApplyButtonTheme(
            button,
            font: CardTitle,
            backColor: TealAccent,
            foreColor: OnPrimary,
            borderColor: TealAccent,
            hoverColor: TealHover,
            pressedColor: TealPressed,
            baseBorderSize: 0,
            focusBorderColor: OnPrimary);
    }

    /// <summary>
    /// Styles a neutral bordered secondary button.
    /// </summary>
    public static void StyleSecondaryButton(Button button)
    {
        ArgumentNullException.ThrowIfNull(button);
        ApplyButtonTheme(
            button,
            font: BodyCompact,
            backColor: Surface,
            foreColor: InkPrimary,
            borderColor: BorderStrong,
            hoverColor: SurfaceSubtle,
            pressedColor: Border,
            baseBorderSize: 1,
            focusBorderColor: NavyPrimary);
    }

    /// <summary>
    /// Styles a compact icon/symbol-only button and enforces a clear AccessibleName.
    /// </summary>
    public static void StyleIconButton(Button button, string accessibleName)
    {
        ArgumentNullException.ThrowIfNull(button);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);

        button.AccessibleName = accessibleName;
        ApplyButtonTheme(
            button,
            font: BodyCompact,
            backColor: Surface,
            foreColor: InkSecondary,
            borderColor: Border,
            hoverColor: SurfaceSubtle,
            pressedColor: Border,
            baseBorderSize: 1,
            focusBorderColor: NavyPrimary);
    }

    /// <summary>
    /// Styles a functional semantic status pill label with accessible contrast.
    /// </summary>
    public static void StyleStatusPill(Label label, StatusColorPair palette, string? text = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        if (text != null)
        {
            label.Text = text;
        }

        label.BackColor = palette.Background;
        label.ForeColor = palette.Ink;
        label.Font = CaptionBold;
        label.TextAlign = ContentAlignment.MiddleCenter;
        label.Padding = new Padding(SpaceSm, SpaceXs, SpaceSm, SpaceXs);
    }

    /// <summary>
    /// Styles a passive elevated or subtle recessed surface card.
    /// </summary>
    public static void StyleSurfaceCard(Panel card, bool subtle = false)
    {
        ArgumentNullException.ThrowIfNull(card);
        card.BackColor = subtle ? SurfaceSubtle : Surface;
        card.ForeColor = InkPrimary;
        card.BorderStyle = BorderStyle.FixedSingle;
    }

    /// <summary>
    /// Styles a selectable option card with NavySoftBg + 3px NavyPrimary left indicator bar when selected,
    /// and a visible keyboard focus border when focused. Idempotent across repeated calls.
    /// </summary>
    public static void StyleSelectableCard(Panel card, bool isSelected, bool isFocused = false)
    {
        ArgumentNullException.ThrowIfNull(card);

        var state = CardStates.GetValue(card, _ => new CardVisualState());
        state.IsSelected = isSelected;
        state.IsFocused = isFocused;

        card.BorderStyle = BorderStyle.None;
        SyncCardVisuals(card, state);

        if (!state.HandlersAttached)
        {
            state.HandlersAttached = true;
            card.Paint += (_, e) => PaintSelectableCard(card, e.Graphics, state);
            card.MouseEnter += (_, _) =>
            {
                state.IsHovered = true;
                SyncCardVisuals(card, state);
            };
            card.MouseLeave += (_, _) =>
            {
                state.IsHovered = false;
                state.IsPressed = false;
                SyncCardVisuals(card, state);
            };
            card.MouseDown += (_, _) =>
            {
                if (!card.Enabled)
                {
                    return;
                }
                state.IsPressed = true;
                SyncCardVisuals(card, state);
            };
            card.MouseUp += (_, _) =>
            {
                state.IsPressed = false;
                SyncCardVisuals(card, state);
            };
            card.Enter += (_, _) =>
            {
                state.IsFocused = true;
                SyncCardVisuals(card, state);
            };
            card.Leave += (_, _) =>
            {
                state.IsFocused = false;
                SyncCardVisuals(card, state);
            };
            card.EnabledChanged += (_, _) => SyncCardVisuals(card, state);
        }
    }

    private static void SyncCardVisuals(Panel card, CardVisualState state)
    {
        if (!card.Enabled)
        {
            card.BackColor = Neutral.Background;
            card.ForeColor = InkMuted;
            card.Cursor = Cursors.Default;
        }
        else if (state.IsPressed)
        {
            card.BackColor = state.IsSelected ? NavySoftBg : Border;
            card.ForeColor = InkPrimary;
            card.Cursor = Cursors.Hand;
        }
        else if (state.IsSelected)
        {
            card.BackColor = NavySoftBg;
            card.ForeColor = InkPrimary;
            card.Cursor = Cursors.Hand;
        }
        else if (state.IsHovered)
        {
            card.BackColor = SurfaceSubtle;
            card.ForeColor = InkPrimary;
            card.Cursor = Cursors.Hand;
        }
        else
        {
            card.BackColor = Surface;
            card.ForeColor = InkPrimary;
            card.Cursor = Cursors.Hand;
        }

        card.Invalidate();
    }

    private static void PaintSelectableCard(Panel card, Graphics graphics, CardVisualState state)
    {
        if (card.Width <= 0 || card.Height <= 0)
        {
            return;
        }

        var rect = new Rectangle(0, 0, card.Width - 1, card.Height - 1);
        Color borderColor;
        int borderWidth;
        if (!card.Enabled)
        {
            borderColor = Border;
            borderWidth = 1;
        }
        else if (state.IsFocused)
        {
            borderColor = NavyPrimary;
            borderWidth = 2;
        }
        else if (state.IsSelected)
        {
            borderColor = NavyPrimary;
            borderWidth = 1;
        }
        else if (state.IsHovered || state.IsPressed)
        {
            borderColor = BorderStrong;
            borderWidth = 1;
        }
        else
        {
            borderColor = Border;
            borderWidth = 1;
        }

        using (var borderPen = new Pen(borderColor, borderWidth))
        {
            graphics.DrawRectangle(borderPen, rect);
        }

        if (state.IsSelected && card.Enabled)
        {
            using var barBrush = new SolidBrush(NavyPrimary);
            graphics.FillRectangle(barBrush, 0, 0, 3, card.Height);
        }
    }

    private static void ApplyButtonTheme(
        Button button,
        Font font,
        Color backColor,
        Color foreColor,
        Color borderColor,
        Color hoverColor,
        Color pressedColor,
        int baseBorderSize,
        Color focusBorderColor)
    {
        var state = ButtonStates.GetValue(button, _ => new ButtonVisualState());
        state.BackColor = backColor;
        state.ForeColor = foreColor;
        state.BorderColor = borderColor;
        state.BaseBorderSize = baseBorderSize;
        state.FocusBorderColor = focusBorderColor;

        button.Font = font;
        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.FlatAppearance.MouseOverBackColor = hoverColor;
        button.FlatAppearance.MouseDownBackColor = pressedColor;

        SyncButtonVisuals(button, state);

        if (!state.HandlersAttached)
        {
            state.HandlersAttached = true;
            button.EnabledChanged += (_, _) => SyncButtonVisuals(button, state);
            button.Enter += (_, _) =>
            {
                state.IsFocused = true;
                SyncButtonVisuals(button, state);
            };
            button.Leave += (_, _) =>
            {
                state.IsFocused = false;
                SyncButtonVisuals(button, state);
            };
        }
    }

    private static void SyncButtonVisuals(Button button, ButtonVisualState state)
    {
        if (!button.Enabled)
        {
            button.BackColor = Neutral.Background;
            button.ForeColor = InkMuted;
            button.FlatAppearance.BorderColor = Border;
            button.FlatAppearance.BorderSize = 1;
            button.Cursor = Cursors.Default;
            return;
        }

        button.BackColor = state.BackColor;
        button.ForeColor = state.ForeColor;
        button.FlatAppearance.BorderColor = state.IsFocused ? state.FocusBorderColor : state.BorderColor;
        button.FlatAppearance.BorderSize = state.IsFocused ? Math.Max(2, state.BaseBorderSize) : state.BaseBorderSize;
        button.Cursor = Cursors.Hand;
    }
}
