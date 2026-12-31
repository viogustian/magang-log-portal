using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Forms;

/// <summary>
/// Modal dialog displaying details of a past or selected day's logbook entry,
/// including official text (Aktivitas, Pembelajaran, Kendala), evidence references, and status.
/// </summary>
public class DayDetailForm : Form
{
    private readonly BackendApiClient? _apiClient;
    public string TargetDate { get; }

    public Label DateLabel { get; }
    public Label StatusBadgeLabel { get; }
    public Label KehadiranLabel { get; }
    public TextBox AktivitasTextBox { get; }
    public TextBox PembelajaranTextBox { get; }
    public TextBox KendalaTextBox { get; }
    public Label EvidenceSummaryLabel { get; }
    public Button CloseButton { get; }

    public DayDetailForm(
        string dateStr,
        EntryDetailResponse? entry = null,
        BackendApiClient? apiClient = null)
    {
        TargetDate = dateStr;
        _apiClient = apiClient;

        AppTheme.StyleForm(this);
        Text = $"Detail Logbook: {TargetDate}";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        Size = new Size(680, 620);
        MinimumSize = new Size(520, 480);
        Padding = new Padding(AppTheme.SpaceLg);
        AppIconHelper.ApplyTo(this);

        // Header card (fluid 2-column TableLayoutPanel)
        var headerCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            Padding = new Padding(AppTheme.SpaceLg, AppTheme.SpaceMd, AppTheme.SpaceLg, AppTheme.SpaceMd)
        };
        AppTheme.StyleSurfaceCard(headerCard, subtle: false);

        var headerRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = AppTheme.Surface,
            Margin = Padding.Empty
        };
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        DateLabel = new Label
        {
            Text = $"Tanggal: {TargetDate}",
            Font = AppTheme.Title,
            ForeColor = AppTheme.InkPrimary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };

        StatusBadgeLabel = new Label
        {
            AutoSize = true,
            MinimumSize = new Size(92, 24),
            Anchor = AnchorStyles.Right,
            UseMnemonic = false
        };
        AppTheme.StyleStatusPill(StatusBadgeLabel, AppTheme.Neutral, "KOSONG");

        headerRow.Controls.Add(DateLabel, 0, 0);
        headerRow.Controls.Add(StatusBadgeLabel, 1, 0);
        headerCard.Controls.Add(headerRow);

        // Bottom bar
        var bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 50,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, AppTheme.SpaceMd, 0, 0)
        };

        CloseButton = new Button
        {
            Text = "Tutup",
            Width = 104,
            Height = 36,
            Dock = DockStyle.Right,
            DialogResult = DialogResult.Cancel,
            AccessibleName = "Tutup detail logbook"
        };
        AppTheme.StyleSecondaryButton(CloseButton);
        CloseButton.Click += (_, _) => CloseDialog();
        bottomPanel.Controls.Add(CloseButton);
        CancelButton = CloseButton;

        // Scrollable fluid main content
        var contentPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, AppTheme.SpaceMd, 0, AppTheme.SpaceSm)
        };

        var stack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = AppTheme.Canvas,
            Margin = Padding.Empty
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        // Row 0: Kehadiran row
        var kehadiranRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = AppTheme.Canvas,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceSm)
        };
        kehadiranRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        kehadiranRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        var lblKhdTitle = new Label
        {
            Text = "Status Kehadiran:",
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkSecondary,
            AutoSize = true,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, 0),
            UseMnemonic = false
        };
        KehadiranLabel = new Label
        {
            Text = "Hadir",
            Font = AppTheme.Body,
            ForeColor = AppTheme.InkPrimary,
            AutoSize = true,
            Dock = DockStyle.Fill,
            UseMnemonic = false
        };
        kehadiranRow.Controls.Add(lblKhdTitle, 0, 0);
        kehadiranRow.Controls.Add(KehadiranLabel, 1, 0);

        // Rows 1-3: Official text fields
        AktivitasTextBox = CreateReadOnlyTextBox();
        PembelajaranTextBox = CreateReadOnlyTextBox();
        KendalaTextBox = CreateReadOnlyTextBox();

        var aktivitasCard = CreateFieldCard("Aktivitas Utama", AktivitasTextBox, 118);
        var pembelajaranCard = CreateFieldCard("Pembelajaran / Refleksi", PembelajaranTextBox, 98);
        var kendalaCard = CreateFieldCard("Kendala dan Hambatan", KendalaTextBox, 88);

        // Row 4: Evidence summary
        var evidenceCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, AppTheme.SpaceXs, 0, 0),
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };
        AppTheme.StyleSurfaceCard(evidenceCard, subtle: true);

        EvidenceSummaryLabel = new Label
        {
            Text = "Bukti Terkait: Tidak ada bukti aktivitas terekam.",
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkSecondary,
            BackColor = AppTheme.SurfaceSubtle,
            Dock = DockStyle.Top,
            AutoSize = true,
            UseMnemonic = false
        };
        evidenceCard.Controls.Add(EvidenceSummaryLabel);

        stack.Controls.Add(kehadiranRow, 0, 0);
        stack.Controls.Add(aktivitasCard, 0, 1);
        stack.Controls.Add(pembelajaranCard, 0, 2);
        stack.Controls.Add(kendalaCard, 0, 3);
        stack.Controls.Add(evidenceCard, 0, 4);

        contentPanel.Controls.Add(stack);

        Controls.Add(contentPanel);
        Controls.Add(bottomPanel);
        Controls.Add(headerCard);

        if (entry != null)
        {
            LoadEntry(entry);
        }
        else
        {
            SetEmptyState();
        }
    }

    private static TextBox CreateReadOnlyTextBox()
    {
        return new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            Dock = DockStyle.Fill,
            ScrollBars = ScrollBars.Vertical,
            Font = AppTheme.Body,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.InkPrimary,
            BorderStyle = BorderStyle.None
        };
    }

    private static Panel CreateFieldCard(string title, TextBox textBox, int height)
    {
        var card = new Panel
        {
            Dock = DockStyle.Top,
            Height = height,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceSm),
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };
        AppTheme.StyleSurfaceCard(card, subtle: false);

        var lblTitle = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 20,
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkSecondary,
            UseMnemonic = false
        };

        var bodyWrap = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Surface,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, 0)
        };
        bodyWrap.Controls.Add(textBox);

        card.Controls.Add(bodyWrap);
        card.Controls.Add(lblTitle);
        return card;
    }

    public void LoadEntry(EntryDetailResponse entry)
    {
        KehadiranLabel.Text = entry.Kehadiran ?? "Hadir";
        AktivitasTextBox.Text = entry.Aktivitas ?? string.Empty;
        PembelajaranTextBox.Text = entry.Pembelajaran ?? string.Empty;
        KendalaTextBox.Text = entry.Kendala ?? string.Empty;

        var status = entry.Status?.ToUpperInvariant() ?? "TERKIRIM";
        UpdateStatusBadge(status);

        if (entry.EvidenceRefs != null && entry.EvidenceRefs.Count > 0)
        {
            var summary = string.Join(", ", entry.EvidenceRefs.Select(kv => $"{kv.Key} ({kv.Value.Count})"));
            EvidenceSummaryLabel.Text = $"Bukti Terkait: {summary}";
            EvidenceSummaryLabel.ForeColor = AppTheme.InkPrimary;
        }
    }

    private void SetEmptyState()
    {
        KehadiranLabel.Text = "-";
        AktivitasTextBox.Text = "Tidak ada draf atau catatan resmi logbook yang tersimpan untuk tanggal ini.";
        PembelajaranTextBox.Text = "-";
        KendalaTextBox.Text = "-";
        UpdateStatusBadge("KOSONG");
    }

    private void UpdateStatusBadge(string status)
    {
        var (palette, label) = status switch
        {
            "TERKIRIM" or "BERHASIL" => (AppTheme.Success, status),
            "PENDING" => (AppTheme.Warning, status),
            "TERKUNCI" => (AppTheme.Danger, status),
            "LIBUR" => (AppTheme.Neutral, status),
            _ => (AppTheme.Neutral, "KOSONG")
        };
        AppTheme.StyleStatusPill(StatusBadgeLabel, palette, label);
    }

    public void CloseDialog()
    {
        Close();
    }
}
