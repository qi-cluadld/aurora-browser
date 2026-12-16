using System.Drawing.Drawing2D;

namespace AuroraCef;

public sealed class PersonalizeDialog : Form
{
    private static readonly (string Id, string Name)[] Accents =
    {
        ("blue", "蓝色"),
        ("green", "绿色"),
        ("purple", "紫色"),
        ("orange", "橙色"),
    };

    private readonly MainForm _owner;
    private readonly ComboBox _theme;
    private readonly ComboBox _accent;
    private readonly ComboBox _background;
    private readonly TextBox _imagePath;
    private readonly Button _browse;
    private readonly CheckBox _shortcuts;
    private readonly CheckBox _bookmarksBar;
    private readonly Panel _preview;

    public PersonalizeDialog(MainForm owner)
    {
        _owner = owner;
        Text = "个性化";
        Size = new Size(680, 590);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Microsoft YaHei UI", 9F);
        BackColor = AppTheme.Window;
        ForeColor = AppTheme.Text;

        _theme = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        _theme.Items.AddRange(new object[] { "浅色", "深色" });
        _theme.SelectedIndex = AppTheme.IsDark ? 1 : 0;
        _theme.SelectedIndexChanged += (_, _) => _preview.Invalidate();

        _accent = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        foreach (var item in Accents)
        {
            _accent.Items.Add(item.Name);
        }
        var accentIndex = Array.FindIndex(Accents, item => item.Id == AppTheme.AccentName);
        _accent.SelectedIndex = accentIndex >= 0 ? accentIndex : 0;
        _accent.SelectedIndexChanged += (_, _) => _preview.Invalidate();

        _background = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        foreach (var item in StartPage.Backgrounds)
        {
            _background.Items.Add(item.Name);
        }
        var bgIndex = Array.FindIndex(StartPage.Backgrounds, item => item.Id == AppData.Settings.StartBackground);
        _background.SelectedIndex = bgIndex >= 0 ? bgIndex : 0;
        _background.SelectedIndexChanged += (_, _) =>
        {
            UpdateImageControls();
            _preview.Invalidate();
        };

        _imagePath = new TextBox
        {
            Text = AppData.Settings.CustomBackgroundPath ?? string.Empty,
            Width = 300,
            BackColor = AppTheme.Omnibox,
            ForeColor = AppTheme.Text,
            BorderStyle = BorderStyle.FixedSingle,
        };
        _imagePath.TextChanged += (_, _) => _preview.Invalidate();
        _browse = MakeButton("选择图片…", BrowseImage);
        _browse.Margin = new Padding(8, 0, 0, 0);

        _shortcuts = new CheckBox
        {
            Text = "在新标签页显示书签快捷方式（最多 8 个）",
            Checked = AppData.Settings.ShowStartShortcuts,
            AutoSize = true,
            ForeColor = AppTheme.Text,
            BackColor = Color.Transparent,
        };
        _bookmarksBar = new CheckBox
        {
            Text = "显示书签栏",
            Checked = AppData.Settings.ShowBookmarksBar,
            AutoSize = true,
            ForeColor = AppTheme.Text,
            BackColor = Color.Transparent,
        };

        _preview = new Panel
        {
            Height = 126,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 10, 0, 6),
            BackColor = AppTheme.Surface,
        };
        _preview.Paint += PaintPreview;
        _preview.Resize += (_, _) => _preview.Invalidate();

        var form = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(20, 16, 20, 8),
            BackColor = AppTheme.Window,
            ForeColor = AppTheme.Text,
        };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(form, "界面主题", _theme);
        AddRow(form, "强调色", _accent);
        AddRow(form, "新标签页背景", _background);
        AddRow(form, "背景图片", Wrap(_imagePath, _browse));
        AddRow(form, "", _shortcuts);
        AddRow(form, "", _bookmarksBar);

        var previewRow = form.RowCount++;
        form.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        form.Controls.Add(new Label
        {
            Text = "预览",
            AutoSize = true,
            ForeColor = AppTheme.Muted,
            Margin = new Padding(0, 12, 0, 0),
        }, 0, previewRow);
        form.Controls.Add(_preview, 1, previewRow);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(12, 10, 12, 10),
            BackColor = AppTheme.Window,
        };
        var save = MakeButton("保存", SaveAndClose);
        save.BackColor = AppTheme.AccentDeep;
        save.ForeColor = Color.White;
        save.FlatAppearance.BorderSize = 0;
        var cancel = MakeButton("取消", Close);
        cancel.DialogResult = DialogResult.Cancel;
        var reset = MakeButton("恢复默认", ResetDefaults);
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(reset);

        Controls.Add(form);
        Controls.Add(buttons);
        AcceptButton = save;
        CancelButton = cancel;
        UpdateImageControls();
        Shown += (_, _) => _preview.Invalidate();
    }

    private static Button MakeButton(string text, Action action)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.Text,
            Margin = new Padding(0, 0, 8, 0),
        };
        button.FlatAppearance.BorderColor = AppTheme.Border;
        button.Click += (_, _) => action();
        return button;
    }

    private static Control Wrap(params Control[] controls)
    {
        var panel = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Color.Transparent,
        };
        panel.Controls.AddRange(controls);
        return panel;
    }

    private static void AddRow(TableLayoutPanel form, string label, Control control)
    {
        var row = form.RowCount++;
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        form.Controls.Add(new Label
        {
            Text = label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            ForeColor = AppTheme.Text,
            Margin = new Padding(0, 10, 8, 0),
        }, 0, row);
        control.Anchor = AnchorStyles.Left;
        form.Controls.Add(control, 1, row);
    }

    private void UpdateImageControls()
    {
        var custom = StartPage.Backgrounds[_background.SelectedIndex].Id == "custom";
        _imagePath.Enabled = custom;
        _browse.Enabled = custom;
    }

    private void BrowseImage()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "选择背景图片",
            Filter = "图片文件 (*.png;*.jpg;*.jpeg;*.webp;*.gif;*.bmp)|*.png;*.jpg;*.jpeg;*.webp;*.gif;*.bmp|所有文件 (*.*)|*.*",
            InitialDirectory = Directory.Exists(Path.GetDirectoryName(_imagePath.Text))
                ? Path.GetDirectoryName(_imagePath.Text)
                : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _imagePath.Text = dialog.FileName;
            var customIndex = Array.FindIndex(StartPage.Backgrounds, item => item.Id == "custom");
            if (customIndex >= 0)
            {
                _background.SelectedIndex = customIndex;
            }
            _preview.Invalidate();
        }
    }

    private void SaveAndClose()
    {
        var bgId = StartPage.Backgrounds[_background.SelectedIndex].Id;
        if (bgId == "custom" && (string.IsNullOrWhiteSpace(_imagePath.Text) || !File.Exists(_imagePath.Text)))
        {
            MessageBox.Show(this, "请选择一张存在的背景图片。", "个性化", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        AppData.Settings.Theme = _theme.SelectedIndex == 1 ? "dark" : "light";
        AppData.Settings.Accent = Accents[_accent.SelectedIndex].Id;
        AppData.Settings.StartBackground = bgId;
        AppData.Settings.CustomBackgroundPath = _imagePath.Text.Trim();
        AppData.Settings.ShowStartShortcuts = _shortcuts.Checked;
        AppData.Settings.ShowBookmarksBar = _bookmarksBar.Checked;
        AppData.SaveSettings();
        _owner.ApplySettingsFromAppData();
        DialogResult = DialogResult.OK;
        Close();
    }

    private void ResetDefaults()
    {
        _theme.SelectedIndex = 0;
        _accent.SelectedIndex = 0;
        _background.SelectedIndex = 0;
        _imagePath.Text = string.Empty;
        _shortcuts.Checked = true;
        _bookmarksBar.Checked = true;
        UpdateImageControls();
        _preview.Invalidate();
    }

    private void PaintPreview(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, _preview.Width - 1, _preview.Height - 1);
        using var clip = RoundedRect(rect, 12);
        var state = g.Save();
        g.SetClip(clip);

        var bgId = StartPage.Backgrounds[_background.SelectedIndex].Id;
        var previewDark = bgId is "midnight" or "custom" || _theme.SelectedIndex == 1;
        Color[] colors = bgId switch
        {
            "ocean" => new[] { Color.FromArgb(219, 234, 254), Color.FromArgb(191, 219, 254) },
            "forest" => new[] { Color.FromArgb(220, 252, 231), Color.FromArgb(187, 247, 208) },
            "sunset" => new[] { Color.FromArgb(255, 228, 230), Color.FromArgb(254, 215, 170) },
            "violet" => new[] { Color.FromArgb(237, 233, 254), Color.FromArgb(221, 214, 254) },
            "midnight" => new[] { Color.FromArgb(30, 58, 138), Color.FromArgb(76, 29, 149) },
            "custom" => new[] { Color.FromArgb(52, 60, 72), Color.FromArgb(28, 35, 46) },
            _ => new[] { Color.FromArgb(219, 234, 254), Color.FromArgb(220, 252, 231) },
        };
        if (_theme.SelectedIndex == 1 && bgId != "custom")
        {
            colors = new[]
            {
                Color.FromArgb(38, 42, 52),
                Color.FromArgb(28, 32, 42),
            };
            previewDark = true;
        }
        if (bgId == "custom" && File.Exists(_imagePath.Text))
        {
            try
            {
                using var image = Image.FromFile(_imagePath.Text);
                var scale = Math.Max((float)_preview.Width / image.Width, (float)_preview.Height / image.Height);
                var w = image.Width * scale;
                var h = image.Height * scale;
                g.DrawImage(image, (_preview.Width - w) / 2, (_preview.Height - h) / 2, w, h);
                using var overlay = new SolidBrush(Color.FromArgb(100, 10, 12, 16));
                g.FillRectangle(overlay, rect);
            }
            catch
            {
                using var brush = new LinearGradientBrush(rect, colors[0], colors[1], 45f);
                g.FillRectangle(brush, rect);
            }
        }
        else
        {
            using var brush = new LinearGradientBrush(rect, colors[0], colors[1], 45f);
            g.FillRectangle(brush, rect);
        }

        var textColor = previewDark ? Color.FromArgb(241, 243, 244) : Color.FromArgb(32, 33, 36);
        var accentName = Accents[_accent.SelectedIndex].Id;
        var accent = accentName switch
        {
            "green" => Color.FromArgb(24, 128, 56),
            "purple" => Color.FromArgb(124, 58, 237),
            "orange" => Color.FromArgb(213, 110, 12),
            _ => Color.FromArgb(26, 115, 232),
        };
        if (previewDark)
        {
            accent = accentName switch
            {
                "green" => Color.FromArgb(129, 201, 149),
                "purple" => Color.FromArgb(197, 138, 249),
                "orange" => Color.FromArgb(252, 173, 112),
                _ => Color.FromArgb(138, 180, 248),
            };
        }

        var cx = _preview.Width / 2f;
        using var logoBrush = new SolidBrush(accent);
        g.FillEllipse(logoBrush, cx - 18, 16, 36, 36);
        using var logoFont = new Font("Segoe UI", 14F, FontStyle.Bold);
        using var logoText = new SolidBrush(previewDark ? Color.FromArgb(20, 24, 30) : Color.White);
        var logoSize = g.MeasureString("A", logoFont);
        g.DrawString("A", logoFont, logoText, cx - logoSize.Width / 2, 16 + (36 - logoSize.Height) / 2);

        using var titleFont = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        using var titleBrush = new SolidBrush(textColor);
        using var titleFormat = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString("Aurora CEF", titleFont, titleBrush, cx, 58, titleFormat);

        var barRect = new RectangleF(cx - 150, 86, 300, 24);
        using var barBrush = new SolidBrush(previewDark
            ? Color.FromArgb(80, Color.FromArgb(41, 42, 45))
            : Color.FromArgb(220, 255, 255, 255));
        g.FillPath(barBrush, RoundedRect(Rectangle.Round(barRect), 12));
        using var hintBrush = new SolidBrush(previewDark ? Color.FromArgb(174, 179, 185) : Color.FromArgb(128, 134, 139));
        using var hintFont = new Font("Microsoft YaHei UI", 7.5F);
        g.DrawString("搜索或输入网址", hintFont, hintBrush, barRect.X + 12, barRect.Y + 5);

        g.Restore(state);
        using var border = new Pen(previewDark ? Color.FromArgb(70, 74, 80) : Color.FromArgb(210, 214, 220));
        g.DrawPath(border, clip);
    }

    private static GraphicsPath RoundedRect(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        if (rect.Width <= d || rect.Height <= d)
        {
            path.AddRectangle(rect);
            return path;
        }
        path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
