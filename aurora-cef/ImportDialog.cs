namespace AuroraCef;

public sealed class ImportBrowserDataDialog : Form
{
    private readonly ListView _list;
    private readonly CheckBox _bookmarks;
    private readonly CheckBox _history;
    private readonly Label _result;

    public ImportBrowserDataDialog()
    {
        Text = "导入浏览器数据";
        Size = new Size(760, 480);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Microsoft YaHei UI", 9F);
        MinimizeBox = false;
        MaximizeBox = false;

        _list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            CheckBoxes = true,
            FullRowSelect = true,
            HideSelection = false,
        };
        _list.Columns.Add("浏览器", 160);
        _list.Columns.Add("配置文件", 260);
        _list.Columns.Add("书签", 90);
        _list.Columns.Add("历史记录", 90);

        foreach (var profile in BrowserDataImporter.DetectProfiles())
        {
            var item = new ListViewItem(profile.BrowserName) { Tag = profile, Checked = true };
            item.SubItems.Add(profile.ProfileName);
            item.SubItems.Add(string.IsNullOrEmpty(profile.BookmarksPath) ? "无" : "可导入");
            item.SubItems.Add(string.IsNullOrEmpty(profile.HistoryPath) ? "无" : "可导入");
            item.ToolTipText = profile.Directory;
            _list.Items.Add(item);
        }

        _bookmarks = new CheckBox
        {
            Text = "导入书签",
            Checked = true,
            AutoSize = true,
            Margin = new Padding(0, 6, 18, 0),
        };
        _history = new CheckBox
        {
            Text = "导入历史记录",
            Checked = true,
            AutoSize = true,
            Margin = new Padding(0, 6, 18, 0),
        };
        _result = new Label
        {
            AutoSize = true,
            ForeColor = Color.FromArgb(95, 99, 104),
            Margin = new Padding(0, 10, 0, 0),
        };

        var options = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 38,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(2, 0, 0, 0),
            BackColor = Color.White,
        };
        options.Controls.Add(_bookmarks);
        options.Controls.Add(_history);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 52,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8, 10, 8, 8),
            BackColor = Color.White,
        };
        var import = new Button { Text = "开始导入", Width = 100, Height = 30 };
        var close = new Button { Text = "关闭", Width = 80, Height = 30 };
        import.Click += (_, _) => RunImport();
        close.Click += (_, _) => Close();
        buttons.Controls.Add(import);
        buttons.Controls.Add(close);
        buttons.Controls.Add(_result);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(12),
            BackColor = Color.White,
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        root.Controls.Add(options, 0, 0);
        root.Controls.Add(_list, 0, 1);
        root.Controls.Add(buttons, 0, 2);
        Controls.Add(root);

        if (_list.Items.Count == 0)
        {
            _result.Text = "没有检测到 Edge / Chrome / Firefox 的配置文件。";
        }
    }

    private void RunImport()
    {
        if (!_bookmarks.Checked && !_history.Checked)
        {
            _result.Text = "请至少选择一种要导入的数据。";
            return;
        }
        if (_list.CheckedItems.Count == 0)
        {
            _result.Text = "请选择要导入的浏览器配置文件。";
            return;
        }

        var totalBookmarks = 0;
        var totalHistory = 0;
        Cursor = Cursors.WaitCursor;
        try
        {
            foreach (ListViewItem item in _list.CheckedItems)
            {
                if (item.Tag is not BrowserProfile profile)
                {
                    continue;
                }
                var result = BrowserDataImporter.Import(
                    profile, _bookmarks.Checked, _history.Checked);
                totalBookmarks += result.Bookmarks;
                totalHistory += result.History;
            }
            _result.Text = $"导入完成：书签 {totalBookmarks} 条，历史记录 {totalHistory} 条。";
        }
        catch (Exception ex)
        {
            _result.Text = "导入失败：" + ex.Message;
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
