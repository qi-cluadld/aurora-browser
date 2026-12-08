using CefSharp;
using CefSharp.WinForms;

namespace AuroraCef;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var appData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AuroraCef");
        Directory.CreateDirectory(appData);

        var settings = new CefSettings
        {
            CachePath = Path.Combine(appData, "cache"),
            PersistSessionCookies = true,
            Locale = "zh-CN",
            AcceptLanguageList = "zh-CN,zh;q=0.9,en;q=0.8",
            LogSeverity = LogSeverity.Disable,
        };
        Cef.Initialize(settings);

        var args = Environment.GetCommandLineArgs();
        var startupUrl = args.Length > 1 ? args[1] : null;
        Application.Run(new MainForm(startupUrl));
        Cef.Shutdown();
    }
}
