using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace AuroraCef;

public enum NavKind
{
    Back,
    Forward,
    Reload,
    NewTab,
    Theme,
}

public sealed class NavButton : Control
{
    private bool _hover;

    public NavKind Kind { get; }

    public NavButton(NavKind kind)
    {
        Kind = kind;
        Size = new Size(32, 32);
        Cursor = Cursors.Hand;
        TabStop = false;
        SetStyle(
            ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.SupportsTransparentBackColor,
            true);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_hover && Enabled)
        {
            using var hoverBrush = new SolidBrush(AppTheme.Hover);
            g.FillEllipse(hoverBrush, 1, 1, Width - 2, Height - 2);
        }

        var color = Enabled ? AppTheme.Icon : AppTheme.IconDisabled;
        using var pen = new Pen(color, 2.0f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };

        var cx = Width / 2f;
        var cy = Height / 2f;

        switch (Kind)
        {
            case NavKind.Back:
                DrawArrow(g, pen, cx, cy, false);
                break;
            case NavKind.Forward:
                DrawArrow(g, pen, cx, cy, true);
                break;
            case NavKind.Reload:
                DrawReload(g, pen, color, cx, cy);
                break;
            case NavKind.NewTab:
                DrawPlus(g, pen, cx, cy);
                break;
            case NavKind.Theme:
                DrawTheme(g, pen, color, cx, cy);
                break;
        }
    }

    private static void DrawArrow(Graphics g, Pen pen, float cx, float cy, bool forward)
    {
        var direction = forward ? 1f : -1f;
        var tail = 7.5f * direction;
        g.DrawLine(pen, cx + tail, cy, cx - tail, cy);
        g.DrawLines(
            pen,
            new[]
            {
                new PointF(cx - 1.5f * direction, cy - 6.0f),
                new PointF(cx - 7.5f * direction, cy),
                new PointF(cx - 1.5f * direction, cy + 6.0f),
            });
    }

    private static void DrawReload(Graphics g, Pen pen, Color color, float cx, float cy)
    {
        var rect = new RectangleF(cx - 8, cy - 8, 16, 16);
        g.DrawArc(pen, rect, 35, 285);
        using var brush = new SolidBrush(color);
        g.FillPolygon(
            brush,
            new[]
            {
                new PointF(cx + 12.0f, cy - 11.0f),
                new PointF(cx + 12.5f, cy - 3.0f),
                new PointF(cx + 5.0f, cy - 6.5f),
            });
    }

    private static void DrawPlus(Graphics g, Pen pen, float cx, float cy)
    {
        const float arm = 5.5f;
        g.DrawLine(pen, cx - arm, cy, cx + arm, cy);
        g.DrawLine(pen, cx, cy - arm, cx, cy + arm);
    }

    private static void DrawTheme(Graphics g, Pen pen, Color color, float cx, float cy)
    {
        var rect = new RectangleF(cx - 7.5f, cy - 7.5f, 15, 15);
        g.DrawEllipse(pen, rect);
        using var brush = new SolidBrush(color);
        g.FillPie(brush, rect.X, rect.Y, rect.Width, rect.Height, 90, 180);
    }
}

public sealed class TabHeader : Control
{
    private bool _selected;
    private bool _hover;
    private bool _hoverClose;

    public string Title { get; set; } = "新标签页";
    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value)
            {
                return;
            }
            _selected = value;
            Invalidate();
        }
    }

    public event EventHandler Activated;
    public event EventHandler CloseRequested;

    public TabHeader()
    {
        Size = new Size(170, 36);
        Margin = new Padding(3, 4, 0, 0);
        Cursor = Cursors.Hand;
        TabStop = false;
        SetStyle(
            ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.SupportsTransparentBackColor
                | ControlStyles.Selectable,
            true);
    }

    private Rectangle CloseRect => new(Width - 27, (Height - 16) / 2, 16, 16);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var hoverClose = CloseRect.Contains(e.Location);
        if (_hoverClose != hoverClose)
        {
            _hoverClose = hoverClose;
            Invalidate(CloseRect);
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        _hoverClose = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            if (CloseRect.Contains(e.Location))
            {
                CloseRequested?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                Activated?.Invoke(this, EventArgs.Empty);
            }
        }
        base.OnMouseDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (Selected)
        {
            using var path = RoundedTop(ClientRectangle, 10);
            using var brush = new SolidBrush(AppTheme.TabSelected);
            g.FillPath(brush, path);
        }
        else if (_hover)
        {
            using var path = RoundedTop(ClientRectangle, 10);
            using var brush = new SolidBrush(AppTheme.TabHover);
            g.FillPath(brush, path);
        }

        var textRect = new Rectangle(12, 0, Width - 44, Height);
        TextRenderer.DrawText(
            g,
            Title,
            Font,
            textRect,
            AppTheme.Text,
            TextFormatFlags.Left
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix);

        var closeRect = CloseRect;
        if (_hoverClose)
        {
            using var hoverBrush = new SolidBrush(AppTheme.TabCloseHover);
            g.FillEllipse(hoverBrush, closeRect);
        }
        using var closePen = new Pen(AppTheme.Icon, 1.5f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
        };
        g.DrawLine(closePen, closeRect.Left + 4, closeRect.Top + 4, closeRect.Right - 4, closeRect.Bottom - 4);
        g.DrawLine(closePen, closeRect.Right - 4, closeRect.Top + 4, closeRect.Left + 4, closeRect.Bottom - 4);
    }

    private static GraphicsPath RoundedTop(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        var diameter = radius * 2;
        path.AddArc(rect.Left, rect.Top, diameter, diameter, 180, 90);
        path.AddArc(rect.Right - diameter, rect.Top, diameter, diameter, 270, 90);
        path.AddLine(rect.Right, rect.Top + radius, rect.Right, rect.Bottom);
        path.AddLine(rect.Right, rect.Bottom, rect.Left, rect.Bottom);
        path.AddLine(rect.Left, rect.Bottom, rect.Left, rect.Top + radius);
        path.CloseFigure();
        return path;
    }
}

public sealed class Omnibox : Panel
{
    private const int EmSetCueBanner = 0x1501;
    private readonly TextBox _textBox;
    private string _placeholder = "搜索或输入网址";

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

    public string Address
    {
        get => _textBox.Text;
        set => _textBox.Text = value;
    }

    public string Placeholder
    {
        get => _placeholder;
        set
        {
            _placeholder = value;
            if (_textBox.IsHandleCreated)
            {
                SendMessage(_textBox.Handle, EmSetCueBanner, (IntPtr)1, value);
            }
        }
    }

    public event EventHandler Submitted;

    public Omnibox()
    {
        BackColor = AppTheme.Omnibox;
        SetStyle(
            ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw,
            true);

        _textBox = new TextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = AppTheme.Omnibox,
            ForeColor = AppTheme.Text,
            Font = new Font("Microsoft YaHei UI", 10F),
        };
        _textBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Submitted?.Invoke(this, EventArgs.Empty);
            }
        };
        _textBox.Enter += (_, _) =>
        {
            _textBox.BackColor = AppTheme.OmniboxFocus;
            Invalidate();
        };
        _textBox.Leave += (_, _) =>
        {
            _textBox.BackColor = AppTheme.Omnibox;
            Invalidate();
        };
        _textBox.HandleCreated += (_, _) =>
            SendMessage(_textBox.Handle, EmSetCueBanner, (IntPtr)1, _placeholder);
        Controls.Add(_textBox);
        Height = 36;
    }

    public void ApplyTheme()
    {
        BackColor = AppTheme.Omnibox;
        _textBox.BackColor = _textBox.Focused ? AppTheme.OmniboxFocus : AppTheme.Omnibox;
        _textBox.ForeColor = AppTheme.Text;
        Invalidate();
    }

    public new void Focus()
    {
        _textBox.Focus();
    }

    public void SelectAll()
    {
        _textBox.SelectAll();
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        if (_textBox == null)
        {
            return;
        }
        _textBox.SetBounds(12, Math.Max(1, (Height - _textBox.PreferredHeight) / 2), Width - 24, _textBox.PreferredHeight);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        _textBox.Focus();
        base.OnMouseDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = RoundedRect(rect, 18);
        using var brush = new SolidBrush(_textBox.Focused ? AppTheme.OmniboxFocus : AppTheme.Omnibox);
        g.FillPath(brush, path);
        using var pen = new Pen(
            _textBox.Focused ? AppTheme.Accent : AppTheme.Omnibox);
        g.DrawPath(pen, path);
    }

    private static GraphicsPath RoundedRect(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

public sealed class EngineSelector : Control
{
    private readonly List<string> _items = new();
    private string _selected = string.Empty;
    private bool _hover;

    public event EventHandler SelectedItemChanged;

    public string SelectedItem
    {
        get => _selected;
        set
        {
            if (_selected == value)
            {
                return;
            }
            _selected = value ?? string.Empty;
            Invalidate();
        }
    }

    public EngineSelector()
    {
        Size = new Size(104, 32);
        Cursor = Cursors.Hand;
        TabStop = false;
        SetStyle(
            ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw,
            true);
    }

    public void AddItem(string item)
    {
        _items.Add(item);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }
        var menu = new ContextMenuStrip
        {
            Font = Font,
            ShowImageMargin = false,
            BackColor = AppTheme.Menu,
            ForeColor = AppTheme.Text,
        };
        foreach (var item in _items)
        {
            var entry = new ToolStripMenuItem(item)
            {
                Checked = item == _selected,
                ForeColor = AppTheme.Text,
                BackColor = AppTheme.Menu,
            };
            entry.Click += (_, _) =>
            {
                if (_selected != item)
                {
                    _selected = item;
                    Invalidate();
                    SelectedItemChanged?.Invoke(this, EventArgs.Empty);
                }
            };
            menu.Items.Add(entry);
        }
        menu.Show(this, new Point(0, Height));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = RoundedRect(rect, 8);
        using var background = new SolidBrush(_hover ? AppTheme.Hover : AppTheme.Omnibox);
        g.FillPath(background, path);

        var textRect = new Rectangle(10, 0, Width - 30, Height);
        TextRenderer.DrawText(
            g,
            _selected,
            Font,
            textRect,
            AppTheme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        var cx = Width - 15f;
        var cy = Height / 2f;
        using var pen = new Pen(AppTheme.Icon, 1.6f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };
        g.DrawLines(
            pen,
            new[]
            {
                new PointF(cx - 4, cy - 2),
                new PointF(cx, cy + 2),
                new PointF(cx + 4, cy - 2),
            });
    }

    private static GraphicsPath RoundedRect(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
