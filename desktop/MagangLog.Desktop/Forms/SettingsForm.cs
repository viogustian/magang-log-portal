using System.Globalization;
using MagangLog.Desktop.Controls;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Forms;

/// <summary>
/// Settings reconfiguration dialog with a vertical category sidebar and Editorial Civic Workbench styling:
/// 0: WorkProfile &amp; Aplikasi
/// 1: Folder Proyek
/// 2: Sumber Data &amp; Privasi
/// 3: Mode Pengiriman
/// 4: Penjadwalan
/// 5: Antigravity CLI &amp; Portal
/// 6: Requirement
/// </summary>
public class SettingsForm : Form
{
    public const string AutoModelDisplayLabel = "Auto (Default agy CLI)";

    private static readonly string[] DefaultCategoryNames =
    [
        "WorkProfile & Aplikasi",
        "Folder Proyek",
        "Sumber Data & Privasi",
        "Mode Pengiriman",
        "Penjadwalan",
        "Antigravity CLI & Portal",
        "Requirement"
    ];

    private sealed class ModelOption
    {
        public string Id { get; init; } = string.Empty;
        public string DisplayText { get; init; } = string.Empty;
        public override string ToString() => DisplayText;
    }

    private sealed class SidebarCategoryButton : Button
    {
        private bool _isHovered;
        private bool _isPressed;
        public bool IsActiveCategory { get; set; }

        public SidebarCategoryButton()
        {
            MouseEnter += (_, _) => { _isHovered = true; Invalidate(); };
            MouseLeave += (_, _) => { _isHovered = false; _isPressed = false; Invalidate(); };
            MouseDown += (_, _) => { if (Enabled) { _isPressed = true; Invalidate(); } };
            MouseUp += (_, _) => { _isPressed = false; Invalidate(); };
            EnabledChanged += (_, _) => Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Color bgColor;
            if (!Enabled)
            {
                bgColor = AppTheme.Neutral.Background;
            }
            else if (_isPressed)
            {
                bgColor = IsActiveCategory ? AppTheme.NavySoftBg : AppTheme.Border;
            }
            else if (IsActiveCategory)
            {
                bgColor = AppTheme.NavySoftBg;
            }
            else if (_isHovered)
            {
                bgColor = AppTheme.Border;
            }
            else
            {
                bgColor = AppTheme.SurfaceSubtle;
            }

            using (var bgBrush = new SolidBrush(bgColor))
            {
                e.Graphics.FillRectangle(bgBrush, ClientRectangle);
            }

            if (IsActiveCategory && Enabled)
            {
                using var barBrush = new SolidBrush(AppTheme.NavyPrimary);
                e.Graphics.FillRectangle(barBrush, 0, 0, 3, Height);
            }

            if (Focused && Enabled)
            {
                using var focusPen = new Pen(AppTheme.NavyPrimary, 2);
                e.Graphics.DrawRectangle(focusPen, 1, 1, Width - 3, Height - 3);
            }

            var textRect = new Rectangle(14, 0, Math.Max(0, Width - 22), Height);
            var textColor = !Enabled
                ? AppTheme.InkMuted
                : (IsActiveCategory ? AppTheme.NavyPrimary : AppTheme.InkSecondary);
            var textFont = IsActiveCategory ? AppTheme.CardTitle : AppTheme.BodyCompact;
            TextRenderer.DrawText(
                e.Graphics,
                Text,
                textFont,
                textRect,
                textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    private readonly BackendApiClient _apiClient;
    private SaveConfigRequest _activeConfig = new();
    private readonly List<WorkProfile> _presets = new();

    // Navigation & Shell Controls
    private readonly Panel _sidebarPanel;
    private readonly SidebarCategoryButton[] _sidebarButtons;
    private readonly Panel[] _sectionPanels;
    private readonly Label _lblSectionHeading;
    private readonly Label _lblStatus;
    private readonly Button _btnSave;
    private readonly Button _btnCancel;
    private int _selectedIndex = 0;

    // Section 0: WorkProfile & Aplikasi
    private readonly TextBox _txtProfileName;
    private readonly TextBox _txtDescription;
    private readonly Button _btnPredictProfile;
    private readonly ComboBox _cboPresets;
    private readonly Panel _pnlAiBanner;
    private readonly Label _lblAiBanner;
    private readonly KeywordListPanel _keywordListPanel;
    private readonly TextBox _txtFileExtensions;

    // Section 1: Folder Proyek
    private readonly FolderListPanel _folderListPanel;

    // Section 2: Sumber Data & Privasi
    private readonly RadioButton _rdoGitSering;
    private readonly RadioButton _rdoGitJarang;
    private readonly RadioButton _rdoGitTidak;
    private readonly CheckBox _chkGitEnabled;
    private readonly CheckBox _chkAppEnabled;
    private readonly CheckBox _chkBrowserEnabled;
    private readonly TextBox _txtAllowDomains;

    // Section 3: Mode Pengiriman
    private readonly RadioButton _rdoReview;
    private readonly RadioButton _rdoNotify;
    private readonly RadioButton _rdoAuto;
    private readonly Panel _cardReview;
    private readonly Panel _cardNotify;
    private readonly Panel _cardAuto;
    private readonly Panel _pnlAutoWarning;
    private readonly CheckBox _chkAutoConfirm;
    private bool _isAutoWarningVisible = false;

    // Section 4: Penjadwalan
    private readonly CheckBox _chkSchedulerEnabled;
    private readonly DateTimePicker _dtpReviewTime;
    private readonly DateTimePicker _dtpResumeTime;
    private readonly CheckBox _chkMon;
    private readonly CheckBox _chkTue;
    private readonly CheckBox _chkWed;
    private readonly CheckBox _chkThu;
    private readonly CheckBox _chkFri;
    private readonly CheckBox _chkSat;
    private readonly CheckBox _chkSun;
    private readonly Label _lblSchedulerStatus;
    private readonly Label _lblSchedulerDetails;
    private readonly Button _btnRegisterScheduler;
    private readonly Button _btnUnregisterScheduler;
    private readonly CheckBox _chkNotifyToast;
    private readonly ComboBox _cboReminderLeadTime;
    private readonly CheckBox _chkNotifyOnSuccess;

    // Section 5: Antigravity CLI & Portal
    private readonly Label _lblAgyStatusPill;
    private readonly Label _lblAgyMessage;
    private readonly Label _lblAgyVersionValue;
    private readonly Label _lblAgyAccountValue;
    private readonly Label _lblAgyInstallCommand;
    private readonly Panel _pnlAgyInstallCommand;
    private readonly ComboBox _cboAgyModel;
    private readonly Button _btnRefreshAgyModels;
    private readonly Button _btnLoginAgy;
    private readonly Button _btnRecheckAgy;
    private readonly PortalAuthPanel _portalAuthPanel;
    private AgyStatusResponse? _agyStatus;
    private bool _isAgyReady;
    private bool _isAgyBusy;

    // Section 6: Requirement
    private readonly RequirementListPanel _requirementPanel;

    // Public Navigation & Inspection Properties
    public int CategoryCount => DefaultCategoryNames.Length;
    public IReadOnlyList<string> CategoryNames => DefaultCategoryNames;
    public IReadOnlyList<Button> SidebarButtons => _sidebarButtons;
    public int SelectedIndex
    {
        get => _selectedIndex;
        set => SelectCategory(value);
    }

    public SaveConfigRequest ActiveConfig => _activeConfig;
    public FolderListPanel FolderPanel => _folderListPanel;
    public KeywordListPanel KeywordPanel => _keywordListPanel;
    public RequirementListPanel RequirementPanel => _requirementPanel;
    public ComboBox PresetsComboBox => _cboPresets;
    public Button PredictProfileButton => _btnPredictProfile;
    public Panel AiBannerPanel => _pnlAiBanner;
    public Label AiBannerLabel => _lblAiBanner;
    private bool _isAiBannerVisible = false;
    public bool IsAiBannerVisible => _isAiBannerVisible;

    // Section 0 Properties
    public string ProfileName
    {
        get => _txtProfileName.Text.Trim();
        set
        {
            _txtProfileName.Text = value ?? string.Empty;
            _keywordListPanel.ProfileName = value ?? string.Empty;
        }
    }

    public string NaturalDescription
    {
        get => _txtDescription.Text.Trim();
        set => _txtDescription.Text = value ?? string.Empty;
    }

    public IReadOnlyList<string> Keywords => _keywordListPanel.Keywords;

    public string FileExtensionsRawText
    {
        get => _txtFileExtensions.Text;
        set => _txtFileExtensions.Text = value ?? string.Empty;
    }

    // Section 2 Properties
    public string AllowDomainsRawText
    {
        get => _txtAllowDomains.Text;
        set => _txtAllowDomains.Text = value ?? string.Empty;
    }

    public string GitFrequency
    {
        get
        {
            if (_rdoGitTidak.Checked) return "tidak_sama_sekali";
            if (_rdoGitJarang.Checked) return "jarang";
            return "sering";
        }
        set
        {
            switch (value?.ToLowerInvariant())
            {
                case "tidak_sama_sekali":
                    _rdoGitTidak.Checked = true;
                    break;
                case "jarang":
                    _rdoGitJarang.Checked = true;
                    break;
                default:
                    _rdoGitSering.Checked = true;
                    break;
            }
        }
    }

    public bool GitEnabled
    {
        get => _chkGitEnabled.Checked;
        set => _chkGitEnabled.Checked = value;
    }

    public bool AppEnabled
    {
        get => _chkAppEnabled.Checked;
        set => _chkAppEnabled.Checked = value;
    }

    public bool BrowserEnabled
    {
        get => _chkBrowserEnabled.Checked;
        set => _chkBrowserEnabled.Checked = value;
    }

    // Section 3 Properties
    public string ReviewMode
    {
        get
        {
            if (_rdoAuto.Checked) return "auto";
            if (_rdoNotify.Checked) return "notify";
            return "review";
        }
        set
        {
            _rdoReview.Checked = false;
            _rdoNotify.Checked = false;
            _rdoAuto.Checked = false;

            switch (value?.ToLowerInvariant())
            {
                case "auto":
                    _rdoAuto.Checked = true;
                    break;
                case "notify":
                    _rdoNotify.Checked = true;
                    break;
                default:
                    _rdoReview.Checked = true;
                    break;
            }
            UpdateAutoWarningVisibility();
            RefreshModeCardStyles();
        }
    }

    public bool AutoConfirmed
    {
        get => _chkAutoConfirm.Checked;
        set => _chkAutoConfirm.Checked = value;
    }

    public bool IsAutoWarningVisible => _isAutoWarningVisible || _pnlAutoWarning.Visible;
    public bool IsGuardrailSatisfied => ReviewMode != "auto" || AutoConfirmed;

    // Section 4 Properties
    public bool SchedulerEnabled
    {
        get => _chkSchedulerEnabled.Checked;
        set => _chkSchedulerEnabled.Checked = value;
    }

    public string ReviewTime
    {
        get => _dtpReviewTime.Value.ToString("HH:mm");
        set
        {
            if (DateTime.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            {
                _dtpReviewTime.Value = dt;
            }
            else if (DateTime.TryParse(value, out dt))
            {
                _dtpReviewTime.Value = dt;
            }
        }
    }

    public string ResumeTime
    {
        get => _dtpResumeTime.Value.ToString("HH:mm");
        set
        {
            if (DateTime.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            {
                _dtpResumeTime.Value = dt;
            }
            else if (DateTime.TryParse(value, out dt))
            {
                _dtpResumeTime.Value = dt;
            }
        }
    }

    public bool NotifyToast
    {
        get => _chkNotifyToast.Checked;
        set => _chkNotifyToast.Checked = value;
    }

    public bool NotifyOnSuccess
    {
        get => _chkNotifyOnSuccess.Checked;
        set => _chkNotifyOnSuccess.Checked = value;
    }

    public string SchedulerStatusText => _lblSchedulerStatus.Text;
    public string SchedulerDetailsText => _lblSchedulerDetails.Text;

    // Section 5 Properties (Antigravity CLI & Portal)
    public bool IsAgyReady => _isAgyReady;
    public Label AgyStatusPillLabel => _lblAgyStatusPill;
    public Label AgyStatusMessageLabel => _lblAgyMessage;
    public Label AgyVersionValueLabel => _lblAgyVersionValue;
    public Label AgyAccountValueLabel => _lblAgyAccountValue;
    public ComboBox AgyModelComboBox => _cboAgyModel;
    public Button LoginAgyButton => _btnLoginAgy;
    public Button RecheckAgyButton => _btnRecheckAgy;
    public Button RefreshAgyModelsButton => _btnRefreshAgyModels;
    public string PortalStatusText => _portalAuthPanel.StatusLabel.Text;
    public PortalAuthPanel PortalAuthControl => _portalAuthPanel;
    public Button CancelActionButton => _btnCancel;
    public Button SaveButton => _btnSave;

    public string SelectedAgyModel
    {
        get => (_cboAgyModel.SelectedItem as ModelOption)?.Id ?? string.Empty;
        set
        {
            var normalized = (value ?? string.Empty).Trim();
            for (int i = 0; i < _cboAgyModel.Items.Count; i++)
            {
                if (_cboAgyModel.Items[i] is ModelOption opt &&
                    string.Equals(opt.Id, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    _cboAgyModel.SelectedIndex = i;
                    return;
                }
            }

            if (string.IsNullOrEmpty(normalized))
            {
                if (_cboAgyModel.Items.Count > 0)
                {
                    _cboAgyModel.SelectedIndex = 0;
                }
                return;
            }

            var added = new ModelOption { Id = normalized, DisplayText = normalized };
            _cboAgyModel.Items.Add(added);
            _cboAgyModel.SelectedItem = added;
        }
    }

    public SettingsForm(BackendApiClient? apiClient = null)
    {
        _apiClient = apiClient ?? new BackendApiClient();

        AppTheme.StyleForm(this);
        Text = "Pengaturan Konfigurasi: MagangLog Portal";
        Size = new Size(920, 700);
        MinimumSize = new Size(820, 620);
        StartPosition = FormStartPosition.CenterParent;
        AppIconHelper.ApplyTo(this);
        MaximizeBox = false;
        MinimizeBox = false;

        var headerPanel = BuildHeaderPanel();
        var bottomPanel = BuildBottomPanel(out _lblStatus, out _btnSave, out _btnCancel);

        // Body: Left vertical category sidebar + Right spacious content area
        var bodyPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Canvas
        };

        _sidebarPanel = BuildSidebarPanel(out _sidebarButtons);

        var contentHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(AppTheme.SpaceXl, AppTheme.SpaceLg, AppTheme.SpaceXl, AppTheme.SpaceMd)
        };

        var sectionHeaderBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, 0, 0, AppTheme.SpaceSm)
        };
        sectionHeaderBar.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.Border);
            e.Graphics.DrawLine(pen, 0, sectionHeaderBar.Height - 1, sectionHeaderBar.Width, sectionHeaderBar.Height - 1);
        };

        _lblSectionHeading = new Label
        {
            Text = DefaultCategoryNames[0],
            Dock = DockStyle.Fill,
            Font = AppTheme.SectionHeading,
            ForeColor = AppTheme.InkPrimary,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        sectionHeaderBar.Controls.Add(_lblSectionHeading);

        var sectionStack = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, AppTheme.SpaceMd, 0, 0)
        };

        _sectionPanels = new Panel[DefaultCategoryNames.Length];
        _sectionPanels[0] = BuildSection0WorkProfile(
            out _txtProfileName, out _txtDescription, out _btnPredictProfile,
            out _cboPresets, out _pnlAiBanner, out _lblAiBanner, out _keywordListPanel, out _txtFileExtensions);
        _sectionPanels[1] = BuildSection1Folders(out _folderListPanel);
        _sectionPanels[2] = BuildSection2SourcesAndPrivacy(
            out _rdoGitSering, out _rdoGitJarang, out _rdoGitTidak,
            out _chkGitEnabled, out _chkAppEnabled, out _chkBrowserEnabled, out _txtAllowDomains);
        _sectionPanels[3] = BuildSection3ReviewMode(
            out _rdoReview, out _rdoNotify, out _rdoAuto,
            out _cardReview, out _cardNotify, out _cardAuto,
            out _pnlAutoWarning, out _chkAutoConfirm);
        _sectionPanels[4] = BuildSection4Scheduler(
            out _chkSchedulerEnabled, out _dtpReviewTime, out _dtpResumeTime,
            out _chkMon, out _chkTue, out _chkWed, out _chkThu, out _chkFri, out _chkSat, out _chkSun,
            out _lblSchedulerStatus, out _lblSchedulerDetails, out _btnRegisterScheduler, out _btnUnregisterScheduler,
            out _chkNotifyToast, out _cboReminderLeadTime, out _chkNotifyOnSuccess);
        _sectionPanels[5] = BuildSection5AgyAndPortal(
            out _lblAgyStatusPill, out _lblAgyMessage, out _lblAgyVersionValue, out _lblAgyAccountValue,
            out _pnlAgyInstallCommand, out _lblAgyInstallCommand, out _cboAgyModel, out _btnRefreshAgyModels,
            out _btnLoginAgy, out _btnRecheckAgy, out _portalAuthPanel);
        _sectionPanels[6] = BuildSection6Requirements(out _requirementPanel);

        foreach (var pnl in _sectionPanels)
        {
            pnl.Dock = DockStyle.Fill;
            pnl.Visible = false;
            sectionStack.Controls.Add(pnl);
        }

        contentHost.Controls.Add(sectionStack);
        contentHost.Controls.Add(sectionHeaderBar);

        bodyPanel.Controls.Add(contentHost);
        bodyPanel.Controls.Add(_sidebarPanel);

        Controls.Add(bodyPanel);
        Controls.Add(bottomPanel);
        Controls.Add(headerPanel);

        CancelButton = _btnCancel;

        _txtProfileName.TextChanged += (_, _) => _keywordListPanel.ProfileName = _txtProfileName.Text;

        SelectCategory(0);
    }

    public void SelectCategory(int index)
    {
        var clamped = Math.Clamp(index, 0, DefaultCategoryNames.Length - 1);
        _selectedIndex = clamped;
        _lblSectionHeading.Text = DefaultCategoryNames[clamped];

        for (int i = 0; i < _sectionPanels.Length; i++)
        {
            _sectionPanels[i].Visible = (i == clamped);
            _sidebarButtons[i].IsActiveCategory = (i == clamped);
            _sidebarButtons[i].BackColor = (i == clamped) ? AppTheme.NavySoftBg : AppTheme.SurfaceSubtle;
            _sidebarButtons[i].AccessibleDescription = (i == clamped) ? "Kategori aktif" : string.Empty;
            _sidebarButtons[i].Invalidate();
        }
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await LoadInitialDataAsync();
    }

    /// <summary>
    /// Loads active configuration from backend and initializes all form controls.
    /// </summary>
    public async Task LoadInitialDataAsync()
    {
        try
        {
            _lblStatus.Text = "Memuat konfigurasi aktif...";
            _lblStatus.ForeColor = AppTheme.InkSecondary;

            var presetsTask = _apiClient.GetPresetsAsync();
            var configTask = _apiClient.GetAppConfigAsync();
            var schedulerTask = RefreshSchedulerStatusAsync();
            var portalTask = RefreshPortalAuthStatusAsync();
            var reqTask = _requirementPanel.LoadRequirementsAsync();
            var agyTask = LoadAgyStatusAndModelsAsync();

            await Task.WhenAll(presetsTask, configTask, schedulerTask, portalTask, reqTask, agyTask);

            var presets = await presetsTask;
            if (presets != null && presets.Count > 0)
            {
                _presets.Clear();
                _presets.AddRange(presets);
                _cboPresets.Items.Clear();
                _cboPresets.Items.Add("Pilih Preset Standar...");
                foreach (var p in _presets)
                {
                    _cboPresets.Items.Add(p.ProfileName);
                }
                _cboPresets.SelectedIndex = 0;
            }

            var config = await configTask;
            if (config != null)
            {
                PopulateFromConfig(config);
                _lblStatus.Text = "Konfigurasi aktif berhasil dimuat.";
                _lblStatus.ForeColor = AppTheme.Success.Ink;
            }
            else
            {
                _lblStatus.Text = "Menggunakan konfigurasi default (belum tersimpan).";
                _lblStatus.ForeColor = AppTheme.InkSecondary;
            }
        }
        catch (Exception ex)
        {
            _lblStatus.Text = $"Gagal memuat konfigurasi: {ex.Message}";
            _lblStatus.ForeColor = AppTheme.DangerText;
        }
    }

    /// <summary>
    /// Populates all section controls from a loaded SaveConfigRequest.
    /// </summary>
    public void PopulateFromConfig(SaveConfigRequest config)
    {
        if (config == null) return;
        _activeConfig = config;

        var profile = config.WorkProfile ?? config.Sources?.App?.WorkProfile;
        if (profile != null)
        {
            ProfileName = profile.ProfileName;
            NaturalDescription = profile.NaturalDescription;

            var keywords = profile.ExtractKeywords();
            if (keywords.Count == 0 && profile.Applications?.Count > 0)
            {
                keywords = profile.Applications.SelectMany(a => a.ProcessNames).ToList();
            }
            _keywordListPanel.SetProfile(profile.ProfileName, keywords);

            var extensions = profile.Applications?
                .SelectMany(a => a.FileExtensions)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList() ?? new List<string>();
            SetFileExtensions(extensions);
        }
        else
        {
            _keywordListPanel.SetProfile(string.Empty, Array.Empty<string>());
            SetFileExtensions(Array.Empty<string>());
        }

        var repos = config.Sources?.Git?.Repositories ?? new List<string>();
        if (repos.Count == 0 && profile?.WatchFolders?.Count > 0)
        {
            repos = profile.WatchFolders;
        }
        if (repos.Count > 0)
        {
            _ = _folderListPanel.LoadFoldersAsync(repos);
        }

        var gitEnabled = config.Sources?.Git?.Enabled ?? true;
        var appEnabled = config.Sources?.App?.Enabled ?? true;
        var browserEnabled = config.Sources?.Browser?.Enabled ?? false;

        if (!gitEnabled)
        {
            GitFrequency = "tidak_sama_sekali";
        }
        else if (browserEnabled)
        {
            GitFrequency = "jarang";
        }
        else
        {
            GitFrequency = "sering";
        }

        GitEnabled = gitEnabled;
        AppEnabled = appEnabled;
        BrowserEnabled = browserEnabled;

        var allowDomains = config.Sources?.Browser?.AllowDomains;
        if ((allowDomains == null || allowDomains.Count == 0) && profile?.BrowserDomains?.Count > 0)
        {
            allowDomains = profile.BrowserDomains;
        }
        SetAllowDomains(allowDomains ?? new List<string>());

        ReviewMode = config.Review?.Mode ?? "review";

        SetWorkdays(config.Workdays);
        NotifyToast = config.Notify?.Channels?.Contains("toast") ?? true;
        NotifyOnSuccess = config.Notify?.NotifyOnSuccess ?? false;

        if (config.Llm != null)
        {
            SelectedAgyModel = config.Llm.Model ?? string.Empty;
        }
    }

    /// <summary>
    /// Writes user inputs back into the target configuration DTO using the agy provider.
    /// </summary>
    public void ApplyToConfig(SaveConfigRequest target)
    {
        target.Review ??= new ReviewSettingsDto();
        target.Review.Mode = ReviewMode;

        target.Sources ??= new SourcesSettingsDto();
        target.Sources.Git ??= new GitSourceSettingsDto();
        target.Sources.Git.Enabled = GitEnabled;
        target.Sources.Git.Repositories = _folderListPanel.GetValidFolderPaths();

        target.Sources.App ??= new AppSourceSettingsDto();
        target.Sources.App.Enabled = AppEnabled;

        target.Sources.Browser ??= new BrowserSourceSettingsDto();
        target.Sources.Browser.Enabled = BrowserEnabled;
        target.Sources.Browser.AllowDomains = GetAllowDomains();

        var profile = target.WorkProfile ?? target.Sources.App.WorkProfile ?? new WorkProfile();
        profile.ProfileName = ProfileName;
        profile.NaturalDescription = NaturalDescription;
        profile.BrowserDomains = GetAllowDomains();
        profile.WatchFolders = _folderListPanel.GetValidFolderPaths();

        var appConfig = profile.Applications.FirstOrDefault() ?? new ApplicationConfig();
        appConfig.Name = string.IsNullOrWhiteSpace(ProfileName) ? "Primary App" : ProfileName;
        appConfig.ProcessNames = _keywordListPanel.Keywords.ToList();
        appConfig.FileExtensions = GetFileExtensions();
        if (!profile.Applications.Contains(appConfig))
        {
            profile.Applications.Add(appConfig);
        }

        target.WorkProfile = profile;
        target.Sources.App.WorkProfile = profile;

        target.Workdays = GetActiveWorkdays();

        target.Notify ??= new NotifySettingsDto();
        target.Notify.Channels = NotifyToast ? new List<string> { "toast" } : new List<string>();
        target.Notify.NotifyOnSuccess = NotifyOnSuccess;

        target.Llm ??= new LlmSettingsDto();
        target.Llm.Provider = "agy";
        target.Llm.Model = SelectedAgyModel;
        if (target.Llm.TimeoutSeconds <= 0)
        {
            target.Llm.TimeoutSeconds = 120;
        }
    }

    /// <summary>
    /// Validates inputs across all sections before saving.
    /// </summary>
    public bool ValidateTabs(out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(ProfileName))
        {
            errorMessage = "Nama profil atau peran magang pada WorkProfile & Aplikasi tidak boleh kosong.";
            SelectCategory(0);
            return false;
        }

        if (ReviewMode == "auto" && !AutoConfirmed)
        {
            errorMessage = "Mode pengiriman Otomatis memerlukan persetujuan guardrail konfirmasi pada Mode Pengiriman.";
            SelectCategory(3);
            return false;
        }

        if (SchedulerEnabled)
        {
            var workdays = GetActiveWorkdays();
            if (workdays.Count == 0)
            {
                errorMessage = "Pilih minimal satu hari kerja aktif pada Penjadwalan ketika penjadwalan otomatis diaktifkan.";
                SelectCategory(4);
                return false;
            }

            var tReview = _dtpReviewTime.Value.TimeOfDay;
            var tResume = _dtpResumeTime.Value.TimeOfDay;
            if (tReview >= tResume)
            {
                errorMessage = "Jam eksekusi utama (review sore) harus lebih awal dari jam eksekusi cadangan (resume malam).";
                SelectCategory(4);
                return false;
            }
        }

        errorMessage = null;
        return true;
    }

    /// <summary>
    /// Collects all inputs, sends payload to POST /api/setup/save, registers scheduled tasks if enabled, and updates status.
    /// </summary>
    public async Task<bool> SaveAllSettingsAsync()
    {
        if (!ValidateTabs(out var error))
        {
            _lblStatus.Text = error;
            _lblStatus.ForeColor = AppTheme.DangerText;
            MessageBox.Show(this, error, "Validasi Pengaturan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        _btnSave.Enabled = false;
        _lblStatus.Text = "Menyimpan pengaturan ke backend...";
        _lblStatus.ForeColor = AppTheme.InkSecondary;

        try
        {
            ApplyToConfig(_activeConfig);
            var response = await _apiClient.SaveConfigAsync(_activeConfig);
            if (response != null && response.Success)
            {
                _lblStatus.Text = "Semua pengaturan berhasil disimpan.";
                _lblStatus.ForeColor = AppTheme.Success.Ink;

                if (SchedulerEnabled)
                {
                    _ = await _apiClient.RegisterSchedulerAsync(new RegisterSchedulerRequest
                    {
                        ReviewTime = ReviewTime,
                        ResumeTime = ResumeTime,
                        ActiveDays = GetActiveWorkdays(),
                        TaskPrefix = "MagangLog"
                    });
                }
                else
                {
                    _ = await _apiClient.UnregisterSchedulerAsync("MagangLog");
                }

                DialogResult = DialogResult.OK;
                Close();
                return true;
            }

            _lblStatus.Text = "Gagal menyimpan konfigurasi ke backend.";
            _lblStatus.ForeColor = AppTheme.DangerText;
            return false;
        }
        catch (Exception ex)
        {
            _lblStatus.Text = $"Error penyimpanan: {ex.Message}";
            _lblStatus.ForeColor = AppTheme.DangerText;
            return false;
        }
        finally
        {
            _btnSave.Enabled = true;
        }
    }

    public void AddKeyword(string keyword) => _keywordListPanel.AddKeyword(keyword);

    public List<string> GetAllowDomains()
    {
        var raw = _txtAllowDomains.Text;
        if (string.IsNullOrWhiteSpace(raw)) return new List<string>();

        var separators = new[] { '\r', '\n', ',', ';' };
        var domains = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in raw.Split(separators, StringSplitOptions.RemoveEmptyEntries))
        {
            var cleaned = item.Trim();
            if (cleaned.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                cleaned = cleaned.Substring(7);
            }
            else if (cleaned.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                cleaned = cleaned.Substring(8);
            }

            var slashIdx = cleaned.IndexOf('/');
            if (slashIdx >= 0)
            {
                cleaned = cleaned.Substring(0, slashIdx);
            }

            cleaned = cleaned.Trim().ToLowerInvariant();
            if (!string.IsNullOrEmpty(cleaned))
            {
                domains.Add(cleaned);
            }
        }

        return domains.ToList();
    }

    public void SetAllowDomains(IEnumerable<string>? domains)
    {
        _txtAllowDomains.Text = domains == null
            ? string.Empty
            : string.Join(Environment.NewLine, domains);
    }

    public List<string> GetFileExtensions()
    {
        var raw = _txtFileExtensions.Text;
        if (string.IsNullOrWhiteSpace(raw)) return new List<string>();

        var separators = new[] { ',', ';', ' ', '\r', '\n' };
        var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in raw.Split(separators, StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmed = item.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(trimmed)) continue;

            if (!trimmed.StartsWith("."))
            {
                trimmed = "." + trimmed;
            }
            extensions.Add(trimmed);
        }

        return extensions.ToList();
    }

    public void SetFileExtensions(IEnumerable<string>? extensions)
    {
        _txtFileExtensions.Text = extensions == null
            ? string.Empty
            : string.Join(", ", extensions.Select(e => e.StartsWith(".") ? e : "." + e));
    }

    #region Scheduler & Antigravity CLI Helpers

    public List<string> GetActiveWorkdays()
    {
        var days = new List<string>();
        if (_chkMon.Checked) days.Add("mon");
        if (_chkTue.Checked) days.Add("tue");
        if (_chkWed.Checked) days.Add("wed");
        if (_chkThu.Checked) days.Add("thu");
        if (_chkFri.Checked) days.Add("fri");
        if (_chkSat.Checked) days.Add("sat");
        if (_chkSun.Checked) days.Add("sun");
        return days;
    }

    public void SetWorkdays(IEnumerable<string>? days)
    {
        var set = new HashSet<string>(days?.Select(d => d.ToLowerInvariant()) ?? Enumerable.Empty<string>());
        _chkMon.Checked = set.Contains("mon");
        _chkTue.Checked = set.Contains("tue");
        _chkWed.Checked = set.Contains("wed");
        _chkThu.Checked = set.Contains("thu");
        _chkFri.Checked = set.Contains("fri");
        _chkSat.Checked = set.Contains("sat");
        _chkSun.Checked = set.Contains("sun");
    }

    public void SelectWeekdaysOnly() => SetWorkdays(new[] { "mon", "tue", "wed", "thu", "fri" });

    public void SelectAllWorkdays() => SetWorkdays(new[] { "mon", "tue", "wed", "thu", "fri", "sat", "sun" });

    public async Task RefreshSchedulerStatusAsync()
    {
        try
        {
            var res = await _apiClient.GetSchedulerStatusAsync();
            if (res != null)
            {
                if (res.IsRegistered)
                {
                    _lblSchedulerStatus.Text = $"Terdaftar Aktif ({res.ReviewTime ?? "16:30"} WIB & {res.ResumeTime ?? "20:00"} WIB)";
                    _lblSchedulerStatus.ForeColor = AppTheme.Success.Ink;
                    _lblSchedulerDetails.Text = $"Tugas Windows: {res.ReviewTaskName} ({res.ReviewTime}) & {res.ResumeTaskName} ({res.ResumeTime}). Berjalan otomatis di latar belakang.";
                    _lblSchedulerDetails.ForeColor = AppTheme.InkSecondary;
                }
                else
                {
                    _lblSchedulerStatus.Text = "Tidak Ada Jadwal Aktif di Windows Task Scheduler";
                    _lblSchedulerStatus.ForeColor = AppTheme.InkSecondary;
                    _lblSchedulerDetails.Text = "Belum ada tugas otomatis yang terdaftar di Windows Task Scheduler.";
                    _lblSchedulerDetails.ForeColor = AppTheme.InkMuted;
                }
            }
        }
        catch (Exception ex)
        {
            _lblSchedulerStatus.Text = $"Gagal membaca status: {ex.Message}";
            _lblSchedulerStatus.ForeColor = AppTheme.DangerText;
            _lblSchedulerDetails.Text = string.Empty;
        }
    }

    public async Task RegisterSchedulerAsync()
    {
        _btnRegisterScheduler.Enabled = false;
        try
        {
            var res = await _apiClient.RegisterSchedulerAsync(new RegisterSchedulerRequest
            {
                ReviewTime = ReviewTime,
                ResumeTime = ResumeTime,
                ActiveDays = GetActiveWorkdays(),
                TaskPrefix = "MagangLog"
            });
            if (res != null && res.Success)
            {
                _chkSchedulerEnabled.Checked = true;
                _lblSchedulerStatus.Text = $"Berhasil didaftarkan ({res.ReviewTime} & {res.ResumeTime})";
                _lblSchedulerStatus.ForeColor = AppTheme.Success.Ink;
                _lblSchedulerDetails.Text = $"Tugas Windows: MagangLog-Review ({res.ReviewTime}) & MagangLog-Resume ({res.ResumeTime}). Berjalan otomatis.";
                _lblSchedulerDetails.ForeColor = AppTheme.InkSecondary;
                MessageBox.Show(this, "Jadwal Windows Task Scheduler berhasil didaftarkan / diperbarui.", "Task Scheduler", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                _lblSchedulerStatus.Text = "Gagal mendaftarkan jadwal Windows.";
                _lblSchedulerStatus.ForeColor = AppTheme.DangerText;
            }
        }
        catch (Exception ex)
        {
            _lblSchedulerStatus.Text = $"Error: {ex.Message}";
            _lblSchedulerStatus.ForeColor = AppTheme.DangerText;
        }
        finally
        {
            _btnRegisterScheduler.Enabled = true;
        }
    }

    public async Task UnregisterSchedulerAsync()
    {
        var confirm = MessageBox.Show(this,
            "Apakah Anda yakin ingin menghapus jadwal otomatis dari Windows Task Scheduler?",
            "Konfirmasi Hapus Jadwal",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return;

        _btnUnregisterScheduler.Enabled = false;
        try
        {
            var res = await _apiClient.UnregisterSchedulerAsync("MagangLog");
            if (res != null && res.Success)
            {
                _chkSchedulerEnabled.Checked = false;
                _lblSchedulerStatus.Text = "Jadwal berhasil dihapus dari Windows Task Scheduler.";
                _lblSchedulerStatus.ForeColor = AppTheme.InkSecondary;
                _lblSchedulerDetails.Text = "Semua tugas terjadwal MagangLog telah dihentikan dan dihapus dari sistem.";
                _lblSchedulerDetails.ForeColor = AppTheme.InkMuted;
                MessageBox.Show(this, "Jadwal Windows Task Scheduler berhasil dihapus dari sistem.", "Task Scheduler", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                _lblSchedulerStatus.Text = "Gagal menghapus jadwal Windows.";
                _lblSchedulerStatus.ForeColor = AppTheme.DangerText;
            }
        }
        catch (Exception ex)
        {
            _lblSchedulerStatus.Text = $"Error: {ex.Message}";
            _lblSchedulerStatus.ForeColor = AppTheme.DangerText;
        }
        finally
        {
            _btnUnregisterScheduler.Enabled = true;
        }
    }

    public async Task LoadAgyStatusAndModelsAsync()
    {
        if (IsDisposed) return;

        SetAgyBusy(true, "Memeriksa status dan model Antigravity CLI (agy)...");
        try
        {
            await RefreshAgyStatusCoreAsync();
            if (_agyStatus != null && _agyStatus.Installed && _agyStatus.Authenticated)
            {
                await RefreshAgyModelsCoreAsync();
            }
            else
            {
                ResetAgyModelItems(Array.Empty<AgyModelItem>(), SelectedAgyModel);
            }
        }
        finally
        {
            if (!IsDisposed)
            {
                SetAgyBusy(false);
            }
        }
    }

    public async Task RefreshAgyStatusAsync()
    {
        if (IsDisposed) return;

        SetAgyBusy(true, "Memeriksa status Antigravity CLI (agy)...");
        try
        {
            await RefreshAgyStatusCoreAsync();
        }
        finally
        {
            if (!IsDisposed)
            {
                SetAgyBusy(false);
            }
        }
    }

    private async Task RefreshAgyStatusCoreAsync()
    {
        try
        {
            var status = await _apiClient.GetAgyStatusAsync();
            if (IsDisposed) return;
            ApplyAgyStatus(status);
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            ApplyAgyStatus(null, $"Gagal memeriksa status agy: {ex.Message}");
        }
    }

    public async Task RefreshAgyModelsAsync()
    {
        if (IsDisposed) return;

        _btnRefreshAgyModels.Enabled = false;
        try
        {
            await RefreshAgyModelsCoreAsync();
        }
        finally
        {
            if (!IsDisposed)
            {
                SyncAgyButtons();
            }
        }
    }

    private async Task RefreshAgyModelsCoreAsync()
    {
        if (IsDisposed) return;

        var previousSelection = SelectedAgyModel;
        try
        {
            var res = await _apiClient.GetAgyModelsAsync();
            if (IsDisposed) return;

            if (res != null)
            {
                ResetAgyModelItems(res.Models, previousSelection);
            }
            else
            {
                _lblAgyMessage.Text = "Daftar model belum dapat dimuat. Default Auto digunakan.";
            }
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                _lblAgyMessage.Text = $"Gagal memuat daftar model ({ex.Message}). Default Auto digunakan.";
            }
        }
    }

    public async Task<bool> LaunchAgyLoginAsync()
    {
        if (IsDisposed) return false;

        SetAgyBusy(true, "Meluncurkan login Antigravity CLI (agy login)...");
        try
        {
            var res = await _apiClient.LaunchAgyLoginAsync();
            if (IsDisposed) return false;

            if (res != null && res.Success && res.Authenticated)
            {
                await LoadAgyStatusAndModelsAsync();
                return _isAgyReady;
            }

            AppTheme.StyleStatusPill(_lblAgyStatusPill, AppTheme.Warning, "Perlu Login");
            _lblAgyMessage.Text = !string.IsNullOrWhiteSpace(res?.Message)
                ? res.Message
                : "Login Antigravity CLI belum selesai. Silakan coba lagi lalu klik Cek Ulang.";
            _lblAgyMessage.ForeColor = AppTheme.Warning.Ink;
            _isAgyReady = false;
            return false;
        }
        catch (Exception ex)
        {
            if (IsDisposed) return false;
            AppTheme.StyleStatusPill(_lblAgyStatusPill, AppTheme.Danger, "Login Gagal");
            _lblAgyMessage.Text = $"Gagal menjalankan login Antigravity CLI: {ex.Message}";
            _lblAgyMessage.ForeColor = AppTheme.DangerText;
            _isAgyReady = false;
            return false;
        }
        finally
        {
            if (!IsDisposed)
            {
                SetAgyBusy(false);
            }
        }
    }

    public void ApplyAgyStatus(AgyStatusResponse? status, string? fallbackError = null)
    {
        _agyStatus = status;
        _isAgyReady = status != null && status.Installed && status.Authenticated;

        if (status == null)
        {
            AppTheme.StyleStatusPill(_lblAgyStatusPill, AppTheme.Danger, "Tidak Terbaca");
            _lblAgyMessage.Text = fallbackError ?? "Gagal terhubung ke backend untuk memeriksa Antigravity CLI (agy).";
            _lblAgyMessage.ForeColor = AppTheme.DangerText;
            _lblAgyVersionValue.Text = "-";
            _lblAgyAccountValue.Text = "-";
            _pnlAgyInstallCommand.Visible = false;
        }
        else if (!status.Installed)
        {
            AppTheme.StyleStatusPill(_lblAgyStatusPill, AppTheme.Danger, "Belum Terpasang");
            _lblAgyMessage.Text = !string.IsNullOrWhiteSpace(status.Message)
                ? status.Message
                : "Antigravity CLI (agy) belum terpasang pada sistem ini.";
            _lblAgyMessage.ForeColor = AppTheme.DangerText;
            _lblAgyVersionValue.Text = "Belum terpasang";
            _lblAgyAccountValue.Text = "-";
            if (!string.IsNullOrWhiteSpace(status.InstallCommand))
            {
                _lblAgyInstallCommand.Text = $"Perintah instalasi: {status.InstallCommand}";
                _pnlAgyInstallCommand.Visible = true;
            }
            else
            {
                _pnlAgyInstallCommand.Visible = false;
            }
        }
        else if (!status.Authenticated)
        {
            AppTheme.StyleStatusPill(_lblAgyStatusPill, AppTheme.Warning, "Belum Login");
            _lblAgyMessage.Text = !string.IsNullOrWhiteSpace(status.Message)
                ? status.Message
                : "Antigravity CLI (agy) terpasang, tetapi belum login. Klik 'Login / Ganti Akun'.";
            _lblAgyMessage.ForeColor = AppTheme.Warning.Ink;
            _lblAgyVersionValue.Text = string.IsNullOrWhiteSpace(status.Version) ? "Terpasang" : status.Version;
            _lblAgyAccountValue.Text = "Belum login";
            _pnlAgyInstallCommand.Visible = false;
        }
        else
        {
            AppTheme.StyleStatusPill(_lblAgyStatusPill, AppTheme.Success, "Siap");
            _lblAgyMessage.Text = !string.IsNullOrWhiteSpace(status.Message)
                ? status.Message
                : "Antigravity CLI (agy) siap digunakan untuk menyusun draf logbook.";
            _lblAgyMessage.ForeColor = AppTheme.Success.Ink;
            _lblAgyVersionValue.Text = string.IsNullOrWhiteSpace(status.Version) ? "Terpasang" : status.Version;
            _lblAgyAccountValue.Text = string.IsNullOrWhiteSpace(status.Account) ? "Terautentikasi" : status.Account;
            _pnlAgyInstallCommand.Visible = false;
        }

        SyncAgyButtons();
    }

    private void SyncAgyButtons()
    {
        // Allow switching account in Settings whenever agy is installed.
        _btnLoginAgy.Enabled = !_isAgyBusy && _agyStatus != null && _agyStatus.Installed;
        _btnRecheckAgy.Enabled = !_isAgyBusy;
        _btnRefreshAgyModels.Enabled = !_isAgyBusy && _isAgyReady;
        _cboAgyModel.Enabled = !_isAgyBusy;
    }

    private void SetAgyBusy(bool busy, string? message = null)
    {
        _isAgyBusy = busy;
        SyncAgyButtons();

        if (busy && !string.IsNullOrWhiteSpace(message))
        {
            AppTheme.StyleStatusPill(_lblAgyStatusPill, AppTheme.Info, "Memeriksa...");
            _lblAgyMessage.Text = message;
            _lblAgyMessage.ForeColor = AppTheme.InkSecondary;
        }
    }

    private void ResetAgyModelItems(IReadOnlyList<AgyModelItem> models, string preferredModelId)
    {
        _cboAgyModel.BeginUpdate();
        try
        {
            _cboAgyModel.Items.Clear();
            _cboAgyModel.Items.Add(new ModelOption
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

                _cboAgyModel.Items.Add(new ModelOption
                {
                    Id = id,
                    DisplayText = label
                });
            }

            SelectedAgyModel = preferredModelId;
        }
        finally
        {
            _cboAgyModel.EndUpdate();
        }
    }

    public Task RefreshPortalAuthStatusAsync() => _portalAuthPanel.RefreshAuthStatusAsync();

    public Task OpenPortalLoginAsync() => _portalAuthPanel.OpenPortalLoginAsync();

    public Task ConfirmPortalLoginAsync() => _portalAuthPanel.ConfirmPortalLoginAsync();

    #endregion

    #region Layout Builders

    private Panel BuildHeaderPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(0, 70),
            BackColor = AppTheme.Surface,
            Padding = new Padding(AppTheme.SpaceXl, AppTheme.SpaceMd, AppTheme.SpaceXl, AppTheme.SpaceMd)
        };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.Border);
            e.Graphics.DrawLine(pen, 0, panel.Height - 1, panel.Width, panel.Height - 1);
        };

        var lblTitle = new Label
        {
            Text = "Pengaturan Konfigurasi Aplikasi dan Integrasi",
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(0, 0, 0, 2),
            Font = AppTheme.Title,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false
        };

        var lblSubtitle = new Label
        {
            Text = "Sesuaikan WorkProfile, direktori repositori, penjadwalan otomatis, Antigravity CLI (agy), dan status portal.",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkSecondary,
            UseMnemonic = false
        };

        panel.Controls.Add(lblSubtitle);
        panel.Controls.Add(lblTitle);
        return panel;
    }

    private Panel BuildSidebarPanel(out SidebarCategoryButton[] buttons)
    {
        var sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 220,
            BackColor = AppTheme.SurfaceSubtle,
            Padding = new Padding(0, AppTheme.SpaceMd, 0, AppTheme.SpaceMd)
        };
        sidebar.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.Border);
            e.Graphics.DrawLine(pen, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
        };

        var lblNavHeading = new Label
        {
            Text = "KATEGORI",
            Dock = DockStyle.Top,
            Height = 26,
            Padding = new Padding(AppTheme.SpaceLg, 0, 0, 0),
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkMuted,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };

        buttons = new SidebarCategoryButton[DefaultCategoryNames.Length];
        for (int i = 0; i < DefaultCategoryNames.Length; i++)
        {
            var idx = i;
            var btn = new SidebarCategoryButton
            {
                Text = DefaultCategoryNames[i],
                Dock = DockStyle.Top,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = AppTheme.SurfaceSubtle,
                ForeColor = AppTheme.InkSecondary,
                Font = AppTheme.BodyCompact,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                TabStop = true,
                TabIndex = i,
                UseMnemonic = false,
                AccessibleName = DefaultCategoryNames[i],
                AccessibleRole = AccessibleRole.PageTab
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (_, _) => SelectCategory(idx);
            btn.Enter += (_, _) => btn.Invalidate();
            btn.Leave += (_, _) => btn.Invalidate();
            btn.PreviewKeyDown += (_, e) =>
            {
                if (e.KeyCode is Keys.Up or Keys.Down)
                {
                    e.IsInputKey = true;
                }
            };
            btn.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Down)
                {
                    var next = (idx + 1) % DefaultCategoryNames.Length;
                    _sidebarButtons[next].Focus();
                    SelectCategory(next);
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Up)
                {
                    var prev = (idx - 1 + DefaultCategoryNames.Length) % DefaultCategoryNames.Length;
                    _sidebarButtons[prev].Focus();
                    SelectCategory(prev);
                    e.Handled = true;
                }
                else if (e.KeyCode is Keys.Enter or Keys.Space)
                {
                    SelectCategory(idx);
                    e.Handled = true;
                }
            };
            buttons[i] = btn;
        }

        for (int i = buttons.Length - 1; i >= 0; i--)
        {
            sidebar.Controls.Add(buttons[i]);
        }
        sidebar.Controls.Add(lblNavHeading);

        return sidebar;
    }

    private Panel BuildBottomPanel(out Label lblStatus, out Button btnSave, out Button btnCancel)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 60,
            BackColor = AppTheme.SurfaceSubtle,
            Padding = new Padding(AppTheme.SpaceLg, AppTheme.SpaceMd, AppTheme.SpaceLg, AppTheme.SpaceMd)
        };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.Border);
            e.Graphics.DrawLine(pen, 0, 0, panel.Width, 0);
        };

        lblStatus = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkSecondary,
            Text = "Siap.",
            UseMnemonic = false
        };

        btnCancel = new Button
        {
            Text = "Batal",
            Dock = DockStyle.Right,
            Width = 90,
            Height = 36,
            DialogResult = DialogResult.Cancel,
            AccessibleName = "Batal dan tutup pengaturan"
        };
        AppTheme.StyleSecondaryButton(btnCancel);
        btnCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        var spacer = new Panel { Dock = DockStyle.Right, Width = AppTheme.SpaceSm, BackColor = AppTheme.SurfaceSubtle };

        btnSave = new Button
        {
            Text = "Simpan Semua Pengaturan",
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(216, 36),
            Padding = new Padding(AppTheme.SpaceMd, 0, AppTheme.SpaceMd, 0),
            AccessibleName = "Simpan semua pengaturan"
        };
        AppTheme.StylePrimaryButton(btnSave);
        btnSave.Click += async (_, _) => await SaveAllSettingsAsync();

        panel.Controls.Add(lblStatus);
        panel.Controls.Add(btnSave);
        panel.Controls.Add(spacer);
        panel.Controls.Add(btnCancel);

        return panel;
    }

    private Panel BuildSection0WorkProfile(
        out TextBox txtProfileName,
        out TextBox txtDesc,
        out Button btnPredict,
        out ComboBox cboPresets,
        out Panel pnlAiBanner,
        out Label lblAiBanner,
        out KeywordListPanel keywordPanel,
        out TextBox txtFileExts)
    {
        var page = new Panel
        {
            BackColor = AppTheme.Canvas
        };

        var topContainer = new Panel
        {
            Dock = DockStyle.Top,
            Height = 160,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, 0, 0, AppTheme.SpaceSm)
        };

        var lblProfile = new Label
        {
            Text = "Nama Peran / Profil Pekerjaan:",
            Dock = DockStyle.Top,
            Height = 20,
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkSecondary,
            UseMnemonic = false
        };

        txtProfileName = new TextBox
        {
            Dock = DockStyle.Top,
            Font = AppTheme.Body,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.InkPrimary,
            PlaceholderText = "Misal: Software Engineer, UI/UX Designer, Data Analyst...",
            AccessibleName = "Nama peran atau profil pekerjaan"
        };

        var lblDesc = new Label
        {
            Text = "Deskripsi Tugas dan Aktivitas Kerja Harian:",
            Dock = DockStyle.Top,
            Height = 24,
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkSecondary,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, 0),
            UseMnemonic = false
        };

        txtDesc = new TextBox
        {
            Dock = DockStyle.Top,
            Multiline = true,
            AcceptsReturn = true,
            Height = 48,
            Font = AppTheme.BodyCompact,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.InkPrimary,
            ScrollBars = ScrollBars.Vertical,
            PlaceholderText = "Ceritakan aktivitas harian Anda untuk prediksi kata kunci melalui Antigravity CLI (agy)...",
            AccessibleName = "Deskripsi tugas dan aktivitas harian"
        };

        var actionRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 38,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = AppTheme.Canvas,
            Margin = Padding.Empty,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, 0)
        };
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        btnPredict = new Button
        {
            Text = "Prediksi Ulang (agy)",
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(176, 32),
            Padding = new Padding(AppTheme.SpaceMd, 0, AppTheme.SpaceMd, 0),
            Margin = new Padding(0, 0, AppTheme.SpaceSm, 0),
            AccessibleName = "Prediksi ulang kata kunci dengan Antigravity CLI"
        };
        AppTheme.StylePrimaryButton(btnPredict);
        btnPredict.Click += async (_, _) => await PredictProfileAiAsync();

        var lblOr = new Label
        {
            Text = "atau",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, 0),
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkMuted,
            UseMnemonic = false
        };

        cboPresets = new ComboBox
        {
            Dock = DockStyle.Left,
            Width = 220,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = AppTheme.BodyCompact,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.InkPrimary,
            Margin = new Padding(0, 3, 0, 3),
            AccessibleName = "Pilih preset peran kerja standar"
        };
        cboPresets.Items.Add("Pilih Preset Standar...");
        cboPresets.SelectedIndex = 0;
        cboPresets.SelectedIndexChanged += (_, _) => HandlePresetSelected();

        actionRow.Controls.Add(btnPredict, 0, 0);
        actionRow.Controls.Add(lblOr, 1, 0);
        actionRow.Controls.Add(cboPresets, 2, 0);

        topContainer.Controls.Add(actionRow);
        topContainer.Controls.Add(txtDesc);
        topContainer.Controls.Add(lblDesc);
        topContainer.Controls.Add(txtProfileName);
        topContainer.Controls.Add(lblProfile);

        pnlAiBanner = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(0, 32),
            Visible = false,
            BackColor = AppTheme.Info.Background,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(AppTheme.SpaceSm, AppTheme.SpaceXs, AppTheme.SpaceSm, AppTheme.SpaceXs)
        };
        lblAiBanner = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.Info.Ink,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        pnlAiBanner.Controls.Add(lblAiBanner);

        var extPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, AppTheme.SpaceSm, 0, 0)
        };

        var lblExt = new Label
        {
            Text = "Ekstensi Berkas Proyek yang Dipantau:",
            Dock = DockStyle.Top,
            Height = 20,
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkSecondary,
            UseMnemonic = false
        };

        txtFileExts = new TextBox
        {
            Dock = DockStyle.Top,
            Font = AppTheme.Body,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.InkPrimary,
            PlaceholderText = "Misal: .cs, .py, .fig, .pbix, .sql, .tsx...",
            AccessibleName = "Ekstensi berkas proyek yang dipantau"
        };

        extPanel.Controls.Add(txtFileExts);
        extPanel.Controls.Add(lblExt);

        keywordPanel = new KeywordListPanel
        {
            Dock = DockStyle.Fill
        };

        page.Controls.Add(keywordPanel);
        page.Controls.Add(extPanel);
        page.Controls.Add(pnlAiBanner);
        page.Controls.Add(topContainer);

        return page;
    }

    public async Task PredictProfileAiAsync()
    {
        var desc = NaturalDescription;
        if (string.IsNullOrWhiteSpace(desc))
        {
            ShowAiBanner("Tuliskan deskripsi aktivitas kerja harian terlebih dahulu.", AppTheme.Danger);
            return;
        }

        _btnPredictProfile.Enabled = false;
        var originalText = _btnPredictProfile.Text;
        _btnPredictProfile.Text = "Memprediksi...";

        try
        {
            var res = await _apiClient.PredictProfileAsync(desc);
            if (res != null && res.Profile != null)
            {
                var profile = res.Profile;
                if (!string.IsNullOrWhiteSpace(profile.ProfileName))
                {
                    ProfileName = profile.ProfileName;
                }
                var keywords = profile.ExtractKeywords();
                _keywordListPanel.SetProfile(profile.ProfileName, keywords);

                var exts = profile.Applications?
                    .SelectMany(a => a.FileExtensions)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                if (exts != null && exts.Count > 0)
                {
                    SetFileExtensions(exts);
                }

                if (string.Equals(res.Source, "agy", StringComparison.OrdinalIgnoreCase))
                {
                    ShowAiBanner($"Berhasil memprediksi profil dari Antigravity CLI ({keywords.Count} kata kunci terdeteksi).", AppTheme.Success);
                }
                else
                {
                    ShowAiBanner($"Mode offline: kata kunci diisi dari preset terdekat ({keywords.Count} kata kunci).", AppTheme.Warning);
                }
            }
            else
            {
                ShowAiBanner("Tidak dapat memprediksi kata kunci dari Antigravity CLI. Silakan gunakan preset atau input manual.", AppTheme.Danger);
            }
        }
        catch (Exception ex)
        {
            ShowAiBanner($"Gagal memprediksi: {ex.Message}", AppTheme.Danger);
        }
        finally
        {
            _btnPredictProfile.Enabled = true;
            _btnPredictProfile.Text = originalText;
        }
    }

    public void HandlePresetSelected()
    {
        if (_cboPresets.SelectedIndex <= 0) return;
        var selectedName = _cboPresets.SelectedItem?.ToString();
        var preset = _presets.FirstOrDefault(p => p.ProfileName.Equals(selectedName, StringComparison.OrdinalIgnoreCase));
        if (preset != null)
        {
            ProfileName = preset.ProfileName;
            NaturalDescription = preset.NaturalDescription;
            var keywords = preset.ExtractKeywords();
            _keywordListPanel.SetProfile(preset.ProfileName, keywords);

            var exts = preset.Applications?
                .SelectMany(a => a.FileExtensions)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (exts != null && exts.Count > 0)
            {
                SetFileExtensions(exts);
            }

            ShowAiBanner($"Preset '{preset.ProfileName}' berhasil diterapkan.", AppTheme.Success);
        }
    }

    private void ShowAiBanner(string message, StatusColorPair palette)
    {
        _isAiBannerVisible = true;
        _lblAiBanner.Text = message;
        _lblAiBanner.ForeColor = palette.Ink;
        _pnlAiBanner.BackColor = palette.Background;
        _pnlAiBanner.Visible = true;
    }

    private Panel BuildSection1Folders(out FolderListPanel folderPanel)
    {
        var page = new Panel
        {
            BackColor = AppTheme.Canvas
        };

        var promptPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 46,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, 0, 0, AppTheme.SpaceXs)
        };

        var lblTitle = new Label
        {
            Text = "Direktori Kerja dan Repositori Git yang Dipantau:",
            Dock = DockStyle.Top,
            Height = 22,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false
        };

        var lblSub = new Label
        {
            Text = "Tambahkan folder proyek lokal Anda. Sistem memantau commit log Git dan perubahan berkas lokal.",
            Dock = DockStyle.Top,
            Height = 20,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkSecondary,
            UseMnemonic = false
        };

        promptPanel.Controls.Add(lblSub);
        promptPanel.Controls.Add(lblTitle);

        folderPanel = new FolderListPanel(_apiClient)
        {
            Dock = DockStyle.Fill
        };

        page.Controls.Add(folderPanel);
        page.Controls.Add(promptPanel);
        return page;
    }

    private Panel BuildSection2SourcesAndPrivacy(
        out RadioButton rdoSering,
        out RadioButton rdoJarang,
        out RadioButton rdoTidak,
        out CheckBox chkGit,
        out CheckBox chkApp,
        out CheckBox chkBrowser,
        out TextBox txtDomains)
    {
        var page = new Panel
        {
            BackColor = AppTheme.Canvas,
            AutoScroll = true
        };

        var privacyBanner = new Panel
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };
        AppTheme.StyleSurfaceCard(privacyBanner, subtle: true);

        var lblPrivacy = new Label
        {
            Text = "Jaminan Privasi: Seluruh pemindaian aktivitas (Git, aplikasi, browser) berjalan 100% lokal di mesin Anda. Tidak ada data pribadi atau konten rahasia yang dikirim keluar selain draf logbook resmi yang Anda setujui.",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkSecondary,
            UseMnemonic = false
        };
        privacyBanner.Controls.Add(lblPrivacy);

        var gitCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };
        AppTheme.StyleSurfaceCard(gitCard, subtle: false);

        var lblGitHeader = new Label
        {
            Text = "Intensitas Penggunaan Git",
            Dock = DockStyle.Top,
            Height = 22,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false
        };

        rdoSering = new RadioButton
        {
            Text = "Sering: hampir tiap hari push/commit (fokus utama Git commits)",
            Dock = DockStyle.Top,
            Height = 24,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkPrimary,
            Checked = true,
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };

        rdoJarang = new RadioButton
        {
            Text = "Jarang: seimbang antara berkas dokumen, aplikasi, dan Git",
            Dock = DockStyle.Top,
            Height = 24,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkPrimary,
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };

        rdoTidak = new RadioButton
        {
            Text = "Tidak sama sekali: non-coding (hanya aplikasi desktop dan peramban)",
            Dock = DockStyle.Top,
            Height = 24,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkPrimary,
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };

        gitCard.Controls.Add(rdoTidak);
        gitCard.Controls.Add(rdoJarang);
        gitCard.Controls.Add(rdoSering);
        gitCard.Controls.Add(lblGitHeader);

        var sourcesCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };
        AppTheme.StyleSurfaceCard(sourcesCard, subtle: false);

        var lblSourcesHeader = new Label
        {
            Text = "Toggle Sumber Bukti Kegiatan Individual",
            Dock = DockStyle.Top,
            Height = 22,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false
        };

        chkGit = new CheckBox
        {
            Text = "Pantau Repositori Git dan Log Commit (sources.git.enabled)",
            Dock = DockStyle.Top,
            Height = 26,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkPrimary,
            Checked = true,
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };

        chkApp = new CheckBox
        {
            Text = "Pantau Jendela dan Proses Aplikasi Desktop Aktif (sources.app.enabled)",
            Dock = DockStyle.Top,
            Height = 26,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkPrimary,
            Checked = true,
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };

        chkBrowser = new CheckBox
        {
            Text = "Pantau Riwayat Peramban / Browser Disetujui (sources.browser.enabled)",
            Dock = DockStyle.Top,
            Height = 26,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkPrimary,
            Checked = false,
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };

        sourcesCard.Controls.Add(chkBrowser);
        sourcesCard.Controls.Add(chkApp);
        sourcesCard.Controls.Add(chkGit);
        sourcesCard.Controls.Add(lblSourcesHeader);

        var pnlAllowlist = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, AppTheme.SpaceSm, 0, AppTheme.SpaceSm)
        };

        var lblAllowTitle = new Label
        {
            Text = "Daftar Domain Browser yang Disetujui (Approved Allowlist):",
            Dock = DockStyle.Top,
            Height = 22,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false
        };

        var lblAllowSub = new Label
        {
            Text = "Batasi riwayat peramban hanya pada situs kerja resmi (satu domain per baris, mis. github.com, learn.microsoft.com):",
            Dock = DockStyle.Top,
            Height = 20,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkSecondary,
            UseMnemonic = false
        };

        txtDomains = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            AcceptsReturn = true,
            ScrollBars = ScrollBars.Vertical,
            Font = AppTheme.BodyCompact,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.InkPrimary,
            PlaceholderText = "github.com\nlearn.microsoft.com\nstackoverflow.com",
            AccessibleName = "Daftar domain browser yang diizinkan"
        };

        pnlAllowlist.Controls.Add(txtDomains);
        pnlAllowlist.Controls.Add(lblAllowSub);
        pnlAllowlist.Controls.Add(lblAllowTitle);

        page.Controls.Add(pnlAllowlist);
        page.Controls.Add(sourcesCard);
        page.Controls.Add(new Panel { Dock = DockStyle.Top, Height = AppTheme.SpaceSm, BackColor = AppTheme.Canvas });
        page.Controls.Add(gitCard);
        page.Controls.Add(privacyBanner);

        var localTidak = rdoTidak;
        var localSering = rdoSering;
        var localJarang = rdoJarang;
        var localChkGit = chkGit;

        localTidak.CheckedChanged += (_, _) => { if (localTidak.Checked) localChkGit.Checked = false; };
        localSering.CheckedChanged += (_, _) => { if (localSering.Checked) localChkGit.Checked = true; };
        localJarang.CheckedChanged += (_, _) => { if (localJarang.Checked) localChkGit.Checked = true; };

        return page;
    }

    private Panel BuildSection3ReviewMode(
        out RadioButton rdoReview,
        out RadioButton rdoNotify,
        out RadioButton rdoAuto,
        out Panel cardReview,
        out Panel cardNotify,
        out Panel cardAuto,
        out Panel pnlWarning,
        out CheckBox chkConfirm)
    {
        var page = new Panel
        {
            BackColor = AppTheme.Canvas,
            AutoScroll = true
        };

        var lblTitle = new Label
        {
            Text = "Pilih Mode Pengiriman Logbook ke Portal Monev Kemnaker:",
            Dock = DockStyle.Top,
            Height = 26,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false
        };

        var optionsContainer = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, AppTheme.SpaceSm)
        };

        cardAuto = CreateModeOptionCard(
            out rdoAuto,
            "Otomatis (Full Access)",
            "Draf disusun dan langsung dikirim secara otomatis ke portal Monev Kemnaker tanpa konfirmasi manual.");

        cardNotify = CreateModeOptionCard(
            out rdoNotify,
            "Notifikasi Saja",
            "Draf logbook disusun lokal dan notifikasi pengingat dikirim, namun pengiriman portal tidak dijalankan otomatis.");

        cardReview = CreateModeOptionCard(
            out rdoReview,
            "Review Dulu (Direkomendasikan)",
            "Draf logbook harian disusun untuk Anda tinjau dan setujui di dashboard sebelum dikirim ke portal Monev Kemnaker.");

        var localRdoReview = rdoReview;
        var localRdoNotify = rdoNotify;
        var localRdoAuto = rdoAuto;

        localRdoReview.CheckedChanged += (_, _) =>
        {
            if (localRdoReview.Checked)
            {
                localRdoNotify.Checked = false;
                localRdoAuto.Checked = false;
                UpdateAutoWarningVisibility();
                RefreshModeCardStyles();
            }
        };
        localRdoNotify.CheckedChanged += (_, _) =>
        {
            if (localRdoNotify.Checked)
            {
                localRdoReview.Checked = false;
                localRdoAuto.Checked = false;
                UpdateAutoWarningVisibility();
                RefreshModeCardStyles();
            }
        };
        localRdoAuto.CheckedChanged += (_, _) =>
        {
            if (localRdoAuto.Checked)
            {
                localRdoReview.Checked = false;
                localRdoNotify.Checked = false;
                UpdateAutoWarningVisibility();
                RefreshModeCardStyles();
            }
        };

        optionsContainer.Controls.Add(cardAuto);
        optionsContainer.Controls.Add(new Panel { Dock = DockStyle.Top, Height = AppTheme.SpaceSm, BackColor = AppTheme.Canvas });
        optionsContainer.Controls.Add(cardNotify);
        optionsContainer.Controls.Add(new Panel { Dock = DockStyle.Top, Height = AppTheme.SpaceSm, BackColor = AppTheme.Canvas });
        optionsContainer.Controls.Add(cardReview);

        pnlWarning = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Visible = false,
            BackColor = AppTheme.Danger.Background,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };

        var lblWarnTitle = new Label
        {
            Text = "Peringatan Risiko Keamanan Mode Otomatis",
            Dock = DockStyle.Top,
            Height = 20,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.Danger.Ink,
            UseMnemonic = false
        };

        var lblWarnDesc = new Label
        {
            Text = "Draf logbook harian yang dibuat akan langsung dikirim ke portal Kemnaker atas nama Anda tanpa review manual. Pastikan Anda telah memeriksa keakuratan data dan konfigurasi sebelum mengaktifkan mode ini.",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.Danger.Ink,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, AppTheme.SpaceXs),
            UseMnemonic = false
        };

        chkConfirm = new CheckBox
        {
            Text = "Saya memahami dan menyetujui pengiriman otomatis ke portal Kemnaker tanpa review manual.",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.Danger.Ink,
            Checked = false,
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };

        pnlWarning.Controls.Add(chkConfirm);
        pnlWarning.Controls.Add(lblWarnDesc);
        pnlWarning.Controls.Add(lblWarnTitle);

        localRdoReview.Checked = true;

        page.Controls.Add(pnlWarning);
        page.Controls.Add(optionsContainer);
        page.Controls.Add(lblTitle);

        return page;
    }

    private void UpdateAutoWarningVisibility()
    {
        _isAutoWarningVisible = _rdoAuto?.Checked == true;
        if (_pnlAutoWarning != null)
        {
            _pnlAutoWarning.Visible = _isAutoWarningVisible;
        }
    }

    private void RefreshModeCardStyles()
    {
        if (_cardReview == null || _cardNotify == null || _cardAuto == null) return;
        AppTheme.StyleSelectableCard(_cardReview, _rdoReview.Checked, _rdoReview.Focused);
        AppTheme.StyleSelectableCard(_cardNotify, _rdoNotify.Checked, _rdoNotify.Focused);
        AppTheme.StyleSelectableCard(_cardAuto, _rdoAuto.Checked, _rdoAuto.Focused);
    }

    private Panel CreateModeOptionCard(out RadioButton rdo, string title, string description)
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

        var localRdo = rdo;
        card.Click += (_, _) =>
        {
            localRdo.Focus();
            localRdo.Checked = true;
        };
        lblDesc.Click += (_, _) =>
        {
            localRdo.Focus();
            localRdo.Checked = true;
        };
        localRdo.Enter += (_, _) => AppTheme.StyleSelectableCard(card, localRdo.Checked, isFocused: true);
        localRdo.Leave += (_, _) => AppTheme.StyleSelectableCard(card, localRdo.Checked, isFocused: false);

        card.Controls.Add(lblDesc);
        card.Controls.Add(rdo);
        AppTheme.StyleSelectableCard(card, isSelected: false, isFocused: false);
        return card;
    }

    private Panel BuildSection4Scheduler(
        out CheckBox chkEnabled,
        out DateTimePicker dtpReview,
        out DateTimePicker dtpResume,
        out CheckBox chkMon,
        out CheckBox chkTue,
        out CheckBox chkWed,
        out CheckBox chkThu,
        out CheckBox chkFri,
        out CheckBox chkSat,
        out CheckBox chkSun,
        out Label lblStatus,
        out Label lblDetails,
        out Button btnRegister,
        out Button btnUnregister,
        out CheckBox chkNotifyToast,
        out ComboBox cboLeadTime,
        out CheckBox chkNotifySuccess)
    {
        var page = new Panel
        {
            BackColor = AppTheme.Canvas,
            AutoScroll = true
        };

        chkEnabled = new CheckBox
        {
            Text = "Aktifkan Penjadwalan Otomatis Harian (scheduler.enabled)",
            Dock = DockStyle.Top,
            Height = 28,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            Checked = true,
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };

        // Dual Execution Times Card
        var timesCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };
        AppTheme.StyleSurfaceCard(timesCard, subtle: false);

        var lblTimesHeader = new Label
        {
            Text = "Jam Eksekusi Harian (WIB)",
            Dock = DockStyle.Top,
            Height = 22,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false
        };

        var timesRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = AppTheme.Surface,
            WrapContents = true,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, 0)
        };

        var lblReview = new Label
        {
            Text = "Draf Sore:",
            AutoSize = true,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkSecondary,
            Margin = new Padding(0, 6, AppTheme.SpaceXs, 0),
            UseMnemonic = false
        };
        dtpReview = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "HH:mm",
            ShowUpDown = true,
            Size = new Size(80, 26),
            Font = AppTheme.CardTitle,
            Value = DateTime.Today.AddHours(16).AddMinutes(30),
            Margin = new Padding(0, 2, AppTheme.SpaceXl, 0),
            AccessibleName = "Jam draf sore"
        };

        var lblResume = new Label
        {
            Text = "Resume Malam:",
            AutoSize = true,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkSecondary,
            Margin = new Padding(0, 6, AppTheme.SpaceXs, 0),
            UseMnemonic = false
        };
        dtpResume = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "HH:mm",
            ShowUpDown = true,
            Size = new Size(80, 26),
            Font = AppTheme.CardTitle,
            Value = DateTime.Today.AddHours(20),
            Margin = new Padding(0, 2, 0, 0),
            AccessibleName = "Jam resume malam"
        };

        timesRow.Controls.Add(lblReview);
        timesRow.Controls.Add(dtpReview);
        timesRow.Controls.Add(lblResume);
        timesRow.Controls.Add(dtpResume);
        timesCard.Controls.Add(timesRow);
        timesCard.Controls.Add(lblTimesHeader);

        // Active Workdays Card
        var daysCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };
        AppTheme.StyleSurfaceCard(daysCard, subtle: false);

        var lblDaysHeader = new Label
        {
            Text = "Pilihan Hari Kerja Aktif",
            Dock = DockStyle.Top,
            Height = 22,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false
        };

        var daysFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = AppTheme.Surface,
            WrapContents = true,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, AppTheme.SpaceXs)
        };

        chkMon = CreateDayCheckBox("Senin", true);
        chkTue = CreateDayCheckBox("Selasa", true);
        chkWed = CreateDayCheckBox("Rabu", true);
        chkThu = CreateDayCheckBox("Kamis", true);
        chkFri = CreateDayCheckBox("Jumat", true);
        chkSat = CreateDayCheckBox("Sabtu", false);
        chkSun = CreateDayCheckBox("Minggu", false);
        daysFlow.Controls.AddRange(new Control[] { chkMon, chkTue, chkWed, chkThu, chkFri, chkSat, chkSun });

        var dayBtnsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = AppTheme.Surface,
            WrapContents = true
        };

        var btnWeekdays = new Button
        {
            Text = "Hari Kerja (Senin-Jumat)",
            Width = 176,
            Height = 28,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, 0),
            AccessibleName = "Pilih hari kerja Senin sampai Jumat"
        };
        AppTheme.StyleSecondaryButton(btnWeekdays);
        btnWeekdays.Click += (_, _) => SelectWeekdaysOnly();

        var btnAllDays = new Button
        {
            Text = "Pilih Semua",
            Width = 104,
            Height = 28,
            AccessibleName = "Pilih semua hari"
        };
        AppTheme.StyleSecondaryButton(btnAllDays);
        btnAllDays.Click += (_, _) => SelectAllWorkdays();

        dayBtnsFlow.Controls.Add(btnWeekdays);
        dayBtnsFlow.Controls.Add(btnAllDays);
        daysCard.Controls.Add(dayBtnsFlow);
        daysCard.Controls.Add(daysFlow);
        daysCard.Controls.Add(lblDaysHeader);

        // Windows Task Scheduler Card
        var schedulerCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };
        AppTheme.StyleSurfaceCard(schedulerCard, subtle: false);

        var lblSchedulerHeader = new Label
        {
            Text = "Integrasi Windows Task Scheduler",
            Dock = DockStyle.Top,
            Height = 22,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false
        };

        lblStatus = new Label
        {
            Text = "Memeriksa status registrasi Task Scheduler...",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkSecondary,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, 2),
            UseMnemonic = false
        };

        lblDetails = new Label
        {
            Text = "Memeriksa detail tugas di host Windows...",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkMuted,
            Padding = new Padding(0, 0, 0, AppTheme.SpaceSm),
            UseMnemonic = false
        };

        var schedBtnsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = AppTheme.Surface,
            WrapContents = true
        };

        btnRegister = new Button
        {
            Text = "Daftarkan / Perbarui Jadwal",
            Width = 212,
            Height = 32,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, 0),
            AccessibleName = "Daftarkan atau perbarui jadwal Windows Task Scheduler"
        };
        AppTheme.StylePrimaryButton(btnRegister);
        btnRegister.Click += async (_, _) => await RegisterSchedulerAsync();

        btnUnregister = new Button
        {
            Text = "Hapus Jadwal",
            Width = 128,
            Height = 32,
            AccessibleName = "Hapus jadwal Windows Task Scheduler"
        };
        AppTheme.StyleSecondaryButton(btnUnregister);
        btnUnregister.Click += async (_, _) => await UnregisterSchedulerAsync();

        schedBtnsFlow.Controls.Add(btnRegister);
        schedBtnsFlow.Controls.Add(btnUnregister);
        schedulerCard.Controls.Add(schedBtnsFlow);
        schedulerCard.Controls.Add(lblDetails);
        schedulerCard.Controls.Add(lblStatus);
        schedulerCard.Controls.Add(lblSchedulerHeader);

        // Notifications Card
        var notifyCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };
        AppTheme.StyleSurfaceCard(notifyCard, subtle: true);

        var lblNotifyHeader = new Label
        {
            Text = "Preferensi Notifikasi Desktop",
            Dock = DockStyle.Top,
            Height = 22,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false
        };

        chkNotifyToast = new CheckBox
        {
            Text = "Kirim Notifikasi Windows Toast (notify.channels)",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkPrimary,
            Checked = true,
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };

        var notifyOptionsRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = AppTheme.SurfaceSubtle,
            WrapContents = true,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, 0)
        };

        var lblLeadTime = new Label
        {
            Text = "Waktu Pengingat Awal:",
            AutoSize = true,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkSecondary,
            Margin = new Padding(0, 6, AppTheme.SpaceXs, 0),
            UseMnemonic = false
        };

        cboLeadTime = new ComboBox
        {
            Size = new Size(160, 24),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = AppTheme.BodyCompact,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.InkPrimary,
            Margin = new Padding(0, 2, AppTheme.SpaceLg, 0),
            AccessibleName = "Waktu pengingat awal notifikasi"
        };
        cboLeadTime.Items.AddRange(new object[] { "Tepat Waktu", "15 Menit Sebelum", "30 Menit Sebelum", "60 Menit Sebelum" });
        cboLeadTime.SelectedIndex = 1;

        chkNotifySuccess = new CheckBox
        {
            Text = "Notifikasi status sukses (meskipun tanpa aksi manual)",
            AutoSize = true,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkPrimary,
            Checked = false,
            Margin = new Padding(0, 4, 0, 0),
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };

        notifyOptionsRow.Controls.Add(lblLeadTime);
        notifyOptionsRow.Controls.Add(cboLeadTime);
        notifyOptionsRow.Controls.Add(chkNotifySuccess);
        notifyCard.Controls.Add(notifyOptionsRow);
        notifyCard.Controls.Add(chkNotifyToast);
        notifyCard.Controls.Add(lblNotifyHeader);

        page.Controls.Add(notifyCard);
        page.Controls.Add(new Panel { Dock = DockStyle.Top, Height = AppTheme.SpaceSm, BackColor = AppTheme.Canvas });
        page.Controls.Add(schedulerCard);
        page.Controls.Add(new Panel { Dock = DockStyle.Top, Height = AppTheme.SpaceSm, BackColor = AppTheme.Canvas });
        page.Controls.Add(daysCard);
        page.Controls.Add(new Panel { Dock = DockStyle.Top, Height = AppTheme.SpaceSm, BackColor = AppTheme.Canvas });
        page.Controls.Add(timesCard);
        page.Controls.Add(new Panel { Dock = DockStyle.Top, Height = AppTheme.SpaceXs, BackColor = AppTheme.Canvas });
        page.Controls.Add(chkEnabled);

        return page;
    }

    private static CheckBox CreateDayCheckBox(string text, bool isChecked) => new()
    {
        Text = text,
        AutoSize = true,
        Checked = isChecked,
        Font = AppTheme.BodyCompact,
        ForeColor = AppTheme.InkPrimary,
        Margin = new Padding(0, 0, AppTheme.SpaceMd, AppTheme.SpaceXs),
        Cursor = Cursors.Hand,
        UseMnemonic = false
    };

    private Panel BuildSection5AgyAndPortal(
        out Label lblStatusPill,
        out Label lblMessage,
        out Label lblVersionValue,
        out Label lblAccountValue,
        out Panel pnlInstallCommand,
        out Label lblInstallCommand,
        out ComboBox cboModel,
        out Button btnRefreshModels,
        out Button btnLogin,
        out Button btnRecheck,
        out PortalAuthPanel portalAuthPanel)
    {
        var page = new Panel
        {
            BackColor = AppTheme.Canvas,
            AutoScroll = true
        };

        // 1. Antigravity CLI (agy) Card
        var agyCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceLg, AppTheme.SpaceMd, AppTheme.SpaceLg, AppTheme.SpaceMd)
        };
        AppTheme.StyleSurfaceCard(agyCard, subtle: false);

        var agyLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = AppTheme.Surface,
            Margin = Padding.Empty
        };
        agyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        var headerRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = AppTheme.Surface,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceSm)
        };
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var lblHeader = new Label
        {
            Text = "Antigravity CLI (agy)",
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.NavyPrimary,
            AutoSize = true,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };

        lblStatusPill = new Label
        {
            AutoSize = true,
            MinimumSize = new Size(108, 24),
            Anchor = AnchorStyles.Right,
            UseMnemonic = false
        };
        AppTheme.StyleStatusPill(lblStatusPill, AppTheme.Info, "Memeriksa...");

        headerRow.Controls.Add(lblHeader, 0, 0);
        headerRow.Controls.Add(lblStatusPill, 1, 0);

        lblMessage = new Label
        {
            Text = "Memeriksa instalasi dan sesi login Antigravity CLI (agy)...",
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkSecondary,
            Dock = DockStyle.Top,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceSm),
            UseMnemonic = false
        };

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

        var lblVerKey = new Label
        {
            Text = "Versi agy:",
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkSecondary,
            AutoSize = true,
            Margin = new Padding(0, 2, AppTheme.SpaceSm, 2),
            UseMnemonic = false
        };
        lblVersionValue = new Label
        {
            Text = "Memeriksa...",
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkPrimary,
            AutoSize = true,
            Margin = new Padding(0, 2, 0, 2),
            UseMnemonic = false
        };
        var lblAccKey = new Label
        {
            Text = "Akun Login:",
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkSecondary,
            AutoSize = true,
            Margin = new Padding(0, 2, AppTheme.SpaceSm, 2),
            UseMnemonic = false
        };
        lblAccountValue = new Label
        {
            Text = "Belum terdeteksi",
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkPrimary,
            AutoSize = true,
            Margin = new Padding(0, 2, 0, 2),
            UseMnemonic = false
        };
        metaGrid.Controls.Add(lblVerKey, 0, 0);
        metaGrid.Controls.Add(lblVersionValue, 1, 0);
        metaGrid.Controls.Add(lblAccKey, 0, 1);
        metaGrid.Controls.Add(lblAccountValue, 1, 1);

        pnlInstallCommand = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Visible = false,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceSm),
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };
        AppTheme.StyleSurfaceCard(pnlInstallCommand, subtle: true);
        lblInstallCommand = new Label
        {
            Text = string.Empty,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.DangerText,
            BackColor = AppTheme.SurfaceSubtle,
            Dock = DockStyle.Top,
            AutoSize = true,
            UseMnemonic = false
        };
        pnlInstallCommand.Controls.Add(lblInstallCommand);

        var controlsStack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = AppTheme.Surface,
            Margin = Padding.Empty
        };
        controlsStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        var modelRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = AppTheme.Surface,
            Margin = new Padding(0, 0, 0, AppTheme.SpaceSm)
        };
        modelRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        modelRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        modelRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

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

        cboModel = new ComboBox
        {
            Dock = DockStyle.Fill,
            MinimumSize = new Size(160, 28),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = AppTheme.BodyCompact,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.InkPrimary,
            Margin = new Padding(0, 2, AppTheme.SpaceSm, 2),
            AccessibleName = "Pilih model Antigravity CLI"
        };
        cboModel.Items.Add(new ModelOption { Id = string.Empty, DisplayText = AutoModelDisplayLabel });
        cboModel.SelectedIndex = 0;

        btnRefreshModels = new Button
        {
            Text = "Segarkan Model",
            Width = 128,
            Height = 30,
            Anchor = AnchorStyles.Right,
            AccessibleName = "Segarkan daftar model Antigravity CLI"
        };
        AppTheme.StyleSecondaryButton(btnRefreshModels);
        btnRefreshModels.Click += async (_, _) => await RefreshAgyModelsAsync();

        modelRow.Controls.Add(lblModel, 0, 0);
        modelRow.Controls.Add(cboModel, 1, 0);
        modelRow.Controls.Add(btnRefreshModels, 2, 0);

        var buttonRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = AppTheme.Surface,
            WrapContents = true
        };

        btnLogin = new Button
        {
            Text = "Login / Ganti Akun",
            Width = 160,
            Height = 34,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, 0),
            AccessibleName = "Login atau ganti akun Antigravity CLI"
        };
        AppTheme.StyleAccentButton(btnLogin);
        btnLogin.Click += async (_, _) => await LaunchAgyLoginAsync();

        btnRecheck = new Button
        {
            Text = "Cek Ulang",
            Width = 104,
            Height = 34,
            AccessibleName = "Cek ulang status Antigravity CLI"
        };
        AppTheme.StyleSecondaryButton(btnRecheck);
        btnRecheck.Click += async (_, _) => await LoadAgyStatusAndModelsAsync();

        buttonRow.Controls.Add(btnLogin);
        buttonRow.Controls.Add(btnRecheck);

        controlsStack.Controls.Add(modelRow, 0, 0);
        controlsStack.Controls.Add(buttonRow, 0, 1);

        agyLayout.Controls.Add(headerRow, 0, 0);
        agyLayout.Controls.Add(lblMessage, 0, 1);
        agyLayout.Controls.Add(metaGrid, 0, 2);
        agyLayout.Controls.Add(pnlInstallCommand, 0, 3);
        agyLayout.Controls.Add(controlsStack, 0, 4);

        agyCard.Controls.Add(agyLayout);

        // 2. MagangHub Kemnaker Portal Authentication Card
        portalAuthPanel = new PortalAuthPanel(
            _apiClient,
            groupTitle: "Sesi Autentikasi Portal Monev Kemnaker",
            panelHeight: 152,
            cardBackColor: AppTheme.Surface);

        page.Controls.Add(portalAuthPanel);
        page.Controls.Add(new Panel { Dock = DockStyle.Top, Height = AppTheme.SpaceMd, BackColor = AppTheme.Canvas });
        page.Controls.Add(agyCard);

        return page;
    }

    private Panel BuildSection6Requirements(out RequirementListPanel requirementPanel)
    {
        var page = new Panel
        {
            BackColor = AppTheme.Canvas
        };

        var topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 44,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, 0, 0, AppTheme.SpaceSm)
        };

        var btnRecheck = new Button
        {
            Text = "Cek Ulang Semua Requirement",
            Dock = DockStyle.Left,
            Width = 224,
            Height = 34,
            AccessibleName = "Cek ulang semua requirement sistem"
        };
        AppTheme.StyleSecondaryButton(btnRecheck);
        topBar.Controls.Add(btnRecheck);

        requirementPanel = new RequirementListPanel(_apiClient)
        {
            Dock = DockStyle.Fill
        };

        var localReqPanel = requirementPanel;
        btnRecheck.Click += async (_, _) => await localReqPanel.LoadRequirementsAsync();

        page.Controls.Add(requirementPanel);
        page.Controls.Add(topBar);

        return page;
    }

    #endregion
}
