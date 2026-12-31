using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Controls;

/// <summary>
/// Horizontal progress strip displaying the 6 onboarding steps and their completion status.
/// Renders single-line items with proportional column widths so step labels remain aligned
/// and meet WCAG AA contrast across active, completed, and inactive states.
/// </summary>
public class StepIndicatorPanel : Panel
{
    private static readonly string[] DefaultStepTitles =
    [
        "1. Sistem & AI",
        "2. Folder Proyek",
        "3. Kata Kunci",
        "4. Intensitas Git",
        "5. Mode Kirim",
        "6. Ringkasan"
    ];

    private const TextFormatFlags SingleLineFlags =
        TextFormatFlags.SingleLine |
        TextFormatFlags.HorizontalCenter |
        TextFormatFlags.VerticalCenter |
        TextFormatFlags.EndEllipsis |
        TextFormatFlags.NoPrefix;

    private sealed class SingleLineStepLabel : Label
    {
        public bool IsActiveStep { get; set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var bgColor = BackColor == Color.Transparent && Parent != null ? Parent.BackColor : BackColor;
            using var bgBrush = new SolidBrush(bgColor);
            e.Graphics.FillRectangle(bgBrush, ClientRectangle);

            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor, SingleLineFlags);

            if (IsActiveStep && Height > 3)
            {
                using var barBrush = new SolidBrush(AppTheme.NavyPrimary);
                e.Graphics.FillRectangle(barBrush, 0, Height - 3, Width, 3);
            }
        }
    }

    private readonly TableLayoutPanel _table;
    private readonly SingleLineStepLabel[] _stepLabels;
    private readonly int[] _columnWidths;
    private readonly int _requiredMinWidth;
    private int _currentStep = 0;
    private readonly HashSet<int> _completedSteps = new();

    public int StepCount => DefaultStepTitles.Length;
    public int CurrentStep => _currentStep;
    public IReadOnlyCollection<int> CompletedSteps => _completedSteps;

    public StepIndicatorPanel()
    {
        DoubleBuffered = true;
        Dock = DockStyle.Top;
        BackColor = AppTheme.SurfaceSubtle;
        Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, 0);

        var maxTextHeight = 0;
        _columnWidths = new int[DefaultStepTitles.Length];
        for (int i = 0; i < DefaultStepTitles.Length; i++)
        {
            var measured = TextRenderer.MeasureText(
                DefaultStepTitles[i],
                AppTheme.CaptionBold,
                new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            _columnWidths[i] = measured.Width + 24;
            maxTextHeight = Math.Max(maxTextHeight, measured.Height);
        }

        Height = Math.Max(46, maxTextHeight + 24);
        var cellHorizontalMarginSum = DefaultStepTitles.Length * 4;
        _requiredMinWidth = _columnWidths.Sum() + Padding.Horizontal + cellHorizontalMarginSum;

        _table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = DefaultStepTitles.Length,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = AppTheme.SurfaceSubtle
        };
        _table.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        float totalColumnWeight = _columnWidths.Sum();
        for (int i = 0; i < DefaultStepTitles.Length; i++)
        {
            var pct = _columnWidths[i] / totalColumnWeight * 100f;
            _table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, pct));
        }

        _stepLabels = new SingleLineStepLabel[DefaultStepTitles.Length];
        for (int i = 0; i < DefaultStepTitles.Length; i++)
        {
            var lbl = new SingleLineStepLabel
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                Margin = new Padding(2, 0, 2, 0),
                Padding = new Padding(4, 0, 4, 3),
                TextAlign = ContentAlignment.MiddleCenter,
                UseMnemonic = false,
                Font = AppTheme.Caption,
                ForeColor = AppTheme.InkMuted,
                BackColor = Color.Transparent,
                Text = DefaultStepTitles[i]
            };
            _stepLabels[i] = lbl;
            _table.Controls.Add(lbl, i, 0);
        }

        Controls.Add(_table);
        UpdateVisuals();
    }

    /// <summary>
    /// Returns the minimum control width needed so all 6 step titles fit without truncation or wrapping.
    /// </summary>
    public int GetRequiredMinimumWidth() => _requiredMinWidth;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(AppTheme.Border);
        e.Graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1);
    }

    /// <summary>
    /// Update active step and completed steps.
    /// </summary>
    public void UpdateStep(int currentStep, IReadOnlyList<int>? completedSteps = null)
    {
        _currentStep = Math.Clamp(currentStep, 0, StepCount - 1);
        _completedSteps.Clear();
        if (completedSteps != null)
        {
            foreach (var s in completedSteps)
            {
                _completedSteps.Add(s);
            }
        }
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        for (int i = 0; i < _stepLabels.Length; i++)
        {
            var title = DefaultStepTitles[i];
            var lbl = _stepLabels[i];

            if (i == _currentStep)
            {
                lbl.Text = title;
                lbl.Font = AppTheme.CaptionBold;
                lbl.ForeColor = AppTheme.NavyPrimary;
                lbl.BackColor = AppTheme.NavySoftBg;
                lbl.IsActiveStep = true;
                lbl.AccessibleDescription = "Langkah aktif";
            }
            else if (_completedSteps.Contains(i))
            {
                lbl.Text = title;
                lbl.Font = AppTheme.CaptionBold;
                lbl.ForeColor = AppTheme.Success.Ink;
                lbl.BackColor = Color.Transparent;
                lbl.IsActiveStep = false;
                lbl.AccessibleDescription = "Langkah selesai";
            }
            else
            {
                lbl.Text = title;
                lbl.Font = AppTheme.Caption;
                lbl.ForeColor = AppTheme.InkMuted; // 5.12:1 on SurfaceSubtle (#EFECE6)
                lbl.BackColor = Color.Transparent;
                lbl.IsActiveStep = false;
                lbl.AccessibleDescription = "Belum selesai";
            }

            lbl.Invalidate();
        }
    }
}
