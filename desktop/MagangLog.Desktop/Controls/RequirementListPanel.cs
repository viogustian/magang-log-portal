using System.Diagnostics;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Controls;

/// <summary>
/// Panel that renders the system requirements checklist, per-item status pills,
/// inline re-check buttons, and Windows installation/troubleshooting guides.
/// </summary>
public class RequirementListPanel : Panel
{
    private readonly BackendApiClient _apiClient;
    private readonly List<RequirementItem> _items = new();
    private readonly Panel _cardsContainer;
    private readonly Label _lblSummary;

    public bool AllRequirementsSatisfied => _items.Count > 0 && _items.All(i => i.Status == "ok");
    public int UnmetCount => _items.Count(i => i.Status != "ok");
    public IReadOnlyList<RequirementItem> Items => _items;

    public event EventHandler? GateStateChanged;

    public RequirementListPanel(BackendApiClient? apiClient = null)
    {
        _apiClient = apiClient ?? new BackendApiClient();

        Dock = DockStyle.Fill;
        AutoScroll = true;
        Padding = new Padding(0, AppTheme.SpaceXs, 0, 0);
        BackColor = AppTheme.Canvas;

        _lblSummary = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkSecondary,
            Text = "Memeriksa dependensi sistem...",
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        Controls.Add(_lblSummary);

        _cardsContainer = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = AppTheme.Canvas
        };
        Controls.Add(_cardsContainer);
        _cardsContainer.BringToFront();
    }

    /// <summary>
    /// Fetch requirements list from backend and render visual items.
    /// </summary>
    public async Task LoadRequirementsAsync()
    {
        _lblSummary.Text = "Memindai requirement dari sistem...";
        _lblSummary.ForeColor = AppTheme.InkSecondary;
        try
        {
            var results = await _apiClient.GetRequirementsAsync();
            _items.Clear();
            _items.AddRange(results);

            RenderItems();
            NotifyGateState();
        }
        catch (Exception ex)
        {
            _lblSummary.Text = $"Gagal memuat requirement: {ex.Message}";
            _lblSummary.ForeColor = AppTheme.DangerText;
        }
    }

    /// <summary>
    /// Re-evaluates a single requirement by name and updates its visual state.
    /// </summary>
    public async Task RecheckItemAsync(string name)
    {
        Cursor = Cursors.WaitCursor;
        try
        {
            var updated = await _apiClient.RecheckRequirementAsync(name);
            if (updated != null)
            {
                var index = _items.FindIndex(i => i.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (index >= 0)
                {
                    _items[index] = updated;
                }
                else
                {
                    _items.Add(updated);
                }

                RenderItems();
                NotifyGateState();
            }
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void NotifyGateState()
    {
        if (AllRequirementsSatisfied)
        {
            _lblSummary.Text = "Semua requirement sistem telah terpenuhi.";
            _lblSummary.ForeColor = AppTheme.Success.Ink;
        }
        else
        {
            _lblSummary.Text = $"{UnmetCount} requirement belum terpenuhi. Selesaikan panduan di bawah.";
            _lblSummary.ForeColor = AppTheme.DangerText;
        }

        GateStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RenderItems()
    {
        _cardsContainer.Controls.Clear();
        _cardsContainer.SuspendLayout();

        for (int i = _items.Count - 1; i >= 0; i--)
        {
            var item = _items[i];
            var wrapper = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = AppTheme.Canvas,
                Padding = new Padding(0, 0, 0, AppTheme.SpaceSm)
            };
            wrapper.Controls.Add(CreateRequirementCard(item));
            _cardsContainer.Controls.Add(wrapper);
        }

        _cardsContainer.ResumeLayout(true);
    }

    private Control CreateRequirementCard(RequirementItem item)
    {
        var card = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm)
        };
        AppTheme.StyleSurfaceCard(card, subtle: true);

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = AppTheme.SurfaceSubtle,
            Margin = Padding.Empty
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var titleLabel = new Label
        {
            Text = $"{item.Name} ({item.MinVersion})",
            Font = AppTheme.CardTitle,
            ForeColor = AppTheme.InkPrimary,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, 0),
            UseMnemonic = false
        };

        var badgeLabel = new Label
        {
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, 0),
            UseMnemonic = false
        };

        if (item.Status == "ok")
        {
            AppTheme.StyleStatusPill(badgeLabel, AppTheme.Success, $"Terpenuhi (v{item.InstalledVersion ?? "terinstal"})");
        }
        else if (item.Status == "version_mismatch")
        {
            AppTheme.StyleStatusPill(badgeLabel, AppTheme.Warning, $"Versi kurang (v{item.InstalledVersion}, butuh {item.MinVersion})");
        }
        else
        {
            AppTheme.StyleStatusPill(badgeLabel, AppTheme.Danger, $"Belum terinstal (butuh {item.MinVersion})");
        }

        var btnRecheck = new Button
        {
            Text = "Cek Ulang",
            Width = 92,
            Height = 28,
            Anchor = AnchorStyles.Right,
            AccessibleName = $"Cek ulang requirement {item.Name}"
        };
        AppTheme.StyleSecondaryButton(btnRecheck);
        btnRecheck.Click += async (_, _) => await RecheckItemAsync(item.Name);

        header.Controls.Add(titleLabel, 0, 0);
        header.Controls.Add(badgeLabel, 1, 0);
        header.Controls.Add(btnRecheck, 2, 0);
        card.Controls.Add(header);

        if (item.Status != "ok" && item.Guidance != null)
        {
            var guidePanel = CreateGuidePanel(item.Guidance);
            card.Controls.Add(guidePanel);
            guidePanel.BringToFront();
        }

        return card;
    }

    private Control CreateGuidePanel(InstallationGuidance guidance)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceSm, AppTheme.SpaceMd, AppTheme.SpaceSm),
            Margin = new Padding(0, AppTheme.SpaceSm, 0, 0)
        };
        AppTheme.StyleSurfaceCard(panel, subtle: false);

        var flow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            BackColor = AppTheme.Surface,
            Margin = Padding.Empty
        };
        flow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        int row = 0;

        if (!string.IsNullOrEmpty(guidance.DownloadUrl))
        {
            var link = new LinkLabel
            {
                Text = $"Unduh Installer Windows Resmi: {guidance.DownloadUrl}",
                AutoSize = true,
                Dock = DockStyle.Top,
                Font = AppTheme.BodyCompact,
                LinkColor = AppTheme.NavyPrimary,
                ActiveLinkColor = AppTheme.TealAccent,
                Margin = new Padding(0, 2, 0, 6),
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };
            link.LinkClicked += (_, _) =>
            {
                try
                {
                    Process.Start(new ProcessStartInfo(guidance.DownloadUrl) { UseShellExecute = true });
                }
                catch
                {
                    // Fallback if browser launcher fails
                }
            };
            flow.Controls.Add(link, 0, row++);
        }

        if (guidance.InstallSteps.Count > 0)
        {
            var stepsTitle = new Label
            {
                Text = "Langkah Instalasi:",
                Font = AppTheme.CaptionBold,
                ForeColor = AppTheme.InkSecondary,
                AutoSize = true,
                Margin = new Padding(0, 4, 0, 2),
                UseMnemonic = false
            };
            flow.Controls.Add(stepsTitle, 0, row++);

            for (int s = 0; s < guidance.InstallSteps.Count; s++)
            {
                var stepLbl = new Label
                {
                    Text = $"{s + 1}. {guidance.InstallSteps[s]}",
                    Font = AppTheme.Caption,
                    ForeColor = AppTheme.InkPrimary,
                    AutoSize = true,
                    Margin = new Padding(AppTheme.SpaceSm, 1, 0, 1),
                    UseMnemonic = false
                };
                flow.Controls.Add(stepLbl, 0, row++);
            }
        }

        if (!string.IsNullOrEmpty(guidance.VerificationCommand))
        {
            var verifyLbl = new Label
            {
                Text = $"Perintah Verifikasi: {guidance.VerificationCommand} (output: {guidance.ExpectedOutput})",
                Font = AppTheme.Caption,
                ForeColor = AppTheme.InkPrimary,
                AutoSize = true,
                Margin = new Padding(0, 6, 0, 4),
                BackColor = AppTheme.SurfaceSubtle,
                Padding = new Padding(AppTheme.SpaceXs),
                UseMnemonic = false
            };
            flow.Controls.Add(verifyLbl, 0, row++);
        }

        if (guidance.Troubleshooting.Count > 0)
        {
            var tipsTitle = new Label
            {
                Text = "Troubleshooting dan Tips PATH:",
                Font = AppTheme.CaptionBold,
                ForeColor = AppTheme.Warning.Ink,
                AutoSize = true,
                Margin = new Padding(0, 4, 0, 2),
                UseMnemonic = false
            };
            flow.Controls.Add(tipsTitle, 0, row++);

            foreach (var tip in guidance.Troubleshooting)
            {
                var tipLbl = new Label
                {
                    Text = $"- {tip}",
                    Font = AppTheme.Caption,
                    ForeColor = AppTheme.InkSecondary,
                    AutoSize = true,
                    Margin = new Padding(AppTheme.SpaceSm, 1, 0, 1),
                    UseMnemonic = false
                };
                flow.Controls.Add(tipLbl, 0, row++);
            }
        }

        flow.RowCount = Math.Max(1, row);
        panel.Controls.Add(flow);
        return panel;
    }
}
