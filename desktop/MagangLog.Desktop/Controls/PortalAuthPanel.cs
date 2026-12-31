using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Controls;

/// <summary>
/// Shared portal authentication card control used by Setup Wizard and Settings.
/// Provides non-blocking login launch, live status polling, and an explicit confirmation button.
/// </summary>
public class PortalAuthPanel : Panel
{
    private readonly BackendApiClient _apiClient;
    private readonly Panel _cardSurface;
    private readonly Label _lblStatus;
    private readonly Button _btnOpenLogin;
    private readonly Button _btnConfirmLogin;
    private readonly Button _btnRefreshStatus;
    private readonly System.Windows.Forms.Timer _pollTimer;
    private bool _isLoginRunning;
    private bool _isPollingTick;

    public Label StatusLabel => _lblStatus;
    public Button OpenLoginButton => _btnOpenLogin;
    public Button ConfirmLoginButton => _btnConfirmLogin;
    public Button RefreshStatusButton => _btnRefreshStatus;
    public bool IsAuthenticated { get; private set; }

    public PortalAuthPanel(
        BackendApiClient apiClient,
        string groupTitle = "Sesi Autentikasi Portal Monev MagangHub Kemnaker",
        int panelHeight = 148,
        Color? cardBackColor = null)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));

        Dock = DockStyle.Top;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = new Size(0, panelHeight);
        BackColor = Color.Transparent;

        _cardSurface = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceMd, AppTheme.SpaceMd, AppTheme.SpaceMd)
        };
        AppTheme.StyleSurfaceCard(_cardSurface, subtle: false);
        if (cardBackColor.HasValue)
        {
            _cardSurface.BackColor = cardBackColor.Value;
        }

        var lblHeader = new Label
        {
            Text = groupTitle,
            Dock = DockStyle.Top,
            Height = 22,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false
        };

        _lblStatus = new Label
        {
            Text = "Status Sesi: Belum login / memeriksa sesi...",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkSecondary,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, AppTheme.SpaceSm),
            UseMnemonic = false
        };

        var btnRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
            Padding = new Padding(0, 0, 0, AppTheme.SpaceSm)
        };

        _btnOpenLogin = new Button
        {
            Text = "Buka Browser Login",
            Width = 172,
            Height = 32,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, AppTheme.SpaceXs),
            AccessibleName = "Buka browser login portal MagangHub"
        };
        AppTheme.StyleAccentButton(_btnOpenLogin);
        _btnOpenLogin.Click += async (_, _) => await OpenPortalLoginAsync();

        _btnConfirmLogin = new Button
        {
            Text = "Sudah Selesai Login",
            Width = 172,
            Height = 32,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, AppTheme.SpaceXs),
            Enabled = false,
            AccessibleName = "Konfirmasi selesai login portal"
        };
        AppTheme.StylePrimaryButton(_btnConfirmLogin);
        _btnConfirmLogin.Click += async (_, _) => await ConfirmPortalLoginAsync();

        _btnRefreshStatus = new Button
        {
            Text = "Cek Status",
            Width = 112,
            Height = 32,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceXs),
            AccessibleName = "Cek status sesi portal"
        };
        AppTheme.StyleSecondaryButton(_btnRefreshStatus);
        _btnRefreshStatus.Click += async (_, _) => await RefreshAuthStatusAsync();

        btnRow.Controls.Add(_btnOpenLogin);
        btnRow.Controls.Add(_btnConfirmLogin);
        btnRow.Controls.Add(_btnRefreshStatus);

        var lblHelp = new Label
        {
            Text = "1. Klik 'Buka Browser Login' lalu masuk dan isi OTP di jendela Chrome.\r\n2. Jika status belum otomatis berubah, klik 'Sudah Selesai Login' untuk memeriksa dan menyimpan sesi ke data/auth/state.json.",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkMuted,
            UseMnemonic = false
        };

        _cardSurface.Controls.Add(lblHelp);
        _cardSurface.Controls.Add(btnRow);
        _cardSurface.Controls.Add(_lblStatus);
        _cardSurface.Controls.Add(lblHeader);
        Controls.Add(_cardSurface);

        _pollTimer = new System.Windows.Forms.Timer { Interval = 1500 };
        _pollTimer.Tick += async (_, _) => await PollDuringLoginAsync();
    }

    private void SetConfirmButtonActive(bool active)
    {
        _btnConfirmLogin.Enabled = active;
    }

    private async Task PollDuringLoginAsync()
    {
        if (!_isLoginRunning || _isPollingTick || IsDisposed)
        {
            return;
        }

        _isPollingTick = true;
        try
        {
            await RefreshAuthStatusAsync(onlyUpdateIfRelevant: true);
        }
        finally
        {
            _isPollingTick = false;
        }
    }

    /// <summary>
    /// Refreshes session status from backend GET /api/portal/auth-status.
    /// </summary>
    public async Task RefreshAuthStatusAsync(bool onlyUpdateIfRelevant = false)
    {
        if (IsDisposed) return;

        try
        {
            var res = await _apiClient.GetPortalAuthStatusAsync();
            if (IsDisposed) return;

            if (res != null && res.Authenticated)
            {
                IsAuthenticated = true;
                _lblStatus.Text = $"Sesi Aktif ({res.Username ?? "User Terautentikasi"})";
                _lblStatus.ForeColor = AppTheme.Success.Ink;
                SetConfirmButtonActive(false);
                _btnOpenLogin.Enabled = true;
                _pollTimer.Stop();
            }
            else if (res != null && res.LoginInProgress)
            {
                IsAuthenticated = false;
                _lblStatus.Text = res.LoginMessage ?? "Browser Chrome terbuka. Login lalu klik 'Sudah Selesai Login'.";
                _lblStatus.ForeColor = AppTheme.NavyPrimary;
                SetConfirmButtonActive(true);
                _btnOpenLogin.Enabled = false;
            }
            else if (!onlyUpdateIfRelevant)
            {
                IsAuthenticated = false;
                _lblStatus.Text = "Sesi Belum Ada / Kedaluwarsa (Silakan Login)";
                _lblStatus.ForeColor = AppTheme.InkSecondary;
                SetConfirmButtonActive(_isLoginRunning);
                _btnOpenLogin.Enabled = !_isLoginRunning;
            }
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            if (!onlyUpdateIfRelevant)
            {
                _lblStatus.Text = $"Gagal membaca status: {ex.Message}";
                _lblStatus.ForeColor = AppTheme.DangerText;
            }
        }
    }

    /// <summary>
    /// Launches interactive Playwright browser login and polls status until finished or manually confirmed.
    /// </summary>
    public async Task OpenPortalLoginAsync()
    {
        if (IsDisposed) return;

        _isLoginRunning = true;
        _btnOpenLogin.Enabled = false;
        SetConfirmButtonActive(true);
        _lblStatus.Text = "Meluncurkan browser Chrome untuk login Portal MagangHub...";
        _lblStatus.ForeColor = AppTheme.InkSecondary;
        _pollTimer.Start();

        try
        {
            var res = await _apiClient.OpenPortalLoginAsync(300);
            if (IsDisposed) return;

            if (res != null && res.Success)
            {
                _isLoginRunning = false;
                _pollTimer.Stop();
                SetConfirmButtonActive(false);
                _lblStatus.Text = res.Authenticated ? "Login Berhasil." : "Sesi login selesai.";
                _lblStatus.ForeColor = AppTheme.Success.Ink;
                await RefreshAuthStatusAsync();
            }
            else if (res != null && res.AlreadyInProgress)
            {
                _lblStatus.Text = res.Message;
                _lblStatus.ForeColor = AppTheme.NavyPrimary;
                SetConfirmButtonActive(true);
                return;
            }
            else
            {
                _isLoginRunning = false;
                _pollTimer.Stop();
                SetConfirmButtonActive(false);
                _lblStatus.Text = res?.Message ?? "Gagal membuka login.";
                _lblStatus.ForeColor = AppTheme.DangerText;
            }
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            _isLoginRunning = false;
            _pollTimer.Stop();
            SetConfirmButtonActive(false);
            _lblStatus.Text = $"Error: {ex.Message}";
            _lblStatus.ForeColor = AppTheme.DangerText;
        }
        finally
        {
            if (!IsDisposed && !_isLoginRunning)
            {
                _btnOpenLogin.Enabled = true;
            }
        }
    }

    /// <summary>
    /// Asks the backend to immediately check the open Chrome tab, navigate if needed, and save the session.
    /// </summary>
    public async Task ConfirmPortalLoginAsync()
    {
        if (IsDisposed) return;

        _btnConfirmLogin.Enabled = false;
        _lblStatus.Text = "Memeriksa halaman portal dan menyimpan sesi...";
        _lblStatus.ForeColor = AppTheme.NavyPrimary;

        try
        {
            var res = await _apiClient.ConfirmPortalLoginAsync();
            if (IsDisposed) return;

            if (res != null && res.Authenticated)
            {
                _isLoginRunning = false;
                _pollTimer.Stop();
                _lblStatus.Text = "Login Berhasil. Sesi tersimpan.";
                _lblStatus.ForeColor = AppTheme.Success.Ink;
                await RefreshAuthStatusAsync();
            }
            else
            {
                _lblStatus.Text = res?.Message ?? "Sesi belum terdeteksi. Pastikan sudah login di Chrome lalu klik lagi.";
                _lblStatus.ForeColor = AppTheme.Warning.Ink;
                SetConfirmButtonActive(true);
            }
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            _lblStatus.Text = $"Error konfirmasi login: {ex.Message}";
            _lblStatus.ForeColor = AppTheme.DangerText;
            SetConfirmButtonActive(true);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pollTimer.Stop();
            _pollTimer.Dispose();
            if (_isLoginRunning)
            {
                _isLoginRunning = false;
                _ = _apiClient.CancelPortalLoginAsync();
            }
        }
        base.Dispose(disposing);
    }
}
