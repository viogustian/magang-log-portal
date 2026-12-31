using System.Drawing;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Controls;

/// <summary>
/// Focal daily logbook draft reviewer and inline editor built on the Editorial Civic Workbench
/// theme. Flows fluidly at 800x600 without fixed 600px/620px interior widths.
/// </summary>
public class DraftEditorPanel : Panel
{
    private readonly BackendApiClient _apiClient;

    public const string DefaultProgressText =
        "Tahapan pengiriman: 1. Isi formulir, 2. Kirim ke portal, 3. Verifikasi halaman";

    public ComboBox KehadiranComboBox { get; }
    public TextBox AktivitasTextBox { get; }
    public TextBox PembelajaranTextBox { get; }
    public TextBox KendalaTextBox { get; }

    public Label AktivitasCharCountLabel { get; }
    public Label PembelajaranCharCountLabel { get; }
    public Label KendalaCharCountLabel { get; }

    public Button SaveDraftButton { get; }
    public Button RegenerateDraftButton { get; }
    public Button ApproveAndSubmitButton { get; }

    public ProgressBar SubmissionProgressBar { get; }
    public Label ProgressStepLabel { get; }

    public EntryDetailResponse? CurrentEntry { get; private set; }
    public Action<string, string>? ErrorNotifier { get; set; }

    public event Action? OnDraftUpdated;

    public DraftEditorPanel(BackendApiClient? apiClient = null)
    {
        _apiClient = apiClient ?? new BackendApiClient();
        ErrorNotifier = (title, message) => MessageBox.Show(
            message,
            title,
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);

        Dock = DockStyle.Fill;
        AutoScroll = true;
        BackColor = AppTheme.Canvas;
        Padding = new Padding(AppTheme.SpaceLg, AppTheme.SpaceLg, AppTheme.SpaceLg, AppTheme.SpaceXl);

        var mainContainer = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        mainContainer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        // Header Title
        var lblHeader = new Label
        {
            Text = "Draf Logbook Harian",
            Font = AppTheme.SectionHeading,
            ForeColor = AppTheme.InkPrimary,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceMd)
        };
        mainContainer.Controls.Add(lblHeader);

        // 1. Kehadiran Card
        var kehadiranCard = CreateSurfaceCard(height: 68);
        var lblKehadiran = new Label
        {
            Text = "Status Kehadiran",
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkSecondary,
            Dock = DockStyle.Top,
            Height = 20
        };
        KehadiranComboBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Dock = DockStyle.Bottom,
            Font = AppTheme.Body,
            ForeColor = AppTheme.InkPrimary,
            BackColor = AppTheme.Surface,
            Cursor = Cursors.Hand,
            AccessibleName = "Status Kehadiran"
        };
        KehadiranComboBox.Items.AddRange(new object[] { "Hadir", "Izin", "Sakit", "Cuti" });
        KehadiranComboBox.SelectedItem = "Hadir";
        kehadiranCard.Controls.Add(KehadiranComboBox);
        kehadiranCard.Controls.Add(lblKehadiran);
        mainContainer.Controls.Add(kehadiranCard);

        // 2. Aktivitas Utama Card
        AktivitasTextBox = CreateMultilineTextBox("Aktivitas Utama");
        AktivitasCharCountLabel = CreateCharCountLabel();
        mainContainer.Controls.Add(CreateFieldCard(
            "Aktivitas Utama (Minimal 100 karakter)",
            AktivitasTextBox,
            AktivitasCharCountLabel));

        // 3. Pembelajaran Card
        PembelajaranTextBox = CreateMultilineTextBox("Pembelajaran dan Refleksi");
        PembelajaranCharCountLabel = CreateCharCountLabel();
        mainContainer.Controls.Add(CreateFieldCard(
            "Pembelajaran / Refleksi (Minimal 100 karakter)",
            PembelajaranTextBox,
            PembelajaranCharCountLabel));

        // 4. Kendala & Solusi Card
        KendalaTextBox = CreateMultilineTextBox("Kendala dan Solusi");
        KendalaCharCountLabel = CreateCharCountLabel();
        mainContainer.Controls.Add(CreateFieldCard(
            "Kendala & Solusi (Minimal 100 karakter)",
            KendalaTextBox,
            KendalaCharCountLabel));

        // Live character count & validation
        AktivitasTextBox.TextChanged += (_, _) => UpdateValidationState();
        PembelajaranTextBox.TextChanged += (_, _) => UpdateValidationState();
        KendalaTextBox.TextChanged += (_, _) => UpdateValidationState();

        // 5. Actions Bar (fluid wrap so buttons never clip at 800x600)
        var actionsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            BackColor = Color.Transparent,
            Margin = new Padding(0, AppTheme.SpaceXs, 0, AppTheme.SpaceSm)
        };

        SaveDraftButton = new Button
        {
            Text = "Simpan Draf",
            Height = 36,
            AutoSize = true,
            Padding = new Padding(AppTheme.SpaceMd, 0, AppTheme.SpaceMd, 0),
            Margin = new Padding(0, 0, AppTheme.SpaceSm, AppTheme.SpaceSm)
        };
        AppTheme.StyleSecondaryButton(SaveDraftButton);
        SaveDraftButton.Click += async (_, _) => await SaveDraftAsync();

        RegenerateDraftButton = new Button
        {
            Text = "Buat Ulang Draf (agy)",
            Height = 36,
            AutoSize = true,
            Padding = new Padding(AppTheme.SpaceMd, 0, AppTheme.SpaceMd, 0),
            Margin = new Padding(0, 0, AppTheme.SpaceSm, AppTheme.SpaceSm)
        };
        AppTheme.StyleSecondaryButton(RegenerateDraftButton);
        RegenerateDraftButton.Click += async (_, _) => await RegenerateDraftAsync();

        ApproveAndSubmitButton = new Button
        {
            Text = "Setujui & Kirim ke Portal",
            Height = 36,
            AutoSize = true,
            Padding = new Padding(AppTheme.SpaceLg, 0, AppTheme.SpaceLg, 0),
            Margin = new Padding(0, 0, 0, AppTheme.SpaceSm),
            Enabled = false
        };
        AppTheme.StyleAccentButton(ApproveAndSubmitButton);
        ApproveAndSubmitButton.Click += async (_, _) => await ApproveAndSubmitAsync();

        actionsPanel.Controls.Add(SaveDraftButton);
        actionsPanel.Controls.Add(RegenerateDraftButton);
        actionsPanel.Controls.Add(ApproveAndSubmitButton);
        mainContainer.Controls.Add(actionsPanel);

        // 6. Structured Progress Bar and Step Readout
        var progressContainer = new Panel
        {
            Dock = DockStyle.Fill,
            Height = 44,
            BackColor = Color.Transparent,
            Margin = new Padding(0, AppTheme.SpaceXs, 0, AppTheme.SpaceMd)
        };

        SubmissionProgressBar = new ProgressBar
        {
            Dock = DockStyle.Top,
            Height = 8,
            Style = ProgressBarStyle.Continuous,
            Value = 0,
            Visible = false
        };

        ProgressStepLabel = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 28,
            Text = DefaultProgressText,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkSecondary,
            TextAlign = ContentAlignment.MiddleLeft,
            Visible = false
        };

        progressContainer.Controls.Add(ProgressStepLabel);
        progressContainer.Controls.Add(SubmissionProgressBar);
        mainContainer.Controls.Add(progressContainer);

        Controls.Add(mainContainer);

        UpdateValidationState();
    }

    private static Panel CreateSurfaceCard(int height)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            Height = height,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm),
            Margin = new Padding(0, 0, 0, AppTheme.SpaceMd)
        };
        AppTheme.StyleSurfaceCard(card, subtle: false);
        return card;
    }

    private static TextBox CreateMultilineTextBox(string accessibleName)
    {
        return new TextBox
        {
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            Font = AppTheme.Body,
            ForeColor = AppTheme.InkPrimary,
            BackColor = AppTheme.Surface,
            AccessibleName = accessibleName
        };
    }

    private static Label CreateCharCountLabel()
    {
        return new Label
        {
            Dock = DockStyle.Bottom,
            Height = 20,
            Text = "(0/5000 karakter)",
            Font = AppTheme.Caption,
            ForeColor = AppTheme.DangerText,
            TextAlign = ContentAlignment.MiddleRight
        };
    }

    private static Panel CreateFieldCard(string title, TextBox textBox, Label charCountLabel)
    {
        var card = CreateSurfaceCard(height: 152);

        var header = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 22,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkSecondary
        };

        var body = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, 0)
        };
        body.Controls.Add(textBox);
        body.Controls.Add(charCountLabel);

        card.Controls.Add(body);
        card.Controls.Add(header);
        return card;
    }

    /// <summary>
    /// Update live character counts, WCAG AA threshold colors, and submit button enable status.
    /// </summary>
    public void UpdateValidationState()
    {
        UpdateCounter(AktivitasTextBox.Text, AktivitasCharCountLabel);
        UpdateCounter(PembelajaranTextBox.Text, PembelajaranCharCountLabel);
        UpdateCounter(KendalaTextBox.Text, KendalaCharCountLabel);

        ApproveAndSubmitButton.Enabled = CharacterCounterHelper.CanApprove(
            AktivitasTextBox.Text,
            PembelajaranTextBox.Text,
            KendalaTextBox.Text);
    }

    private static void UpdateCounter(string text, Label label)
    {
        var count = text?.Length ?? 0;
        label.Text = CharacterCounterHelper.GetCharacterCountText(count);
        label.ForeColor = CharacterCounterHelper.GetCharacterCountColor(count);
    }

    /// <summary>
    /// Load entry details into form fields.
    /// </summary>
    public void LoadEntry(EntryDetailResponse? entry)
    {
        CurrentEntry = entry;
        if (entry == null)
        {
            KehadiranComboBox.SelectedItem = "Hadir";
            AktivitasTextBox.Text = string.Empty;
            PembelajaranTextBox.Text = string.Empty;
            KendalaTextBox.Text = string.Empty;
            UpdateValidationState();
            return;
        }

        if (KehadiranComboBox.Items.Contains(entry.Kehadiran))
        {
            KehadiranComboBox.SelectedItem = entry.Kehadiran;
        }

        AktivitasTextBox.Text = entry.Aktivitas ?? string.Empty;
        PembelajaranTextBox.Text = entry.Pembelajaran ?? string.Empty;
        KendalaTextBox.Text = entry.Kendala ?? string.Empty;

        UpdateValidationState();
    }

    /// <summary>
    /// Persist current text fields to backend ledger via POST /api/entry/edit.
    /// </summary>
    public async Task<bool> SaveDraftAsync(string? workDate = null)
    {
        var targetDate = workDate ?? CurrentEntry?.WorkDate;
        var req = new EditEntryRequest
        {
            WorkDate = targetDate,
            Kehadiran = KehadiranComboBox.SelectedItem?.ToString() ?? "Hadir",
            Aktivitas = AktivitasTextBox.Text,
            Pembelajaran = PembelajaranTextBox.Text,
            Kendala = KendalaTextBox.Text
        };

        SaveDraftButton.Enabled = false;
        try
        {
            var res = await _apiClient.EditEntryAsync(req);
            if (res != null && res.Success)
            {
                OnDraftUpdated?.Invoke();
                return true;
            }

            ErrorNotifier?.Invoke(
                "Gagal Menyimpan Draf",
                "Gagal menyimpan draf logbook. Pastikan seluruh kolom terisi.");
            return false;
        }
        catch (Exception ex)
        {
            ErrorNotifier?.Invoke(
                "Kesalahan Menyimpan Draf",
                $"Terjadi kesalahan saat menyimpan draf: {ex.Message}");
            return false;
        }
        finally
        {
            SaveDraftButton.Enabled = true;
        }
    }

    /// <summary>
    /// Request fresh Antigravity CLI (agy) draft via POST /api/entry/draft (fail-closed).
    /// </summary>
    public async Task<bool> RegenerateDraftAsync(string? workDate = null)
    {
        var targetDate = workDate ?? CurrentEntry?.WorkDate;
        RegenerateDraftButton.Enabled = false;
        try
        {
            var res = await _apiClient.DraftEntryAsync(targetDate);
            if (res != null && res.Success && res.Draft != null)
            {
                LoadEntry(res.Draft);
                OnDraftUpdated?.Invoke();
                return true;
            }

            var detail = !string.IsNullOrWhiteSpace(res?.ErrorMessage)
                ? res.ErrorMessage
                : "Gagal menyusun ulang draf dengan Antigravity CLI (agy). Pastikan backend aktif dan agy sudah login.";
            ErrorNotifier?.Invoke("Gagal Menyusun Ulang Draf", detail);
            return false;
        }
        catch (Exception ex)
        {
            ErrorNotifier?.Invoke(
                "Kesalahan Menyusun Ulang Draf",
                $"Terjadi kesalahan saat menyusun ulang draf melalui Antigravity CLI (agy): {ex.Message}");
            return false;
        }
        finally
        {
            RegenerateDraftButton.Enabled = true;
        }
    }

    /// <summary>
    /// Coordinate approval and automated submission to Kemnaker Monev portal.
    /// </summary>
    public async Task<bool> ApproveAndSubmitAsync(string? workDate = null)
    {
        if (!CharacterCounterHelper.CanApprove(AktivitasTextBox.Text, PembelajaranTextBox.Text, KendalaTextBox.Text))
        {
            ErrorNotifier?.Invoke(
                "Validasi Belum Terpenuhi",
                "Kolom Aktivitas, Pembelajaran, dan Kendala harus memiliki panjang minimal 100 karakter sebelum disetujui.");
            return false;
        }

        var targetDate = workDate ?? CurrentEntry?.WorkDate;
        SetSubmissionProgress(33, "Tahap 1/3: Mengisi formulir...");

        try
        {
            var saveReq = new EditEntryRequest
            {
                WorkDate = targetDate,
                Kehadiran = KehadiranComboBox.SelectedItem?.ToString() ?? "Hadir",
                Aktivitas = AktivitasTextBox.Text,
                Pembelajaran = PembelajaranTextBox.Text,
                Kendala = KendalaTextBox.Text
            };
            await _apiClient.EditEntryAsync(saveReq);

            SetSubmissionProgress(66, "Tahap 2/3: Mengirim logbook ke portal...");

            var res = await _apiClient.ApproveEntryAsync(targetDate);
            if (res != null && res.Success)
            {
                SetSubmissionProgress(100, "Tahap 3/3: Verifikasi halaman portal selesai");
                OnDraftUpdated?.Invoke();
                return true;
            }

            var errMsg = res?.ErrorMessage ?? "Backend mengembalikan status gagal.";
            ErrorNotifier?.Invoke(
                "Pengiriman Gagal",
                $"Gagal mengirim logbook ke portal Monev Kemnaker:\n{errMsg}");
            return false;
        }
        catch (Exception ex)
        {
            ErrorNotifier?.Invoke(
                "Kesalahan Jaringan",
                $"Terjadi kesalahan koneksi saat pengiriman: {ex.Message}");
            return false;
        }
        finally
        {
            ResetSubmissionProgress();
        }
    }

    private void SetSubmissionProgress(int progressValue, string stepText)
    {
        SubmissionProgressBar.Visible = true;
        SubmissionProgressBar.Value = Math.Clamp(progressValue, 0, 100);
        ProgressStepLabel.Visible = true;
        ProgressStepLabel.Text = stepText;
        ApproveAndSubmitButton.Enabled = false;
        SaveDraftButton.Enabled = false;
        RegenerateDraftButton.Enabled = false;
    }

    private void ResetSubmissionProgress()
    {
        SubmissionProgressBar.Visible = false;
        ProgressStepLabel.Visible = false;
        SaveDraftButton.Enabled = true;
        RegenerateDraftButton.Enabled = true;
        UpdateValidationState();
    }
}
