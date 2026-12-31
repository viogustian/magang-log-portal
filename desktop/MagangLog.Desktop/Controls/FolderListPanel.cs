using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Controls;

/// <summary>
/// Panel that manages project work directories selection, backend path validation,
/// Git repository badge detection, and item removal.
/// </summary>
public class FolderListPanel : Panel
{
    private readonly BackendApiClient _apiClient;
    private readonly List<FolderValidationResult> _folders = new();
    private readonly Panel _listContainer;
    private readonly TextBox _txtManualPath;
    private readonly Button _btnAddManual;
    private readonly Label _lblSummary;

    public IReadOnlyList<FolderValidationResult> Folders => _folders;
    public bool HasValidFolders => _folders.Any(f => f.IsValid);
    public int ValidFolderCount => _folders.Count(f => f.IsValid);

    public event EventHandler? GateStateChanged;

    public FolderListPanel(BackendApiClient? apiClient = null)
    {
        _apiClient = apiClient ?? new BackendApiClient();

        Dock = DockStyle.Fill;
        Padding = new Padding(0, AppTheme.SpaceXs, 0, 0);
        BackColor = AppTheme.Canvas;

        var topBar = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = AppTheme.Canvas,
            Margin = Padding.Empty,
            Padding = new Padding(0, 0, 0, AppTheme.SpaceSm)
        };
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var btnBrowse = new Button
        {
            Text = "Tambah Folder",
            Width = 132,
            Height = 34,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, 0),
            AccessibleName = "Pilih folder proyek"
        };
        AppTheme.StylePrimaryButton(btnBrowse);
        btnBrowse.Click += async (_, _) => await HandleBrowseClickAsync();

        _txtManualPath = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = AppTheme.Body,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.InkPrimary,
            Margin = new Padding(0, 4, AppTheme.SpaceSm, 4),
            PlaceholderText = "Atau masukkan / tempel path folder lengkap di sini...",
            AccessibleName = "Path folder proyek manual"
        };

        _btnAddManual = new Button
        {
            Text = "Tambah",
            Width = 84,
            Height = 34,
            Margin = Padding.Empty,
            AccessibleName = "Tambahkan path folder manual"
        };
        AppTheme.StyleSecondaryButton(_btnAddManual);
        _btnAddManual.Click += async (_, _) => await AddManualPathAsync();

        _txtManualPath.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await AddManualPathAsync();
            }
        };

        topBar.Controls.Add(btnBrowse, 0, 0);
        topBar.Controls.Add(_txtManualPath, 1, 0);
        topBar.Controls.Add(_btnAddManual, 2, 0);
        Controls.Add(topBar);

        _lblSummary = new Label
        {
            Dock = DockStyle.Top,
            Height = 26,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkSecondary,
            Text = "Pilih minimal satu folder proyek lokal untuk dipantau.",
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        Controls.Add(_lblSummary);

        _listContainer = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, AppTheme.SpaceXs, 0, 0)
        };
        Controls.Add(_listContainer);
        _listContainer.BringToFront();
    }

    private async Task AddManualPathAsync()
    {
        var path = _txtManualPath.Text.Trim();
        if (!string.IsNullOrEmpty(path))
        {
            await AddFolderAsync(path);
            _txtManualPath.Text = string.Empty;
        }
    }

    private async Task HandleBrowseClickAsync()
    {
        using var dlg = new FolderBrowserDialog
        {
            Description = "Pilih folder proyek kerja Anda",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false
        };

        if (dlg.ShowDialog(FindForm()) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
        {
            await AddFolderAsync(dlg.SelectedPath);
        }
    }

    /// <summary>
    /// Validates and adds a folder path into the active list.
    /// </summary>
    public async Task AddFolderAsync(string folderPath)
    {
        var cleanPath = folderPath.Trim();
        if (string.IsNullOrWhiteSpace(cleanPath))
        {
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            var results = await _apiClient.ValidateFoldersAsync(new[] { cleanPath });
            var result = results.FirstOrDefault() ?? new FolderValidationResult
            {
                Path = cleanPath,
                Exists = false,
                Readable = false,
                IsGit = false,
                Error = "Folder tidak ditemukan"
            };

            _folders.RemoveAll(f => f.Path.Equals(result.Path, StringComparison.OrdinalIgnoreCase)
                                 || f.Path.Equals(cleanPath, StringComparison.OrdinalIgnoreCase));
            _folders.Add(result);

            RenderItems();
            NotifyGateState();
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    /// <summary>
    /// Remove folder from list.
    /// </summary>
    public void RemoveFolder(string folderPath)
    {
        _folders.RemoveAll(f => f.Path.Equals(folderPath, StringComparison.OrdinalIgnoreCase));
        RenderItems();
        NotifyGateState();
    }

    /// <summary>
    /// Bulk load saved folder paths.
    /// </summary>
    public async Task LoadFoldersAsync(IEnumerable<string> paths)
    {
        var list = paths.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        if (list.Count == 0)
        {
            return;
        }

        try
        {
            var results = await _apiClient.ValidateFoldersAsync(list);
            _folders.Clear();
            _folders.AddRange(results);
            RenderItems();
            NotifyGateState();
        }
        catch
        {
            foreach (var p in list)
            {
                _folders.Add(new FolderValidationResult { Path = p, Exists = false, Error = "Belum divalidasi" });
            }
            RenderItems();
            NotifyGateState();
        }
    }

    public List<string> GetValidFolderPaths()
    {
        return _folders.Where(f => f.IsValid).Select(f => f.Path).ToList();
    }

    private void NotifyGateState()
    {
        if (HasValidFolders)
        {
            _lblSummary.Text = $"{ValidFolderCount} folder proyek valid terdaftar.";
            _lblSummary.ForeColor = AppTheme.Success.Ink;
        }
        else
        {
            _lblSummary.Text = "Minimal satu folder proyek valid harus ditambahkan untuk melanjutkan.";
            _lblSummary.ForeColor = AppTheme.DangerText;
        }

        GateStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RenderItems()
    {
        _listContainer.Controls.Clear();
        _listContainer.SuspendLayout();

        for (int i = _folders.Count - 1; i >= 0; i--)
        {
            var item = _folders[i];
            var wrapper = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = AppTheme.Canvas,
                Padding = new Padding(0, 0, 0, AppTheme.SpaceSm)
            };
            wrapper.Controls.Add(CreateFolderCard(item));
            _listContainer.Controls.Add(wrapper);
        }

        _listContainer.ResumeLayout(true);
    }

    private Control CreateFolderCard(FolderValidationResult item)
    {
        var card = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = AppTheme.Surface,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Padding = new Padding(AppTheme.SpaceMd, AppTheme.SpaceXs, AppTheme.SpaceSm, AppTheme.SpaceXs)
        };
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };

        var pathLabel = new Label
        {
            Text = item.Path,
            Font = AppTheme.BodyCompact,
            ForeColor = AppTheme.InkPrimary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseMnemonic = false
        };

        var statusBadge = new Label
        {
            AutoSize = true,
            Anchor = AnchorStyles.Right,
            Margin = new Padding(AppTheme.SpaceSm, 0, AppTheme.SpaceXs, 0),
            UseMnemonic = false
        };
        if (item.IsValid)
        {
            AppTheme.StyleStatusPill(statusBadge, AppTheme.Success, "Siap");
        }
        else
        {
            AppTheme.StyleStatusPill(statusBadge, AppTheme.Danger, item.Error ?? "Tidak valid");
        }

        var gitBadge = new Label
        {
            AutoSize = true,
            Anchor = AnchorStyles.Right,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, 0),
            UseMnemonic = false
        };
        if (item.IsGit)
        {
            AppTheme.StyleStatusPill(gitBadge, AppTheme.Info, "Git repo");
        }
        else
        {
            AppTheme.StyleStatusPill(gitBadge, AppTheme.Neutral, "Non-Git");
        }

        var btnRemove = new Button
        {
            Text = "×",
            Width = 30,
            Height = 28,
            Anchor = AnchorStyles.Right,
            Margin = Padding.Empty
        };
        AppTheme.StyleIconButton(btnRemove, $"Hapus folder {item.Path}");
        btnRemove.Click += (_, _) => RemoveFolder(item.Path);

        card.Controls.Add(pathLabel, 0, 0);
        card.Controls.Add(statusBadge, 1, 0);
        card.Controls.Add(gitBadge, 2, 0);
        card.Controls.Add(btnRemove, 3, 0);

        return card;
    }
}
