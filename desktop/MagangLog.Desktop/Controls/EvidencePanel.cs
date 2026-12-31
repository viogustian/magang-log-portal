using System.Drawing;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Controls;

/// <summary>
/// Explicit display state for data-bound dashboard panels.
/// </summary>
public enum PanelLoadState
{
    Loading,
    Loaded,
    Empty,
    Error
}

/// <summary>
/// Right-hand timeline feed displaying today's immutable evidence records.
/// Distinguishes Loading, Empty, Loaded, and Error states using AppTheme semantic tokens.
/// </summary>
public class EvidencePanel : Panel
{
    private readonly List<EvidenceItem> _allItems = new();

    public ComboBox FilterSourceComboBox { get; }
    public DataGridView EvidenceGrid { get; }
    public Label EmptyPlaceholderLabel { get; }
    public Label LoadingPlaceholderLabel { get; }
    public Label ErrorPlaceholderLabel { get; }
    public PanelLoadState CurrentState { get; private set; } = PanelLoadState.Empty;

    public IReadOnlyList<EvidenceItem> AllItems => _allItems.AsReadOnly();

    public EvidencePanel()
    {
        Dock = DockStyle.Fill;
        BackColor = AppTheme.Surface;
        Padding = new Padding(AppTheme.SpaceLg, AppTheme.SpaceMd, AppTheme.SpaceLg, AppTheme.SpaceMd);

        // 1. Header & Filter Bar
        var topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 42,
            BackColor = Color.Transparent
        };

        var lblTitle = new Label
        {
            Text = "Bukti Aktivitas Hari Ini",
            Font = AppTheme.SectionHeading,
            ForeColor = AppTheme.InkPrimary,
            Dock = DockStyle.Left,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 8, 0, 0)
        };

        var filterFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            BackColor = Color.Transparent,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0)
        };

        FilterSourceComboBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 110,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkPrimary,
            BackColor = AppTheme.Surface,
            Cursor = Cursors.Hand,
            AccessibleName = "Filter sumber bukti"
        };
        FilterSourceComboBox.Items.AddRange(new object[] { "Semua", "Git", "App", "Browser", "Catatan" });
        FilterSourceComboBox.SelectedIndex = 0;
        FilterSourceComboBox.SelectedIndexChanged += (_, _) =>
        {
            if (CurrentState == PanelLoadState.Loaded || CurrentState == PanelLoadState.Empty)
            {
                ApplyFilter();
            }
        };

        var lblFilter = new Label
        {
            Text = "Filter:",
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkSecondary,
            AutoSize = true,
            Margin = new Padding(0, 6, AppTheme.SpaceXs, 0)
        };

        filterFlow.Controls.Add(FilterSourceComboBox);
        filterFlow.Controls.Add(lblFilter);

        topPanel.Controls.Add(lblTitle);
        topPanel.Controls.Add(filterFlow);

        // 2. DataGridView for Evidence Items
        EvidenceGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            BackgroundColor = AppTheme.Surface,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = AppTheme.Border,
            EnableHeadersVisualStyles = false,
            AutoGenerateColumns = false
        };

        EvidenceGrid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.InkPrimary,
            Font = AppTheme.BodyCompact,
            SelectionBackColor = AppTheme.NavySoftBg,
            SelectionForeColor = AppTheme.InkPrimary
        };

        EvidenceGrid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = AppTheme.SurfaceSubtle,
            ForeColor = AppTheme.InkSecondary,
            Font = AppTheme.CaptionBold,
            SelectionBackColor = AppTheme.SurfaceSubtle,
            SelectionForeColor = AppTheme.InkSecondary
        };
        EvidenceGrid.ColumnHeadersHeight = 32;

        var colTime = new DataGridViewTextBoxColumn
        {
            HeaderText = "Waktu",
            Name = "colTime",
            Width = 60,
            ReadOnly = true,
            DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter }
        };
        var colSource = new DataGridViewTextBoxColumn
        {
            HeaderText = "Sumber",
            Name = "colSource",
            Width = 76,
            ReadOnly = true
        };
        var colTitle = new DataGridViewTextBoxColumn
        {
            HeaderText = "Judul",
            Name = "colTitle",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            ReadOnly = true
        };
        var colStrength = new DataGridViewTextBoxColumn
        {
            HeaderText = "Kekuatan",
            Name = "colStrength",
            Width = 82,
            ReadOnly = true,
            DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter }
        };

        EvidenceGrid.Columns.Add(colTime);
        EvidenceGrid.Columns.Add(colSource);
        EvidenceGrid.Columns.Add(colTitle);
        EvidenceGrid.Columns.Add(colStrength);

        EvidenceGrid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == 3 && e.CellStyle != null)
            {
                TriggerCellFormatting(e.RowIndex, e.ColumnIndex, e.Value, e.CellStyle);
            }
        };

        // 3. Explicit Loading, Empty, and Error State Labels
        EmptyPlaceholderLabel = CreateStateLabel(
            "Belum ada aktivitas terekam hari ini.",
            AppTheme.InkMuted,
            AppTheme.Surface);

        LoadingPlaceholderLabel = CreateStateLabel(
            "Memuat bukti aktivitas hari ini...",
            AppTheme.Info.Ink,
            AppTheme.Info.Background);

        ErrorPlaceholderLabel = CreateStateLabel(
            "Gagal memuat bukti aktivitas. Pastikan server backend aktif.",
            AppTheme.Danger.Ink,
            AppTheme.Danger.Background);

        var contentPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent
        };
        contentPanel.Controls.Add(ErrorPlaceholderLabel);
        contentPanel.Controls.Add(LoadingPlaceholderLabel);
        contentPanel.Controls.Add(EmptyPlaceholderLabel);
        contentPanel.Controls.Add(EvidenceGrid);

        Controls.Add(contentPanel);
        Controls.Add(topPanel);

        SetState(PanelLoadState.Empty);
    }

    private static Label CreateStateLabel(string text, Color foreColor, Color backColor)
    {
        return new Label
        {
            Text = text,
            Font = AppTheme.Body,
            ForeColor = foreColor,
            BackColor = backColor,
            Dock = DockStyle.Fill,
            Padding = new Padding(AppTheme.SpaceLg),
            TextAlign = ContentAlignment.MiddleCenter,
            Visible = false
        };
    }

    private void SetState(PanelLoadState state)
    {
        CurrentState = state;
        EvidenceGrid.Visible = state == PanelLoadState.Loaded;
        EmptyPlaceholderLabel.Visible = state == PanelLoadState.Empty;
        LoadingPlaceholderLabel.Visible = state == PanelLoadState.Loading;
        ErrorPlaceholderLabel.Visible = state == PanelLoadState.Error;
        FilterSourceComboBox.Enabled = state == PanelLoadState.Loaded || state == PanelLoadState.Empty;
    }

    /// <summary>
    /// Displays the explicit loading indicator while evidence is being fetched.
    /// </summary>
    public void SetLoading()
    {
        SetState(PanelLoadState.Loading);
    }

    /// <summary>
    /// Displays the explicit error state when fetching evidence fails.
    /// </summary>
    public void SetError(string? message = null)
    {
        ErrorPlaceholderLabel.Text = !string.IsNullOrWhiteSpace(message)
            ? message
            : "Gagal memuat bukti aktivitas. Pastikan server backend aktif.";
        SetState(PanelLoadState.Error);
    }

    /// <summary>
    /// Populate evidence items feed from backend data and apply current filter.
    /// </summary>
    public void SetEvidenceItems(IEnumerable<EvidenceItem>? items)
    {
        _allItems.Clear();
        if (items != null)
        {
            _allItems.AddRange(items);
        }

        ApplyFilter();
    }

    /// <summary>
    /// Apply active client-side category filter to the DataGridView rows.
    /// </summary>
    public void ApplyFilter()
    {
        EvidenceGrid.Rows.Clear();

        var selectedFilter = FilterSourceComboBox.SelectedItem?.ToString() ?? "Semua";
        var filtered = EvidenceHelper.FilterItems(_allItems, selectedFilter);

        foreach (var item in filtered)
        {
            var rowIndex = EvidenceGrid.Rows.Add(
                EvidenceHelper.FormatTime(item.Timestamp),
                EvidenceHelper.GetSourceBadge(item.Source),
                item.Title,
                EvidenceHelper.GetStrengthLabel(item.Strength)
            );
            EvidenceGrid.Rows[rowIndex].Tag = item;
        }

        SetState(EvidenceGrid.Rows.Count > 0 ? PanelLoadState.Loaded : PanelLoadState.Empty);
    }

    /// <summary>
    /// Format strength cell background and text styling using WCAG AA AppTheme pairs.
    /// </summary>
    public void TriggerCellFormatting(int row, int col, object? value, DataGridViewCellStyle cellStyle)
    {
        var raw = value?.ToString();
        bool isStrong = string.Equals(raw, "strong", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(raw, "Kuat", StringComparison.OrdinalIgnoreCase);
        var palette = EvidenceHelper.GetStrengthPalette(isStrong ? "strong" : "weak");
        cellStyle.BackColor = palette.Background;
        cellStyle.ForeColor = palette.Ink;
        cellStyle.Font = AppTheme.CaptionBold;
    }
}
