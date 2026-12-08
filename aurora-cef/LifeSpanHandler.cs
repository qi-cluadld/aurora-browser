using CefSharp;

namespace AuroraCef;

public sealed class BrowserLifeSpanHandler : ILifeSpanHandler
{
    private readonly MainForm _form;

    public BrowserLifeSpanHandler(MainForm form)
    {
        _form = form;
    }

    public bool OnBeforePopup(
        IWebBrowser browserControl,
        IBrowser browser,
        IFrame frame,
        string targetUrl,
        string targetFrameName,
        WindowOpenDisposition targetDisposition,
        bool userGesture,
        IPopupFeatures popupFeatures,
        IWindowInfo windowInfo,
        IBrowserSettings browserSettings,
        ref bool noJavascriptAccess,
        out IWebBrowser newBrowser)
    {
        newBrowser = null;
        if (!string.IsNullOrWhiteSpace(targetUrl))
        {
            _form.BeginInvoke(new Action(() => _form.OpenUrlInNewTab(targetUrl)));
        }
        return true;
    }

    public void OnAfterCreated(IWebBrowser browserControl, IBrowser browser)
    {
    }

    public bool DoClose(IWebBrowser browserControl, IBrowser browser)
    {
        return false;
    }

    public void OnBeforeClose(IWebBrowser browserControl, IBrowser browser)
    {
    }
}
