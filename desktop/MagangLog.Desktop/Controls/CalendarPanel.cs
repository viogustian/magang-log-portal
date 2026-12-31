using System.Drawing;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Controls;

/// <summary>
/// Monthly visual calendar panel for Kemnaker Monev compliance monitoring,
/// with 7-column weekday matrix (Mon-Sun), muted AppTheme semantic status tints,
/// explicit Loading/Loaded/Error states, and accessible month navigation.
/// </summary>
public class CalendarPanel : Panel
{
    private readonly BackendApiClient _apiClient;

    public int CurrentYear { get; private set; }
    public int CurrentMonth { get; private set; }
    public MonthCalendarResponse? CurrentData { get; private set; }
    public List<CalendarDayCellModel[]> CurrentMatrix { get; private set; } = new();
    public PanelLoadState CurrentState { get; private set; } = PanelLoadState.Loaded;
    public bool IsLoading => CurrentState == PanelLoadState.Loading;
    public bool HasError => CurrentState == PanelLoadState.Error;

    public Button PrevMonthButton { get; }
    public Button NextMonthButton { get; }
    public Label MonthTitleLabel { get; }
    public Label StatusMessageLabel { get; }
    public DataGridView CalendarGrid { get; }

    public event Action<CalendarDayCellModel>? OnDaySelected;
    public event Action<int, int>? OnMonthChanged;

    public CalendarPanel(BackendApiClient? apiClient = null)
    {
        _apiClient = apiClient ?? new BackendApiClient();

        Dock = DockStyle.Fill;
        BackColor = AppTheme.Surface;
        Padding = new Padding(AppTheme.SpaceLg, AppTheme.SpaceSm, AppTheme.SpaceLg, AppTheme.SpaceSm);

        // Header Panel (Nav buttons, month title, and semantic status legends)
        var headerTextHeight = TextRenderer.MeasureText("Kalender", AppTheme.SectionHeading).Height;
        var headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = Math.Max(36, headerTextHeight + 12),
            BackColor = AppTheme.Surface,
            Padding = new Padding(0, 0, 0, AppTheme.SpaceXs)
        };

        var navFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            BackColor = Color.Transparent,
            WrapContents = false,
            Margin = Padding.Empty
        };

        var lblCalendarTitle = new Label
        {
            Text = "Kalender Monev",
            Font = AppTheme.SectionHeading,
            ForeColor = AppTheme.InkPrimary,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 4, AppTheme.SpaceMd, 0)
        };
        navFlow.Controls.Add(lblCalendarTitle);

        PrevMonthButton = new Button
        {
            Text = "<",
            Width = 30,
            Height = 26,
            Margin = new Padding(0, 2, AppTheme.SpaceXs, 0)
        };
        AppTheme.StyleIconButton(PrevMonthButton, "Bulan sebelumnya");
        PrevMonthButton.Click += async (_, _) => await NavigatePrevMonthAsync();
        navFlow.Controls.Add(PrevMonthButton);

        MonthTitleLabel = new Label
        {
            Text = "Oktober 2026",
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(AppTheme.SpaceXs, 5, AppTheme.SpaceXs, 0)
        };
        navFlow.Controls.Add(MonthTitleLabel);

        NextMonthButton = new Button
        {
            Text = ">",
            Width = 30,
            Height = 26,
            Margin = new Padding(AppTheme.SpaceXs, 2, 0, 0)
        };
        AppTheme.StyleIconButton(NextMonthButton, "Bulan berikutnya");
        NextMonthButton.Click += async (_, _) => await NavigateNextMonthAsync();
        navFlow.Controls.Add(NextMonthButton);

        // Compact semantic legend pills (zero decorative emojis, fits cleanly at 800px)
        var legendFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            BackColor = Color.Transparent,
            WrapContents = false,
            Margin = new Padding(0, 3, 0, 0)
        };
        legendFlow.Controls.Add(CreateLegendPill("Terkirim", AppTheme.Success));
        legendFlow.Controls.Add(CreateLegendPill("Perlu Catatan", AppTheme.Warning));
        legendFlow.Controls.Add(CreateLegendPill("Libur", AppTheme.Neutral));
        legendFlow.Controls.Add(CreateLegendPill("Terkunci", AppTheme.Danger));

        headerPanel.Controls.Add(navFlow);
        headerPanel.Controls.Add(legendFlow);
        Controls.Add(headerPanel);

        // Explicit Loading / Error State Banner (hidden when Loaded)
        StatusMessageLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 24,
            Font = AppTheme.CaptionBold,
            TextAlign = ContentAlignment.MiddleCenter,
            Visible = false
        };
        Controls.Add(StatusMessageLabel);

        // Calendar DataGridView
        CalendarGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AllowUserToResizeColumns = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.CellSelect,
            MultiSelect = false,
            BackgroundColor = AppTheme.Surface,
            GridColor = AppTheme.Border,
            BorderStyle = BorderStyle.None,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            EnableHeadersVisualStyles = false
        };

        var colHeaderFont = AppTheme.CaptionBold;
        CalendarGrid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            Alignment = DataGridViewContentAlignment.MiddleCenter,
            BackColor = AppTheme.SurfaceSubtle,
            ForeColor = AppTheme.InkSecondary,
            Font = colHeaderFont,
            SelectionBackColor = AppTheme.SurfaceSubtle,
            SelectionForeColor = AppTheme.InkSecondary
        };
        CalendarGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        CalendarGrid.ColumnHeadersHeight = Math.Max(
            28,
            TextRenderer.MeasureText("Min", colHeaderFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.SingleLine).Height + 10);

        var colNames = new[] { "Sen", "Sel", "Rab", "Kam", "Jum", "Sab", "Min" };
        foreach (var colName in colNames)
        {
            var col = new DataGridViewTextBoxColumn
            {
                HeaderText = colName,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    Font = AppTheme.BodyCompact,
                    SelectionBackColor = AppTheme.NavySoftBg,
                    SelectionForeColor = AppTheme.NavyPrimary
                }
            };
            CalendarGrid.Columns.Add(col);
        }

        CalendarGrid.CellFormatting += OnCellFormatting;
        CalendarGrid.CellPainting += OnCellPainting;
        CalendarGrid.CellMouseMove += OnCellMouseMove;
        CalendarGrid.CellClick += OnCellClick;
        CalendarGrid.CellDoubleClick += OnCellClick;
        CalendarGrid.SizeChanged += (_, _) => FitCalendarRows();

        Controls.Add(CalendarGrid);
        // Ensure Fill grid docks below headerPanel and StatusMessageLabel.
        StatusMessageLabel.BringToFront();
        CalendarGrid.BringToFront();

        // Initialize with current month
        var now = DateTime.Today;
        SetMonth(now.Year, now.Month);
    }

    /// <summary>
    /// Returns the total panel height needed to fit header, column headers, and the requested number of week rows.
    /// </summary>
    public int GetPreferredHeight(int rows = 6)
    {
        var headerHeight = Controls.OfType<Panel>().FirstOrDefault(p => p.Dock == DockStyle.Top)?.Height ?? 36;
        var minRowHeight = GetMinimumRowHeight();
        return Padding.Vertical + headerHeight + CalendarGrid.ColumnHeadersHeight + (Math.Max(1, rows) * minRowHeight) + 6;
    }

    private int GetMinimumRowHeight()
    {
        var cellFont = CalendarGrid.Columns.Count > 0
            ? CalendarGrid.Columns[0].DefaultCellStyle.Font ?? CalendarGrid.Font
            : CalendarGrid.Font;
        var textH = TextRenderer.MeasureText("30", cellFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.SingleLine).Height;
        return Math.Max(26, textH + 8);
    }

    private void FitCalendarRows()
    {
        if (CalendarGrid.RowCount <= 0)
        {
            return;
        }

        var available = CalendarGrid.ClientSize.Height - CalendarGrid.ColumnHeadersHeight - 2;
        var minRowHeight = GetMinimumRowHeight();
        var targetHeight = available >= minRowHeight * CalendarGrid.RowCount
            ? available / CalendarGrid.RowCount
            : minRowHeight;

        for (int r = 0; r < CalendarGrid.RowCount; r++)
        {
            CalendarGrid.Rows[r].Height = targetHeight;
        }
    }

    private static Label CreateLegendPill(string text, StatusColorPair palette)
    {
        return new Label
        {
            Text = text,
            Font = AppTheme.CaptionBold,
            ForeColor = palette.Ink,
            BackColor = palette.Background,
            AutoSize = true,
            Padding = new Padding(6, 2, 6, 2),
            Margin = new Padding(AppTheme.SpaceXs, 2, 0, 0)
        };
    }

    public void SetLoading(bool isLoading)
    {
        if (isLoading)
        {
            CurrentState = PanelLoadState.Loading;
            StatusMessageLabel.Text = "Memuat kalender bulan ini...";
            StatusMessageLabel.BackColor = AppTheme.Info.Background;
            StatusMessageLabel.ForeColor = AppTheme.Info.Ink;
            StatusMessageLabel.Visible = true;
            PrevMonthButton.Enabled = false;
            NextMonthButton.Enabled = false;
        }
        else
        {
            if (CurrentState == PanelLoadState.Loading)
            {
                CurrentState = PanelLoadState.Loaded;
            }
            StatusMessageLabel.Visible = false;
            PrevMonthButton.Enabled = true;
            NextMonthButton.Enabled = true;
        }
    }

    public void SetError(string? message = null)
    {
        CurrentState = PanelLoadState.Error;
        StatusMessageLabel.Text = !string.IsNullOrWhiteSpace(message)
            ? message
            : "Gagal memuat data kalender. Pastikan server backend aktif.";
        StatusMessageLabel.BackColor = AppTheme.Danger.Background;
        StatusMessageLabel.ForeColor = AppTheme.Danger.Ink;
        StatusMessageLabel.Visible = true;
        PrevMonthButton.Enabled = true;
        NextMonthButton.Enabled = true;
    }

    public void SetMonth(int year, int month, MonthCalendarResponse? data = null)
        => PopulateMonth(year, month, data, markLoaded: true);

    private void PopulateMonth(int year, int month, MonthCalendarResponse? data, bool markLoaded)
    {
        CurrentYear = year;
        CurrentMonth = month;
        CurrentData = data;
        if (markLoaded)
        {
            CurrentState = PanelLoadState.Loaded;
            StatusMessageLabel.Visible = false;
            PrevMonthButton.Enabled = true;
            NextMonthButton.Enabled = true;
        }

        MonthTitleLabel.Text = GetMonthTitle(year, month);
        CurrentMatrix = CalendarGridBuilder.BuildMonthMatrix(year, month, data?.Days);

        CalendarGrid.RowCount = CurrentMatrix.Count;
        for (int r = 0; r < CurrentMatrix.Count; r++)
        {
            for (int c = 0; c < 7; c++)
            {
                var cellModel = CurrentMatrix[r][c];
                CalendarGrid.Rows[r].Cells[c].Value = cellModel.DayNumber?.ToString() ?? string.Empty;
            }
        }
        FitCalendarRows();
        CalendarGrid.Invalidate();
    }

    public Color GetCellBackgroundColor(int row, int col)
    {
        if (row < 0 || row >= CurrentMatrix.Count || col < 0 || col >= 7)
        {
            return AppTheme.Surface;
        }

        var cellModel = CurrentMatrix[row][col];
        if (!cellModel.DayNumber.HasValue)
        {
            return AppTheme.Canvas;
        }

        if (cellModel.IsToday && string.IsNullOrWhiteSpace(cellModel.Status))
        {
            return AppTheme.NavySoftBg;
        }

        return CalendarColorMapper.GetStatusColor(cellModel.Status);
    }

    private void OnCellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= CurrentMatrix.Count || e.ColumnIndex < 0 || e.ColumnIndex >= 7 || e.Graphics == null)
        {
            return;
        }

        var cellModel = CurrentMatrix[e.RowIndex][e.ColumnIndex];
        if (!cellModel.IsToday)
        {
            return;
        }

        e.Paint(e.CellBounds, DataGridViewPaintParts.All);
        var rect = new Rectangle(e.CellBounds.X + 1, e.CellBounds.Y + 1, e.CellBounds.Width - 3, e.CellBounds.Height - 3);
        using var pen = new Pen(AppTheme.NavyPrimary, 2);
        e.Graphics.DrawRectangle(pen, rect);
        e.Handled = true;
    }

    private void OnCellMouseMove(object? sender, DataGridViewCellMouseEventArgs e)
    {
        bool clickable = e.RowIndex >= 0 && e.RowIndex < CurrentMatrix.Count
                         && e.ColumnIndex >= 0 && e.ColumnIndex < 7
                         && CurrentMatrix[e.RowIndex][e.ColumnIndex].DayNumber.HasValue;
        CalendarGrid.Cursor = clickable ? Cursors.Hand : Cursors.Default;
    }

    private void OnCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= CurrentMatrix.Count || e.ColumnIndex < 0 || e.ColumnIndex >= 7 || e.CellStyle == null)
        {
            return;
        }

        var cellModel = CurrentMatrix[e.RowIndex][e.ColumnIndex];
        if (!cellModel.DayNumber.HasValue)
        {
            e.Value = string.Empty;
            e.CellStyle.BackColor = AppTheme.Canvas;
            e.CellStyle.ForeColor = AppTheme.Canvas;
            return;
        }

        e.Value = cellModel.DayNumber.Value.ToString();
        var palette = CalendarColorMapper.GetStatusPalette(cellModel.Status);
        e.CellStyle.BackColor = cellModel.IsToday && string.IsNullOrWhiteSpace(cellModel.Status)
            ? AppTheme.NavySoftBg
            : palette.Background;

        if (cellModel.IsToday)
        {
            e.CellStyle.Font = AppTheme.CardTitle;
            e.CellStyle.ForeColor = AppTheme.NavyPrimary;
        }
        else
        {
            e.CellStyle.Font = AppTheme.BodyCompact;
            e.CellStyle.ForeColor = palette.Ink;
        }
    }

    private void OnCellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= CurrentMatrix.Count || e.ColumnIndex < 0 || e.ColumnIndex >= 7)
        {
            return;
        }

        var cellModel = CurrentMatrix[e.RowIndex][e.ColumnIndex];
        if (cellModel.DayNumber.HasValue)
        {
            OnDaySelected?.Invoke(cellModel);
        }
    }

    public void SimulateCellClick(int row, int col)
    {
        if (row < 0 || row >= CurrentMatrix.Count || col < 0 || col >= 7)
        {
            return;
        }

        var cellModel = CurrentMatrix[row][col];
        if (cellModel.DayNumber.HasValue)
        {
            OnDaySelected?.Invoke(cellModel);
        }
    }

    public async Task LoadMonthAsync(int year, int month)
    {
        SetLoading(true);
        try
        {
            var data = await _apiClient.GetCalendarMonthAsync(year, month);
            if (data == null)
            {
                PopulateMonth(year, month, null, markLoaded: false);
                SetError("Gagal memuat data kalender. Pastikan server backend aktif.");
                return;
            }

            SetMonth(year, month, data);
        }
        catch (Exception)
        {
            PopulateMonth(year, month, null, markLoaded: false);
            SetError("Gagal memuat data kalender. Pastikan server backend aktif.");
        }
    }

    public async Task NavigatePrevMonthAsync()
    {
        var year = CurrentYear;
        var month = CurrentMonth - 1;
        if (month < 1)
        {
            month = 12;
            year--;
        }

        await LoadMonthAsync(year, month);
        OnMonthChanged?.Invoke(year, month);
    }

    public async Task NavigateNextMonthAsync()
    {
        var year = CurrentYear;
        var month = CurrentMonth + 1;
        if (month > 12)
        {
            month = 1;
            year++;
        }

        await LoadMonthAsync(year, month);
        OnMonthChanged?.Invoke(year, month);
    }

    private static string GetMonthTitle(int year, int month)
    {
        var monthNames = new[]
        {
            "Januari", "Februari", "Maret", "April", "Mei", "Juni",
            "Juli", "Agustus", "September", "Oktober", "November", "Desember"
        };

        if (month >= 1 && month <= 12)
        {
            return $"{monthNames[month - 1]} {year}";
        }
        return $"{month} {year}";
    }
}
