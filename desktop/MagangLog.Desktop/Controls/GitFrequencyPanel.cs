using MagangLog.Desktop.Models;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Controls;

/// <summary>
/// Panel for Step 4 of the onboarding wizard allowing interns to select their Git usage
/// frequency, view active data sources mapping, and provide explicit privacy consents.
/// </summary>
public class GitFrequencyPanel : Panel
{
    private readonly RadioButton _rdoSering;
    private readonly RadioButton _rdoJarang;
    private readonly RadioButton _rdoTidakSamaSekali;
    private readonly Panel _cardSering;
    private readonly Panel _cardJarang;
    private readonly Panel _cardTidak;
    private bool _isUpdatingRadio = false;

    private readonly Panel _pnlBrowserConsent;
    private readonly CheckBox _chkAppConsent;
    private readonly CheckBox _chkBrowserConsent;
    private readonly Label _lblSourceSummary;

    public RadioButton RadioSering => _rdoSering;
    public RadioButton RadioJarang => _rdoJarang;
    public RadioButton RadioTidakSamaSekali => _rdoTidakSamaSekali;

    public event EventHandler? SourcesChanged;

    public string GitFrequency
    {
        get
        {
            if (_rdoTidakSamaSekali.Checked) return "tidak_sama_sekali";
            if (_rdoJarang.Checked) return "jarang";
            return "sering";
        }
        set => SetFrequency(value);
    }

    public bool GitEnabled => GitFrequency != "tidak_sama_sekali";

    public bool AppConsent
    {
        get => _chkAppConsent.Checked;
        set
        {
            _chkAppConsent.Checked = value;
            UpdateSummary();
        }
    }

    public bool BrowserConsent
    {
        get => _chkBrowserConsent.Checked;
        set
        {
            _chkBrowserConsent.Checked = value;
            UpdateSummary();
        }
    }

    public bool AppEnabled => AppConsent;

    public bool BrowserEnabled =>
        (GitFrequency == "jarang" || GitFrequency == "tidak_sama_sekali") && BrowserConsent;

    public bool IsBrowserConsentVisible => _pnlBrowserConsent.Visible;

    public bool HasActiveSources => GitEnabled || AppEnabled || BrowserEnabled;

    public GitFrequencyPanel()
    {
        Dock = DockStyle.Fill;
        BackColor = AppTheme.Canvas;
        Padding = new Padding(0, AppTheme.SpaceXs, 0, 0);
        AutoScroll = true;

        var lblTitle = new Label
        {
            Text = "Seberapa sering Anda menggunakan Git dalam pekerjaan magang?",
            Dock = DockStyle.Top,
            Height = 26,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false
        };

        var optionsPanel = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, AppTheme.SpaceSm)
        };

        _cardTidak = CreateOptionCard(
            out _rdoTidakSamaSekali,
            "Tidak sama sekali",
            "Fokus pada aktivitas aplikasi desktop dan riwayat peramban pada domain kerja yang diizinkan. Git dinonaktifkan.");
        _rdoTidakSamaSekali.CheckedChanged += (_, _) =>
        {
            if (_rdoTidakSamaSekali.Checked) SelectFrequency(_rdoTidakSamaSekali);
        };

        _cardJarang = CreateOptionCard(
            out _rdoJarang,
            "Jarang (sesekali saja)",
            "Kombinasi commit Git, aktivitas aplikasi desktop, dan riwayat peramban pada domain kerja yang diizinkan.");
        _rdoJarang.CheckedChanged += (_, _) =>
        {
            if (_rdoJarang.Checked) SelectFrequency(_rdoJarang);
        };

        _cardSering = CreateOptionCard(
            out _rdoSering,
            "Sering (hampir tiap hari push/commit)",
            "Git menjadi sumber bukti utama. Aktivitas aplikasi aktif. Riwayat browser dinonaktifkan.");
        _rdoSering.Checked = true;
        _rdoSering.CheckedChanged += (_, _) =>
        {
            if (_rdoSering.Checked) SelectFrequency(_rdoSering);
        };

        // Dock.Top stacks bottom-most first visually when added in order, so add bottom -> top
        optionsPanel.Controls.Add(_cardTidak);
        optionsPanel.Controls.Add(new Panel { Dock = DockStyle.Top, Height = AppTheme.SpaceSm, BackColor = AppTheme.Canvas });
        optionsPanel.Controls.Add(_cardJarang);
        optionsPanel.Controls.Add(new Panel { Dock = DockStyle.Top, Height = AppTheme.SpaceSm, BackColor = AppTheme.Canvas });
        optionsPanel.Controls.Add(_cardSering);

        // --- Privacy Consent Section ---
        var consentCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceMd, AppTheme.SpaceMd, AppTheme.SpaceMd)
        };
        AppTheme.StyleSurfaceCard(consentCard, subtle: true);

        var lblConsentHeader = new Label
        {
            Text = "Persetujuan Privasi dan Keamanan Data Lokal",
            Dock = DockStyle.Top,
            Height = 22,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false
        };

        var lblPrivacyNotice = new Label
        {
            Text = "Semua bukti diproses 100% lokal di komputer ini. Tidak ada file dokumen yang dikirim ke server.",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkSecondary,
            Padding = new Padding(0, 0, 0, AppTheme.SpaceSm),
            UseMnemonic = false
        };

        var pnlAppConsent = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = AppTheme.SurfaceSubtle,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, AppTheme.SpaceXs)
        };

        _chkAppConsent = new CheckBox
        {
            Text = "Saya menyetujui pemantauan aktivitas aplikasi desktop dan file baru dibuka (Windows Recent)",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkPrimary,
            Checked = true,
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };
        _chkAppConsent.CheckedChanged += (_, _) =>
        {
            UpdateSummary();
            SourcesChanged?.Invoke(this, EventArgs.Empty);
        };

        var lblAppDetail = new Label
        {
            Text = "Mendeteksi proses aplikasi aktif dan file terkait kata kunci profil kerja Anda.",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkSecondary,
            Padding = new Padding(22, 2, 0, 0),
            UseMnemonic = false
        };
        pnlAppConsent.Controls.Add(lblAppDetail);
        pnlAppConsent.Controls.Add(_chkAppConsent);

        _pnlBrowserConsent = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = AppTheme.SurfaceSubtle,
            Padding = new Padding(0, AppTheme.SpaceSm, 0, AppTheme.SpaceXs),
            Visible = false
        };

        _chkBrowserConsent = new CheckBox
        {
            Text = "Saya menyetujui pembacaan riwayat peramban web lokal untuk domain kerja yang diizinkan",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkPrimary,
            Checked = true,
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };
        _chkBrowserConsent.CheckedChanged += (_, _) =>
        {
            UpdateSummary();
            SourcesChanged?.Invoke(this, EventArgs.Empty);
        };

        var lblBrowserDetail = new Label
        {
            Text = "Hanya memeriksa judul tab dan domain kerja (GitHub, StackOverflow, Figma, dll). Riwayat personal diabaikan.",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkSecondary,
            Padding = new Padding(22, 2, 0, 0),
            UseMnemonic = false
        };
        _pnlBrowserConsent.Controls.Add(lblBrowserDetail);
        _pnlBrowserConsent.Controls.Add(_chkBrowserConsent);

        consentCard.Controls.Add(_pnlBrowserConsent);
        consentCard.Controls.Add(pnlAppConsent);
        consentCard.Controls.Add(lblPrivacyNotice);
        consentCard.Controls.Add(lblConsentHeader);

        // Active sources summary strip
        var summaryPanel = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, AppTheme.SpaceMd, 0, 0)
        };

        _lblSourceSummary = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.Success.Ink,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        summaryPanel.Controls.Add(_lblSourceSummary);

        Controls.Add(summaryPanel);
        Controls.Add(consentCard);
        Controls.Add(optionsPanel);
        Controls.Add(lblTitle);

        RefreshCardSelectionStyles();
        UpdateSummary();
    }

    private Panel CreateOptionCard(out RadioButton rdo, string title, string description)
    {
        var card = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };

        rdo = new RadioButton
        {
            Text = title,
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            BackColor = Color.Transparent,
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };

        var lblDesc = new Label
        {
            Text = description,
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkSecondary,
            BackColor = Color.Transparent,
            Padding = new Padding(22, 2, 0, 0),
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };

        var rdoLocal = rdo;
        card.Click += (_, _) =>
        {
            rdoLocal.Focus();
            SelectFrequency(rdoLocal);
        };
        lblDesc.Click += (_, _) =>
        {
            rdoLocal.Focus();
            SelectFrequency(rdoLocal);
        };
        rdoLocal.Enter += (_, _) => AppTheme.StyleSelectableCard(card, rdoLocal.Checked, isFocused: true);
        rdoLocal.Leave += (_, _) => AppTheme.StyleSelectableCard(card, rdoLocal.Checked, isFocused: false);

        card.Controls.Add(lblDesc);
        card.Controls.Add(rdo);
        AppTheme.StyleSelectableCard(card, isSelected: false, isFocused: false);
        return card;
    }

    private void RefreshCardSelectionStyles()
    {
        AppTheme.StyleSelectableCard(_cardSering, _rdoSering.Checked, _rdoSering.Focused);
        AppTheme.StyleSelectableCard(_cardJarang, _rdoJarang.Checked, _rdoJarang.Focused);
        AppTheme.StyleSelectableCard(_cardTidak, _rdoTidakSamaSekali.Checked, _rdoTidakSamaSekali.Focused);
    }

    public void SelectFrequency(RadioButton selected)
    {
        if (_isUpdatingRadio) return;
        _isUpdatingRadio = true;
        try
        {
            _rdoSering.Checked = (selected == _rdoSering);
            _rdoJarang.Checked = (selected == _rdoJarang);
            _rdoTidakSamaSekali.Checked = (selected == _rdoTidakSamaSekali);
        }
        finally
        {
            _isUpdatingRadio = false;
        }
        RefreshCardSelectionStyles();
        HandleFrequencyChanged();
    }

    public void SetFrequency(string frequency)
    {
        var clean = frequency?.Trim().ToLowerInvariant();
        if (clean == "tidak_sama_sekali")
        {
            SelectFrequency(_rdoTidakSamaSekali);
        }
        else if (clean == "jarang")
        {
            SelectFrequency(_rdoJarang);
        }
        else
        {
            SelectFrequency(_rdoSering);
        }
    }

    private void HandleFrequencyChanged()
    {
        _pnlBrowserConsent.Visible = GitFrequency != "sering";
        UpdateSummary();
        SourcesChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateSummary()
    {
        var gitStatus = GitEnabled ? "Aktif" : "Nonaktif";
        var appStatus = AppEnabled ? "Aktif" : "Nonaktif";
        var browserStatus = BrowserEnabled ? "Aktif" : "Nonaktif";

        _lblSourceSummary.Text = $"Sumber Bukti Aktif: Git [{gitStatus}], Aplikasi [{appStatus}], Browser [{browserStatus}]";
        _lblSourceSummary.ForeColor = HasActiveSources ? AppTheme.Success.Ink : AppTheme.DangerText;
    }

    /// <summary>
    /// Produces a snapshot of current sources configuration.
    /// </summary>
    public SourcesConfig GetConfig()
    {
        return new SourcesConfig
        {
            GitFrequency = GitFrequency,
            GitEnabled = GitEnabled,
            AppEnabled = AppEnabled,
            BrowserEnabled = BrowserEnabled,
            AppConsent = AppConsent,
            BrowserConsent = BrowserConsent
        };
    }

    /// <summary>
    /// Rehydrates state from a saved SourcesConfig.
    /// </summary>
    public void SetConfig(SourcesConfig config)
    {
        if (config == null) return;

        SetFrequency(config.GitFrequency);
        _chkAppConsent.Checked = config.AppConsent;
        _chkBrowserConsent.Checked = config.BrowserConsent;
        UpdateSummary();
    }
}
