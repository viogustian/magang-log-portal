using System.Drawing;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Controls;

/// <summary>
/// Quick reflection note fallback panel (ADR-0003) displayed when today's evidence is empty
/// or requires manual input. Flows fluidly within 800x600 layouts using AppTheme tokens.
/// </summary>
public class FallbackNotePanel : Panel
{
    private readonly BackendApiClient _apiClient;
    private string _targetDate = DateTime.Today.ToString("yyyy-MM-dd");

    public ComboBox CategoryComboBox { get; }
    public TextBox NoteTextBox { get; }
    public Label CharCountLabel { get; }
    public Label ErrorLabel { get; }
    public Label StatusLabel { get; }

    public Button SendNoteButton { get; }
    public Button SwitchToEditorButton { get; }

    public event Action? OnNoteSubmitted;
    public event Action? OnSwitchToEditorRequested;

    public FallbackNotePanel(BackendApiClient? apiClient = null)
    {
        _apiClient = apiClient ?? new BackendApiClient();

        Dock = DockStyle.Fill;
        AutoScroll = true;
        BackColor = AppTheme.Canvas;
        Padding = new Padding(AppTheme.SpaceLg, AppTheme.SpaceLg, AppTheme.SpaceLg, AppTheme.SpaceXl);

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        // Semantic Warning Notice Card (auto-sized so text wraps cleanly at narrow widths)
        var noticeCard = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            BackColor = AppTheme.Warning.Background,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceLg),
            Padding = new Padding(AppTheme.SpaceLg, AppTheme.SpaceMd, AppTheme.SpaceLg, AppTheme.SpaceMd)
        };
        noticeCard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        var noticeTitle = new Label
        {
            Text = "Catatan Refleksi Cepat: Butuh Input Kegiatan",
            Font = AppTheme.SectionHeading,
            ForeColor = AppTheme.Warning.Ink,
            Dock = DockStyle.Fill,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceXs)
        };

        var noticeDesc = new Label
        {
            Text = "Bukti aktivitas otomatis hari ini belum tersedia atau sistem memerlukan input manual. " +
                   "Tuliskan ringkasan kegiatan, pembelajaran, atau kendala Anda di bawah untuk melanjutkan penyusunan logbook.",
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.Warning.Ink,
            Dock = DockStyle.Fill,
            AutoSize = true,
            Margin = Padding.Empty
        };

        noticeCard.Controls.Add(noticeTitle);
        noticeCard.Controls.Add(noticeDesc);
        mainLayout.Controls.Add(noticeCard);

        // Category Card
        var categoryCard = new Panel
        {
            Dock = DockStyle.Fill,
            Height = 68,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm),
            Margin = new Padding(0, 0, 0, AppTheme.SpaceMd)
        };
        AppTheme.StyleSurfaceCard(categoryCard, subtle: false);

        var lblCategory = new Label
        {
            Text = "Kategori Catatan",
            Dock = DockStyle.Top,
            Height = 20,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkSecondary
        };

        CategoryComboBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Dock = DockStyle.Bottom,
            Font = AppTheme.Body,
            ForeColor = AppTheme.InkPrimary,
            BackColor = AppTheme.Surface,
            Cursor = Cursors.Hand,
            AccessibleName = "Kategori Catatan"
        };
        CategoryComboBox.Items.AddRange(new object[] { "Aktivitas", "Pembelajaran", "Kendala" });
        CategoryComboBox.SelectedItem = "Aktivitas";
        categoryCard.Controls.Add(CategoryComboBox);
        categoryCard.Controls.Add(lblCategory);
        mainLayout.Controls.Add(categoryCard);

        // Note Input Card
        var noteCard = new Panel
        {
            Dock = DockStyle.Fill,
            Height = 200,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm),
            Margin = new Padding(0, 0, 0, AppTheme.SpaceSm)
        };
        AppTheme.StyleSurfaceCard(noteCard, subtle: false);

        var lblNote = new Label
        {
            Text = "Isi Catatan Refleksi Ringkas",
            Dock = DockStyle.Top,
            Height = 22,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkSecondary
        };

        NoteTextBox = new TextBox
        {
            Multiline = true,
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            ScrollBars = ScrollBars.Vertical,
            Font = AppTheme.Body,
            ForeColor = AppTheme.InkPrimary,
            BackColor = AppTheme.Surface,
            AccessibleName = "Isi Catatan Refleksi Ringkas"
        };
        NoteTextBox.TextChanged += (_, _) => UpdateCharCount();

        var noteBottomBar = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 22,
            BackColor = Color.Transparent
        };

        CharCountLabel = new Label
        {
            Text = "0 / 5000 karakter",
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkMuted,
            Dock = DockStyle.Right,
            AutoSize = true
        };

        noteBottomBar.Controls.Add(CharCountLabel);
        noteCard.Controls.Add(NoteTextBox);
        noteCard.Controls.Add(noteBottomBar);
        noteCard.Controls.Add(lblNote);
        mainLayout.Controls.Add(noteCard);

        // Error & Status Feedback Labels
        ErrorLabel = new Label
        {
            Text = "Catatan tidak boleh kosong.",
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.DangerText,
            Dock = DockStyle.Fill,
            AutoSize = true,
            Visible = false,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceXs)
        };
        mainLayout.Controls.Add(ErrorLabel);

        StatusLabel = new Label
        {
            Text = "Catatan berhasil disimpan.",
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.Success.Ink,
            Dock = DockStyle.Fill,
            AutoSize = true,
            Visible = false,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceXs)
        };
        mainLayout.Controls.Add(StatusLabel);

        // Action Buttons Bar
        var buttonsBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            BackColor = Color.Transparent,
            Margin = new Padding(0, AppTheme.SpaceSm, 0, 0)
        };

        SendNoteButton = new Button
        {
            Text = "Simpan Catatan",
            Height = 36,
            AutoSize = true,
            Padding = new Padding(AppTheme.SpaceLg, 0, AppTheme.SpaceLg, 0),
            Margin = new Padding(0, 0, AppTheme.SpaceSm, AppTheme.SpaceSm)
        };
        AppTheme.StylePrimaryButton(SendNoteButton);
        SendNoteButton.Click += async (_, _) => await SubmitNoteAsync();

        SwitchToEditorButton = new Button
        {
            Text = "Kembali ke Editor Draf",
            Height = 36,
            AutoSize = true,
            Padding = new Padding(AppTheme.SpaceMd, 0, AppTheme.SpaceMd, 0),
            Margin = new Padding(0, 0, 0, AppTheme.SpaceSm)
        };
        AppTheme.StyleSecondaryButton(SwitchToEditorButton);
        SwitchToEditorButton.Click += (_, _) => SwitchToEditor();

        buttonsBar.Controls.Add(SendNoteButton);
        buttonsBar.Controls.Add(SwitchToEditorButton);
        mainLayout.Controls.Add(buttonsBar);

        Controls.Add(mainLayout);
        UpdateCharCount();
    }

    public void SetTargetDate(string? dateStr)
    {
        if (!string.IsNullOrWhiteSpace(dateStr))
        {
            _targetDate = dateStr.Trim();
        }
    }

    public string GetSelectedCategoryKey()
    {
        var selected = CategoryComboBox.SelectedItem?.ToString() ?? "Aktivitas";
        return selected.Trim().ToLowerInvariant() switch
        {
            "pembelajaran" => "pembelajaran",
            "kendala" => "kendala",
            _ => "aktivitas"
        };
    }

    private void UpdateCharCount()
    {
        var count = NoteTextBox.Text.Length;
        CharCountLabel.Text = $"{count} / 5000 karakter";
        CharCountLabel.ForeColor = count > 5000 ? AppTheme.DangerText : AppTheme.InkMuted;
    }

    public void SwitchToEditor()
    {
        OnSwitchToEditorRequested?.Invoke();
    }

    public async Task<bool> SubmitNoteAsync(string? workDate = null)
    {
        var targetDate = !string.IsNullOrWhiteSpace(workDate) ? workDate : _targetDate;
        var rawNote = NoteTextBox.Text;

        ErrorLabel.Visible = false;
        StatusLabel.Visible = false;

        if (!FallbackNoteHelper.IsValidNote(rawNote))
        {
            ErrorLabel.Text = "Catatan tidak boleh kosong atau melebihi 5000 karakter.";
            ErrorLabel.Visible = true;
            return false;
        }

        SendNoteButton.Enabled = false;
        SendNoteButton.Text = "Menyimpan...";

        try
        {
            var req = new CreateNoteRequest
            {
                WorkDate = targetDate,
                Category = GetSelectedCategoryKey(),
                Note = rawNote.Trim()
            };

            var res = await _apiClient.PostNoteAsync(req);
            if (res != null && res.Success)
            {
                NoteTextBox.Text = string.Empty;
                StatusLabel.Text = "Catatan berhasil disimpan. Pipeline sedang diperbarui...";
                StatusLabel.Visible = true;
                OnNoteSubmitted?.Invoke();
                return true;
            }

            ErrorLabel.Text = "Gagal menyimpan catatan ke backend. Pastikan server aktif.";
            ErrorLabel.Visible = true;
            return false;
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = $"Terjadi kesalahan: {ex.Message}";
            ErrorLabel.Visible = true;
            return false;
        }
        finally
        {
            SendNoteButton.Enabled = true;
            SendNoteButton.Text = "Simpan Catatan";
        }
    }
}
