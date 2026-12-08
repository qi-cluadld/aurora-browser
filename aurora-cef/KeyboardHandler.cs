using CefSharp;

namespace AuroraCef;

public sealed class BrowserKeyboardHandler : IKeyboardHandler
{
    private readonly MainForm _form;

    public BrowserKeyboardHandler(MainForm form)
    {
        _form = form;
    }

    public bool OnPreKeyEvent(
        IWebBrowser browserControl,
        IBrowser browser,
        KeyType type,
        int windowsKeyCode,
        int nativeKeyCode,
        CefEventFlags modifiers,
        bool isSystemKey,
        ref bool isKeyboardShortcut)
    {
        if (type != KeyType.RawKeyDown && type != KeyType.KeyDown)
        {
            return false;
        }

        var control = (modifiers & CefEventFlags.ControlDown) != 0;
        var alt = (modifiers & CefEventFlags.AltDown) != 0;
        var shift = (modifiers & CefEventFlags.ShiftDown) != 0;

        Action action = null;
        if (control && windowsKeyCode == 0x54) // T
        {
            action = _form.ShortcutNewTab;
        }
        else if (control && windowsKeyCode == 0x57) // W
        {
            action = _form.ShortcutCloseTab;
        }
        else if (control && windowsKeyCode == 0x4C) // L
        {
            action = _form.ShortcutFocusAddress;
        }
        else if (control && windowsKeyCode == 0x52) // R
        {
            action = _form.ShortcutReload;
        }
        else if (control && windowsKeyCode == 0x44) // D
        {
            action = _form.ShortcutBookmark;
        }
        else if (control && windowsKeyCode == 0x48) // H
        {
            action = _form.ShortcutHistory;
        }
        else if (control && windowsKeyCode == 0x4A) // J
        {
            action = _form.ShortcutDownloads;
        }
        else if (control && windowsKeyCode == 0x46) // F
        {
            action = _form.ShortcutFind;
        }
        else if (control && shift && windowsKeyCode == 0x4F) // Shift+O
        {
            action = _form.ShortcutBookmarks;
        }
        else if (windowsKeyCode == 0x7A) // F11
        {
            action = _form.ShortcutFullScreen;
        }
        else if (windowsKeyCode == 0x74) // F5
        {
            action = _form.ShortcutReload;
        }
        else if (windowsKeyCode == 0x7B) // F12
        {
            action = _form.ShortcutDevTools;
        }
        else if (control && windowsKeyCode == 0x09) // Tab
        {
            action = () => _form.ShortcutNextTab(shift ? -1 : 1);
        }
        else if (alt && windowsKeyCode == 0x25) // Left
        {
            action = _form.ShortcutBack;
        }
        else if (alt && windowsKeyCode == 0x27) // Right
        {
            action = _form.ShortcutForward;
        }

        if (action == null)
        {
            return false;
        }

        isKeyboardShortcut = true;
        _form.BeginInvoke(action);
        return true;
    }

    public bool OnKeyEvent(
        IWebBrowser browserControl,
        IBrowser browser,
        KeyType type,
        int windowsKeyCode,
        int nativeKeyCode,
        CefEventFlags modifiers,
        bool isSystemKey)
    {
        return false;
    }
}
