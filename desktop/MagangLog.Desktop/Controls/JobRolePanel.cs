using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Controls;

/// <summary>
/// Panel for Step 3 of the onboarding wizard allowing interns to describe their role,
/// predict application detection keywords via Antigravity CLI (agy), select offline presets,
/// and review keywords.
/// </summary>
public class JobRolePanel : Panel
{
    private readonly BackendApiClient _apiClient;
    private readonly List<WorkProfile> _presets = new();

    private readonly TextBox _txtDescription;
    private readonly Button _btnPredict;
    private readonly ComboBox _cboPresets;
    private readonly Panel _pnlBanner;
    private readonly Label _lblBanner;
    private readonly KeywordListPanel _keywordPanel;
    private bool _isErrorBanner = false;

    public KeywordListPanel KeywordPanel => _keywordPanel;
    public Button PredictButton => _btnPredict;

    public string Description
    {
        get => _txtDescription.Text.Trim();
        set => _txtDescription.Text = value ?? string.Empty;
    }

    public bool HasValidProfile =>
        !string.IsNullOrWhiteSpace(_keywordPanel.ProfileName) && _keywordPanel.Keywords.Count > 0;

    public bool IsWarningBannerVisible => _pnlBanner.Visible && _isErrorBanner;
    public bool IsBannerVisible => _pnlBanner.Visible;
    public string WarningBannerText => _lblBanner.Text;
    public int PresetCount => _presets.Count;

    public event EventHandler? GateStateChanged;

    public JobRolePanel(BackendApiClient? apiClient = null)
    {
        _apiClient = apiClient ?? new BackendApiClient();

        Dock = DockStyle.Fill;
        BackColor = AppTheme.Canvas;
        Padding = new Padding(0, AppTheme.SpaceXs, 0, 0);

        // --- Top Prompt Section ---
        var promptPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 122,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, 0, 0, AppTheme.SpaceSm)
        };

        var lblPrompt = new Label
        {
            Text = "Kamu bekerja sebagai apa? Ceritakan singkat kegiatan harianmu:",
            Dock = DockStyle.Top,
            Height = 24,
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            UseMnemonic = false
        };

        _txtDescription = new TextBox
        {
            Dock = DockStyle.Top,
            Multiline = true,
            AcceptsReturn = true,
            Height = 56,
            ScrollBars = ScrollBars.Vertical,
            Font = AppTheme.Body,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.InkPrimary,
            PlaceholderText = "Contoh: Saya mengerjakan frontend web dengan React dan VS Code, membuat desain di Figma, dan push commit ke Git...",
            AccessibleName = "Deskripsi kegiatan kerja harian"
        };
        _txtDescription.TextChanged += (_, _) => GateStateChanged?.Invoke(this, EventArgs.Empty);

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

        _btnPredict = new Button
        {
            Text = "Prediksi Kata Kunci (agy)",
            Width = 186,
            Height = 32,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, 0),
            AccessibleName = "Prediksi kata kunci menggunakan Antigravity CLI"
        };
        AppTheme.StylePrimaryButton(_btnPredict);
        _btnPredict.Click += async (_, _) => await PredictKeywordsAsync();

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

        _cboPresets = new ComboBox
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
        _cboPresets.Items.Add("Pilih Preset Standar...");
        _cboPresets.SelectedIndex = 0;
        _cboPresets.SelectedIndexChanged += (_, _) => HandlePresetSelectionChanged();

        actionRow.Controls.Add(_btnPredict, 0, 0);
        actionRow.Controls.Add(lblOr, 1, 0);
        actionRow.Controls.Add(_cboPresets, 2, 0);

        promptPanel.Controls.Add(actionRow);
        promptPanel.Controls.Add(_txtDescription);
        promptPanel.Controls.Add(lblPrompt);

        // --- Status / Warning Banner ---
        _pnlBanner = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(0, 34),
            Visible = false,
            BackColor = AppTheme.Danger.Background,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };

        _lblBanner = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.Danger.Ink,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        _pnlBanner.Controls.Add(_lblBanner);

        // --- Information Label ---
        var infoPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 28,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, AppTheme.SpaceXs)
        };

        var lblInfo = new Label
        {
            Text = "Kata kunci ini dicocokkan dengan proses Windows aktif dan judul jendela aplikasi untuk menangkap bukti kegiatan.",
            Dock = DockStyle.Fill,
            Font = AppTheme.Caption,
            ForeColor = AppTheme.InkMuted,
            AutoEllipsis = true,
            UseMnemonic = false
        };
        infoPanel.Controls.Add(lblInfo);

        // --- Center: Keyword Management Panel ---
        _keywordPanel = new KeywordListPanel
        {
            Dock = DockStyle.Fill
        };
        _keywordPanel.KeywordsChanged += (_, _) => GateStateChanged?.Invoke(this, EventArgs.Empty);

        Controls.Add(_keywordPanel);
        Controls.Add(infoPanel);
        Controls.Add(_pnlBanner);
        Controls.Add(promptPanel);
    }

    /// <summary>
    /// Calls the backend Antigravity CLI prediction service or handles errors gracefully by falling back to manual entry.
    /// </summary>
    public async Task PredictKeywordsAsync()
    {
        var desc = Description;
        if (string.IsNullOrWhiteSpace(desc))
        {
            ShowBanner("Silakan tuliskan deskripsi kegiatan harian Anda terlebih dahulu.", AppTheme.Danger, isError: true);
            return;
        }

        _btnPredict.Enabled = false;
        var originalText = _btnPredict.Text;
        _btnPredict.Text = "Memprediksi...";

        try
        {
            var result = await _apiClient.PredictProfileAsync(desc);
            if (result != null && result.Profile != null)
            {
                var keywords = result.Profile.ExtractKeywords();
                _keywordPanel.SetProfile(result.Profile.ProfileName, keywords);

                if (string.Equals(result.Source, "agy", StringComparison.OrdinalIgnoreCase))
                {
                    ShowBanner("Kata kunci berhasil diprediksi oleh Antigravity CLI (agy).", AppTheme.Success, isError: false);
                }
                else if (string.Equals(result.Source, "preset_fallback", StringComparison.OrdinalIgnoreCase))
                {
                    ShowBanner("Mode offline: kata kunci diisi dari preset terdekat.", AppTheme.Warning, isError: false);
                }
                else
                {
                    ShowBanner($"Kata kunci dimuat dari sumber '{result.Source}'.", AppTheme.Info, isError: false);
                }
            }
            else
            {
                ShowBanner("Gagal melakukan prediksi (offline atau server tidak merespons). Anda dapat memilih preset atau menambah kata kunci manual.", AppTheme.Danger, isError: true);
            }
        }
        catch (Exception ex)
        {
            ShowBanner($"Gagal menghubungi layanan prediksi: {ex.Message}. Silakan gunakan preset atau input manual.", AppTheme.Danger, isError: true);
        }
        finally
        {
            _btnPredict.Enabled = true;
            _btnPredict.Text = originalText;
            GateStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Loads standard presets from the backend to populate the dropdown.
    /// </summary>
    public async Task LoadPresetsAsync()
    {
        try
        {
            var presets = await _apiClient.GetPresetsAsync();
            _presets.Clear();
            _cboPresets.Items.Clear();
            _cboPresets.Items.Add("Pilih Preset Standar...");

            if (presets != null && presets.Count > 0)
            {
                _presets.AddRange(presets);
                foreach (var p in presets)
                {
                    _cboPresets.Items.Add(p.ProfileName);
                }
            }
            _cboPresets.SelectedIndex = 0;
        }
        catch
        {
            // Silently ignore if offline
        }
    }

    /// <summary>
    /// Selects a preset by profile name and populates the keyword panel.
    /// </summary>
    public void SelectPresetByName(string profileName)
    {
        var found = _presets.FirstOrDefault(p =>
            string.Equals(p.ProfileName, profileName, StringComparison.OrdinalIgnoreCase));

        if (found != null)
        {
            _keywordPanel.SetProfile(found.ProfileName, found.ExtractKeywords());
            if (string.IsNullOrWhiteSpace(_txtDescription.Text))
            {
                _txtDescription.Text = found.NaturalDescription;
            }
            HideBanner();
            GateStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void HandlePresetSelectionChanged()
    {
        if (_cboPresets.SelectedIndex > 0 && _cboPresets.SelectedIndex - 1 < _presets.Count)
        {
            var selectedPreset = _presets[_cboPresets.SelectedIndex - 1];
            SelectPresetByName(selectedPreset.ProfileName);
        }
    }

    private void ShowBanner(string message, StatusColorPair palette, bool isError)
    {
        _isErrorBanner = isError;
        _lblBanner.Text = message;
        _pnlBanner.BackColor = palette.Background;
        _lblBanner.ForeColor = palette.Ink;
        _pnlBanner.Visible = true;
    }

    private void HideBanner()
    {
        _isErrorBanner = false;
        _pnlBanner.Visible = false;
        _lblBanner.Text = string.Empty;
    }
}
