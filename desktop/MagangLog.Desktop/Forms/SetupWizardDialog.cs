using MagangLog.Desktop.Controls;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Forms;

/// <summary>
/// Modal 6-step guided onboarding dialog for Antigravity CLI (agy) readiness, system requirements,
/// project folders, WorkProfile detection, Git intensity, review mode, and configuration summary.
/// </summary>
public class SetupWizardDialog : Form
{
    private readonly BackendApiClient _apiClient;
    private readonly StepIndicatorPanel _indicator;
    private readonly Panel _contentContainer;
    private readonly Panel[] _stepPanels;
    private readonly AgyCliStatusCard _agyCard;
    private readonly RequirementListPanel _requirementPanel;
    private readonly FolderListPanel _folderPanel;
    private readonly JobRolePanel _rolePanel;
    private readonly GitFrequencyPanel _frequencyPanel;
    private readonly SubmissionModePanel _submissionModePanel;
    private readonly SummaryPanel _summaryPanel;
    private readonly Button _btnCancel;
    private readonly Button _btnBack;
    private readonly Button _btnNext;
    private readonly Label _lblStatus;

    private int _currentStep = 0;
    private int? _returnStep = null;

    public int StepCount => 6;
    public int CurrentStep => _currentStep;
    public WizardProgressState State { get; private set; } = new();

    public Button CancelActionButton => _btnCancel;
    public Button BackButton => _btnBack;
    public Button NextButton => _btnNext;
    public Label StatusLabel => _lblStatus;
    public StepIndicatorPanel StepIndicator => _indicator;
    public AgyCliStatusCard AgyCard => _agyCard;
    public RequirementListPanel RequirementPanel => _requirementPanel;
    public FolderListPanel FolderPanel => _folderPanel;
    public JobRolePanel RolePanel => _rolePanel;
    public GitFrequencyPanel FrequencyPanel => _frequencyPanel;
    public SubmissionModePanel SubmissionModePanel => _submissionModePanel;
    public SummaryPanel SummaryPanel => _summaryPanel;
    public IReadOnlyList<Panel> StepPanels => _stepPanels;

    public SetupWizardDialog(BackendApiClient? apiClient = null)
    {
        _apiClient = apiClient ?? new BackendApiClient();

        AppTheme.StyleForm(this);
        Text = "Setup Wizard: Magang Log";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;

        // Top: Step Indicator Panel
        _indicator = new StepIndicatorPanel();

        var frameOverhead = Width - ClientSize.Width;
        var minClientWidth = Math.Max(760, _indicator.GetRequiredMinimumWidth() + 16);
        var defaultClientWidth = Math.Max(840, minClientWidth + 24);
        var dpiScale = Math.Max(1f, DeviceDpi / 96f);

        MinimumSize = new Size(
            minClientWidth + Math.Max(16, frameOverhead),
            (int)Math.Ceiling(600 * dpiScale));
        Size = new Size(
            defaultClientWidth + Math.Max(16, frameOverhead),
            (int)Math.Ceiling(680 * dpiScale));
        AppIconHelper.ApplyTo(this);

        Controls.Add(_indicator);

        // Bottom: Navigation Panel
        var navTextHeight = TextRenderer.MeasureText("Aj", AppTheme.CardTitle).Height;
        var navPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = Math.Max(64, navTextHeight + 42),
            BackColor = AppTheme.SurfaceSubtle,
            Padding = new Padding(AppTheme.SpaceLg, AppTheme.SpaceMd, AppTheme.SpaceLg, AppTheme.SpaceMd)
        };
        navPanel.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.Border);
            e.Graphics.DrawLine(pen, 0, 0, navPanel.Width, 0);
        };

        _lblStatus = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            Padding = new Padding(0, 0, AppTheme.SpaceMd, 0),
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = AppTheme.InkSecondary,
            Font = AppTheme.BodyCompact,
            UseMnemonic = false
        };

        _btnNext = new Button
        {
            Text = "Lanjut",
            Dock = DockStyle.Right,
            Width = 112,
            Height = 36,
            AccessibleName = "Lanjut ke langkah berikutnya"
        };
        AppTheme.StylePrimaryButton(_btnNext);
        _btnNext.Click += async (_, _) => await HandleNextClickAsync();

        _btnBack = new Button
        {
            Text = "Kembali",
            Dock = DockStyle.Right,
            Width = 98,
            Height = 36,
            Enabled = false,
            AccessibleName = "Kembali ke langkah sebelumnya"
        };
        AppTheme.StyleSecondaryButton(_btnBack);
        _btnBack.Click += (_, _) => NavigateBack();

        _btnCancel = new Button
        {
            Text = "Batal",
            Dock = DockStyle.Right,
            Width = 84,
            Height = 36,
            DialogResult = DialogResult.Cancel,
            AccessibleName = "Batal dan tutup setup wizard"
        };
        AppTheme.StyleSecondaryButton(_btnCancel);

        var spacer1 = new Panel { Dock = DockStyle.Right, Width = AppTheme.SpaceSm, BackColor = AppTheme.SurfaceSubtle };
        var spacer2 = new Panel { Dock = DockStyle.Right, Width = AppTheme.SpaceSm, BackColor = AppTheme.SurfaceSubtle };

        navPanel.Controls.Add(_btnCancel);
        navPanel.Controls.Add(spacer2);
        navPanel.Controls.Add(_btnBack);
        navPanel.Controls.Add(spacer1);
        navPanel.Controls.Add(_btnNext);
        navPanel.Controls.Add(_lblStatus);
        _lblStatus.BringToFront();
        Controls.Add(navPanel);

        AcceptButton = _btnNext;
        CancelButton = _btnCancel;

        // Center: Content Container managing 6 step panels
        _contentContainer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(AppTheme.SpaceXl, AppTheme.SpaceLg, AppTheme.SpaceXl, AppTheme.SpaceLg)
        };

        _stepPanels = new Panel[StepCount];
        for (int i = 0; i < StepCount; i++)
        {
            var pnl = CreateStepPanel(i);
            _stepPanels[i] = pnl;
            _contentContainer.Controls.Add(pnl);
        }

        // Step 0: Antigravity CLI status card + System requirements checklist
        _agyCard = new AgyCliStatusCard(_apiClient);
        _agyCard.Dock = DockStyle.Top;
        _agyCard.GateStateChanged += (_, _) => EvaluateGateState();

        _requirementPanel = new RequirementListPanel(_apiClient);
        _requirementPanel.Dock = DockStyle.Fill;
        _requirementPanel.GateStateChanged += (_, _) => EvaluateGateState();

        _stepPanels[0].Controls.Add(_agyCard);
        _agyCard.BringToFront();
        _stepPanels[0].Controls.Add(_requirementPanel);
        _requirementPanel.BringToFront();

        // Step 1: FolderListPanel
        _folderPanel = new FolderListPanel(_apiClient);
        _folderPanel.GateStateChanged += (_, _) => EvaluateGateState();
        _stepPanels[1].Controls.Add(_folderPanel);
        _folderPanel.BringToFront();

        // Step 2: JobRolePanel (no API key dependency)
        _rolePanel = new JobRolePanel(_apiClient);
        _rolePanel.GateStateChanged += (_, _) => EvaluateGateState();
        _stepPanels[2].Controls.Add(_rolePanel);
        _rolePanel.BringToFront();

        // Step 3: GitFrequencyPanel
        _frequencyPanel = new GitFrequencyPanel();
        _frequencyPanel.SourcesChanged += (_, _) => EvaluateGateState();
        _stepPanels[3].Controls.Add(_frequencyPanel);
        _frequencyPanel.BringToFront();

        // Step 4: SubmissionModePanel
        _submissionModePanel = new SubmissionModePanel(_apiClient);
        _submissionModePanel.ModeChanged += (_, _) => EvaluateGateState();
        _stepPanels[4].Controls.Add(_submissionModePanel);
        _submissionModePanel.BringToFront();

        // Step 5: SummaryPanel
        _summaryPanel = new SummaryPanel();
        _summaryPanel.EditSectionRequested += (_, targetStep) => HandleEditSection(targetStep);
        _stepPanels[5].Controls.Add(_summaryPanel);
        _summaryPanel.BringToFront();

        Controls.Add(_contentContainer);
        _contentContainer.BringToFront();

        GoToStep(0);
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await LoadProgressAsync();
        _ = _rolePanel.LoadPresetsAsync();
        if (_currentStep == 0)
        {
            await _agyCard.LoadStatusAndModelsAsync();
            await _requirementPanel.LoadRequirementsAsync();
        }
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);

        if (DialogResult != DialogResult.OK)
        {
            try
            {
                State.CurrentStep = _currentStep;
                State.AgyModel = _agyCard.SelectedModel;
                State.AgyReady = _agyCard.IsReady;
                await _apiClient.SaveWizardProgressAsync(State);
            }
            catch
            {
                // Suppress background errors during closing
            }
        }
    }

    /// <summary>
    /// Loads saved wizard progress from the backend and resumes at the appropriate step.
    /// </summary>
    public async Task LoadProgressAsync()
    {
        try
        {
            var saved = await _apiClient.GetWizardProgressAsync();
            if (saved != null && (saved.CurrentStep > 0 || saved.CompletedSteps.Count > 0 || saved.StepData.Count > 0))
            {
                ApplyProgressState(saved);
            }
        }
        catch
        {
            // Fallback to initial step if backend is unreachable
        }
    }

    /// <summary>
    /// Applies progress state and activates the corresponding step panel.
    /// </summary>
    public void ApplyProgressState(WizardProgressState state)
    {
        State = state;
        _agyCard.SelectedModel = state.AgyModel ?? string.Empty;

        if (state.ProjectFolders != null && state.ProjectFolders.Count > 0)
        {
            _ = _folderPanel.LoadFoldersAsync(state.ProjectFolders);
        }

        if (!string.IsNullOrEmpty(state.ProfileName) || (state.Keywords != null && state.Keywords.Count > 0))
        {
            _rolePanel.Description = state.RoleDescription;
            _rolePanel.KeywordPanel.SetProfile(state.ProfileName, state.Keywords ?? new List<string>());
        }

        if (state.Sources != null)
        {
            _frequencyPanel.SetConfig(state.Sources);
        }

        if (!string.IsNullOrEmpty(state.ReviewMode))
        {
            _submissionModePanel.SetMode(state.ReviewMode, state.FullAccessConfirmed);
        }

        var stepToActivate = Math.Clamp(state.CurrentStep, 0, StepCount - 1);
        GoToStep(stepToActivate);
    }

    private void HandleEditSection(int targetStep)
    {
        _returnStep = 5;
        GoToStep(targetStep);
    }

    /// <summary>
    /// Switch active panel and update navigation buttons and step indicator.
    /// </summary>
    public void GoToStep(int stepIndex)
    {
        _currentStep = Math.Clamp(stepIndex, 0, StepCount - 1);

        for (int i = 0; i < _stepPanels.Length; i++)
        {
            _stepPanels[i].Visible = (i == _currentStep);
        }

        _btnBack.Enabled = (_currentStep > 0);
        _btnNext.Text = (_currentStep == StepCount - 1) ? "Selesai" : "Lanjut";
        _btnNext.AccessibleName = (_currentStep == StepCount - 1)
            ? "Simpan konfigurasi dan selesaikan setup"
            : "Lanjut ke langkah berikutnya";

        _indicator.UpdateStep(_currentStep, State.CompletedSteps);

        if (_currentStep == 4)
        {
            _ = _submissionModePanel.RefreshAuthStatusAsync();
        }
        else if (_currentStep == 5)
        {
            _summaryPanel.RefreshSummary(State);
        }

        EvaluateGateState();
    }

    /// <summary>
    /// Evaluates step-specific gates (e.g. Antigravity CLI + Requirement gate on step 0, Folder gate on step 1).
    /// </summary>
    public void EvaluateGateState()
    {
        if (_currentStep == 0)
        {
            var agyReady = _agyCard != null && _agyCard.IsReady;
            var reqsSatisfied = _requirementPanel != null && _requirementPanel.AllRequirementsSatisfied;

            if (agyReady && reqsSatisfied)
            {
                _btnNext.Enabled = true;
                _lblStatus.Text = "Antigravity CLI (agy) dan semua requirement sistem siap.";
                _lblStatus.ForeColor = AppTheme.Success.Ink;
            }
            else if (!agyReady && !reqsSatisfied)
            {
                _btnNext.Enabled = false;
                var count = _requirementPanel?.UnmetCount ?? 0;
                _lblStatus.Text = $"Antigravity CLI (agy) belum siap dan {count} requirement belum terpenuhi.";
                _lblStatus.ForeColor = AppTheme.DangerText;
            }
            else if (!agyReady)
            {
                _btnNext.Enabled = false;
                _lblStatus.Text = "Antigravity CLI (agy) harus terpasang dan sudah login untuk melanjutkan.";
                _lblStatus.ForeColor = AppTheme.DangerText;
            }
            else
            {
                _btnNext.Enabled = false;
                var count = _requirementPanel?.UnmetCount ?? 0;
                _lblStatus.Text = $"{count} requirement belum terpenuhi. Lihat panduan di bawah.";
                _lblStatus.ForeColor = AppTheme.DangerText;
            }
        }
        else if (_currentStep == 1)
        {
            if (_folderPanel == null || _folderPanel.HasValidFolders)
            {
                _btnNext.Enabled = true;
                var count = _folderPanel?.ValidFolderCount ?? 0;
                _lblStatus.Text = $"{count} folder proyek valid terdaftar.";
                _lblStatus.ForeColor = AppTheme.Success.Ink;
            }
            else
            {
                _btnNext.Enabled = false;
                _lblStatus.Text = "Pilih minimal satu folder proyek yang valid untuk melanjutkan.";
                _lblStatus.ForeColor = AppTheme.DangerText;
            }
        }
        else if (_currentStep == 2)
        {
            if (_rolePanel == null || _rolePanel.HasValidProfile)
            {
                _btnNext.Enabled = true;
                var count = _rolePanel?.KeywordPanel.Keywords.Count ?? 0;
                _lblStatus.Text = $"Profil '{_rolePanel?.KeywordPanel.ProfileName}' siap ({count} kata kunci).";
                _lblStatus.ForeColor = AppTheme.Success.Ink;
            }
            else
            {
                _btnNext.Enabled = false;
                _lblStatus.Text = "Masukkan nama profil dan minimal satu kata kunci aplikasi untuk melanjutkan.";
                _lblStatus.ForeColor = AppTheme.DangerText;
            }
        }
        else if (_currentStep == 3)
        {
            if (_frequencyPanel == null || _frequencyPanel.HasActiveSources)
            {
                _btnNext.Enabled = true;
                _lblStatus.Text = "Pilihan frekuensi Git dan persetujuan privasi siap.";
                _lblStatus.ForeColor = AppTheme.Success.Ink;
            }
            else
            {
                _btnNext.Enabled = false;
                _lblStatus.Text = "Aktifkan minimal satu sumber bukti (Git, Aplikasi, atau Browser) untuk melanjutkan.";
                _lblStatus.ForeColor = AppTheme.DangerText;
            }
        }
        else if (_currentStep == 4)
        {
            if (_submissionModePanel == null || _submissionModePanel.IsGateSatisfied)
            {
                _btnNext.Enabled = true;
                var modeName = _submissionModePanel?.ReviewMode switch
                {
                    "auto" => "Full Access (Otomatis)",
                    "notify" => "Notifikasi Saja",
                    _ => "Review Dulu"
                };
                _lblStatus.Text = $"Mode pengiriman '{modeName}' siap.";
                _lblStatus.ForeColor = AppTheme.Success.Ink;
            }
            else
            {
                _btnNext.Enabled = false;
                _lblStatus.Text = "Centang konfirmasi persetujuan keamanan Full Access untuk melanjutkan.";
                _lblStatus.ForeColor = AppTheme.DangerText;
            }
        }
        else if (_currentStep == 5)
        {
            _btnNext.Enabled = true;
            _lblStatus.Text = "Semua konfigurasi siap disimpan. Klik Selesai untuk mulai menggunakan Magang Log.";
            _lblStatus.ForeColor = AppTheme.Success.Ink;
        }
        else
        {
            _btnNext.Enabled = true;
            _lblStatus.Text = string.Empty;
        }
    }

    /// <summary>
    /// Move backward to the previous step.
    /// </summary>
    public void NavigateBack()
    {
        if (_currentStep > 0)
        {
            GoToStep(_currentStep - 1);
        }
    }

    /// <summary>
    /// Advance to the next step, mark previous completed, and save state.
    /// </summary>
    public async Task HandleNextClickAsync()
    {
        if (_currentStep == 0)
        {
            State.AgyModel = _agyCard.SelectedModel;
            State.AgyReady = _agyCard.IsReady;
            State.SetStepData("agy_model", State.AgyModel);
            State.SetStepData("agy_ready", State.AgyReady);
        }
        else if (_currentStep == 1)
        {
            State.ProjectFolders = _folderPanel.GetValidFolderPaths();
            State.SetStepData("project_folders", State.ProjectFolders);
        }
        else if (_currentStep == 2)
        {
            State.RoleDescription = _rolePanel.Description;
            State.ProfileName = _rolePanel.KeywordPanel.ProfileName;
            State.Keywords = _rolePanel.KeywordPanel.Keywords.ToList();
            State.SetStepData("role_description", State.RoleDescription);
            State.SetStepData("profile_name", State.ProfileName);
            State.SetStepData("keywords", State.Keywords);
        }
        else if (_currentStep == 3)
        {
            State.Sources = _frequencyPanel.GetConfig();
            State.SetStepData("sources", State.Sources);
        }
        else if (_currentStep == 4)
        {
            State.ReviewMode = _submissionModePanel.ReviewMode;
            State.FullAccessConfirmed = _submissionModePanel.FullAccessConfirmed;
            State.SetStepData("review_mode", State.ReviewMode);
            State.SetStepData("full_access_confirmed", State.FullAccessConfirmed);
        }

        if (_returnStep.HasValue)
        {
            var dest = _returnStep.Value;
            _returnStep = null;
            GoToStep(dest);
            return;
        }

        if (_currentStep >= StepCount - 1)
        {
            _btnNext.Enabled = false;
            _btnNext.Text = "Menyimpan...";
            try
            {
                var appConfigs = new List<ApplicationConfig>();
                if (State.Keywords != null && State.Keywords.Count > 0)
                {
                    appConfigs.Add(new ApplicationConfig
                    {
                        Name = string.IsNullOrWhiteSpace(State.ProfileName) ? "General" : State.ProfileName,
                        ProcessNames = State.Keywords.Where(k => k.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)).ToList(),
                        FileExtensions = new List<string>()
                    });
                }

                var workProfile = new WorkProfile
                {
                    ProfileName = string.IsNullOrWhiteSpace(State.ProfileName) ? "General Intern" : State.ProfileName,
                    NaturalDescription = State.RoleDescription,
                    Applications = appConfigs,
                    WatchFolders = State.ProjectFolders ?? new List<string>(),
                    BrowserDomains = new List<string> { "github.com", "gitlab.com", "stackoverflow.com" }
                };

                var saveReq = new SaveConfigRequest
                {
                    Timezone = "Asia/Jakarta",
                    Workdays = new List<string> { "mon", "tue", "wed", "thu", "fri" },
                    Review = new ReviewSettingsDto
                    {
                        Mode = State.ReviewMode,
                        AutoIfConfident = false
                    },
                    Sources = new SourcesSettingsDto
                    {
                        Git = new GitSourceSettingsDto
                        {
                            Enabled = State.Sources?.GitEnabled ?? true,
                            Repositories = State.ProjectFolders ?? new List<string>()
                        },
                        App = new AppSourceSettingsDto
                        {
                            Enabled = State.Sources?.AppEnabled ?? true,
                            WorkProfile = workProfile
                        },
                        Browser = new BrowserSourceSettingsDto
                        {
                            Enabled = State.Sources?.BrowserEnabled ?? false,
                            AllowDomains = new List<string> { "github.com", "gitlab.com", "stackoverflow.com" }
                        }
                    },
                    WorkProfile = workProfile,
                    Llm = new LlmSettingsDto
                    {
                        Provider = "agy",
                        Model = State.AgyModel ?? string.Empty,
                        TimeoutSeconds = 120,
                        ApiKey = null
                    }
                };

                await _apiClient.SaveConfigAsync(saveReq);

                State.MarkStepCompleted(_currentStep);
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
            catch (Exception ex)
            {
                _btnNext.Enabled = true;
                _btnNext.Text = "Selesai";
                _lblStatus.Text = $"Gagal menyimpan konfigurasi: {ex.Message}";
                _lblStatus.ForeColor = AppTheme.DangerText;
                return;
            }
        }

        State.MarkStepCompleted(_currentStep);
        var nextStep = _currentStep + 1;
        State.CurrentStep = nextStep;

        GoToStep(nextStep);

        try
        {
            await _apiClient.SaveWizardProgressAsync(State);
        }
        catch (Exception ex)
        {
            _lblStatus.Text = $"Peringatan simpan progres: {ex.Message}";
            _lblStatus.ForeColor = AppTheme.Warning.Ink;
        }
    }

    private Panel CreateStepPanel(int stepIndex)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Canvas,
            Visible = false
        };

        var titles = new[]
        {
            "Langkah 1: Antigravity CLI (agy) dan Requirement Sistem",
            "Langkah 2: Folder Proyek",
            "Langkah 3: Pekerjaan dan Kata Kunci Aplikasi",
            "Langkah 4: Seberapa Sering Pakai Git",
            "Langkah 5: Mode Pengiriman Log",
            "Langkah 6: Ringkasan dan Konfirmasi"
        };

        var subtitles = new[]
        {
            "Pastikan Antigravity CLI (agy) sudah terpasang, login, dan dependensi runtime terpenuhi.",
            "Pilih satu atau beberapa direktori proyek untuk pemantauan aktivitas.",
            "Ceritakan peran harian Anda atau gunakan kata kunci deteksi aplikasi desktop.",
            "Tentukan intensitas penggunaan Git untuk mengatur bobot sumber data bukti.",
            "Pilih mode persetujuan dan pengiriman draf logbook ke portal Monev Kemnaker.",
            "Tinjau kembali seluruh pilihan konfigurasi sebelum menyelesaikan penyiapan."
        };

        var headerHeight = Math.Max(
            32,
            TextRenderer.MeasureText(
                titles[stepIndex],
                AppTheme.Title,
                new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Height + 6);

        var header = new Label
        {
            Text = titles[stepIndex],
            Font = AppTheme.Title,
            ForeColor = AppTheme.InkPrimary,
            Dock = DockStyle.Top,
            Height = headerHeight,
            UseMnemonic = false
        };

        var subHeight = Math.Max(
            26,
            TextRenderer.MeasureText(
                subtitles[stepIndex],
                AppTheme.Body,
                new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Height + 8);

        var subHeader = new Label
        {
            Text = subtitles[stepIndex],
            Font = AppTheme.Body,
            ForeColor = AppTheme.InkSecondary,
            Dock = DockStyle.Top,
            Height = subHeight,
            Padding = new Padding(0, 0, 0, AppTheme.SpaceXs),
            UseMnemonic = false
        };

        panel.Controls.Add(subHeader);
        panel.Controls.Add(header);
        return panel;
    }
}
