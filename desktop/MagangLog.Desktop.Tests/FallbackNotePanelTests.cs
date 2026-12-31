using System.Net;
using MagangLog.Desktop.Controls;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using Xunit;

namespace MagangLog.Desktop.Tests;

public class FallbackNotePanelTests
{
    [Fact]
    public void TestFallbackNotePanelInitialization()
    {
        var panel = new FallbackNotePanel();

        Assert.NotNull(panel.CategoryComboBox);
        Assert.Equal(3, panel.CategoryComboBox.Items.Count);
        Assert.Equal("Aktivitas", panel.CategoryComboBox.SelectedItem);

        Assert.NotNull(panel.NoteTextBox);
        Assert.Empty(panel.NoteTextBox.Text);

        Assert.NotNull(panel.SendNoteButton);
        Assert.Equal("Simpan Catatan", panel.SendNoteButton.Text);
        Assert.NotNull(panel.SwitchToEditorButton);
        Assert.Equal("Kembali ke Editor Draf", panel.SwitchToEditorButton.Text);
        Assert.False(panel.ErrorLabel.Visible);

        // Verify zero em dashes and zero non-ASCII emojis in visible copy
        var table = panel.Controls.OfType<TableLayoutPanel>().Single();
        var noticeLabels = table.Controls.OfType<TableLayoutPanel>().First().Controls.OfType<Label>().ToList();
        Assert.Contains(noticeLabels, l => l.Text == "Catatan Refleksi Cepat: Butuh Input Kegiatan");
        Assert.All(noticeLabels, l => Assert.DoesNotContain("\u2014", l.Text));
        Assert.All(noticeLabels, l => Assert.DoesNotContain("ADR-", l.Text));
        Assert.DoesNotContain(panel.SendNoteButton.Text, c => c > 127);
        Assert.DoesNotContain(panel.SwitchToEditorButton.Text, c => c > 127);
    }

    [Fact]
    public void TestFallbackNotePanel_FlowsFluentlyAtNarrowWidth()
    {
        using var panel = new FallbackNotePanel { Size = new System.Drawing.Size(460, 500) };
        panel.CreateControl();
        panel.PerformLayout();

        var mainTable = panel.Controls.OfType<TableLayoutPanel>().Single();
        Assert.True(mainTable.Width <= panel.ClientSize.Width);
        foreach (Control child in mainTable.Controls)
        {
            Assert.True(child.Right <= mainTable.Width + 2, $"Control '{child.Text}' overflowed narrow width.");
        }
    }

    [Theory]
    [InlineData("Aktivitas", "aktivitas")]
    [InlineData("Pembelajaran", "pembelajaran")]
    [InlineData("Kendala", "kendala")]
    public void TestCategoryKeyResolution(string displayCategory, string expectedKey)
    {
        var panel = new FallbackNotePanel();
        panel.CategoryComboBox.SelectedItem = displayCategory;

        var key = panel.GetSelectedCategoryKey();
        Assert.Equal(expectedKey, key);
    }

    [Fact]
    public async Task TestSubmitEmptyNote_ShowsValidationError()
    {
        var handler = new MockHttpMessageHandler("{}");
        var client = new BackendApiClient(new HttpClient(handler));
        var panel = new FallbackNotePanel(client);

        panel.NoteTextBox.Text = "   ";
        var submittedFired = false;
        panel.OnNoteSubmitted += () => submittedFired = true;

        var success = await panel.SubmitNoteAsync("2026-11-10");

        Assert.False(success);
        Assert.False(submittedFired);
        Assert.True(panel.ErrorLabel.Visible);
        Assert.Contains("Catatan tidak boleh kosong", panel.ErrorLabel.Text);
        Assert.Empty(handler.SentRequests);
    }

    [Fact]
    public async Task TestSubmitValidNote_Success_ClearsTextAndTriggersEvent()
    {
        var cannedJson = """
        {
            "success": true,
            "note_id": "note-created-1",
            "created_at": "2026-11-10T10:15:00Z"
        }
        """;
        var handler = new MockHttpMessageHandler(cannedJson);
        var client = new BackendApiClient(new HttpClient(handler));
        var panel = new FallbackNotePanel(client);

        panel.CategoryComboBox.SelectedItem = "Aktivitas";
        panel.NoteTextBox.Text = "Mengerjakan tugas integrasi FallbackNotePanel dengan unit testing.";

        var submittedFired = false;
        panel.OnNoteSubmitted += () => submittedFired = true;

        var success = await panel.SubmitNoteAsync("2026-11-10");

        Assert.True(success);
        Assert.True(submittedFired);
        Assert.Empty(panel.NoteTextBox.Text);
        Assert.False(panel.ErrorLabel.Visible);
        Assert.Single(handler.SentRequests);
        Assert.Equal(HttpMethod.Post, handler.SentRequests[0].Method);
        Assert.EndsWith("/api/notes", handler.SentRequests[0].RequestUri!.AbsolutePath);
    }

    [Fact]
    public void TestSwitchToEditorButton_FiresEvent()
    {
        var panel = new FallbackNotePanel();
        var switchedFired = false;
        panel.OnSwitchToEditorRequested += () => switchedFired = true;

        panel.SwitchToEditor();

        Assert.True(switchedFired);
    }
}
