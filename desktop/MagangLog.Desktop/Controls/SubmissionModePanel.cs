using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Controls;

/// <summary>
/// Panel for Step 5 of the onboarding wizard allowing interns to configure the daily logbook
/// submission mode (Review Dulu, Full Access, or Notifikasi Saja), enforce Full Access safety gate,
/// and authenticate session with Monev MagangHub Kemnaker portal.
/// </summary>
public class SubmissionModePanel : Panel
{
    private readonly BackendApiClient _apiClient;
    private readonly RadioButton _rdoReview;
    private readonly RadioButton _rdoAuto;
    private readonly RadioButton _rdoNotify;
    private readonly Panel _cardReview;
    private readonly Panel _cardAuto;
    private readonly Panel _cardNotify;
    private bool _isUpdatingRadio = false;

    private readonly Panel _pnlFullAccessWarning;
    private readonly CheckBox _chkFullAccessConfirm;
    private readonly PortalAuthPanel _portalAuthPanel;

    public RadioButton RadioReview => _rdoReview;
    public RadioButton RadioAuto => _rdoAuto;
    public RadioButton RadioNotify => _rdoNotify;
    public Label PortalStatusLabel => _portalAuthPanel.StatusLabel;
    public Button OpenLoginButton => _portalAuthPanel.OpenLoginButton;
    public Button ConfirmLoginButton => _portalAuthPanel.ConfirmLoginButton;
    public Button RefreshPortalButton => _portalAuthPanel.RefreshStatusButton;
    public bool IsPortalAuthenticated => _portalAuthPanel.IsAuthenticated;

    public event EventHandler? ModeChanged;

    public string ReviewMode
    {
        get
        {
            if (_rdoAuto.Checked) return "auto";
            if (_rdoNotify.Checked) return "notify";
            return "review";
        }
        set => SetMode(value);
    }

    public bool FullAccessConfirmed
    {
        get => _chkFullAccessConfirm.Checked;
        set
        {
            _chkFullAccessConfirm.Checked = value;
            ModeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool IsGateSatisfied => ReviewMode != "auto" || FullAccessConfirmed;

    public bool IsFullAccessWarningVisible => _pnlFullAccessWarning.Visible;

    public SubmissionModePanel(BackendApiClient? apiClient = null)
    {
        _apiClient = apiClient ?? new BackendApiClient();

        Dock = DockStyle.Fill;
        BackColor = AppTheme.Canvas;
        Padding = new Padding(0, AppTheme.SpaceXs, 0, 0);
        AutoScroll = true;

        var lblTitle = new Label
        {
            Text = "Pilih Mode Pengiriman Logbook ke Portal Monev Kemnaker:",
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

        _cardNotify = CreateOptionCard(
            out _rdoNotify,
            "Notifikasi Saja",
            "Draf logbook disusun lokal dan notifikasi pengingat dikirim, namun pengiriman portal tidak dijalankan otomatis.");
        _rdoNotify.CheckedChanged += (_, _) =>
        {
            if (_rdoNotify.Checked) SelectMode(_rdoNotify);
        };

        _cardAuto = CreateOptionCard(
            out _rdoAuto,
            "Full Access (Otomatis Kirim)",
            "Draf disusun dan langsung dikirim secara otomatis ke portal Monev Kemnaker tanpa konfirmasi manual.");
        _rdoAuto.CheckedChanged += (_, _) =>
        {
            if (_rdoAuto.Checked) SelectMode(_rdoAuto);
        };

        _cardReview = CreateOptionCard(
            out _rdoReview,
            "Review Dulu (Direkomendasikan)",
            "Draf logbook harian disusun untuk Anda tinjau dan setujui di dashboard sebelum dikirim ke portal Monev Kemnaker.");
        _rdoReview.Checked = true;
        _rdoReview.CheckedChanged += (_, _) =>
        {
            if (_rdoReview.Checked) SelectMode(_rdoReview);
        };

        optionsPanel.Controls.Add(_cardNotify);
        optionsPanel.Controls.Add(new Panel { Dock = DockStyle.Top, Height = AppTheme.SpaceSm, BackColor = AppTheme.Canvas });
        optionsPanel.Controls.Add(_cardAuto);
        optionsPanel.Controls.Add(new Panel { Dock = DockStyle.Top, Height = AppTheme.SpaceSm, BackColor = AppTheme.Canvas });
        optionsPanel.Controls.Add(_cardReview);

        // --- Safety Warning Panel for Full Access ---
        _pnlFullAccessWarning = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Visible = false,
            BackColor = AppTheme.Danger.Background,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };

        var lblWarningTitle = new Label
        {
            Text = "Peringatan Keamanan Mode Full Access",
            Dock = DockStyle.Top,
            Height = 20,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.Danger.Ink,
            UseMnemonic = false
        };

        var lblWarningDesc = new Label
        {
            Text = "Draf logbook harian yang dibuat akan langsung dikirim ke portal Kemnaker atas nama Anda. Data yang dikirim meliputi: ringkasan harian, berkas proyek terkait, dan log commit Git.",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.Danger.Ink,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, AppTheme.SpaceXs),
            UseMnemonic = false
        };

        _chkFullAccessConfirm = new CheckBox
        {
            Text = "Saya memahami dan menyetujui pengiriman log harian secara otomatis ke portal",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.Danger.Ink,
            Checked = false,
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };
        _chkFullAccessConfirm.CheckedChanged += (_, _) => ModeChanged?.Invoke(this, EventArgs.Empty);

        _pnlFullAccessWarning.Controls.Add(_chkFullAccessConfirm);
        _pnlFullAccessWarning.Controls.Add(lblWarningDesc);
        _pnlFullAccessWarning.Controls.Add(lblWarningTitle);

        var warningSpacer = new Panel { Dock = DockStyle.Top, Height = AppTheme.SpaceSm, BackColor = AppTheme.Canvas };

        // --- Portal Authentication Section ---
        _portalAuthPanel = new PortalAuthPanel(
            _apiClient,
            groupTitle: "Sesi Autentikasi Portal Monev MagangHub Kemnaker",
            panelHeight: 144);

        // --- Notification Banner ---
        var notificationSpacer = new Panel { Dock = DockStyle.Top, Height = AppTheme.SpaceSm, BackColor = AppTheme.Canvas };
        var notificationBanner = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };
        AppTheme.StyleSurfaceCard(notificationBanner, subtle: true);

        var lblNotification = new Label
        {
            Text = "Notifikasi pengingat tetap aktif di semua mode. Jadwal dan saluran notifikasi (toast/desktop) dapat disesuaikan di pengaturan dashboard kapan saja.",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkSecondary,
            UseMnemonic = false
        };
        notificationBanner.Controls.Add(lblNotification);

        Controls.Add(notificationBanner);
        Controls.Add(notificationSpacer);
        Controls.Add(_portalAuthPanel);
        Controls.Add(warningSpacer);
        Controls.Add(_pnlFullAccessWarning);
        Controls.Add(optionsPanel);
        Controls.Add(lblTitle);

        RefreshCardSelectionStyles();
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
            SelectMode(rdoLocal);
        };
        lblDesc.Click += (_, _) =>
        {
            rdoLocal.Focus();
            SelectMode(rdoLocal);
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
        AppTheme.StyleSelectableCard(_cardReview, _rdoReview.Checked, _rdoReview.Focused);
        AppTheme.StyleSelectableCard(_cardAuto, _rdoAuto.Checked, _rdoAuto.Focused);
        AppTheme.StyleSelectableCard(_cardNotify, _rdoNotify.Checked, _rdoNotify.Focused);
    }

    public void SelectMode(RadioButton selected)
    {
        if (_isUpdatingRadio) return;
        _isUpdatingRadio = true;
        try
        {
            _rdoReview.Checked = (selected == _rdoReview);
            _rdoAuto.Checked = (selected == _rdoAuto);
            _rdoNotify.Checked = (selected == _rdoNotify);
        }
        finally
        {
            _isUpdatingRadio = false;
        }
        RefreshCardSelectionStyles();
        HandleModeSelectionChanged();
    }

    public void SetMode(string mode, bool confirmed = false)
    {
        var clean = mode?.Trim().ToLowerInvariant();
        if (clean == "auto")
        {
            SelectMode(_rdoAuto);
            _chkFullAccessConfirm.Checked = confirmed;
        }
        else if (clean == "notify")
        {
            SelectMode(_rdoNotify);
            _chkFullAccessConfirm.Checked = false;
        }
        else
        {
            SelectMode(_rdoReview);
            _chkFullAccessConfirm.Checked = false;
        }
    }

    private void HandleModeSelectionChanged()
    {
        _pnlFullAccessWarning.Visible = _rdoAuto.Checked;
        ModeChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Checks session status from backend and updates portal indicator label.
    /// </summary>
    public Task RefreshAuthStatusAsync() => _portalAuthPanel.RefreshAuthStatusAsync();

    /// <summary>
    /// Launches interactive login browser for portal Monev Kemnaker.
    /// </summary>
    public Task OpenPortalLoginAsync() => _portalAuthPanel.OpenPortalLoginAsync();

    /// <summary>
    /// Asks the backend to confirm and capture the active portal login session immediately.
    /// </summary>
    public Task ConfirmPortalLoginAsync() => _portalAuthPanel.ConfirmPortalLoginAsync();
}
