using System.Diagnostics;

namespace AuroraCef;

public sealed class BookmarkManagerDialog : Form
{
    private readonly MainForm _owner;
    private readonly ListView _list;

    public BookmarkManagerDialog(MainForm owner)
    {
        _owner = owner;
        Text = "书签管理器";
        Size = new Size(760, 500);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Microsoft YaHei UI", 9F);
        MinimizeBox = false;

        _list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = true,
            HideSelection = false,
        };
        _list.Columns.Add("名称", 260);
        _list.Columns.Add("网址", 440);
        _list.DoubleClick += (_, _) => OpenSelected();
        RefreshList();

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(10, 8, 10, 8),
            BackColor = Color.White,
        };
        buttons.Controls.Add(MakeButton("新标签页打开", () => OpenSelected()));
        buttons.Controls.Add(MakeButton("删除", () => DeleteSelected()));
        buttons.Controls.Add(MakeButton("关闭", Close));

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(10),
            BackColor = Color.White,
        };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.Controls.Add(_list, 0, 0);
        root.Controls.Add(buttons, 0, 1);
        Controls.Add(root);

        AppData.BookmarksChanged += OnBookmarksChanged;
        FormClosed += (_, _) => AppData.BookmarksChanged -= OnBookmarksChanged;
    }

    private static Button MakeButton(string text, Action action)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 0, 8, 0),
        };
        button.Click += (_, _) => action();
        return button;
    }

    private void OnBookmarksChanged(object sender, EventArgs e)
    {
        if (IsDisposed)
        {
            return;
        }
        BeginInvoke(RefreshList);
    }

    private void RefreshList()
    {
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var bookmark in AppData.Bookmarks)
        {
            var item = new ListViewItem(bookmark.Title) { Tag = bookmark };
            item.SubItems.Add(bookmark.Url);
            _list.Items.Add(item);
        }
        _list.EndUpdate();
    }

    private void OpenSelected()
    {
        foreach (ListViewItem item in _list.SelectedItems)
        {
            if (item.Tag is BookmarkItem bookmark)
            {
                _owner.OpenUrlInNewTab(bookmark.Url);
            }
        }
    }

    private void DeleteSelected()
    {
        foreach (ListViewItem item in _list.SelectedItems)
        {
            if (item.Tag is BookmarkItem bookmark)
            {
                AppData.RemoveBookmark(bookmark);
            }
        }
    }
}

public sealed class HistoryDialog : Form
{
    private readonly MainForm _owner;
    private readonly ListView _list;
    private readonly TextBox _search;

    public HistoryDialog(MainForm owner)
    {
        _owner = owner;
        Text = "历史记录";
        Size = new Size(900, 560);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Microsoft YaHei UI", 9F);
        MinimizeBox = false;

        _search = new TextBox { Dock = DockStyle.Top, Margin = new Padding(10) };
        _search.PlaceholderText = "搜索历史记录";
        _search.TextChanged += (_, _) => RefreshList();

        _list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = true,
            HideSelection = false,
        };
        _list.Columns.Add("时间", 150);
        _list.Columns.Add("标题", 260);
        _list.Columns.Add("网址", 440);
        _list.DoubleClick += (_, _) => OpenSelected();

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(10, 8, 10, 8),
            BackColor = Color.White,
        };
        buttons.Controls.Add(MakeButton("新标签页打开", () => OpenSelected()));
        buttons.Controls.Add(MakeButton("删除所选", () => DeleteSelected()));
        buttons.Controls.Add(MakeButton("清空历史记录", ClearHistory));
        buttons.Controls.Add(MakeButton("关闭", Close));

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(10),
            BackColor = Color.White,
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.Controls.Add(_search, 0, 0);
        root.Controls.Add(_list, 0, 1);
        root.Controls.Add(buttons, 0, 2);
        Controls.Add(root);

        RefreshList();
    }

    private static Button MakeButton(string text, Action action)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 0, 8, 0),
        };
        button.Click += (_, _) => action();
        return button;
    }

    private void RefreshList()
    {
        var query = _search.Text.Trim();
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var entry in AppData.History)
        {
            if (query.Length > 0
                && !entry.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                && !entry.Url.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            var time = DateTimeOffset.FromUnixTimeMilliseconds(entry.Time).LocalDateTime;
            var item = new ListViewItem(time.ToString("yyyy-MM-dd HH:mm:ss")) { Tag = entry };
            item.SubItems.Add(entry.Title);
            item.SubItems.Add(entry.Url);
            _list.Items.Add(item);
        }
        _list.EndUpdate();
    }

    private void OpenSelected()
    {
        foreach (ListViewItem item in _list.SelectedItems)
        {
            if (item.Tag is HistoryItem entry)
            {
                _owner.OpenUrlInNewTab(entry.Url);
            }
        }
    }

    private void DeleteSelected()
    {
        var entries = _list.SelectedItems
            .Cast<ListViewItem>()
            .Select(item => item.Tag)
            .OfType<HistoryItem>()
            .ToList();
        if (entries.Count == 0)
        {
            return;
        }
        if (MessageBox.Show(this, $"确定删除选中的 {entries.Count} 条记录吗？", "删除历史记录",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }
        AppData.DeleteHistory(entries);
        RefreshList();
    }

    private void ClearHistory()
    {
        if (MessageBox.Show(this, "确定清空全部浏览历史吗？此操作无法撤销。", "清空历史记录",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            return;
        }
        AppData.ClearHistory();
        RefreshList();
    }
}

public sealed class DownloadsDialog : Form
{
    private readonly DownloadManager _manager;
    private readonly ListView _list;
    private readonly System.Windows.Forms.Timer _timer;

    public DownloadsDialog(DownloadManager manager)
    {
        _manager = manager;
        Text = "下载内容";
        Size = new Size(900, 480);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Microsoft YaHei UI", 9F);
        MinimizeBox = false;

        _list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            HideSelection = false,
        };
        _list.Columns.Add("文件", 220);
        _list.Columns.Add("状态", 90);
        _list.Columns.Add("进度", 160);
        _list.Columns.Add("保存位置", 380);
        _list.DoubleClick += (_, _) => OpenFile();

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(10, 8, 10, 8),
            BackColor = Color.White,
        };
        buttons.Controls.Add(MakeButton("暂停", PauseSelected));
        buttons.Controls.Add(MakeButton("继续", ResumeSelected));
        buttons.Controls.Add(MakeButton("取消", CancelSelected));
        buttons.Controls.Add(MakeButton("打开文件", OpenFile));
        buttons.Controls.Add(MakeButton("打开所在文件夹", OpenFolder));
        buttons.Controls.Add(MakeButton("清除已完成记录", ClearFinished));
        buttons.Controls.Add(MakeButton("关闭", Close));

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(10),
            BackColor = Color.White,
        };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.Controls.Add(_list, 0, 0);
        root.Controls.Add(buttons, 0, 1);
        Controls.Add(root);

        _timer = new System.Windows.Forms.Timer { Interval = 500 };
        _timer.Tick += (_, _) => RefreshList();
        _timer.Start();
        FormClosed += (_, _) => _timer.Stop();
        RefreshList();
    }

    private static Button MakeButton(string text, Action action)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 0, 8, 0),
        };
        button.Click += (_, _) => action();
        return button;
    }

    private DownloadEntry SelectedEntry()
    {
        return _list.SelectedItems.Count > 0
            ? _list.SelectedItems[0].Tag as DownloadEntry
            : null;
    }

    private void RefreshList()
    {
        if (IsDisposed)
        {
            return;
        }
        var selected = SelectedEntry()?.Id;
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var entry in _manager.Entries)
        {
            var progress = entry.Total > 0
                ? $"{entry.Received * 100.0 / entry.Total:F0}%  ({FormatSize(entry.Received)} / {FormatSize(entry.Total)})"
                : FormatSize(entry.Received);
            var item = new ListViewItem(entry.Name) { Tag = entry };
            item.SubItems.Add(entry.State);
            item.SubItems.Add(progress);
            item.SubItems.Add(entry.Path);
            _list.Items.Add(item);
            if (entry.Id == selected)
            {
                item.Selected = true;
            }
        }
        _list.EndUpdate();
    }

    private static string FormatSize(long value)
    {
        double size = value;
        foreach (var unit in new[] { "B", "KB", "MB", "GB" })
        {
            if (size < 1024 || unit == "GB")
            {
                return $"{size:F1} {unit}";
            }
            size /= 1024;
        }
        return $"{size:F1} GB";
    }

    private void PauseSelected()
    {
        var entry = SelectedEntry();
        if (entry != null)
        {
            _manager.Pause(entry);
            RefreshList();
        }
    }

    private void ResumeSelected()
    {
        var entry = SelectedEntry();
        if (entry != null)
        {
            _manager.Resume(entry);
            RefreshList();
        }
    }

    private void CancelSelected()
    {
        var entry = SelectedEntry();
        if (entry != null)
        {
            _manager.Cancel(entry);
        }
    }

    private void OpenFile()
    {
        var entry = SelectedEntry();
        if (entry != null && entry.Finished && File.Exists(entry.Path))
        {
            Process.Start(new ProcessStartInfo(entry.Path) { UseShellExecute = true });
        }
    }

    private void OpenFolder()
    {
        var entry = SelectedEntry();
        var directory = entry != null ? Path.GetDirectoryName(entry.Path) : null;
        if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
        {
            Process.Start(new ProcessStartInfo(directory) { UseShellExecute = true });
        }
    }

    private void ClearFinished()
    {
        _manager.ClearFinished();
        RefreshList();
    }
}

public sealed class SettingsDialog : Form
{
    private readonly MainForm _owner;
    private readonly ComboBox _engine;
    private readonly TextBox _homepage;
    private readonly ComboBox _startup;
    private readonly TextBox _downloadDirectory;
    private readonly CheckBox _askDownload;
    private readonly CheckBox _showBookmarks;

    public SettingsDialog(MainForm owner)
    {
        _owner = owner;
        Text = "设置";
        Size = new Size(620, 420);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Microsoft YaHei UI", 9F);

        _engine = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        _engine.Items.AddRange(UrlResolver.SearchEngines.Keys.Cast<object>().ToArray());
        _engine.SelectedItem = AppData.Settings.SearchEngine;

        _homepage = new TextBox { Text = AppData.Settings.Homepage, Width = 320 };
        _startup = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        _startup.Items.AddRange(new object[] { "打开新标签页", "打开主页", "继续上次会话" });
        _startup.SelectedIndex = AppData.Settings.StartupMode switch
        {
            "home" => 1,
            "restore" => 2,
            _ => 0,
        };

        _downloadDirectory = new TextBox
        {
            Text = AppData.Settings.DownloadDirectory,
            Width = 320,
        };
        var browse = new Button { Text = "浏览…", AutoSize = true, FlatStyle = FlatStyle.Flat };
        browse.Click += (_, _) =>
        {
            using var dialog = new FolderBrowserDialog
            {
                SelectedPath = _downloadDirectory.Text,
            };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _downloadDirectory.Text = dialog.SelectedPath;
            }
        };

        _askDownload = new CheckBox
        {
            Text = "每次下载前询问保存位置",
            Checked = AppData.Settings.AskDownloadPath,
            AutoSize = true,
        };
        _showBookmarks = new CheckBox
        {
            Text = "显示书签栏",
            Checked = AppData.Settings.ShowBookmarksBar,
            AutoSize = true,
        };

        var form = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(18),
            BackColor = Color.White,
        };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(form, "默认搜索引擎", _engine);
        AddRow(form, "主页地址", _homepage);
        AddRow(form, "启动时", _startup);
        AddRow(form, "下载位置", Wrap(_downloadDirectory, browse));
        AddRow(form, "", _askDownload);
        AddRow(form, "", _showBookmarks);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 50,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(10),
            BackColor = Color.White,
        };
        var save = new Button { Text = "保存", Width = 90, DialogResult = DialogResult.None };
        var cancel = new Button { Text = "取消", Width = 90, DialogResult = DialogResult.Cancel };
        save.Click += (_, _) => SaveAndClose();
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        Controls.Add(form);
        Controls.Add(buttons);
        AcceptButton = save;
        CancelButton = cancel;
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
        };
        panel.Controls.AddRange(controls);
        return panel;
    }

    private static void AddRow(TableLayoutPanel form, string label, Control control)
    {
        var row = form.RowCount++;
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        form.Controls.Add(new Label
        {
            Text = label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 10, 8, 0),
        }, 0, row);
        control.Anchor = AnchorStyles.Left;
        form.Controls.Add(control, 1, row);
    }

    private void SaveAndClose()
    {
        if (string.IsNullOrWhiteSpace(_homepage.Text))
        {
            MessageBox.Show(this, "请输入主页地址。", "设置", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        AppData.Settings.SearchEngine = _engine.SelectedItem?.ToString() ?? UrlResolver.DefaultEngine;
        AppData.Settings.Homepage = _homepage.Text.Trim();
        AppData.Settings.StartupMode = _startup.SelectedIndex switch
        {
            1 => "home",
            2 => "restore",
            _ => "newtab",
        };
        AppData.Settings.DownloadDirectory = string.IsNullOrWhiteSpace(_downloadDirectory.Text)
            ? AppData.DefaultDownloadDirectory()
            : _downloadDirectory.Text.Trim();
        AppData.Settings.AskDownloadPath = _askDownload.Checked;
        AppData.Settings.ShowBookmarksBar = _showBookmarks.Checked;
        AppData.SaveSettings();
        _owner.ApplySettingsFromAppData();
        DialogResult = DialogResult.OK;
        Close();
    }
}
