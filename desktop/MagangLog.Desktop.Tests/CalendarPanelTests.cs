using MagangLog.Desktop.Controls;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;
using Xunit;

namespace MagangLog.Desktop.Tests;

public class CalendarPanelTests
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
    public void TestCalendarPanelInitializesWithSevenColumnsAndAccessibleNav()
    {
        RunSta(() =>
        {
            using var panel = new CalendarPanel();

            Assert.Equal(7, panel.CalendarGrid.ColumnCount);
            Assert.Equal("Sen", panel.CalendarGrid.Columns[0].HeaderText);
            Assert.Equal("Sel", panel.CalendarGrid.Columns[1].HeaderText);
            Assert.Equal("Rab", panel.CalendarGrid.Columns[2].HeaderText);
            Assert.Equal("Kam", panel.CalendarGrid.Columns[3].HeaderText);
            Assert.Equal("Jum", panel.CalendarGrid.Columns[4].HeaderText);
            Assert.Equal("Sab", panel.CalendarGrid.Columns[5].HeaderText);
            Assert.Equal("Min", panel.CalendarGrid.Columns[6].HeaderText);

            Assert.Equal("<", panel.PrevMonthButton.Text);
            Assert.Equal(">", panel.NextMonthButton.Text);
            Assert.Equal("Bulan sebelumnya", panel.PrevMonthButton.AccessibleName);
            Assert.Equal("Bulan berikutnya", panel.NextMonthButton.AccessibleName);
            Assert.NotNull(panel.MonthTitleLabel);

            // Legend uses clean text without decorative emojis
            var headerPanel = panel.Controls.OfType<Panel>().Single(c => c.Dock == DockStyle.Top);
            var legendFlow = headerPanel.Controls.OfType<FlowLayoutPanel>().Single(f => f.Dock == DockStyle.Right);
            var legendLabels = legendFlow.Controls.OfType<Label>().Select(l => l.Text).ToList();
            Assert.All(legendLabels, t => Assert.DoesNotContain(t, c => c > 127));
        });
    }

    [Fact]
    public void TestSetMonthUpdatesGridRowCountAndTitle()
    {
        RunSta(() =>
        {
            using var panel = new CalendarPanel();
            panel.SetMonth(2026, 10);

            Assert.Contains("Oktober 2026", panel.MonthTitleLabel.Text);
            Assert.Equal(5, panel.CalendarGrid.RowCount);
            Assert.Equal(5, panel.CurrentMatrix.Count);
            Assert.Equal(PanelLoadState.Loaded, panel.CurrentState);
            Assert.False(panel.StatusMessageLabel.Visible);
        });
    }

    [Fact]
    public async Task TestPrevAndNextMonthNavigation()
    {
        var handler = new MockHttpMessageHandler("{\"days\":[]}");
        var client = new BackendApiClient(new HttpClient(handler));

        CalendarPanel? panel = null;
        RunSta(() =>
        {
            panel = new CalendarPanel(client);
            panel.SetMonth(2026, 10);
        });

        try
        {
            int? changedYear = null;
            int? changedMonth = null;
            panel!.OnMonthChanged += (y, m) =>
            {
                changedYear = y;
                changedMonth = m;
            };

            await panel.NavigatePrevMonthAsync();
            Assert.Equal(2026, panel.CurrentYear);
            Assert.Equal(9, panel.CurrentMonth);
            Assert.Equal(2026, changedYear);
            Assert.Equal(9, changedMonth);
            Assert.Equal(PanelLoadState.Loaded, panel.CurrentState);

            await panel.NavigateNextMonthAsync();
            Assert.Equal(2026, panel.CurrentYear);
            Assert.Equal(10, panel.CurrentMonth);
        }
        finally
        {
            panel?.Dispose();
        }
    }

    [Fact]
    public async Task TestLoadMonthAsync_SetsErrorStateWhenBackendFails()
    {
        var handler = new MockHttpMessageHandler(_ => throw new HttpRequestException("offline"));
        var client = new BackendApiClient(new HttpClient(handler));

        CalendarPanel? panel = null;
        RunSta(() =>
        {
            panel = new CalendarPanel(client);
        });

        try
        {
            await panel!.LoadMonthAsync(2026, 10);

            Assert.True(panel.HasError);
            Assert.Equal(PanelLoadState.Error, panel.CurrentState);
            Assert.True(panel.StatusMessageLabel.Visible);
            Assert.Equal(AppTheme.Danger.Background, panel.StatusMessageLabel.BackColor);
            Assert.Equal(AppTheme.Danger.Ink, panel.StatusMessageLabel.ForeColor);
            Assert.Contains("Gagal memuat data kalender", panel.StatusMessageLabel.Text);
        }
        finally
        {
            panel?.Dispose();
        }
    }

    [Fact]
    public void TestCellClick_FiresOnDaySelected_ForValidDay()
    {
        RunSta(() =>
        {
            using var panel = new CalendarPanel();
            panel.SetMonth(2026, 10);

            CalendarDayCellModel? selected = null;
            panel.OnDaySelected += cell => selected = cell;

            panel.SimulateCellClick(0, 3);

            Assert.NotNull(selected);
            Assert.Equal(1, selected.DayNumber);
            Assert.Equal("2026-10-01", selected.DateString);

            selected = null;
            panel.SimulateCellClick(0, 0);
            Assert.Null(selected);
        });
    }

    [Fact]
    public void TestCellFormatting_AppliesAppThemeStatusBackgroundColor()
    {
        RunSta(() =>
        {
            var data = new MonthCalendarResponse
            {
                Days = new List<CalendarDayInfo>
                {
                    new() { Date = "2026-10-01", DayName = "Kamis", Status = "TERKIRIM" }
                }
            };

            using var panel = new CalendarPanel();
            panel.SetMonth(2026, 10, data);

            var color = panel.GetCellBackgroundColor(0, 3);
            Assert.Equal(AppTheme.Success.Background.ToArgb(), color.ToArgb());
        });
    }

    [Fact]
    public void TestCalendarLayout_HeaderDoesNotOverlapGridAndSixWeekMonthFitsCleanly()
    {
        RunSta(() =>
        {
            using var dashboard = new MagangLog.Desktop.Forms.MainDashboardForm();
            dashboard.Width = dashboard.MinimumSize.Width; // 800px narrowest supported width
            dashboard.CreateControl();
            dashboard.PerformLayout();

            var panel = dashboard.CalendarPanel;
            panel.SetMonth(2026, 11); // November 2026 spans 6 calendar rows
            panel.PerformLayout();

            var headerPanel = panel.Controls.OfType<Panel>().Single(c => c.Dock == DockStyle.Top);
            Assert.True(
                panel.CalendarGrid.Top >= headerPanel.Bottom,
                $"CalendarGrid.Top ({panel.CalendarGrid.Top}) overlaps headerPanel.Bottom ({headerPanel.Bottom}).");

            var flows = headerPanel.Controls.OfType<FlowLayoutPanel>().ToList();
            var navFlow = flows.Single(f => f.Dock == DockStyle.Left);
            var legendFlow = flows.Single(f => f.Dock == DockStyle.Right);
            Assert.True(
                legendFlow.Left >= navFlow.Right,
                $"legendFlow.Left ({legendFlow.Left}) collides with navFlow.Right ({navFlow.Right}) at minimum width.");

            Assert.Equal(6, panel.CalendarGrid.RowCount);
            int totalRowsHeight = panel.CalendarGrid.Rows.Cast<DataGridViewRow>().Sum(r => r.Height);
            int neededHeight = panel.CalendarGrid.ColumnHeadersHeight + totalRowsHeight;
            Assert.True(
                neededHeight <= panel.CalendarGrid.ClientSize.Height + 2,
                $"6-row month needs {neededHeight}px inside CalendarGrid, exceeds ClientSize.Height ({panel.CalendarGrid.ClientSize.Height}px).");
        });
    }
}
