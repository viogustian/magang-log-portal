using System.Globalization;
using MagangLog.Desktop.Controls;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Theme;
using Xunit;

namespace MagangLog.Desktop.Tests;

public class StatusBannerPanelTests
{
    private static void RunSta(Action action)
    {
        Exception? ex = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                ex = e;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (ex != null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex).Throw();
        }
    }

    [Fact]
    public void TestStatusBannerPanelInitializesAsCompactStripWithIndonesianDateAndLoadingPill()
    {
        RunSta(() =>
        {
            using var panel = new StatusBannerPanel();

            Assert.Equal(DockStyle.Top, panel.Dock);
            Assert.True(panel.Height < 80);
            Assert.Equal(AppTheme.SurfaceSubtle, panel.BackColor);
            Assert.Equal(StatusBannerPanel.LoadingBadgeText, panel.StatusBadgeLabel.Text);
            Assert.Equal("Perbarui Bukti & Draf", panel.RunPipelineButton.Text);
            Assert.Equal("Buka Portal Monev", panel.OpenPortalButton.Text);

            var idCulture = new CultureInfo("id-ID");
            var expectedDayName = DateTime.Now.ToString("dddd", idCulture);
            Assert.Contains(expectedDayName, panel.DateLabel.Text, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void TestStatusBannerPanelUpdatesToSuccessStatus()
    {
        RunSta(() =>
        {
            using var panel = new StatusBannerPanel();
            var response = new TodayStatusResponse
            {
                TargetDate = "2026-11-10",
                Status = "BERHASIL",
                HasSubmittedEntry = true
            };

            panel.UpdateStatus(response);

            Assert.Equal(DashboardStatus.Berhasil, panel.CurrentStatus);
            Assert.Equal(AppTheme.SurfaceSubtle, panel.BackColor);
            Assert.Equal("Terkirim", panel.StatusBadgeLabel.Text);
            Assert.Equal(AppTheme.Success.Background, panel.StatusBadgeLabel.BackColor);
            Assert.Equal(AppTheme.Success.Ink, panel.StatusBadgeLabel.ForeColor);
            Assert.True(panel.RunPipelineButton.Enabled);
            Assert.True(panel.OpenPortalButton.Enabled);
        });
    }

    [Fact]
    public void TestStatusBannerPanelUpdatesToSiapReviewStatus()
    {
        RunSta(() =>
        {
            using var panel = new StatusBannerPanel();
            var response = new TodayStatusResponse
            {
                TargetDate = "2026-11-10",
                Status = "DRAFTED",
                NeedsUserAction = true
            };

            panel.UpdateStatus(response);

            Assert.Equal(DashboardStatus.SiapReview, panel.CurrentStatus);
            Assert.Equal("Siap Ditinjau", panel.StatusBadgeLabel.Text);
            Assert.Equal(AppTheme.Info.Background, panel.StatusBadgeLabel.BackColor);
            Assert.Equal(AppTheme.Info.Ink, panel.StatusBadgeLabel.ForeColor);
        });
    }

    [Fact]
    public void TestStatusBannerPanelUpdatesToPerluInputStatus()
    {
        RunSta(() =>
        {
            using var panel = new StatusBannerPanel();
            var response = new TodayStatusResponse
            {
                TargetDate = "2026-11-10",
                Status = "PERLU_INPUT",
                NeedsUserAction = true
            };

            panel.UpdateStatus(response);

            Assert.Equal(DashboardStatus.PerluInput, panel.CurrentStatus);
            Assert.Equal("Perlu Catatan", panel.StatusBadgeLabel.Text);
            Assert.Equal(AppTheme.Warning.Background, panel.StatusBadgeLabel.BackColor);
            Assert.Equal(AppTheme.Warning.Ink, panel.StatusBadgeLabel.ForeColor);
        });
    }

    [Fact]
    public void TestStatusBannerPanelUpdatesToHolidayStatus()
    {
        RunSta(() =>
        {
            using var panel = new StatusBannerPanel();
            var response = new TodayStatusResponse
            {
                TargetDate = "2026-11-10",
                Status = "LIBUR",
                IsHoliday = true,
                HolidayName = "Tahun Baru"
            };

            panel.UpdateStatus(response);

            Assert.Equal(DashboardStatus.Libur, panel.CurrentStatus);
            Assert.Equal("Hari Libur (Tahun Baru)", panel.StatusBadgeLabel.Text);
            Assert.Equal(AppTheme.Neutral.Background, panel.StatusBadgeLabel.BackColor);
            Assert.Equal(AppTheme.Neutral.Ink, panel.StatusBadgeLabel.ForeColor);
        });
    }

    [Fact]
    public void TestStatusBannerPanelUpdatesToOfflineStatusDisablesActionButtons()
    {
        RunSta(() =>
        {
            using var panel = new StatusBannerPanel();

            panel.UpdateOffline();

            Assert.Equal(DashboardStatus.Offline, panel.CurrentStatus);
            Assert.True(panel.IsOffline);
            Assert.Equal("Server Offline", panel.StatusBadgeLabel.Text);
            Assert.Equal(AppTheme.Danger.Background, panel.StatusBadgeLabel.BackColor);
            Assert.Equal(AppTheme.Danger.Ink, panel.StatusBadgeLabel.ForeColor);
            Assert.False(panel.RunPipelineButton.Enabled);
            Assert.True(panel.OpenPortalButton.Enabled);
        });
    }

    [Fact]
    public void TestStatusBannerPanelLoadingAndRunningStates()
    {
        RunSta(() =>
        {
            using var panel = new StatusBannerPanel();
            panel.SetLoading(true);
            Assert.True(panel.IsLoading);
            Assert.Equal("Memeriksa...", panel.StatusBadgeLabel.Text);
            Assert.False(panel.RunPipelineButton.Enabled);

            panel.SetPipelineRunning(true);
            Assert.Equal("Memperbarui...", panel.RunPipelineButton.Text);
            Assert.False(panel.RunPipelineButton.Enabled);

            panel.SetLoading(false);
            panel.SetPipelineRunning(false);
            Assert.Equal("Perbarui Bukti & Draf", panel.RunPipelineButton.Text);
            Assert.True(panel.RunPipelineButton.Enabled);
        });
    }
}
