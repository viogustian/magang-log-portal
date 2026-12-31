using System.Drawing;
using System.Net;
using MagangLog.Desktop.Controls;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;
using Xunit;

namespace MagangLog.Desktop.Tests;

public class DraftEditorPanelTests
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
    public void TestDraftEditorPanelInitializesComponents()
    {
        RunSta(() =>
        {
            var handler = new MockHttpMessageHandler("{}");
            var client = new BackendApiClient(new HttpClient(handler));

            using var panel = new DraftEditorPanel(client);

            Assert.True(panel.AutoScroll);
            Assert.NotNull(panel.KehadiranComboBox);
            Assert.Equal(4, panel.KehadiranComboBox.Items.Count);
            Assert.Contains("Hadir", panel.KehadiranComboBox.Items.Cast<string>());
            Assert.Contains("Izin", panel.KehadiranComboBox.Items.Cast<string>());
            Assert.Contains("Sakit", panel.KehadiranComboBox.Items.Cast<string>());
            Assert.Contains("Cuti", panel.KehadiranComboBox.Items.Cast<string>());
            Assert.Equal("Hadir", panel.KehadiranComboBox.SelectedItem);

            Assert.NotNull(panel.AktivitasTextBox);
            Assert.NotNull(panel.PembelajaranTextBox);
            Assert.NotNull(panel.KendalaTextBox);
            Assert.True(panel.AktivitasTextBox.Multiline);
            Assert.Equal(ScrollBars.Vertical, panel.AktivitasTextBox.ScrollBars);

            Assert.Equal("(0/5000 karakter)", panel.AktivitasCharCountLabel.Text);
            Assert.Equal(AppTheme.DangerText.ToArgb(), panel.AktivitasCharCountLabel.ForeColor.ToArgb());

            Assert.Equal("Simpan Draf", panel.SaveDraftButton.Text);
            Assert.Equal("Buat Ulang Draf (agy)", panel.RegenerateDraftButton.Text);
            Assert.Equal("Setujui & Kirim ke Portal", panel.ApproveAndSubmitButton.Text);
            Assert.False(panel.ApproveAndSubmitButton.Enabled);
            Assert.Equal(AppTheme.Neutral.Background, panel.ApproveAndSubmitButton.BackColor);

            Assert.NotNull(panel.SubmissionProgressBar);
            Assert.DoesNotContain("\u2192", panel.ProgressStepLabel.Text);
            Assert.DoesNotContain("\u2014", panel.ProgressStepLabel.Text);
        });
    }

    [Fact]
    public void TestLiveCharacterCountingAndColorThresholds()
    {
        RunSta(() =>
        {
            var handler = new MockHttpMessageHandler("{}");
            var client = new BackendApiClient(new HttpClient(handler));

            using var panel = new DraftEditorPanel(client);

            // < 100 characters -> DangerText
            panel.AktivitasTextBox.Text = new string('A', 80);
            Assert.Equal("(80/5000 karakter)", panel.AktivitasCharCountLabel.Text);
            Assert.Equal(AppTheme.DangerText.ToArgb(), panel.AktivitasCharCountLabel.ForeColor.ToArgb());

            // 100 - 4900 characters -> Success Ink
            panel.AktivitasTextBox.Text = new string('B', 150);
            Assert.Equal("(150/5000 karakter)", panel.AktivitasCharCountLabel.Text);
            Assert.Equal(AppTheme.Success.Ink.ToArgb(), panel.AktivitasCharCountLabel.ForeColor.ToArgb());

            // > 4900 characters -> Warning Ink
            panel.AktivitasTextBox.Text = new string('C', 4920);
            Assert.Equal("(4920/5000 karakter)", panel.AktivitasCharCountLabel.Text);
            Assert.Equal(AppTheme.Warning.Ink.ToArgb(), panel.AktivitasCharCountLabel.ForeColor.ToArgb());
        });
    }

    [Fact]
    public void TestApproveAndSubmitButtonEnablesOnlyWhenAllThreeFieldsMeetMinimum()
    {
        RunSta(() =>
        {
            var handler = new MockHttpMessageHandler("{}");
            var client = new BackendApiClient(new HttpClient(handler));

            using var panel = new DraftEditorPanel(client);

            var validText = new string('X', 120);
            var shortText = new string('Y', 80);

            panel.AktivitasTextBox.Text = validText;
            panel.PembelajaranTextBox.Text = shortText;
            panel.KendalaTextBox.Text = validText;
            Assert.False(panel.ApproveAndSubmitButton.Enabled);

            panel.PembelajaranTextBox.Text = validText;
            Assert.True(panel.ApproveAndSubmitButton.Enabled);
            Assert.Equal(AppTheme.TealAccent, panel.ApproveAndSubmitButton.BackColor);

            panel.KendalaTextBox.Text = shortText;
            Assert.False(panel.ApproveAndSubmitButton.Enabled);
        });
    }

    [Fact]
    public void TestLoadEntryPopulatesFieldsAndCalculatesCounters()
    {
        RunSta(() =>
        {
            var handler = new MockHttpMessageHandler("{}");
            var client = new BackendApiClient(new HttpClient(handler));

            using var panel = new DraftEditorPanel(client);

            var entry = new EntryDetailResponse
            {
                EntryId = "entry-1",
                WorkDate = "2026-11-10",
                Kehadiran = "Izin",
                Aktivitas = new string('A', 110),
                Pembelajaran = new string('B', 120),
                Kendala = new string('C', 130),
                Status = "DRAFTED"
            };

            panel.LoadEntry(entry);

            Assert.Equal("Izin", panel.KehadiranComboBox.SelectedItem);
            Assert.Equal(entry.Aktivitas, panel.AktivitasTextBox.Text);
            Assert.Equal(entry.Pembelajaran, panel.PembelajaranTextBox.Text);
            Assert.Equal(entry.Kendala, panel.KendalaTextBox.Text);

            Assert.Equal("(110/5000 karakter)", panel.AktivitasCharCountLabel.Text);
            Assert.Equal("(120/5000 karakter)", panel.PembelajaranCharCountLabel.Text);
            Assert.Equal("(130/5000 karakter)", panel.KendalaCharCountLabel.Text);
            Assert.True(panel.ApproveAndSubmitButton.Enabled);
        });
    }

    [Fact]
    public async Task TestSaveDraftAsyncCallsApi()
    {
        var editJson = """
        {
            "success": true,
            "validation_passed": true,
            "validation_errors": []
        }
        """;

        var handler = new MockHttpMessageHandler(editJson);
        var client = new BackendApiClient(new HttpClient(handler));

        DraftEditorPanel? panel = null;
        RunSta(() =>
        {
            panel = new DraftEditorPanel(client);
            panel.AktivitasTextBox.Text = new string('A', 120);
            panel.PembelajaranTextBox.Text = new string('B', 120);
            panel.KendalaTextBox.Text = new string('C', 120);
        });

        try
        {
            var success = await panel!.SaveDraftAsync();
            Assert.True(success);
            Assert.Single(handler.SentRequests);
            Assert.EndsWith("/api/entry/edit", handler.SentRequests[0].RequestUri!.AbsolutePath);
        }
        finally
        {
            panel?.Dispose();
        }
    }

    [Fact]
    public async Task TestRegenerateDraftAsyncCallsApiAndLoadsResult()
    {
        var draftJson = """
        {
            "success": true,
            "draft": {
                "entry_id": "regen-1",
                "work_date": "2026-11-10",
                "kehadiran": "Hadir",
                "aktivitas": "Regenerated aktivitas content here with sufficient length to be valid",
                "pembelajaran": "Regenerated pembelajaran content here with sufficient length to be valid",
                "kendala": "Regenerated kendala content here with sufficient length to be valid",
                "status": "DRAFTED",
                "validation_passed": true,
                "validation_errors": []
            },
            "validation_passed": true,
            "validation_errors": []
        }
        """;

        var handler = new MockHttpMessageHandler(draftJson);
        var client = new BackendApiClient(new HttpClient(handler));

        DraftEditorPanel? panel = null;
        RunSta(() =>
        {
            panel = new DraftEditorPanel(client);
        });

        try
        {
            var success = await panel!.RegenerateDraftAsync("2026-11-10");
            Assert.True(success);
            Assert.Equal("Regenerated aktivitas content here with sufficient length to be valid", panel.AktivitasTextBox.Text);
        }
        finally
        {
            panel?.Dispose();
        }
    }

    [Fact]
    public async Task TestApproveAndSubmitAsyncUpdatesProgressStages()
    {
        var approveJson = """
        {
            "success": true,
            "final_status": "SUDAH_TERKIRIM",
            "error_message": null
        }
        """;

        var handler = new MockHttpMessageHandler(approveJson);
        var client = new BackendApiClient(new HttpClient(handler));

        DraftEditorPanel? panel = null;
        RunSta(() =>
        {
            panel = new DraftEditorPanel(client);
            panel.AktivitasTextBox.Text = new string('A', 120);
            panel.PembelajaranTextBox.Text = new string('B', 120);
            panel.KendalaTextBox.Text = new string('C', 120);
        });

        try
        {
            var success = await panel!.ApproveAndSubmitAsync("2026-11-10");
            Assert.True(success);
            Assert.Equal(100, panel.SubmissionProgressBar.Value);
            Assert.Contains("Verifikasi halaman portal selesai", panel.ProgressStepLabel.Text);
        }
        finally
        {
            panel?.Dispose();
        }
    }

    [Fact]
    public async Task TestRegenerateDraftAsync_ForwardsBackendErrorDetailWithoutGemini()
    {
        var handler = new MockHttpMessageHandler(
            """{"detail": "Antigravity CLI belum login. Jalankan agy login terlebih dahulu."}""",
            HttpStatusCode.ServiceUnavailable);
        var client = new BackendApiClient(new HttpClient(handler));

        DraftEditorPanel? panel = null;
        string? capturedError = null;
        RunSta(() =>
        {
            panel = new DraftEditorPanel(client)
            {
                ErrorNotifier = (_, msg) => capturedError = msg
            };
        });

        try
        {
            var ok = await panel!.RegenerateDraftAsync("2026-11-10");
            Assert.False(ok);
            Assert.NotNull(capturedError);
            Assert.Contains("agy login", capturedError);
            Assert.DoesNotContain("gemini", capturedError, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            panel?.Dispose();
        }
    }

    [Fact]
    public void TestDraftEditorPanel_FlowsFluentlyAtNarrowWidth()
    {
        RunSta(() =>
        {
            using var panel = new DraftEditorPanel { Size = new Size(460, 500) };
            panel.CreateControl();
            panel.PerformLayout();

            var mainTable = panel.Controls.OfType<TableLayoutPanel>().Single();
            Assert.True(mainTable.Width <= panel.ClientSize.Width);
            foreach (Control child in mainTable.Controls)
            {
                Assert.True(child.Right <= mainTable.Width + 2, $"Control '{child.Text}' overflowed narrow width.");
            }
        });
    }
}
