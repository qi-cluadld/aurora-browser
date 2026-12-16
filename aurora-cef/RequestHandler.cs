using CefSharp;
using CefSharp.Handler;

namespace AuroraCef;

public sealed class BrowserRequestHandler : RequestHandler
{
    private readonly MainForm _form;

    public BrowserRequestHandler(MainForm form)
    {
        _form = form;
    }

    protected override bool OnBeforeBrowse(
        IWebBrowser chromiumWebBrowser,
        IBrowser browser,
        IFrame frame,
        IRequest request,
        bool userGesture,
        bool isRedirect)
    {
        if (request.Url.StartsWith("aurora://personalize", StringComparison.OrdinalIgnoreCase))
        {
            _form.OpenPersonalizeFromPage();
            return true;
        }
        return base.OnBeforeBrowse(chromiumWebBrowser, browser, frame, request, userGesture, isRedirect);
    }
}
