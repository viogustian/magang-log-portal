using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Controls;

/// <summary>
/// Primary onboarding status and authentication card for Antigravity CLI (`agy`)
/// displayed in Step 1 of the Setup Wizard.
/// </summary>
public class AgyCliStatusCard : Panel
{
    public const string AutoModelDisplayLabel = "Auto (Default agy CLI)";

    private sealed class ModelOption
    {
        public string Id { get; init; } = string.Empty;
        public string DisplayText { get; init; } = string.Empty;
        public override string ToString() => DisplayText;
    }

    private readonly BackendApiClient _apiClient;
    private readonly Panel _cardSurface;
    private readonly Label _lblStatusPill;
    private readonly Label _lblMessage;
    private readonly Label _lblVersionValue;
    private readonly Label _lblAccountValue;
    private readonly Label _lblInstallCommand;
    private readonly Panel _installCommandBox;
    private readonly ComboBox _cboModel;
    private readonly Button _btnLogin;
    private readonly Button _btnRecheck;

    private AgyStatusResponse? _status;
    private bool _isReady;
    private bool _isBusy;

    public AgyStatusResponse? CurrentStatus => _status;
    public bool IsReady => _isReady;
    public Label StatusPillLabel => _lblStatusPill;
    public Label StatusMessageLabel => _lblMessage;
    public Label VersionValueLabel => _lblVersionValue;
    public Label AccountValueLabel => _lblAccountValue;
    public Label InstallCommandLabel => _lblInstallCommand;
    public ComboBox ModelComboBox => _cboModel;
    public Button LoginButton => _btnLogin;
    public Button RecheckButton => _btnRecheck;

    public string SelectedModel
    {
        get => (_cboModel.SelectedItem as ModelOption)?.Id ?? string.Empty;
        set
        {
            var normalized = (value ?? string.Empty).Trim();
            for (int i = 0; i < _cboModel.Items.Count; i++)
            {
                if (_cboModel.Items[i] is ModelOption opt &&
                    string.Equals(opt.Id, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    _cboModel.SelectedIndex = i;
                    return;
                }
            }

            if (string.IsNullOrEmpty(normalized))
            {
                _cboModel.SelectedIndex = 0;
                return;
            }

            var added = new ModelOption { Id = normalized, DisplayText = normalized };
            _cboModel.Items.Add(added);
            _cboModel.SelectedItem = added;
        }
    }

    public event EventHandler? GateStateChanged;

    public AgyCliStatusCard(BackendApiClient? apiClient = null)
    {
        _apiClient = apiClient ?? new BackendApiClient();

        Dock = DockStyle.Top;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = AppTheme.Canvas;
        Padding = new Padding(0, 0, 0, AppTheme.SpaceMd);

        _cardSurface = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceLg, AppTheme.SpaceMd, AppTheme.SpaceLg, AppTheme.SpaceMd)
        };
        AppTheme.StyleSurfaceCard(_cardSurface, subtle: false);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = AppTheme.Surface,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        // Row 0: Header title + status pill
        var headerRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceSm),
            BackColor = AppTheme.Surface
        };
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var lblTitle = new Label
        {
            Text = "1. Antigravity CLI (agy): Koneksi AI Wajib",
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.NavyPrimary,
            AutoSize = true,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, 0),
            UseMnemonic = false
        };

        _lblStatusPill = new Label
        {
            AutoSize = true,
            MinimumSize = new Size(110, 24),
            Anchor = AnchorStyles.Right,
            UseMnemonic = false
        };
        AppTheme.StyleStatusPill(_lblStatusPill, AppTheme.Info, "Memeriksa...");

        headerRow.Controls.Add(lblTitle, 0, 0);
        headerRow.Controls.Add(_lblStatusPill, 1, 0);

        // Row 1: Status message
        _lblMessage = new Label
        {
            Text = "Memeriksa instalasi dan sesi login Antigravity CLI (agy)...",
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkSecondary,
            Dock = DockStyle.Top,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceSm),
            UseMnemonic = false
        };

        // Row 2: Metadata grid (Version + Account)
        var metaGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = AppTheme.SurfaceSubtle,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceSm),
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };
        metaGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110f));
        metaGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        var lblVersionKey = new Label
        {
            Text = "Versi agy:",
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkSecondary,
            AutoSize = true,
            Margin = new Padding(0, 2, AppTheme.SpaceSm, 2),
            UseMnemonic = false
        };

        _lblVersionValue = new Label
        {
            Text = "Memeriksa...",
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkPrimary,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 2, 0, 2),
            UseMnemonic = false
        };

        var lblAccountKey = new Label
        {
            Text = "Akun Login:",
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkSecondary,
            AutoSize = true,
            Margin = new Padding(0, 2, AppTheme.SpaceSm, 2),
            UseMnemonic = false
        };

        _lblAccountValue = new Label
        {
            Text = "Belum terdeteksi",
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkPrimary,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 2, 0, 2),
            UseMnemonic = false
        };

        metaGrid.Controls.Add(lblVersionKey, 0, 0);
        metaGrid.Controls.Add(_lblVersionValue, 1, 0);
        metaGrid.Controls.Add(lblAccountKey, 0, 1);
        metaGrid.Controls.Add(_lblAccountValue, 1, 1);

        // Row 3: Optional install command guidance box (shown only when not installed)
        _installCommandBox = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Visible = false,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceSm),
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };
        AppTheme.StyleSurfaceCard(_installCommandBox, subtle: true);

        _lblInstallCommand = new Label
        {
            Text = string.Empty,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.DangerText,
            BackColor = AppTheme.SurfaceSubtle,
            Dock = DockStyle.Top,
            AutoSize = true,
            UseMnemonic = false
        };
        _installCommandBox.Controls.Add(_lblInstallCommand);

        // Row 4: Controls row (Model dropdown + Login Antigravity + Cek Ulang)
        var actionRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = AppTheme.Surface,
            Margin = Padding.Empty,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, 0)
        };
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var lblModel = new Label
        {
            Text = "Model (opsional):",
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkSecondary,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, 0),
            UseMnemonic = false
        };

        _cboModel = new ComboBox
        {
            Dock = DockStyle.Fill,
            MinimumSize = new Size(160, 28),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = AppTheme.BodyCompact,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.InkPrimary,
            Margin = new Padding(0, 2, AppTheme.SpaceMd, 2),
            AccessibleName = "Pilih model Antigravity CLI"
        };
        ResetModelItems(Array.Empty<AgyModelItem>(), string.Empty);

        _btnLogin = new Button
        {
            Text = "Login Antigravity",
            AutoSize = false,
            Size = new Size(148, 34),
            Anchor = AnchorStyles.Right,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, 0),
            AccessibleName = "Login Antigravity CLI"
        };
        AppTheme.StyleAccentButton(_btnLogin);
        _btnLogin.Click += async (_, _) => await LaunchLoginAsync();

        _btnRecheck = new Button
        {
            Text = "Cek Ulang",
            AutoSize = false,
            Size = new Size(98, 34),
            Anchor = AnchorStyles.Right,
            Margin = Padding.Empty,
            AccessibleName = "Cek ulang status Antigravity CLI"
        };
        AppTheme.StyleSecondaryButton(_btnRecheck);
        _btnRecheck.Click += async (_, _) => await LoadStatusAndModelsAsync();

        actionRow.Controls.Add(lblModel, 0, 0);
        actionRow.Controls.Add(_cboModel, 1, 0);
        actionRow.Controls.Add(_btnLogin, 2, 0);
        actionRow.Controls.Add(_btnRecheck, 3, 0);

        layout.Controls.Add(headerRow, 0, 0);
        layout.Controls.Add(_lblMessage, 0, 1);
        layout.Controls.Add(metaGrid, 0, 2);
        layout.Controls.Add(_installCommandBox, 0, 3);
        layout.Controls.Add(actionRow, 0, 4);

        _cardSurface.Controls.Add(layout);
        Controls.Add(_cardSurface);
    }

    /// <summary>
    /// Refreshes both Antigravity CLI status and available models.
    /// </summary>
    public async Task LoadStatusAndModelsAsync()
    {
        if (IsDisposed) return;

        SetBusy(true, "Memeriksa status dan model Antigravity CLI (agy)...");
        try
        {
            await RefreshStatusCoreAsync();
            if (_status != null && _status.Installed && _status.Authenticated)
            {
                await RefreshModelsCoreAsync();
            }
            else
            {
                ResetModelItems(Array.Empty<AgyModelItem>(), SelectedModel);
            }
        }
        finally
        {
            if (!IsDisposed)
            {
                SetBusy(false);
            }
        }
    }

    /// <summary>
    /// Loads current Antigravity CLI installation and authentication status from GET /api/setup/agy-status.
    /// </summary>
    public async Task RefreshStatusAsync()
    {
        if (IsDisposed) return;

        SetBusy(true, "Memeriksa status Antigravity CLI (agy)...");
        try
        {
            await RefreshStatusCoreAsync();
        }
        finally
        {
            if (!IsDisposed)
            {
                SetBusy(false);
            }
        }
    }

    private async Task RefreshStatusCoreAsync()
    {
        try
        {
            var status = await _apiClient.GetAgyStatusAsync();
            if (IsDisposed) return;

            ApplyStatus(status);
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            ApplyStatus(null, $"Gagal memeriksa status agy: {ex.Message}");
        }
    }

    /// <summary>
    /// Fetches available models from GET /api/setup/agy-models while preserving Auto default.
    /// </summary>
    public Task RefreshModelsAsync() => RefreshModelsCoreAsync();

    private async Task RefreshModelsCoreAsync()
    {
        if (IsDisposed) return;

        var previousSelection = SelectedModel;
        try
        {
            var res = await _apiClient.GetAgyModelsAsync();
            if (IsDisposed) return;

            if (res != null)
            {
                // Always keep the user's choice (defaulting to "" = Auto (Default agy CLI)).
                ResetModelItems(res.Models, previousSelection);
            }
            else if (_isReady)
            {
                _lblMessage.Text = "Antigravity CLI siap, tetapi daftar model belum dapat dimuat. Default Auto digunakan.";
            }
        }
        catch (Exception ex)
        {
            if (!IsDisposed && _isReady)
            {
                _lblMessage.Text = $"Antigravity CLI siap, tetapi gagal memuat daftar model ({ex.Message}). Default Auto digunakan.";
            }
        }
    }

    /// <summary>
    /// Launches interactive Antigravity CLI login via POST /api/setup/agy-login and refreshes status/models.
    /// </summary>
    public async Task<bool> LaunchLoginAsync()
    {
        if (IsDisposed) return false;

        SetBusy(true, "Meluncurkan login Antigravity CLI (agy login)...");
        try
        {
            var res = await _apiClient.LaunchAgyLoginAsync();
            if (IsDisposed) return false;

            if (res != null && res.Success && res.Authenticated)
            {
                await LoadStatusAndModelsAsync();
                return _isReady;
            }

            AppTheme.StyleStatusPill(_lblStatusPill, AppTheme.Warning, "Perlu Login");
            _lblMessage.Text = !string.IsNullOrWhiteSpace(res?.Message)
                ? res.Message
                : "Login Antigravity CLI belum selesai. Silakan coba lagi lalu klik Cek Ulang.";
            _lblMessage.ForeColor = AppTheme.Warning.Ink;
            _isReady = false;
            GateStateChanged?.Invoke(this, EventArgs.Empty);
            return false;
        }
        catch (Exception ex)
        {
            if (IsDisposed) return false;
            AppTheme.StyleStatusPill(_lblStatusPill, AppTheme.Danger, "Login Gagal");
            _lblMessage.Text = $"Gagal menjalankan login Antigravity CLI: {ex.Message}";
            _lblMessage.ForeColor = AppTheme.DangerText;
            _isReady = false;
            GateStateChanged?.Invoke(this, EventArgs.Empty);
            return false;
        }
        finally
        {
            if (!IsDisposed)
            {
                SetBusy(false);
            }
        }
    }

    /// <summary>
    /// Applies a status response snapshot to UI elements and raises GateStateChanged.
    /// </summary>
    public void ApplyStatus(AgyStatusResponse? status, string? fallbackError = null)
    {
        _status = status;
        _isReady = status != null && status.Installed && status.Authenticated;

        if (status == null)
        {
            AppTheme.StyleStatusPill(_lblStatusPill, AppTheme.Danger, "Tidak Terbaca");
            _lblMessage.Text = fallbackError ?? "Gagal terhubung ke backend untuk memeriksa Antigravity CLI (agy).";
            _lblMessage.ForeColor = AppTheme.DangerText;
            _lblVersionValue.Text = "-";
            _lblAccountValue.Text = "-";
            _installCommandBox.Visible = false;
        }
        else if (!status.Installed)
        {
            AppTheme.StyleStatusPill(_lblStatusPill, AppTheme.Danger, "Belum Terpasang");
            _lblMessage.Text = !string.IsNullOrWhiteSpace(status.Message)
                ? status.Message
                : "Antigravity CLI (agy) belum terpasang pada sistem ini.";
            _lblMessage.ForeColor = AppTheme.DangerText;
            _lblVersionValue.Text = "Belum terpasang";
            _lblAccountValue.Text = "-";
            if (!string.IsNullOrWhiteSpace(status.InstallCommand))
            {
                _lblInstallCommand.Text = $"Perintah instalasi: {status.InstallCommand}";
                _installCommandBox.Visible = true;
            }
            else
            {
                _installCommandBox.Visible = false;
            }
        }
        else if (!status.Authenticated)
        {
            AppTheme.StyleStatusPill(_lblStatusPill, AppTheme.Warning, "Belum Login");
            _lblMessage.Text = !string.IsNullOrWhiteSpace(status.Message)
                ? status.Message
                : "Antigravity CLI (agy) terpasang, tetapi belum login. Klik 'Login Antigravity'.";
            _lblMessage.ForeColor = AppTheme.Warning.Ink;
            _lblVersionValue.Text = string.IsNullOrWhiteSpace(status.Version) ? "Terpasang" : status.Version;
            _lblAccountValue.Text = "Belum login";
            _installCommandBox.Visible = false;
        }
        else
        {
            AppTheme.StyleStatusPill(_lblStatusPill, AppTheme.Success, "Siap");
            _lblMessage.Text = !string.IsNullOrWhiteSpace(status.Message)
                ? status.Message
                : "Antigravity CLI (agy) terpasang dan siap digunakan untuk menyusun draf logbook.";
            _lblMessage.ForeColor = AppTheme.Success.Ink;
            _lblVersionValue.Text = string.IsNullOrWhiteSpace(status.Version) ? "Terpasang" : status.Version;
            _lblAccountValue.Text = string.IsNullOrWhiteSpace(status.Account) ? "Terautentikasi" : status.Account;
            _installCommandBox.Visible = false;
        }

        SyncActionButtons();
        GateStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SyncActionButtons()
    {
        _btnLogin.Enabled = !_isBusy && _status != null && _status.Installed && !_status.Authenticated;
        _btnRecheck.Enabled = !_isBusy;
        _cboModel.Enabled = !_isBusy;
    }

    private void SetBusy(bool busy, string? message = null)
    {
        _isBusy = busy;
        SyncActionButtons();

        if (busy && !string.IsNullOrWhiteSpace(message))
        {
            AppTheme.StyleStatusPill(_lblStatusPill, AppTheme.Info, "Memeriksa...");
            _lblMessage.Text = message;
            _lblMessage.ForeColor = AppTheme.InkSecondary;
        }
    }

    private void ResetModelItems(IReadOnlyList<AgyModelItem> models, string preferredModelId)
    {
        _cboModel.BeginUpdate();
        try
        {
            _cboModel.Items.Clear();
            _cboModel.Items.Add(new ModelOption
            {
                Id = string.Empty,
                DisplayText = AutoModelDisplayLabel
            });

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in models)
            {
                var id = (item.Id ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(id) || !seen.Add(id))
                {
                    continue;
                }

                var label = string.IsNullOrWhiteSpace(item.DisplayName)
                    ? id
                    : (string.Equals(item.DisplayName.Trim(), id, StringComparison.OrdinalIgnoreCase)
                        ? id
                        : $"{item.DisplayName.Trim()} ({id})");
                if (item.IsRecommended)
                {
                    label += " (Rekomendasi)";
                }

                _cboModel.Items.Add(new ModelOption
                {
                    Id = id,
                    DisplayText = label
                });
            }

            SelectedModel = preferredModelId;
        }
        finally
        {
            _cboModel.EndUpdate();
        }
    }
}
