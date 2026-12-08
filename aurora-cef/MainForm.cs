using System.Diagnostics;
using CefSharp;
using CefSharp.WinForms;

namespace AuroraCef;

public sealed class MainForm : Form, IMessageFilter
{
    private const int TabStripHeight = 44;
    private const int ToolbarHeight = 50;
    private const int BookmarksHeight = 34;
    private const int FindHeight = 38;

    private readonly List<TabEntry> _tabs = new();
    private TabEntry _active;

    private readonly Panel _browserHost = new();
    private readonly FlowLayoutPanel _tabsFlow = new();
    private readonly TableLayoutPanel _contentLayout = new();
    private readonly RowStyle _bookmarksRow = new(SizeType.Absolute, BookmarksHeight);
    private readonly RowStyle _findRow = new(SizeType.Absolute, 0);
    private readonly FlowLayoutPanel _bookmarksBar = new();
    private readonly Panel _findBar = new();
    private readonly TextBox _findEdit = new();
    private readonly Label _findLabel = new();
    private readonly Omnibox _omnibox = new();
    private readonly ComboBox _engineCombo = new();
    private readonly NavButton _backButton = new(NavKind.Back);
    private readonly NavButton _forwardButton = new(NavKind.Forward);
    private readonly NavButton _reloadButton = new(NavKind.Reload);
    private readonly Button _newTabButton = new();
    private readonly Button _menuButton = new();
    private readonly Button _starButton = new();
    private readonly DownloadManager _downloads;
    private string _searchEngine = UrlResolver.DefaultEngine;
    private bool _starUpdating;

    private sealed class TabEntry
    {
        public TabHeader Header;
        public ChromiumWebBrowser Browser;
        public string Address = string.Empty;
        public string Title = "新标签页";
        public bool CanGoBack;
        public bool CanGoForward;
        public bool Loading;
    }

    public MainForm(string startupUrl = null)
    {
        _downloads = new DownloadManager(this);
        _searchEngine = UrlResolver.SearchEngines.ContainsKey(AppData.Settings.SearchEngine)
            ? AppData.Settings.SearchEngine
            : UrlResolver.DefaultEngine;

        Text = "Aurora CEF";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 600);
        Size = new Size(
            Math.Clamp(AppData.Settings.WindowWidth, 900, 1600),
            Math.Clamp(AppData.Settings.WindowHeight, 600, 1000));
        Font = new Font("Microsoft YaHei UI", 9F);
        BackColor = Color.White;
        KeyPreview = true;
        try
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch
        {
        }

        BuildUi();
        AppData.BookmarksChanged += OnBookmarksChanged;
        Application.AddMessageFilter(this);
        FormClosing += OnFormClosing;

        if (!string.IsNullOrWhiteSpace(startupUrl))
        {
            AddTab(startupUrl, focusAddress: false);
        }
        else if (AppData.Settings.StartupMode == "restore" && AppData.Settings.SessionUrls.Count > 0)
        {
            foreach (var url in AppData.Settings.SessionUrls)
            {
                AddTab(url, focusAddress: false, background: true);
            }
            if (_tabs.Count > 0)
            {
                ActivateTab(_tabs[0]);
            }
            else
            {
                AddTab();
            }
        }
        else if (AppData.Settings.StartupMode == "home")
        {
            AddTab(UrlResolver.Resolve(AppData.Settings.Homepage, _searchEngine), focusAddress: false);
        }
        else
        {
            AddTab();
        }
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Color.White,
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, TabStripHeight));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, ToolbarHeight));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var tabStrip = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(222, 225, 230),
            Padding = new Padding(8, 4, 8, 0),
        };
        _tabsFlow.Dock = DockStyle.Fill;
        _tabsFlow.FlowDirection = FlowDirection.LeftToRight;
        _tabsFlow.WrapContents = false;
        _tabsFlow.AutoScroll = true;
        _tabsFlow.BackColor = Color.Transparent;
        _tabsFlow.Margin = Padding.Empty;
        _tabsFlow.Padding = Padding.Empty;
        tabStrip.Controls.Add(_tabsFlow);

        _newTabButton.Text = "+";
        _newTabButton.Font = new Font("Segoe UI", 15F);
        _newTabButton.FlatStyle = FlatStyle.Flat;
        _newTabButton.FlatAppearance.BorderSize = 0;
        _newTabButton.BackColor = Color.Transparent;
        _newTabButton.ForeColor = Color.FromArgb(95, 99, 104);
        _newTabButton.Size = new Size(30, 30);
        _newTabButton.Margin = new Padding(4, 7, 0, 0);
        _newTabButton.Cursor = Cursors.Hand;
        _newTabButton.TabStop = false;
        _newTabButton.Click += (_, _) => AddTab();
        _tabsFlow.Controls.Add(_newTabButton);
        root.Controls.Add(tabStrip, 0, 0);

        root.Controls.Add(BuildToolbar(), 0, 1);

        _contentLayout.Dock = DockStyle.Fill;
        _contentLayout.ColumnCount = 1;
        _contentLayout.RowCount = 3;
        _contentLayout.Margin = Padding.Empty;
        _contentLayout.Padding = Padding.Empty;
        _contentLayout.BackColor = Color.White;
        _contentLayout.RowStyles.Add(_bookmarksRow);
        _contentLayout.RowStyles.Add(_findRow);
        _contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _bookmarksBar.Dock = DockStyle.Fill;
        _bookmarksBar.FlowDirection = FlowDirection.LeftToRight;
        _bookmarksBar.WrapContents = false;
        _bookmarksBar.AutoScroll = true;
        _bookmarksBar.BackColor = Color.White;
        _bookmarksBar.Padding = new Padding(8, 3, 8, 0);
        _contentLayout.Controls.Add(_bookmarksBar, 0, 0);

        _findBar.Dock = DockStyle.Fill;
        _findBar.BackColor = Color.White;
        _findBar.Padding = new Padding(10, 5, 10, 5);
        BuildFindBar();
        _contentLayout.Controls.Add(_findBar, 0, 1);

        _browserHost.Dock = DockStyle.Fill;
        _browserHost.BackColor = Color.White;
        _contentLayout.Controls.Add(_browserHost, 0, 2);
        root.Controls.Add(_contentLayout, 0, 2);

        RefreshBookmarksBar();
        ApplyBookmarksVisibility();
        UpdatePlaceholder();
        UpdateStar();
    }

    private Control BuildToolbar()
    {
        var toolbar = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(10, 7, 10, 7),
        };
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Color.White,
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 212));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var navFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Color.White,
        };
        _backButton.Margin = new Padding(0, 2, 0, 0);
        _forwardButton.Margin = new Padding(0, 2, 0, 0);
        _reloadButton.Margin = new Padding(0, 2, 0, 0);
        _backButton.Click += (_, _) => GoBack();
        _forwardButton.Click += (_, _) => GoForward();
        _reloadButton.Click += (_, _) => ReloadPage();
        _backButton.Enabled = false;
        _forwardButton.Enabled = false;
        navFlow.Controls.Add(_backButton);
        navFlow.Controls.Add(_forwardButton);
        navFlow.Controls.Add(_reloadButton);
        table.Controls.Add(navFlow, 0, 0);

        _omnibox.Dock = DockStyle.Fill;
        _omnibox.Margin = new Padding(6, 0, 6, 0);
        _omnibox.Submitted += (_, _) => NavigateToAddress();
        table.Controls.Add(_omnibox, 1, 0);

        var rightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Color.White,
        };

        _starButton.Text = "☆";
        _starButton.Font = new Font("Segoe UI Symbol", 14F);
        _starButton.FlatStyle = FlatStyle.Flat;
        _starButton.FlatAppearance.BorderSize = 0;
        _starButton.BackColor = Color.Transparent;
        _starButton.ForeColor = Color.FromArgb(95, 99, 104);
        _starButton.Size = new Size(32, 32);
        _starButton.Margin = new Padding(0, 2, 2, 0);
        _starButton.Cursor = Cursors.Hand;
        _starButton.TabStop = false;
        _starButton.Click += (_, _) => ToggleBookmark();
        rightFlow.Controls.Add(_starButton);

        _engineCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _engineCombo.FlatStyle = FlatStyle.Flat;
        _engineCombo.Font = new Font("Microsoft YaHei UI", 9F);
        _engineCombo.Width = 104;
        _engineCombo.Margin = new Padding(0, 4, 6, 0);
        foreach (var engine in UrlResolver.SearchEngines.Keys)
        {
            _engineCombo.Items.Add(engine);
        }
        _engineCombo.SelectedItem = _searchEngine;
        _engineCombo.SelectedIndexChanged += (_, _) => OnEngineChanged();
        rightFlow.Controls.Add(_engineCombo);

        _menuButton.Text = "⋮";
        _menuButton.Font = new Font("Segoe UI Symbol", 12F);
        _menuButton.FlatStyle = FlatStyle.Flat;
        _menuButton.FlatAppearance.BorderSize = 0;
        _menuButton.BackColor = Color.Transparent;
        _menuButton.ForeColor = Color.FromArgb(95, 99, 104);
        _menuButton.Size = new Size(34, 34);
        _menuButton.Margin = new Padding(0, 2, 0, 0);
        _menuButton.Cursor = Cursors.Hand;
        _menuButton.TabStop = false;
        _menuButton.Click += (_, _) => ShowMenu();
        rightFlow.Controls.Add(_menuButton);
        table.Controls.Add(rightFlow, 2, 0);

        toolbar.Controls.Add(table);
        return toolbar;
    }

    private void BuildFindBar()
    {
        var layout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = Padding.Empty,
            Margin = Padding.Empty,
            BackColor = Color.White,
        };
        _findEdit.Width = 280;
        _findEdit.PlaceholderText = "在网页中查找";
        _findEdit.Margin = new Padding(0, 2, 6, 0);
        _findEdit.TextChanged += (_, _) => FindText(true);
        _findEdit.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                FindText(!e.Shift);
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                HideFind();
            }
        };
        layout.Controls.Add(_findEdit);

        layout.Controls.Add(MakeTextButton("上一个", () => FindText(false)));
        layout.Controls.Add(MakeTextButton("下一个", () => FindText(true)));
        _findLabel.AutoSize = true;
        _findLabel.Margin = new Padding(8, 8, 0, 0);
        _findLabel.ForeColor = Color.FromArgb(95, 99, 104);
        layout.Controls.Add(_findLabel);
        layout.Controls.Add(MakeTextButton("关闭", HideFind));
        _findBar.Controls.Add(layout);
        _findBar.Visible = false;
    }

    private static Button MakeTextButton(string text, Action action)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 2, 6, 0),
        };
        button.Click += (_, _) => action();
        return button;
    }

    private void ShowMenu()
    {
        var menu = new ContextMenuStrip
        {
            Font = new Font("Microsoft YaHei UI", 9F),
            ShowImageMargin = false,
        };
        menu.Items.Add("新建标签页    Ctrl+T", null, (_, _) => AddTab());
        menu.Items.Add("关闭当前标签页    Ctrl+W", null, (_, _) => CloseActiveTab());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("收藏 / 取消收藏    Ctrl+D", null, (_, _) => ToggleBookmark());
        menu.Items.Add("书签管理器    Ctrl+Shift+O", null, (_, _) => OpenBookmarks());
        menu.Items.Add("历史记录    Ctrl+H", null, (_, _) => OpenHistory());
        menu.Items.Add("下载内容    Ctrl+J", null, (_, _) => OpenDownloads());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("在网页中查找    Ctrl+F", null, (_, _) => ShowFind());
        menu.Items.Add("开发者工具    F12", null, (_, _) => ToggleDevTools());
        menu.Items.Add("全屏    F11", null, (_, _) => ToggleFullScreen());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("导入浏览器数据…", null, (_, _) => OpenImportBrowserData());
        menu.Items.Add("设置", null, (_, _) => OpenSettings());
        menu.Items.Add("退出", null, (_, _) => Close());
        menu.Show(_menuButton, new Point(0, _menuButton.Height));
    }

    private void OpenBookmarks()
    {
        using var dialog = new BookmarkManagerDialog(this);
        dialog.ShowDialog(this);
    }

    private void OpenHistory()
    {
        using var dialog = new HistoryDialog(this);
        dialog.ShowDialog(this);
    }

    private void OpenDownloads()
    {
        using var dialog = new DownloadsDialog(_downloads);
        dialog.ShowDialog(this);
    }

    private void OpenSettings()
    {
        using var dialog = new SettingsDialog(this);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            ApplySettingsFromAppData();
        }
    }

    private void OpenImportBrowserData()
    {
        using var dialog = new ImportBrowserDataDialog();
        dialog.ShowDialog(this);
    }

    public void ApplySettingsFromAppData()
    {
        _searchEngine = UrlResolver.SearchEngines.ContainsKey(AppData.Settings.SearchEngine)
            ? AppData.Settings.SearchEngine
            : UrlResolver.DefaultEngine;
        if (_engineCombo.SelectedItem?.ToString() != _searchEngine)
        {
            _engineCombo.SelectedItem = _searchEngine;
        }
        UpdatePlaceholder();
        ApplyBookmarksVisibility();
        RefreshBookmarksBar();
        UpdateStar();
        var active = _active;
        if (active != null && (active.Address.Length == 0 || active.Address == "about:blank"))
        {
            LoadStartPage(active.Browser);
        }
    }

    private void ApplyBookmarksVisibility()
    {
        var visible = AppData.Settings.ShowBookmarksBar;
        _bookmarksRow.Height = visible ? BookmarksHeight : 0;
        _bookmarksBar.Visible = visible;
    }

    private void UpdatePlaceholder()
    {
        _omnibox.Placeholder = $"使用 {_searchEngine} 搜索或输入网址";
    }

    private void OnEngineChanged()
    {
        if (_engineCombo.SelectedItem is not string engine || engine == _searchEngine)
        {
            return;
        }
        _searchEngine = engine;
        AppData.Settings.SearchEngine = engine;
        AppData.SaveSettings();
        UpdatePlaceholder();
        var active = _active;
        if (active != null && (active.Address.Length == 0 || active.Address == "about:blank"))
        {
            LoadStartPage(active.Browser);
        }
    }

    private void OnBookmarksChanged(object sender, EventArgs e)
    {
        RunOnUi(() =>
        {
            RefreshBookmarksBar();
            UpdateStar();
        });
    }

    private void RefreshBookmarksBar()
    {
        _bookmarksBar.SuspendLayout();
        _bookmarksBar.Controls.Clear();
        foreach (var bookmark in AppData.Bookmarks)
        {
            var button = new Button
            {
                Text = bookmark.Title,
                AutoSize = true,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(60, 64, 67),
                BackColor = Color.White,
                Margin = new Padding(0, 0, 4, 0),
                Tag = bookmark,
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (_, _) => OpenUrlInNewTab(bookmark.Url);
            _bookmarksBar.Controls.Add(button);
        }
        if (AppData.Bookmarks.Count == 0)
        {
            var empty = new Label
            {
                Text = "收藏网页后会显示在这里",
                AutoSize = true,
                ForeColor = Color.FromArgb(128, 134, 139),
                Margin = new Padding(4, 7, 0, 0),
            };
            _bookmarksBar.Controls.Add(empty);
        }
        _bookmarksBar.ResumeLayout();
    }

    private void UpdateStar()
    {
        if (_starUpdating)
        {
            return;
        }
        var url = _active?.Address ?? string.Empty;
        var bookmarked = !string.IsNullOrEmpty(url) && AppData.IsBookmarked(url);
        _starUpdating = true;
        _starButton.Text = bookmarked ? "★" : "☆";
        _starButton.ForeColor = bookmarked
            ? Color.FromArgb(244, 180, 0)
            : Color.FromArgb(95, 99, 104);
        _starUpdating = false;
    }

    private void ToggleBookmark()
    {
        var entry = _active;
        if (entry == null || string.IsNullOrWhiteSpace(entry.Address) || entry.Address == "about:blank")
        {
            return;
        }
        var added = AppData.ToggleBookmark(entry.Address, entry.Title);
        RefreshBookmarksBar();
        UpdateStar();
        Text = added ? "已收藏 - Aurora CEF" : "已取消收藏 - Aurora CEF";
        var timer = new System.Windows.Forms.Timer { Interval = 1500 };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            timer.Dispose();
            UpdateWindowTitle();
        };
        timer.Start();
    }

    private TabEntry AddTab(string url = null, bool focusAddress = true, bool background = false)
    {
        var browser = new ChromiumWebBrowser("about:blank")
        {
            Dock = DockStyle.Fill,
            Visible = false,
        };
        var header = new TabHeader { Title = "新标签页" };
        var entry = new TabEntry
        {
            Header = header,
            Browser = browser,
        };

        _browserHost.Controls.Add(browser);
        InsertTabHeader(header);
        _tabs.Add(entry);

        header.Activated += (_, _) => ActivateTab(entry);
        header.CloseRequested += (_, _) => CloseTab(entry);

        browser.TitleChanged += (_, e) => RunOnUi(() =>
        {
            entry.Title = string.IsNullOrWhiteSpace(e.Title) ? "新标签页" : e.Title;
            header.Title = entry.Title;
            header.Invalidate();
            if (entry == _active)
            {
                UpdateWindowTitle();
                UpdateStar();
            }
            RecordHistory(entry);
        });
        browser.AddressChanged += (_, e) => RunOnUi(() =>
        {
            var address = e.Address ?? string.Empty;
            entry.Address = address;
            if (entry == _active)
            {
                _omnibox.Address = address == "about:blank" || address.StartsWith("data:text/html", StringComparison.OrdinalIgnoreCase)
                    ? string.Empty
                    : address;
                UpdateStar();
            }
        });
        browser.LoadingStateChanged += (_, e) => RunOnUi(() =>
        {
            entry.Loading = e.IsLoading;
            entry.CanGoBack = e.CanGoBack;
            entry.CanGoForward = e.CanGoForward;
            if (entry == _active)
            {
                _backButton.Enabled = e.CanGoBack;
                _forwardButton.Enabled = e.CanGoForward;
            }
            if (!e.IsLoading)
            {
                RecordHistory(entry);
            }
        });
        browser.KeyboardHandler = new BrowserKeyboardHandler(this);
        browser.LifeSpanHandler = new BrowserLifeSpanHandler(this);
        browser.DownloadHandler = _downloads;

        if (!background)
        {
            ActivateTab(entry);
        }
        else
        {
            header.Selected = false;
            browser.Visible = false;
        }

        var initialLoaded = false;
        void LoadInitialPage()
        {
            if (initialLoaded || browser.IsDisposed)
            {
                return;
            }
            initialLoaded = true;
            if (!string.IsNullOrWhiteSpace(url))
            {
                browser.Load(UrlResolver.Resolve(url, _searchEngine));
            }
            else
            {
                LoadStartPage(browser);
            }
        }

        if (browser.IsBrowserInitialized)
        {
            LoadInitialPage();
        }
        else
        {
            browser.IsBrowserInitializedChanged += (_, _) => RunOnUi(() =>
            {
                if (browser.IsBrowserInitialized)
                {
                    LoadInitialPage();
                }
            });
        }

        if (!background)
        {
            if (focusAddress)
            {
                _omnibox.Focus();
                _omnibox.SelectAll();
            }
            else
            {
                browser.Focus();
            }
        }
        return entry;
    }

    private void InsertTabHeader(TabHeader header)
    {
        _tabsFlow.Controls.Add(header);
        if (_tabsFlow.Controls.Count >= 2)
        {
            _tabsFlow.Controls.SetChildIndex(header, _tabsFlow.Controls.Count - 2);
        }
    }

    private void LoadStartPage(ChromiumWebBrowser browser)
    {
        var html = StartPage.Build(_searchEngine);
        browser.Load("data:text/html;charset=utf-8," + Uri.EscapeDataString(html));
    }

    private void RecordHistory(TabEntry entry)
    {
        if (entry == null || entry.Loading || string.IsNullOrWhiteSpace(entry.Title))
        {
            return;
        }
        if (entry.Address.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || entry.Address.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            AppData.AddHistory(entry.Address, entry.Title);
        }
    }

    private void ActivateTab(TabEntry entry)
    {
        if (entry == null || entry == _active)
        {
            return;
        }
        if (_active != null)
        {
            _active.Browser.Visible = false;
            _active.Header.Selected = false;
        }
        _active = entry;
        entry.Header.Selected = true;
        entry.Browser.Visible = true;
        entry.Browser.BringToFront();
        _omnibox.Address = entry.Address == "about:blank" || entry.Address.StartsWith("data:text/html", StringComparison.OrdinalIgnoreCase)
            ? string.Empty
            : entry.Address;
        _backButton.Enabled = entry.CanGoBack;
        _forwardButton.Enabled = entry.CanGoForward;
        UpdateWindowTitle();
        UpdateStar();
        entry.Browser.Focus();
    }

    private void CloseTab(TabEntry entry)
    {
        if (entry == null)
        {
            return;
        }
        var index = _tabs.IndexOf(entry);
        if (index < 0)
        {
            return;
        }
        var wasActive = entry == _active;
        _tabs.RemoveAt(index);
        _tabsFlow.Controls.Remove(entry.Header);
        _browserHost.Controls.Remove(entry.Browser);
        entry.Browser.Dispose();
        entry.Header.Dispose();

        if (_tabs.Count == 0)
        {
            Close();
            return;
        }
        if (wasActive)
        {
            _active = null;
            ActivateTab(_tabs[Math.Min(index, _tabs.Count - 1)]);
        }
    }

    private void CloseActiveTab()
    {
        if (_active != null)
        {
            CloseTab(_active);
        }
    }

    private void NavigateToAddress()
    {
        if (_active == null)
        {
            AddTab();
            return;
        }
        var target = UrlResolver.Resolve(_omnibox.Address, _searchEngine);
        _omnibox.Address = target;
        _active.Browser.Load(target);
        _active.Browser.Focus();
    }

    private void GoBack()
    {
        if (_active?.CanGoBack == true)
        {
            _active.Browser.Back();
        }
    }

    private void GoForward()
    {
        if (_active?.CanGoForward == true)
        {
            _active.Browser.Forward();
        }
    }

    private void ReloadPage()
    {
        _active?.Browser.Reload();
    }

    private void ToggleDevTools()
    {
        try
        {
            _active?.Browser.ShowDevTools();
        }
        catch
        {
        }
    }

    private void ToggleFullScreen()
    {
        if (FormBorderStyle == FormBorderStyle.None)
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            WindowState = FormWindowState.Normal;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
        }
    }

    private void ShowFind()
    {
        _findRow.Height = FindHeight;
        _findBar.Visible = true;
        _findEdit.Focus();
        _findEdit.SelectAll();
        FindText(true);
    }

    private void HideFind()
    {
        _findRow.Height = 0;
        _findBar.Visible = false;
        try
        {
            _active?.Browser.GetBrowser()?.StopFinding(true);
        }
        catch
        {
        }
        _active?.Browser.Focus();
    }

    private void FindText(bool forward)
    {
        var text = _findEdit.Text;
        if (string.IsNullOrEmpty(text) || _active == null)
        {
            _findLabel.Text = string.Empty;
            return;
        }
        _active.Browser.Find(text, false, forward, true);
    }

    private void UpdateWindowTitle()
    {
        var title = _active?.Title;
        Text = string.IsNullOrWhiteSpace(title) ? "Aurora CEF" : $"{title} - Aurora CEF";
    }

    private void RunOnUi(Action action)
    {
        if (IsDisposed || Disposing)
        {
            return;
        }
        if (InvokeRequired)
        {
            BeginInvoke(action);
        }
        else
        {
            action();
        }
    }

    public void OpenUrlInNewTab(string url) => AddTab(url, focusAddress: false);

    public void ShortcutNewTab() => AddTab();

    public void ShortcutCloseTab() => CloseActiveTab();

    public void ShortcutReload() => ReloadPage();

    public void ShortcutFocusAddress()
    {
        _omnibox.Focus();
        _omnibox.SelectAll();
    }

    public void ShortcutBack() => GoBack();

    public void ShortcutForward() => GoForward();

    public void ShortcutNextTab(int direction)
    {
        if (_tabs.Count < 2 || _active == null)
        {
            return;
        }
        var index = _tabs.IndexOf(_active);
        index = (index + direction + _tabs.Count) % _tabs.Count;
        ActivateTab(_tabs[index]);
    }

    public void ShortcutDevTools() => ToggleDevTools();

    public void ShortcutBookmark() => ToggleBookmark();

    public void ShortcutFind() => ShowFind();

    public void ShortcutHistory() => OpenHistory();

    public void ShortcutDownloads() => OpenDownloads();

    public void ShortcutBookmarks() => OpenBookmarks();

    public void ShortcutFullScreen() => ToggleFullScreen();

    public bool PreFilterMessage(ref Message m)
    {
        if (m.Msg != 0x0100 && m.Msg != 0x0104)
        {
            return false;
        }

        var key = (Keys)m.WParam;
        var mods = Control.ModifierKeys;
        var control = (mods & Keys.Control) != 0;
        var alt = (mods & Keys.Alt) != 0;
        var shift = (mods & Keys.Shift) != 0;

        if (control && key == Keys.T)
        {
            AddTab();
            return true;
        }
        if (control && key == Keys.W)
        {
            CloseActiveTab();
            return true;
        }
        if (control && key == Keys.L)
        {
            ShortcutFocusAddress();
            return true;
        }
        if (control && key == Keys.D)
        {
            ToggleBookmark();
            return true;
        }
        if (control && key == Keys.H)
        {
            OpenHistory();
            return true;
        }
        if (control && key == Keys.J)
        {
            OpenDownloads();
            return true;
        }
        if (control && key == Keys.F)
        {
            ShowFind();
            return true;
        }
        if (control && shift && key == Keys.O)
        {
            OpenBookmarks();
            return true;
        }
        if (key == Keys.F5 || (control && key == Keys.R))
        {
            ReloadPage();
            return true;
        }
        if (key == Keys.F11)
        {
            ToggleFullScreen();
            return true;
        }
        if (key == Keys.F12)
        {
            ToggleDevTools();
            return true;
        }
        if (control && key == Keys.Tab)
        {
            ShortcutNextTab(shift ? -1 : 1);
            return true;
        }
        if (alt && key == Keys.Left)
        {
            GoBack();
            return true;
        }
        if (alt && key == Keys.Right)
        {
            GoForward();
            return true;
        }
        return false;
    }

    private void OnFormClosing(object sender, FormClosingEventArgs e)
    {
        AppData.Settings.WindowWidth = Width;
        AppData.Settings.WindowHeight = Height;
        AppData.Settings.SessionUrls = _tabs
            .Select(entry => entry.Address)
            .Where(address => !string.IsNullOrWhiteSpace(address)
                && address != "about:blank"
                && !address.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            .ToList();
        AppData.SaveSettings();
    }
}
