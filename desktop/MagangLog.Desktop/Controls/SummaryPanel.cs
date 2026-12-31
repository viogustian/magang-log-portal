using MagangLog.Desktop.Models;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Controls;

/// <summary>
/// Panel for Step 6 of the onboarding wizard displaying a consolidated, fluid summary
/// of all configuration choices with quick "Ubah" buttons to jump back and revise specific inputs.
/// </summary>
public class SummaryPanel : Panel
{
    private readonly Panel _cardsStack;
    private readonly Label _lblRequirements;
    private readonly Label _lblFolders;
    private readonly Label _lblRole;
    private readonly Label _lblSources;
    private readonly Label _lblSubmission;

    public string FoldersSummaryText => _lblFolders.Text;
    public string RoleSummaryText => _lblRole.Text;
    public string SourcesSummaryText => _lblSources.Text;
    public string SubmissionSummaryText => _lblSubmission.Text;
    public string RequirementsSummaryText => _lblRequirements.Text;

    public event EventHandler<int>? EditSectionRequested;

    public SummaryPanel()
    {
        Dock = DockStyle.Fill;
        BackColor = AppTheme.Canvas;
        Padding = new Padding(0, AppTheme.SpaceXs, 0, 0);
        AutoScroll = true;

        _cardsStack = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = AppTheme.Canvas
        };

        var cardSubmission = CreateSummaryCard("5. Mode Pengiriman Logbook ke Portal", out _lblSubmission, 4);
        var cardSources = CreateSummaryCard("4. Frekuensi Git dan Sumber Data Bukti", out _lblSources, 3);
        var cardRole = CreateSummaryCard("3. Peran Pekerjaan dan Kata Kunci Deteksi", out _lblRole, 2);
        var cardFolders = CreateSummaryCard("2. Folder Proyek Dipantau", out _lblFolders, 1);
        var cardReq = CreateSummaryCard("1. Antigravity CLI (agy) dan Requirement Sistem", out _lblRequirements, 0);
        _lblRequirements.Text = "Antigravity CLI (agy): Belum diperiksa (Model: Auto (Default agy CLI)).";

        // Dock.Top stacks from bottom to top
        _cardsStack.Controls.Add(cardSubmission);
        _cardsStack.Controls.Add(CreateSpacer());
        _cardsStack.Controls.Add(cardSources);
        _cardsStack.Controls.Add(CreateSpacer());
        _cardsStack.Controls.Add(cardRole);
        _cardsStack.Controls.Add(CreateSpacer());
        _cardsStack.Controls.Add(cardFolders);
        _cardsStack.Controls.Add(CreateSpacer());
        _cardsStack.Controls.Add(cardReq);

        Controls.Add(_cardsStack);
    }

    private static Panel CreateSpacer() => new()
    {
        Dock = DockStyle.Top,
        Height = AppTheme.SpaceSm,
        BackColor = AppTheme.Canvas
    };

    private Panel CreateSummaryCard(string title, out Label contentLabel, int? targetStepIndex)
    {
        var card = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(0, 66),
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };
        AppTheme.StyleSurfaceCard(card, subtle: true);

        var topRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = AppTheme.SurfaceSubtle,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceXs)
        };
        topRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        topRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var lblTitle = new Label
        {
            Text = title,
            AutoSize = true,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false
        };
        topRow.Controls.Add(lblTitle, 0, 0);

        if (targetStepIndex.HasValue)
        {
            var btnEdit = new Button
            {
                Text = "Ubah",
                Width = 68,
                Height = 26,
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty,
                AccessibleName = $"Ubah bagian {title}"
            };
            AppTheme.StyleSecondaryButton(btnEdit);
            var step = targetStepIndex.Value;
            btnEdit.Click += (_, _) => TriggerEditSection(step);
            topRow.Controls.Add(btnEdit, 1, 0);
        }

        contentLabel = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkSecondary,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, 0),
            UseMnemonic = false
        };

        card.Controls.Add(contentLabel);
        card.Controls.Add(topRow);
        return card;
    }

    /// <summary>
    /// Invokes the EditSectionRequested event for a given step.
    /// </summary>
    public void TriggerEditSection(int targetStepIndex)
    {
        EditSectionRequested?.Invoke(this, targetStepIndex);
    }

    /// <summary>
    /// Refreshes card descriptions based on the consolidated WizardProgressState.
    /// </summary>
    public void RefreshSummary(WizardProgressState state)
    {
        if (state == null) return;

        var modelDisplay = string.IsNullOrWhiteSpace(state.AgyModel)
            ? AgyCliStatusCard.AutoModelDisplayLabel
            : state.AgyModel.Trim();
        var agyState = state.AgyReady ? "Siap" : "Perlu verifikasi";
        _lblRequirements.Text = $"Antigravity CLI (agy): {agyState} | Model: {modelDisplay} | Dependensi sistem diperiksa di Langkah 1.";

        if (state.ProjectFolders != null && state.ProjectFolders.Count > 0)
        {
            var folderList = string.Join("; ", state.ProjectFolders);
            _lblFolders.Text = $"{state.ProjectFolders.Count} folder terdaftar: {folderList}";
        }
        else
        {
            _lblFolders.Text = "Belum ada folder proyek terdaftar.";
        }

        var roleName = string.IsNullOrWhiteSpace(state.ProfileName) ? "Belum ditentukan" : state.ProfileName;
        var kwList = (state.Keywords != null && state.Keywords.Count > 0)
            ? string.Join(", ", state.Keywords)
            : "Tidak ada kata kunci";
        _lblRole.Text = $"Profil: {roleName} | Kata Kunci: {kwList}";

        if (state.Sources != null)
        {
            var freq = state.Sources.GitFrequency switch
            {
                "tidak_sama_sekali" => "Tidak sama sekali",
                "jarang" => "Jarang",
                _ => "Sering"
            };
            var git = state.Sources.GitEnabled ? "Git [Aktif]" : "Git [Nonaktif]";
            var app = state.Sources.AppEnabled ? "Aplikasi [Aktif]" : "Aplikasi [Nonaktif]";
            var browser = state.Sources.BrowserEnabled ? "Browser [Aktif]" : "Browser [Nonaktif]";
            _lblSources.Text = $"Penggunaan Git: {freq} | {git}, {app}, {browser}";
        }
        else
        {
            _lblSources.Text = "Konfigurasi sumber data belum diatur.";
        }

        var modeDesc = state.ReviewMode switch
        {
            "auto" => "Full Access: Draf otomatis diserahkan ke portal",
            "notify" => "Notifikasi Saja: Draf dibuat lokal tanpa kirim otomatis",
            _ => "Review Dulu (Direkomendasikan): Perlu persetujuan di dashboard"
        };
        _lblSubmission.Text = $"Mode: {modeDesc}";
    }
}
