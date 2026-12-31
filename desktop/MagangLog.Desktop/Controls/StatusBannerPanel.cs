using System.Drawing;
using System.Globalization;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Controls;

/// <summary>
/// Compact warm-paper status strip docked below the header bar in MainDashboardForm.
/// Displays today's Indonesian date, a WCAG AA semantic status pill, and two primary actions.
/// </summary>
public class StatusBannerPanel : Panel
{
    private static readonly CultureInfo IdCulture = new("id-ID");

    public const string LoadingBadgeText = "Memeriksa...";
    public const string RunButtonDefaultText = "Perbarui Bukti & Draf";
    public const string RunButtonRunningText = "Memperbarui...";

    public Label DateLabel { get; }
    public Label StatusBadgeLabel { get; }
    public Button RunPipelineButton { get; }
    public Button OpenPortalButton { get; }

    public DashboardStatus CurrentStatus { get; private set; } = DashboardStatus.PerluInput;
    public bool IsOffline { get; private set; } = false;
    public bool IsLoading { get; private set; } = false;

    public StatusBannerPanel()
    {
        Dock = DockStyle.Top;
        Height = 64;
        Padding = new Padding(AppTheme.SpaceXl, 10, AppTheme.SpaceXl, 10);
        BackColor = AppTheme.SurfaceSubtle;

        Paint += (_, e) =>
        {
            if (Width > 0 && Height > 0)
            {
                using var pen = new Pen(AppTheme.Border, 1);
                e.Graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1);
            }
        };

        // Left Container for Date and Status Pill
        var leftFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            BackColor = Color.Transparent,
            WrapContents = false,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        var infoPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Dock = DockStyle.Left,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Color.Transparent
        };

        var lblTodayTitle = new Label
        {
            Text = "Status Hari Ini",
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkSecondary,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 2)
        };

        DateLabel = new Label
        {
            Text = DateTime.Now.ToString("dddd, dd MMMM yyyy", IdCulture),
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            AutoSize = true,
            Margin = Padding.Empty
        };

        StatusBadgeLabel = new Label
        {
            AutoSize = true,
            Margin = new Padding(AppTheme.SpaceLg, AppTheme.SpaceXs, 0, 0)
        };
        AppTheme.StyleStatusPill(StatusBadgeLabel, AppTheme.Neutral, LoadingBadgeText);

        infoPanel.Controls.Add(lblTodayTitle);
        infoPanel.Controls.Add(DateLabel);

        leftFlow.Controls.Add(infoPanel);
        leftFlow.Controls.Add(StatusBadgeLabel);

        // Right Flow for Action Buttons
        var rightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            BackColor = Color.Transparent,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0),
            Margin = Padding.Empty
        };

        OpenPortalButton = new Button
        {
            Text = "Buka Portal Monev",
            Height = 32,
            AutoSize = true,
            Padding = new Padding(AppTheme.SpaceMd, 0, AppTheme.SpaceMd, 0),
            Margin = new Padding(AppTheme.SpaceSm, 0, 0, 0)
        };
        AppTheme.StyleSecondaryButton(OpenPortalButton);

        RunPipelineButton = new Button
        {
            Text = RunButtonDefaultText,
            Height = 32,
            AutoSize = true,
            Padding = new Padding(AppTheme.SpaceMd, 0, AppTheme.SpaceMd, 0),
            Margin = new Padding(AppTheme.SpaceSm, 0, 0, 0)
        };
        AppTheme.StylePrimaryButton(RunPipelineButton);

        rightFlow.Controls.Add(OpenPortalButton);
        rightFlow.Controls.Add(RunPipelineButton);

        Controls.Add(leftFlow);
        Controls.Add(rightFlow);
    }

    /// <summary>
    /// Displays an explicit loading state while dashboard data is being fetched.
    /// </summary>
    public void SetLoading(bool isLoading)
    {
        IsLoading = isLoading;
        if (isLoading)
        {
            BackColor = AppTheme.SurfaceSubtle;
            AppTheme.StyleStatusPill(StatusBadgeLabel, AppTheme.Neutral, LoadingBadgeText);
            RunPipelineButton.Enabled = false;
            OpenPortalButton.Enabled = true;
        }
        else
        {
            RunPipelineButton.Enabled = !IsOffline;
        }
    }

    /// <summary>
    /// Update status strip display based on TodayStatusResponse from backend.
    /// </summary>
    public void UpdateStatus(TodayStatusResponse? response)
    {
        if (response == null)
        {
            UpdateOffline();
            return;
        }

        IsLoading = false;
        IsOffline = false;
        CurrentStatus = DashboardStatusHelper.MapStatus(
            response.Status,
            hasSubmitted: response.HasSubmittedEntry,
            isHoliday: response.IsHoliday
        );

        var palette = DashboardStatusHelper.GetBadgePalette(CurrentStatus);
        var text = DashboardStatusHelper.GetBadgeText(CurrentStatus, response.HolidayName);

        BackColor = AppTheme.SurfaceSubtle;
        AppTheme.StyleStatusPill(StatusBadgeLabel, palette, text);

        RunPipelineButton.Enabled = true;
        OpenPortalButton.Enabled = true;
    }

    /// <summary>
    /// Update status strip to offline state when backend communication fails.
    /// Disables pipeline action safely while keeping portal access available.
    /// </summary>
    public void UpdateOffline()
    {
        IsLoading = false;
        IsOffline = true;
        CurrentStatus = DashboardStatus.Offline;

        var palette = DashboardStatusHelper.GetBadgePalette(DashboardStatus.Offline);
        var text = DashboardStatusHelper.GetBadgeText(DashboardStatus.Offline);

        BackColor = AppTheme.SurfaceSubtle;
        AppTheme.StyleStatusPill(StatusBadgeLabel, palette, text);

        RunPipelineButton.Enabled = false;
        OpenPortalButton.Enabled = true;
    }

    /// <summary>
    /// Set visual feedback on the RunPipeline button while execution is in progress.
    /// </summary>
    public void SetPipelineRunning(bool isRunning)
    {
        if (isRunning)
        {
            RunPipelineButton.Enabled = false;
            RunPipelineButton.Text = RunButtonRunningText;
        }
        else
        {
            RunPipelineButton.Enabled = !IsOffline && !IsLoading;
            RunPipelineButton.Text = RunButtonDefaultText;
        }
    }
}
