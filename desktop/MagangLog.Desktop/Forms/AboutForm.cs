using System.Diagnostics;
using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Forms;

/// <summary>
/// Modal dialog providing attribution to creator and lead developer
/// VIO GUSTIAN NUR ALAMSYAH (@viogustian), along with verified system architecture details and project links.
/// </summary>
public class AboutForm : Form
{
    public const string GitHubProfileUrl = "https://github.com/viogustian";
    public const string RepositoryUrl = "https://github.com/viogustian/magang-log-portal";

    public Label AppTitleLabel { get; }
    public Label VersionLabel { get; }
    public Label SubtitleLabel { get; }

    public Label DeveloperNameLabel { get; }
    public Label DeveloperRoleLabel { get; }
    public Label DeveloperGitHubLabel { get; }
    public Label DedicationLabel { get; }

    public Label ArchitectureSpecsLabel { get; }
    public TextBox? ArchitectureTextBox => null;
    public string ArchitectureSpecsText => ArchitectureSpecsLabel.Text;

    public Button GitHubButton { get; }
    public Button RepoButton { get; }
    public Button CloseButton { get; }

    public Action<string> UrlOpener { get; set; } = url =>
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Gagal membuka tautan peramban: {ex.Message}",
                "Kesalahan Peramban",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    };

    public AboutForm()
    {
        AppTheme.StyleForm(this);
        Text = "Tentang Pengembang dan Arsitektur Sistem";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        Size = new Size(660, 580);
        MinimumSize = new Size(520, 460);
        Padding = new Padding(AppTheme.SpaceXl, AppTheme.SpaceLg, AppTheme.SpaceXl, AppTheme.SpaceLg);
        AppIconHelper.ApplyTo(this);

        // Header card retaining the existing application icon mark
        var headerCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 92,
            Padding = new Padding(AppTheme.SpaceLg, AppTheme.SpaceMd, AppTheme.SpaceLg, AppTheme.SpaceMd)
        };
        AppTheme.StyleSurfaceCard(headerCard, subtle: false);

        var logoBadge = new Panel
        {
            Width = 56,
            Height = 56,
            BackColor = AppTheme.NavyPrimary,
            Dock = DockStyle.Left,
            Margin = new Padding(0, 0, AppTheme.SpaceMd, 0)
        };
        var appBitmap = AppIconHelper.GetAppBitmap(48);
        if (appBitmap != null)
        {
            var picLogo = new PictureBox
            {
                Image = appBitmap,
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };
            picLogo.Disposed += (_, _) => picLogo.Image?.Dispose();
            logoBadge.Controls.Add(picLogo);
        }
        else
        {
            var lblLogo = new Label
            {
                Text = "ML",
                Font = AppTheme.Title,
                ForeColor = AppTheme.OnPrimary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                UseMnemonic = false
            };
            logoBadge.Controls.Add(lblLogo);
        }

        var titleContainer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Surface,
            Padding = new Padding(AppTheme.SpaceMd, 0, 0, 0)
        };

        AppTitleLabel = new Label
        {
            Text = "MagangLog Portal: Local Desktop Dashboard",
            Font = AppTheme.SectionHeading,
            ForeColor = AppTheme.InkPrimary,
            Dock = DockStyle.Top,
            Height = 24,
            UseMnemonic = false
        };

        VersionLabel = new Label
        {
            Text = "v2.0.0",
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.NavyPrimary,
            Dock = DockStyle.Top,
            Height = 20,
            UseMnemonic = false
        };

        SubtitleLabel = new Label
        {
            Text = "Aplikasi bantu pengisian logbook magang harian untuk portal Monev Kemnaker RI",
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkSecondary,
            Dock = DockStyle.Top,
            Height = 20,
            UseMnemonic = false
        };

        titleContainer.Controls.Add(SubtitleLabel);
        titleContainer.Controls.Add(VersionLabel);
        titleContainer.Controls.Add(AppTitleLabel);

        headerCard.Controls.Add(titleContainer);
        headerCard.Controls.Add(logoBadge);

        // Fluid content stack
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
            RowCount = 2,
            BackColor = AppTheme.Canvas,
            Margin = Padding.Empty
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        // 1. Developer profile card
        var devCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceMd),
            Padding = new Padding(AppTheme.SpaceLg, AppTheme.SpaceMd, AppTheme.SpaceLg, AppTheme.SpaceMd)
        };
        AppTheme.StyleSurfaceCard(devCard, subtle: false);

        var devHeading = new Label
        {
            Text = "Profil Pengembang Utama dan Kreator",
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkMuted,
            Dock = DockStyle.Top,
            Height = 20,
            UseMnemonic = false
        };

        DeveloperNameLabel = new Label
        {
            Text = "VIO GUSTIAN NUR ALAMSYAH",
            Font = AppTheme.SectionHeading,
            ForeColor = AppTheme.InkPrimary,
            Dock = DockStyle.Top,
            Height = 24,
            UseMnemonic = false
        };

        DeveloperRoleLabel = new Label
        {
            Text = "Lead Developer & Creator",
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.NavyPrimary,
            Dock = DockStyle.Top,
            Height = 20,
            UseMnemonic = false
        };

        DeveloperGitHubLabel = new Label
        {
            Text = "GitHub: @viogustian (https://github.com/viogustian)",
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkSecondary,
            Dock = DockStyle.Top,
            Height = 22,
            UseMnemonic = false
        };

        DedicationLabel = new Label
        {
            Text = "Dirancang dan dikembangkan secara independen untuk mendisiplinkan pengisian logbook " +
                   "peserta program magang ke portal Monev Kemnaker RI (MagangHub) secara transparan, " +
                   "menjaga privasi data lokal, dan mengurangi kerumitan terminal.",
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkSecondary,
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, 0),
            UseMnemonic = false
        };

        devCard.Controls.Add(DedicationLabel);
        devCard.Controls.Add(DeveloperGitHubLabel);
        devCard.Controls.Add(DeveloperRoleLabel);
        devCard.Controls.Add(DeveloperNameLabel);
        devCard.Controls.Add(devHeading);

        // 2. Architecture specifications card (recessed subtle surface)
        var archCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceLg, AppTheme.SpaceMd, AppTheme.SpaceLg, AppTheme.SpaceMd)
        };
        AppTheme.StyleSurfaceCard(archCard, subtle: true);

        var archHeading = new Label
        {
            Text = "Spesifikasi Teknis dan Arsitektur Sistem",
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkMuted,
            Dock = DockStyle.Top,
            Height = 22,
            UseMnemonic = false
        };

        ArchitectureSpecsLabel = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.BodyCompact,
            BackColor = AppTheme.SurfaceSubtle,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false,
            Text = "- Desktop UI: .NET 8 Windows Forms (C# High-DPI Native UI)\r\n" +
                   "- Backend Service: Python 3.12+ FastAPI (Loopback localhost API)\r\n" +
                   "- AI Drafting Engine: Antigravity CLI (agy) runtime lokal\r\n" +
                   "- Otomasi Web: Playwright Chromium (Automasi Monev MagangHub Kemnaker)\r\n" +
                   "- Database & Ledger: SQLite Local Ledger (data/state.db)\r\n" +
                   "- Hak Cipta © 2026 Vio Gustian Nur Alamsyah."
        };
        archCard.Controls.Add(ArchitectureSpecsLabel);
        archCard.Controls.Add(archHeading);

        stack.Controls.Add(devCard, 0, 0);
        stack.Controls.Add(archCard, 0, 1);
        contentPanel.Controls.Add(stack);

        // Bottom action bar (wraps left buttons cleanly at MinimumSize)
        var bottomPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, AppTheme.SpaceSm, 0, 0),
            Margin = Padding.Empty
        };
        bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var leftLinks = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = AppTheme.Canvas,
            Margin = Padding.Empty
        };

        GitHubButton = new Button
        {
            Text = "Kunjungi GitHub Pengembang",
            Height = 36,
            AutoSize = true,
            Padding = new Padding(AppTheme.SpaceMd, 0, AppTheme.SpaceMd, 0),
            Margin = new Padding(0, 0, AppTheme.SpaceSm, AppTheme.SpaceXs),
            TabIndex = 0,
            UseMnemonic = false,
            AccessibleName = "Buka profil GitHub pengembang"
        };
        AppTheme.StyleSecondaryButton(GitHubButton);
        GitHubButton.Click += (_, _) => OpenGitHubProfile();

        RepoButton = new Button
        {
            Text = "Dokumentasi & Repositori",
            Height = 36,
            AutoSize = true,
            Padding = new Padding(AppTheme.SpaceMd, 0, AppTheme.SpaceMd, 0),
            Margin = new Padding(0, 0, AppTheme.SpaceSm, AppTheme.SpaceXs),
            TabIndex = 1,
            UseMnemonic = false,
            AccessibleName = "Buka dokumentasi dan repositori proyek"
        };
        AppTheme.StyleSecondaryButton(RepoButton);
        RepoButton.Click += (_, _) => OpenRepository();

        CloseButton = new Button
        {
            Text = "Tutup",
            Width = 92,
            Height = 36,
            Anchor = AnchorStyles.Right | AnchorStyles.Top,
            Margin = Padding.Empty,
            TabIndex = 2,
            DialogResult = DialogResult.Cancel,
            AccessibleName = "Tutup jendela tentang"
        };
        AppTheme.StylePrimaryButton(CloseButton);
        CloseButton.Click += (_, _) => CloseDialog();
        CancelButton = CloseButton;

        leftLinks.Controls.Add(GitHubButton);
        leftLinks.Controls.Add(RepoButton);
        bottomPanel.Controls.Add(leftLinks, 0, 0);
        bottomPanel.Controls.Add(CloseButton, 1, 0);

        Controls.Add(contentPanel);
        Controls.Add(bottomPanel);
        Controls.Add(headerCard);
    }

    public void OpenGitHubProfile()
    {
        UrlOpener?.Invoke(GitHubProfileUrl);
    }

    public void OpenRepository()
    {
        UrlOpener?.Invoke(RepositoryUrl);
    }

    public void CloseDialog()
    {
        Close();
    }
}
