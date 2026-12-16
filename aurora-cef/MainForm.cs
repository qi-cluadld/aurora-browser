using System.Diagnostics;
using System.Runtime.InteropServices;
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
    private readonly TableLayoutPanel _root = new();
    private readonly Panel _tabStrip = new();
    private readonly Panel _toolbar = new();
    private readonly TableLayoutPanel _toolbarTable = new();
    private readonly FlowLayoutPanel _navFlow = new();
    private readonly FlowLayoutPanel _rightFlow = new();
    private readonly FlowLayoutPanel _findLayout = new();
    private readonly FlowLayoutPanel _tabsFlow = new();
    private readonly TableLayoutPanel _contentLayout = new();
    private readonly RowStyle _bookmarksRow = new(SizeType.Absolute, BookmarksHeight);
    private readonly RowStyle _findRow = new(SizeType.Absolute, 0);
    private readonly FlowLayoutPanel _bookmarksBar = new();
    private readonly Panel _findBar = new();
    private readonly TextBox _findEdit = new();
    private readonly Label _findLabel = new();
    private readonly Omnibox _omnibox = new();
    private readonly EngineSelector _engineCombo = new();
    private readonly NavButton _backButton = new(NavKind.Back);
    private readonly NavButton _forwardButton = new(NavKind.Forward);
    private readonly NavButton _reloadButton = new(NavKind.Reload);
    private readonly NavButton _newTabButton = new(NavKind.NewTab);
    private readonly NavButton _themeButton = new(NavKind.Theme);
    private readonly Button _menuButton = new();
    private readonly Button _starButton = new();
    private readonly List<Button> _findButtons = new();
    private readonly ToolTip _toolTip = new();
    private readonly DownloadManager _downloads;
    private string _searchEngine = UrlResolver.DefaultEngine;
    private bool _starUpdating;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd, int attribute, ref int value, int size);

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
        _root.Dock = DockStyle.Fill;
        _root.ColumnCount = 1;
        _root.RowCount = 3;
        _root.Margin = Padding.Empty;
        _root.Padding = Padding.Empty;
        _root.BackColor = AppTheme.Window;
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, TabStripHeight));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, ToolbarHeight));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(_root);

        _tabStrip.Dock = DockStyle.Fill;
        _tabStrip.Margin = Padding.Empty;
        _tabStrip.BackColor = AppTheme.TabStrip;
        _tabStrip.Padding = new Padding(8, 4, 8, 0);
        _tabsFlow.Dock = DockStyle.Fill;
        _tabsFlow.FlowDirection = FlowDirection.LeftToRight;
        _tabsFlow.WrapContents = false;
        _tabsFlow.AutoScroll = false;
        _tabsFlow.BackColor = Color.Transparent;
        _tabsFlow.Margin = Padding.Empty;
        _tabsFlow.Padding = Padding.Empty;
        _tabsFlow.Resize += (_, _) => LayoutTabs();
        _tabsFlow.MouseWheel += (_, e) => ShortcutNextTab(e.Delta < 0 ? 1 : -1);
        _tabStrip.Controls.Add(_tabsFlow);

        _newTabButton.Size = new Size(32, 32);
        _newTabButton.Margin = new Padding(4, 6, 0, 0);
        _newTabButton.BackColor = Color.Transparent;
        _newTabButton.Click += (_, _) => AddTab();
        _toolTip.SetToolTip(_newTabButton, "新建标签页 (Ctrl+T)");
        _tabsFlow.Controls.Add(_newTabButton);
        _root.Controls.Add(_tabStrip, 0, 0);

        _root.Controls.Add(BuildToolbar(), 0, 1);

        _contentLayout.Dock = DockStyle.Fill;
        _contentLayout.ColumnCount = 1;
        _contentLayout.RowCount = 3;
        _contentLayout.Margin = Padding.Empty;
        _contentLayout.Padding = Padding.Empty;
        _contentLayout.BackColor = AppTheme.Window;
        _contentLayout.RowStyles.Add(_bookmarksRow);
        _contentLayout.RowStyles.Add(_findRow);
        _contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _bookmarksBar.Dock = DockStyle.Fill;
        _bookmarksBar.Margin = Padding.Empty;
        _bookmarksBar.FlowDirection = FlowDirection.LeftToRight;
        _bookmarksBar.WrapContents = false;
        _bookmarksBar.AutoScroll = false;
        _bookmarksBar.BackColor = AppTheme.Window;
        _bookmarksBar.Padding = new Padding(8, 3, 8, 0);
        _contentLayout.Controls.Add(_bookmarksBar, 0, 0);

        _findBar.Dock = DockStyle.Fill;
        _findBar.Margin = Padding.Empty;
        _findBar.BackColor = AppTheme.Surface;
        _findBar.Padding = new Padding(10, 5, 10, 5);
        BuildFindBar();
        _contentLayout.Controls.Add(_findBar, 0, 1);

        _browserHost.Dock = DockStyle.Fill;
        _browserHost.Margin = Padding.Empty;
        _browserHost.BackColor = AppTheme.Window;
        _contentLayout.Controls.Add(_browserHost, 0, 2);
        _root.Controls.Add(_contentLayout, 0, 2);

        RefreshBookmarksBar();
        ApplyBookmarksVisibility();
        UpdatePlaceholder();
        UpdateStar();
        ApplyTheme();
    }

    private Control BuildToolbar()
    {
        _toolbar.Dock = DockStyle.Fill;
        _toolbar.Margin = Padding.Empty;
        _toolbar.BackColor = AppTheme.Window;
        _toolbar.Padding = new Padding(10, 7, 10, 7);
        _toolbarTable.Dock = DockStyle.Fill;
        _toolbarTable.ColumnCount = 3;
        _toolbarTable.RowCount = 1;
        _toolbarTable.Margin = Padding.Empty;
        _toolbarTable.Padding = Padding.Empty;
        _toolbarTable.BackColor = AppTheme.Window;
        _toolbarTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108));
        _toolbarTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _toolbarTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 246));
        _toolbarTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _navFlow.Dock = DockStyle.Fill;
        _navFlow.FlowDirection = FlowDirection.LeftToRight;
        _navFlow.WrapContents = false;
        _navFlow.Margin = Padding.Empty;
        _navFlow.Padding = Padding.Empty;
        _navFlow.BackColor = AppTheme.Window;
        _backButton.Margin = new Padding(0, 2, 0, 0);
        _forwardButton.Margin = new Padding(0, 2, 0, 0);
        _reloadButton.Margin = new Padding(0, 2, 0, 0);
        _backButton.Click += (_, _) => GoBack();
        _forwardButton.Click += (_, _) => GoForward();
        _reloadButton.Click += (_, _) => ReloadPage();
        _backButton.Enabled = false;
        _forwardButton.Enabled = false;
        _navFlow.Controls.Add(_backButton);
        _navFlow.Controls.Add(_forwardButton);
        _navFlow.Controls.Add(_reloadButton);
        _toolbarTable.Controls.Add(_navFlow, 0, 0);

        _omnibox.Dock = DockStyle.Fill;
        _omnibox.Margin = new Padding(6, 0, 6, 0);
        _omnibox.Submitted += (_, _) => NavigateToAddress();
        _toolbarTable.Controls.Add(_omnibox, 1, 0);

        _rightFlow.Dock = DockStyle.Fill;
        _rightFlow.FlowDirection = FlowDirection.LeftToRight;
        _rightFlow.WrapContents = false;
        _rightFlow.Margin = Padding.Empty;
        _rightFlow.Padding = Padding.Empty;
        _rightFlow.BackColor = AppTheme.Window;

        _themeButton.Size = new Size(32, 32);
        _themeButton.Margin = new Padding(0, 2, 2, 0);
        _themeButton.BackColor = Color.Transparent;
        _themeButton.Click += (_, _) => OpenPersonalize();
        _toolTip.SetToolTip(_themeButton, "个性化");
        _rightFlow.Controls.Add(_themeButton);

        _starButton.Text = "☆";
        _starButton.Font = new Font("Segoe UI Symbol", 14F);
        _starButton.FlatStyle = FlatStyle.Flat;
        _starButton.FlatAppearance.BorderSize = 0;
        _starButton.BackColor = Color.Transparent;
        _starButton.ForeColor = AppTheme.Icon;
        _starButton.Size = new Size(32, 32);
        _starButton.Margin = new Padding(0, 2, 2, 0);
        _starButton.Cursor = Cursors.Hand;
        _starButton.TabStop = false;
        _starButton.Click += (_, _) => ToggleBookmark();
        _toolTip.SetToolTip(_starButton, "收藏 / 取消收藏 (Ctrl+D)");
        _rightFlow.Controls.Add(_starButton);

        _engineCombo.Font = new Font("Microsoft YaHei UI", 9F);
        _engineCombo.Size = new Size(104, 32);
        _engineCombo.Margin = new Padding(0, 2, 6, 0);
        foreach (var engine in UrlResolver.SearchEngines.Keys)
        {
            _engineCombo.AddItem(engine);
        }
        _engineCombo.SelectedItem = _searchEngine;
        _engineCombo.SelectedItemChanged += (_, _) => OnEngineChanged();
        _rightFlow.Controls.Add(_engineCombo);

        _menuButton.Text = "⋮";
        _menuButton.Font = new Font("Segoe UI Symbol", 12F);
        _menuButton.FlatStyle = FlatStyle.Flat;
        _menuButton.FlatAppearance.BorderSize = 0;
        _menuButton.BackColor = Color.Transparent;
        _menuButton.ForeColor = AppTheme.Icon;
        _menuButton.Size = new Size(32, 32);
        _menuButton.Margin = new Padding(0, 2, 0, 0);
        _menuButton.Cursor = Cursors.Hand;
        _menuButton.TabStop = false;
        _menuButton.Click += (_, _) => ShowMenu();
        _toolTip.SetToolTip(_menuButton, "菜单");
        _rightFlow.Controls.Add(_menuButton);
        _toolbarTable.Controls.Add(_rightFlow, 2, 0);

        _toolbar.Controls.Add(_toolbarTable);
        return _toolbar;
    }

    private void BuildFindBar()
    {
        _findLayout.Dock = DockStyle.Fill;
        _findLayout.FlowDirection = FlowDirection.LeftToRight;
        _findLayout.WrapContents = false;
        _findLayout.Padding = Padding.Empty;
        _findLayout.Margin = Padding.Empty;
        _findLayout.BackColor = AppTheme.Surface;
        _findEdit.Width = 280;
        _findEdit.PlaceholderText = "在网页中查找";
        _findEdit.Margin = new Padding(0, 2, 6, 0);
        _findEdit.BackColor = AppTheme.Omnibox;
        _findEdit.ForeColor = AppTheme.Text;
        _findEdit.BorderStyle = BorderStyle.FixedSingle;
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
        _findLayout.Controls.Add(_findEdit);

        _findLayout.Controls.Add(MakeTextButton("上一个", () => FindText(false)));
        _findLayout.Controls.Add(MakeTextButton("下一个", () => FindText(true)));
        _findLabel.AutoSize = true;
        _findLabel.Margin = new Padding(8, 8, 0, 0);
        _findLabel.ForeColor = AppTheme.Muted;
        _findLayout.Controls.Add(_findLabel);
        _findLayout.Controls.Add(MakeTextButton("关闭", HideFind));
        _findBar.Controls.Add(_findLayout);
        _findBar.Visible = false;
    }

    private Button MakeTextButton(string text, Action action)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.Text,
            Margin = new Padding(0, 2, 6, 0),
        };
        button.FlatAppearance.BorderColor = AppTheme.Border;
        button.FlatAppearance.BorderSize = 1;
        button.Click += (_, _) => action();
        _findButtons.Add(button);
        return button;
    }

    private void ShowMenu()
    {
        var menu = new ContextMenuStrip
        {
            Font = new Font("Microsoft YaHei UI", 9F),
            ShowImageMargin = false,
            BackColor = AppTheme.Menu,
            ForeColor = AppTheme.Text,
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
        menu.Items.Add("个性化…", null, (_, _) => OpenPersonalize());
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

    public void OpenPersonalizeFromPage()
    {
        if (IsDisposed || Disposing)
        {
            return;
        }
        if (InvokeRequired)
        {
            BeginInvoke(new Action(OpenPersonalize));
            return;
        }
        OpenPersonalize();
    }

    private void OpenPersonalize()
    {
        using var dialog = new PersonalizeDialog(this);
        dialog.ShowDialog(this);
    }

    public void ApplySettingsFromAppData()
    {
        _searchEngine = UrlResolver.SearchEngines.ContainsKey(AppData.Settings.SearchEngine)
            ? AppData.Settings.SearchEngine
            : UrlResolver.DefaultEngine;
        if (_engineCombo.SelectedItem != _searchEngine)
        {
            _engineCombo.SelectedItem = _searchEngine;
        }
        UpdatePlaceholder();
        ApplyTheme();
        ApplyBookmarksVisibility();
        RefreshBookmarksBar();
        UpdateStar();
        foreach (var tab in _tabs.Where(IsStartPage).ToList())
        {
            LoadStartPage(tab.Browser);
        }
    }

    private static bool IsStartPage(TabEntry entry)
    {
        if (entry == null || string.IsNullOrEmpty(entry.Address) || entry.Address == "about:blank")
        {
            return true;
        }
        return entry.Address.StartsWith("data:text/html", StringComparison.OrdinalIgnoreCase);
    }

    private void ApplyTheme()
    {
        BackColor = AppTheme.Window;
        ForeColor = AppTheme.Text;
        _root.BackColor = AppTheme.Window;
        _tabStrip.BackColor = AppTheme.TabStrip;
        _tabsFlow.BackColor = Color.Transparent;
        _toolbar.BackColor = AppTheme.Window;
        _toolbarTable.BackColor = AppTheme.Window;
        _navFlow.BackColor = AppTheme.Window;
        _rightFlow.BackColor = AppTheme.Window;
        _contentLayout.BackColor = AppTheme.Window;
        _browserHost.BackColor = AppTheme.Window;
        _bookmarksBar.BackColor = AppTheme.Window;
        _findBar.BackColor = AppTheme.Surface;
        _findLayout.BackColor = AppTheme.Surface;
        _findEdit.BackColor = AppTheme.Omnibox;
        _findEdit.ForeColor = AppTheme.Text;
        _findLabel.ForeColor = AppTheme.Muted;
        foreach (var button in _findButtons)
        {
            button.BackColor = AppTheme.Surface;
            button.ForeColor = AppTheme.Text;
            button.FlatAppearance.BorderColor = AppTheme.Border;
        }
        _engineCombo.Invalidate();
        _menuButton.BackColor = Color.Transparent;
        _menuButton.ForeColor = AppTheme.Icon;
        _starButton.BackColor = Color.Transparent;
        _newTabButton.Invalidate();
        _themeButton.Invalidate();
        _backButton.Invalidate();
        _forwardButton.Invalidate();
        _reloadButton.Invalidate();
        foreach (var tab in _tabs)
        {
            tab.Header.Invalidate();
            tab.Browser.BackColor = AppTheme.Window;
        }
        _omnibox.ApplyTheme();
        RefreshBookmarksBar();
        UpdateStar();
        ApplyTitleBarTheme();
    }

    private void ApplyTitleBarTheme()
    {
        if (!IsHandleCreated)
        {
            return;
        }
        try
        {
            var value = AppTheme.IsDark ? 1 : 0;
            DwmSetWindowAttribute(Handle, 20, ref value, sizeof(int));
            DwmSetWindowAttribute(Handle, 19, ref value, sizeof(int));
        }
        catch
        {
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTitleBarTheme();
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
        foreach (var tab in _tabs.Where(IsStartPage).ToList())
        {
            LoadStartPage(tab.Browser);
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
                ForeColor = AppTheme.Text,
                BackColor = AppTheme.Window,
                Margin = new Padding(0, 0, 4, 0),
                Tag = bookmark,
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = AppTheme.Hover;
            button.Click += (_, _) => OpenUrlInNewTab(bookmark.Url);
            _bookmarksBar.Controls.Add(button);
        }
        if (AppData.Bookmarks.Count == 0)
        {
            var empty = new Label
            {
                Text = "收藏网页后会显示在这里",
                AutoSize = true,
                ForeColor = AppTheme.Subtle,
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
            : AppTheme.Icon;
        _starUpdating = false;
    }

    private void ToggleBookmark()
    {
        var entry = _active;
        if (entry == null || IsStartPage(entry))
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
            BackColor = AppTheme.Window,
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
        LayoutTabs();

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
        browser.RequestHandler = new BrowserRequestHandler(this);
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

    private void LayoutTabs()
    {
        if (_tabsFlow.ClientSize.Width <= 0 || _tabs.Count == 0)
        {
            return;
        }
        var plusWidth = _newTabButton.Width + _newTabButton.Margin.Horizontal + 4;
        var available = _tabsFlow.ClientSize.Width - plusWidth;
        var width = Math.Clamp(available / _tabs.Count - 3, 86, 170);
        foreach (var tab in _tabs)
        {
            tab.Header.Width = width;
        }
    }

    private void LoadStartPage(ChromiumWebBrowser browser)
    {
        var html = StartPage.Build(_searchEngine, AppData.Settings, AppData.Bookmarks);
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
        LayoutTabs();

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
