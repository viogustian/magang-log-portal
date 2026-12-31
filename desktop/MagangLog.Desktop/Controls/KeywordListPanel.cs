using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Controls;

/// <summary>
/// Panel for reviewing and editing the canonical job profile name and application detection keywords
/// (process names and window title keywords).
/// </summary>
public class KeywordListPanel : Panel
{
    private readonly List<string> _keywords = new();
    private readonly TextBox _txtProfileName;
    private readonly FlowLayoutPanel _listContainer;
    private readonly TextBox _txtNewKeyword;
    private readonly Button _btnAddKeyword;

    public string ProfileName
    {
        get => _txtProfileName.Text.Trim();
        set => _txtProfileName.Text = value ?? string.Empty;
    }

    public IReadOnlyList<string> Keywords => _keywords.AsReadOnly();

    public event EventHandler? KeywordsChanged;

    public KeywordListPanel()
    {
        Dock = DockStyle.Fill;
        BackColor = AppTheme.Canvas;
        Padding = Padding.Empty;

        // Top: Profile name input row
        var profileRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = AppTheme.Canvas,
            Margin = Padding.Empty,
            Padding = new Padding(0, 0, 0, AppTheme.SpaceSm)
        };
        profileRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        profileRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        var lblProfile = new Label
        {
            Text = "Nama Profil:",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 0, AppTheme.SpaceSm, 0),
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkSecondary,
            UseMnemonic = false
        };

        _txtProfileName = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = AppTheme.Body,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.InkPrimary,
            PlaceholderText = "Misal: Software Engineer, UI/UX Designer, Data Analyst...",
            AccessibleName = "Nama profil pekerjaan"
        };
        _txtProfileName.TextChanged += (_, _) => KeywordsChanged?.Invoke(this, EventArgs.Empty);

        profileRow.Controls.Add(lblProfile, 0, 0);
        profileRow.Controls.Add(_txtProfileName, 1, 0);

        // Action row: Add new keyword
        var addRow = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 42,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = AppTheme.Canvas,
            Margin = Padding.Empty,
            Padding = new Padding(0, AppTheme.SpaceSm, 0, 0)
        };
        addRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        addRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _txtNewKeyword = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = AppTheme.Body,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.InkPrimary,
            Margin = new Padding(0, 2, AppTheme.SpaceSm, 2),
            PlaceholderText = "Tambah kata kunci baru (mis. Code.exe, Photoshop, devenv)...",
            AccessibleName = "Kata kunci aplikasi baru"
        };

        _btnAddKeyword = new Button
        {
            Text = "Tambah",
            Width = 92,
            Height = 32,
            Margin = Padding.Empty,
            AccessibleName = "Tambahkan kata kunci aplikasi"
        };
        AppTheme.StyleSecondaryButton(_btnAddKeyword);
        _btnAddKeyword.Click += (_, _) =>
        {
            var text = _txtNewKeyword.Text.Trim();
            if (!string.IsNullOrEmpty(text))
            {
                AddKeyword(text);
                _txtNewKeyword.Text = string.Empty;
            }
        };

        _txtNewKeyword.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                _btnAddKeyword.PerformClick();
            }
        };

        addRow.Controls.Add(_txtNewKeyword, 0, 0);
        addRow.Controls.Add(_btnAddKeyword, 1, 0);

        var headerRow = new Panel
        {
            Dock = DockStyle.Top,
            Height = 24,
            BackColor = AppTheme.Canvas,
            Padding = new Padding(0, 2, 0, 2)
        };

        var lblKeywords = new Label
        {
            Text = "Kata Kunci Terdeteksi (Proses dan Judul Jendela):",
            Dock = DockStyle.Fill,
            Font = AppTheme.CaptionBold,
            ForeColor = AppTheme.InkSecondary,
            UseMnemonic = false
        };
        headerRow.Controls.Add(lblKeywords);

        _listContainer = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = AppTheme.SurfaceSubtle,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(AppTheme.SpaceSm)
        };

        Controls.Add(_listContainer);
        Controls.Add(headerRow);
        Controls.Add(addRow);
        Controls.Add(profileRow);
    }

    /// <summary>
    /// Sets the canonical profile name and populates the keyword items.
    /// </summary>
    public void SetProfile(string profileName, IEnumerable<string> keywords)
    {
        _txtProfileName.Text = profileName ?? string.Empty;
        _keywords.Clear();
        if (keywords != null)
        {
            foreach (var kw in keywords)
            {
                var trimmed = kw?.Trim();
                if (!string.IsNullOrEmpty(trimmed) && !_keywords.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
                {
                    _keywords.Add(trimmed);
                }
            }
        }
        RebuildKeywordChips();
        KeywordsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Adds a single keyword item if not already present.
    /// </summary>
    public void AddKeyword(string keyword)
    {
        var trimmed = keyword?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return;
        }

        if (!_keywords.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
        {
            _keywords.Add(trimmed);
            RebuildKeywordChips();
            KeywordsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Removes a keyword item by exact or case-insensitive match.
    /// </summary>
    public void RemoveKeyword(string keyword)
    {
        var idx = _keywords.FindIndex(k => string.Equals(k, keyword, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0)
        {
            _keywords.RemoveAt(idx);
            RebuildKeywordChips();
            KeywordsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Updates a keyword at a specific index.
    /// </summary>
    public void UpdateKeyword(int index, string newKeyword)
    {
        if (index >= 0 && index < _keywords.Count)
        {
            var trimmed = newKeyword?.Trim();
            if (!string.IsNullOrEmpty(trimmed))
            {
                _keywords[index] = trimmed;
                RebuildKeywordChips();
                KeywordsChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    private void RebuildKeywordChips()
    {
        _listContainer.SuspendLayout();
        _listContainer.Controls.Clear();

        for (int i = 0; i < _keywords.Count; i++)
        {
            var index = i;
            var keyword = _keywords[i];

            var chip = new Panel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Height = 32,
                Margin = new Padding(AppTheme.SpaceXs),
                Padding = new Padding(AppTheme.SpaceXs, 2, 2, 2)
            };
            AppTheme.StyleSurfaceCard(chip, subtle: false);

            var txtInline = new TextBox
            {
                Text = keyword,
                Font = AppTheme.BodyCompact,
                BorderStyle = BorderStyle.None,
                BackColor = AppTheme.Surface,
                ForeColor = AppTheme.InkPrimary,
                Width = Math.Max(70, TextRenderer.MeasureText(keyword, AppTheme.BodyCompact).Width + 14),
                Location = new Point(4, 6),
                AccessibleName = $"Ubah kata kunci {keyword}"
            };

            txtInline.TextChanged += (_, _) =>
            {
                txtInline.Width = Math.Max(70, TextRenderer.MeasureText(txtInline.Text, txtInline.Font).Width + 14);
            };

            txtInline.LostFocus += (_, _) =>
            {
                var val = txtInline.Text.Trim();
                if (!string.IsNullOrEmpty(val) && val != _keywords[index])
                {
                    _keywords[index] = val;
                    KeywordsChanged?.Invoke(this, EventArgs.Empty);
                }
            };

            var btnDelete = new Button
            {
                Text = "×",
                Width = 24,
                Height = 24,
                Location = new Point(txtInline.Right + 2, 3)
            };
            AppTheme.StyleIconButton(btnDelete, $"Hapus kata kunci {keyword}");
            btnDelete.Click += (_, _) => RemoveKeyword(keyword);

            chip.Controls.Add(txtInline);
            chip.Controls.Add(btnDelete);
            _listContainer.Controls.Add(chip);
        }

        _listContainer.ResumeLayout();
    }
}
