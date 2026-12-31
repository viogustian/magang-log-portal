using System.Diagnostics;
using MagangLog.Desktop.Controls;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Forms;

/// <summary>
/// Main desktop dashboard window for monitoring, review, calendar, and settings.
/// Serves as the primary control center for daily intern log compliance.
/// </summary>
public class MainDashboardForm : Form
{
    private readonly BackendApiClient _apiClient;
    private readonly Label _lblTitle;
    private readonly Button _btnSettings;
    private readonly Button _btnAbout;
    private bool _hasCompletedInitialLoad = false;

    public StatusBannerPanel StatusBanner { get; }
    public SplitContainer MainSplitContainer { get; }
    public CalendarPanel CalendarPanel { get; }
    public EvidencePanel EvidencePanel { get; }
    public DraftEditorPanel DraftEditor { get; }
    public FallbackNotePanel FallbackNote { get; }
    public DashboardMode CurrentMode { get; private set; } = DashboardMode.DraftEditor;
    public System.Windows.Forms.Timer PollingTimer { get; }

    public bool OnboardingComplete { get; set; } = false;
    public bool IsLoading { get; private set; } = false;
    public string ConfigFilePath { get; set; } = "config/config.yaml";
    public string PortalUrl { get; set; } = "https://monev.maganghub.kemnaker.go.id/dashboard/riwayat";

    public Action<DayDetailForm>? DayDetailShower { get; set; }
    public Action<AboutForm>? AboutDialogShower { get; set; }
    public Action<SettingsForm>? SettingsDialogShower { get; set; }
    public Func<DialogResult>? FirstRunWizardLauncher { get; set; }
    public Action<string>? NoticeShower { get; set; }
    public Action? AppCloser { get; set; }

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
                $"Gagal membuka browser default: {ex.Message}",
                "Kesalahan Peramban",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    };

    public MainDashboardForm(BackendApiClient? apiClient = null)
    {
        _apiClient = apiClient ?? new BackendApiClient();

        Text = "Magang Log: Local Dashboard";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1024, 720);
        MinimumSize = new Size(800, 600);
        AppTheme.StyleForm(this);
        AppIconHelper.ApplyTo(this);

        // 1. Header Bar (Dock Top)
        var headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = AppTheme.Surface,
            Padding = new Padding(AppTheme.SpaceXl, AppTheme.SpaceMd, AppTheme.SpaceXl, AppTheme.SpaceMd)
        };
        headerPanel.Paint += (_, e) =>
        {
            if (headerPanel.Width > 0 && headerPanel.Height > 0)
            {
                using var pen = new Pen(AppTheme.Border, 1);
                e.Graphics.DrawLine(pen, 0, headerPanel.Height - 1, headerPanel.Width, headerPanel.Height - 1);
            }
        };

        _lblTitle = new Label
        {
            Text = "Magang Log: Local Dashboard",
            Font = AppTheme.Title,
            ForeColor = AppTheme.InkPrimary,
            Dock = DockStyle.Left,
            AutoSize = true,
            Padding = new Padding(AppTheme.SpaceSm, 0, 0, 0),
            TextAlign = ContentAlignment.MiddleLeft
        };

        PictureBox? picLogo = null;
        var appLogo = AppIconHelper.GetAppBitmap(32);
        if (appLogo != null)
        {
            picLogo = new PictureBox
            {
                Image = appLogo,
                SizeMode = PictureBoxSizeMode.Zoom,
                Width = 32,
                Height = 32,
                Dock = DockStyle.Left,
                BackColor = Color.Transparent
            };
            picLogo.Disposed += (_, _) => picLogo.Image?.Dispose();
        }

        var headerBtnFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            BackColor = Color.Transparent,
            WrapContents = false,
            Margin = Padding.Empty
        };

        _btnSettings = new Button
        {
            Text = "Pengaturan",
            Height = 32,
            AutoSize = true,
            Padding = new Padding(AppTheme.SpaceMd, 0, AppTheme.SpaceMd, 0),
            Margin = new Padding(AppTheme.SpaceSm, 0, 0, 0)
        };
        AppTheme.StyleSecondaryButton(_btnSettings);
        _btnSettings.Click += (_, _) => LaunchSettings();

        _btnAbout = new Button
        {
            Text = "Tentang",
            Height = 32,
            AutoSize = true,
            Padding = new Padding(AppTheme.SpaceMd, 0, AppTheme.SpaceMd, 0),
            Margin = new Padding(AppTheme.SpaceSm, 0, 0, 0)
        };
        AppTheme.StyleSecondaryButton(_btnAbout);
        _btnAbout.Click += (_, _) => LaunchAbout();

        headerBtnFlow.Controls.Add(_btnAbout);
        headerBtnFlow.Controls.Add(_btnSettings);

        headerPanel.Controls.Add(_lblTitle);
        if (picLogo != null)
        {
            headerPanel.Controls.Add(picLogo);
        }
        headerPanel.Controls.Add(headerBtnFlow);

        // 2. Compact Status Strip (Dock Top below Header)
        StatusBanner = new StatusBannerPanel();
        StatusBanner.OpenPortalButton.Click += (_, _) => OpenPortal();
        StatusBanner.RunPipelineButton.Click += async (_, _) => await RunPipelineManualAsync();

        // 3. Bottom Monthly Calendar Panel
        CalendarPanel = new CalendarPanel(_apiClient)
        {
            Dock = DockStyle.Bottom,
            BorderStyle = BorderStyle.FixedSingle
        };
        CalendarPanel.Height = Math.Max(252, CalendarPanel.GetPreferredHeight(6));
        CalendarPanel.OnDaySelected += async cell => await ShowDayDetailAsync(cell);
        DayDetailShower = form => form.ShowDialog(this);
        AboutDialogShower = form => form.ShowDialog(this);
        SettingsDialogShower = form => form.ShowDialog(this);
        NoticeShower = message => MessageBox.Show(
            message,
            "Magang Log Portal",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
        AppCloser = Close;

        // 4. Middle Responsive Content (SplitContainer)
        MainSplitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = AppTheme.SpaceSm,
            BackColor = AppTheme.Canvas
        };

        // Left Panel (Panel1: Draft Editor & Quick Notes Fallback)
        DraftEditor = new DraftEditorPanel(_apiClient);
        DraftEditor.OnDraftUpdated += async () => await RefreshStatusAsync();

        FallbackNote = new FallbackNotePanel(_apiClient);
        FallbackNote.OnNoteSubmitted += async () => await RefreshStatusAsync();
        FallbackNote.OnSwitchToEditorRequested += () => SetDashboardMode(DashboardMode.DraftEditor);
        FallbackNote.Visible = false;

        MainSplitContainer.Panel1.Controls.Add(FallbackNote);
        MainSplitContainer.Panel1.Controls.Add(DraftEditor);

        // Right Panel (Panel2: Evidence Feed)
        EvidencePanel = new EvidencePanel();
        MainSplitContainer.Panel2.Controls.Add(EvidencePanel);

        // Adjust initial splitter proportions (~65-70% left, ~30-35% right)
        MainSplitContainer.SplitterDistance = Math.Max(200, (int)(Width * 0.68));

        // Add controls in reverse dock order:
        // Fill first, then Bottom, then Top banners
        Controls.Add(MainSplitContainer);
        Controls.Add(CalendarPanel);
        Controls.Add(StatusBanner);
        Controls.Add(headerPanel);
        MainSplitContainer.BringToFront();

        // 5. Polling Timer (60s)
        PollingTimer = new System.Windows.Forms.Timer
        {
            Interval = 60000
        };
        PollingTimer.Tick += async (_, _) => await RefreshStatusAsync();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        if (!HandleFirstRunOnboardingIfNeeded())
        {
            return;
        }

        PollingTimer.Start();
        _ = RefreshStatusAsync();
    }

    /// <summary>
    /// Runs SetupWizard automatically on first launch when configuration does not exist.
    /// If canceled before saving configuration, notifies the user and closes cleanly.
    /// </summary>
    public bool HandleFirstRunOnboardingIfNeeded()
    {
        if (!IsOnboardingRequired())
        {
            return true;
        }

        var result = FirstRunWizardLauncher != null
            ? FirstRunWizardLauncher()
            : LaunchSetupWizard(refreshOnSuccess: false);

        if (result != DialogResult.OK && IsOnboardingRequired())
        {
            NoticeShower?.Invoke(
                "Konfigurasi awal belum diselesaikan. Aplikasi akan ditutup. " +
                "Jalankan kembali Magang Log Portal untuk menyelesaikan Setup Wizard.");
            AppCloser?.Invoke();
            return false;
        }

        return true;
    }

    /// <summary>
    /// Fetch today's status from backend and refresh status strip.
    /// Safely catches network exceptions and sets strip to offline status.
    /// </summary>
    public async Task RefreshStatusAsync()
    {
        bool showInitialLoading = !_hasCompletedInitialLoad;
        IsLoading = true;
        if (showInitialLoading)
        {
            StatusBanner.SetLoading(true);
            EvidencePanel.SetLoading();
        }
        try
        {
            var statusTask = _apiClient.GetTodayStatusAsync();
            var evidenceTask = _apiClient.GetEvidenceTodayAsync();
            var entryTask = _apiClient.GetTodayEntryAsync();
            var calendarTask = CalendarPanel.LoadMonthAsync(CalendarPanel.CurrentYear, CalendarPanel.CurrentMonth);

            await Task.WhenAll(statusTask, evidenceTask, entryTask, calendarTask);

            var status = await statusTask;
            var evidence = await evidenceTask;
            var entry = await entryTask;

            if (status == null)
            {
                StatusBanner.UpdateOffline();
                EvidencePanel.SetError();
            }
            else
            {
                StatusBanner.UpdateStatus(status);
                EvidencePanel.SetEvidenceItems(evidence);
            }

            DraftEditor.LoadEntry(entry);
            FallbackNote.SetTargetDate(status?.TargetDate);

            var resolvedMode = DashboardModeResolver.ResolveMode(status, entry);
            SetDashboardMode(resolvedMode);
        }
        catch (Exception)
        {
            StatusBanner.UpdateOffline();
            EvidencePanel.SetError();
            DraftEditor.LoadEntry(null);
            SetDashboardMode(DashboardMode.DraftEditor);
        }
        finally
        {
            _hasCompletedInitialLoad = true;
            IsLoading = false;
            if (showInitialLoading && StatusBanner.IsLoading)
            {
                StatusBanner.SetLoading(false);
            }
        }
    }

    /// <summary>
    /// Open DayDetailForm modal for selected calendar date.
    /// </summary>
    public async Task ShowDayDetailAsync(CalendarDayCellModel cell)
    {
        if (string.IsNullOrWhiteSpace(cell.DateString))
        {
            return;
        }

        EntryDetailResponse? entry = null;
        try
        {
            entry = await _apiClient.GetTodayEntryAsync(cell.DateString);
        }
        catch (Exception)
        {
            entry = null;
        }

        using var dialog = new DayDetailForm(cell.DateString, entry, _apiClient);
        DayDetailShower?.Invoke(dialog);
    }

    /// <summary>
    /// Switch active mode between DraftEditor and FallbackNote.
    /// </summary>
    public void SetDashboardMode(DashboardMode mode)
    {
        CurrentMode = mode;
        if (mode == DashboardMode.FallbackNote)
        {
            FallbackNote.Visible = true;
            DraftEditor.Visible = false;
        }
        else
        {
            FallbackNote.Visible = false;
            DraftEditor.Visible = true;
        }
    }

    public bool IsFallbackNoteVisible => CurrentMode == DashboardMode.FallbackNote;
    public bool IsDraftEditorVisible => CurrentMode == DashboardMode.DraftEditor;

    /// <summary>
    /// Trigger manual pipeline execution and refresh today's status.
    /// </summary>
    public async Task RunPipelineManualAsync()
    {
        StatusBanner.SetPipelineRunning(true);
        try
        {
            var result = await _apiClient.DraftEntryAsync();
            if (result == null)
            {
                StatusBanner.UpdateOffline();
            }
            else if (!result.Success)
            {
                var detail = string.IsNullOrWhiteSpace(result.ErrorMessage)
                    ? "Gagal memperbarui draf. Pastikan Antigravity CLI (agy) aktif dan sudah login."
                    : result.ErrorMessage;
                NoticeShower?.Invoke(detail);
            }
        }
        catch (Exception)
        {
            StatusBanner.UpdateOffline();
        }
        finally
        {
            StatusBanner.SetPipelineRunning(false);
            await RefreshStatusAsync();
        }
    }

    /// <summary>
    /// Open Kemnaker Monev portal in default web browser.
    /// </summary>
    public void OpenPortal()
    {
        UrlOpener.Invoke(PortalUrl);
    }

    /// <summary>
    /// Open Settings reconfiguration dialog.
    /// </summary>
    public void LaunchSettings()
    {
        using var settingsForm = new SettingsForm(_apiClient);
        SettingsDialogShower?.Invoke(settingsForm);
        if (settingsForm.DialogResult == DialogResult.OK)
        {
            _ = RefreshStatusAsync();
        }
    }

    /// <summary>
    /// Open About Developer dialog.
    /// </summary>
    public void LaunchAbout()
    {
        using var aboutForm = new AboutForm();
        AboutDialogShower?.Invoke(aboutForm);
    }

    /// <summary>
    /// Check whether onboarding is required based on explicit flag or config file presence.
    /// </summary>
    public bool IsOnboardingRequired()
    {
        if (OnboardingComplete)
        {
            return false;
        }

        if (File.Exists(ConfigFilePath))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Display SetupWizardDialog modally within the context of the main dashboard.
    /// </summary>
    public DialogResult LaunchSetupWizard() => LaunchSetupWizard(refreshOnSuccess: true);

    private DialogResult LaunchSetupWizard(bool refreshOnSuccess)
    {
        using var wizard = new SetupWizardDialog(_apiClient);
        var result = wizard.ShowDialog(this);
        if (result == DialogResult.OK)
        {
            OnboardingComplete = true;
            if (refreshOnSuccess)
            {
                _ = RefreshStatusAsync();
            }
        }
        return result;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            PollingTimer?.Stop();
            PollingTimer?.Dispose();
        }
        base.Dispose(disposing);
    }
}
