using System.Net;
using CefSharp;

namespace AuroraCef;

public static class StartPage
{
    public static readonly (string Id, string Name)[] Backgrounds =
    {
        ("aurora", "极光"),
        ("ocean", "海蓝"),
        ("forest", "森林"),
        ("sunset", "晚霞"),
        ("violet", "紫罗兰"),
        ("midnight", "午夜"),
        ("custom", "自定义图片"),
    };

    public static string Build(
        string engine,
        AppSettings settings,
        IReadOnlyList<BookmarkItem> bookmarks)
    {
        var baseUrl = UrlResolver.SearchEngines.TryGetValue(engine, out var value)
            ? value
            : UrlResolver.SearchEngines[UrlResolver.DefaultEngine];
        var name = WebUtility.HtmlEncode(engine);
        var chromium = Cef.ChromiumVersion ?? "156";

        var bgId = settings.StartBackground ?? "aurora";
        var (background, backgroundDark) = BuildBackground(bgId, settings.CustomBackgroundPath);
        var dark = AppTheme.IsDark || backgroundDark;

        var text = dark ? "#f1f3f4" : "#202124";
        var sub = dark ? "#c4c7cc" : "#5f6368";
        var hint = dark ? "#aeb3b9" : "#80868b";
        var inputBg = dark ? "rgba(41,42,45,.92)" : "rgba(255,255,255,.94)";
        var inputBorder = dark ? "rgba(255,255,255,.22)" : "#dadce0";
        var inputShadow = dark ? "rgba(0,0,0,.35)" : "rgba(0,0,0,.08)";
        var tileBg = dark ? "rgba(255,255,255,.12)" : "rgba(255,255,255,.68)";
        var tileHover = dark ? "rgba(255,255,255,.22)" : "rgba(255,255,255,.98)";
        var customizeBg = dark ? "rgba(30,32,36,.74)" : "rgba(255,255,255,.80)";
        var customizeBorder = dark ? "rgba(255,255,255,.18)" : "rgba(0,0,0,.10)";
        var accent = AppTheme.Hex(AppTheme.Accent);
        var accentDeep = AppTheme.Hex(AppTheme.AccentDeep);

        var shortcuts = BuildShortcuts(bookmarks, settings.ShowStartShortcuts);
        var customize = """
            <a class="customize" href="aurora://personalize" title="个性化">
              <span class="customize-icon">◐</span>个性化
            </a>
            """;

        return """
<!doctype html>
<html lang="zh-CN">
<head>
<meta charset="utf-8">
<title>新标签页</title>
<style>
* { box-sizing: border-box; }
html, body { height: 100%; }
body { margin: 0; min-height: 100vh; display: flex; align-items: center; justify-content: center;
  font-family: "Microsoft YaHei UI", "Segoe UI", sans-serif; color: __TEXT__;
  background: __BACKGROUND__; background-attachment: fixed; }
main { width: min(680px, 88vw); text-align: center; padding: 28px 0; }
.logo { width: 76px; height: 76px; margin: 0 auto 18px; border-radius: 22px;
  display: grid; place-items: center; color: white; font-size: 46px; font-weight: 700;
  background: linear-gradient(145deg, __ACCENT__, __ACCENT_DEEP__);
  box-shadow: 0 10px 26px __ACCENT_SHADOW__; }
h1 { margin: 0 0 8px; font-size: 28px; font-weight: 600; }
.sub { margin: 0 0 28px; color: __SUB__; font-size: 14px; }
form { display: flex; gap: 8px; }
input { flex: 1; height: 48px; border: 1px solid __INPUT_BORDER__; border-radius: 24px; padding: 0 20px;
  font-family: inherit; font-size: 15px; color: __TEXT__; outline: none; background: __INPUT_BG__;
  box-shadow: 0 3px 14px __INPUT_SHADOW__; }
input::placeholder { color: __HINT__; }
input:focus { border-color: __ACCENT__; }
button { height: 48px; border: 0; border-radius: 24px; padding: 0 22px; background: __ACCENT_DEEP__;
  color: white; font-family: inherit; font-size: 14px; font-weight: 600; cursor: pointer; }
button:hover { filter: brightness(1.06); }
.hint { margin-top: 26px; color: __HINT__; font-size: 12px; line-height: 1.8; }
.shortcuts { margin-top: 26px; display: grid; grid-template-columns: repeat(4, 1fr); gap: 10px; }
.shortcut { display: flex; flex-direction: column; align-items: center; gap: 7px; padding: 10px 4px;
  border-radius: 12px; color: __TEXT__; text-decoration: none; min-width: 0; }
.shortcut:hover { background: __TILE_HOVER__; }
.tile { width: 44px; height: 44px; border-radius: 13px; display: grid; place-items: center;
  background: __TILE_BG__; color: __ACCENT__; font-size: 19px; font-weight: 700;
  box-shadow: 0 2px 8px rgba(0,0,0,.08); }
.label { width: 100%; font-size: 12px; overflow: hidden; text-overflow: ellipsis;
  white-space: nowrap; text-align: center; }
.customize { position: fixed; right: 24px; bottom: 20px; display: inline-flex; align-items: center;
  gap: 7px; height: 36px; padding: 0 14px; border-radius: 18px; color: __TEXT__;
  background: __CUSTOMIZE_BG__; border: 1px solid __CUSTOMIZE_BORDER__; text-decoration: none;
  font-size: 13px; backdrop-filter: blur(8px); }
.customize:hover { filter: brightness(1.06); }
.customize-icon { font-size: 15px; color: __ACCENT__; }
</style>
</head>
<body>
<main>
  <div class="logo">A</div>
  <h1>Aurora CEF</h1>
  <p class="sub">Chromium __CHROMIUM__ · CefSharp</p>
  <form id="search">
    <input id="query" autofocus autocomplete="off" placeholder="使用 __ENGINE__ 搜索或输入网址">
    <button type="submit">搜索</button>
  </form>
  <div class="hint">Ctrl+L 地址栏 · Ctrl+T 新建标签 · Ctrl+W 关闭标签</div>
  __SHORTCUTS__
</main>
__CUSTOMIZE__
<script>
document.getElementById('search').addEventListener('submit', function (event) {
  event.preventDefault();
  var query = document.getElementById('query').value.trim();
  if (!query) return;
  if (/^[a-zA-Z][a-zA-Z0-9+.-]*:/.test(query)) { location.href = query; return; }
  if (/^[\w-]+(\.[\w-]+)+/.test(query)) { location.href = 'https://' + query; return; }
  location.href = '__BASE__' + encodeURIComponent(query);
});
</script>
</body>
</html>
"""
            .Replace("__BACKGROUND__", background)
            .Replace("__TEXT__", text)
            .Replace("__SUB__", sub)
            .Replace("__HINT__", hint)
            .Replace("__INPUT_BG__", inputBg)
            .Replace("__INPUT_BORDER__", inputBorder)
            .Replace("__INPUT_SHADOW__", inputShadow)
            .Replace("__TILE_BG__", tileBg)
            .Replace("__TILE_HOVER__", tileHover)
            .Replace("__CUSTOMIZE_BG__", customizeBg)
            .Replace("__CUSTOMIZE_BORDER__", customizeBorder)
            .Replace("__ACCENT__", accent)
            .Replace("__ACCENT_DEEP__", accentDeep)
            .Replace("__ACCENT_SHADOW__", accent + "33")
            .Replace("__SHORTCUTS__", shortcuts)
            .Replace("__CUSTOMIZE__", customize)
            .Replace("__BASE__", baseUrl)
            .Replace("__ENGINE__", name)
            .Replace("__CHROMIUM__", chromium);
    }

    private static (string Css, bool Dark) BuildBackground(string id, string customPath)
    {
        switch (id)
        {
            case "ocean":
                return ("linear-gradient(135deg, #dbeafe 0%, #bfdbfe 45%, #e0f2fe 100%)", false);
            case "forest":
                return ("linear-gradient(135deg, #dcfce7 0%, #bbf7d0 45%, #ecfccb 100%)", false);
            case "sunset":
                return ("linear-gradient(135deg, #ffe4e6 0%, #fed7aa 55%, #fef3c7 100%)", false);
            case "violet":
                return ("linear-gradient(135deg, #ede9fe 0%, #ddd6fe 50%, #fae8ff 100%)", false);
            case "midnight":
                return (
                    "radial-gradient(circle at 20% 15%, #1e3a8a 0, transparent 42%), " +
                    "radial-gradient(circle at 82% 86%, #4c1d95 0, transparent 46%), #0b1020",
                    true);
            case "custom":
                var custom = TryCustomImage(customPath);
                if (custom != null)
                {
                    return (
                        "linear-gradient(rgba(10,12,16,.38), rgba(10,12,16,.38)), " +
                        "url(\"" + custom + "\") center / cover no-repeat fixed",
                        true);
                }
                break;
        }

        var overlay = AppTheme.IsDark
            ? "linear-gradient(rgba(15,17,21,.76), rgba(15,17,21,.76)), "
            : string.Empty;
        return (
            overlay +
            "radial-gradient(circle at 18% 12%, #dbeafe 0, transparent 34%), " +
            "radial-gradient(circle at 82% 88%, #dcfce7 0, transparent 36%), #f8fafc",
            false);
    }

    private static string TryCustomImage(string path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return null;
            }
            var info = new FileInfo(path);
            if (info.Length > 12 * 1024 * 1024)
            {
                return null;
            }
            var mime = Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".webp" => "image/webp",
                ".gif" => "image/gif",
                ".bmp" => "image/bmp",
                _ => null,
            };
            if (mime == null)
            {
                return null;
            }
            var bytes = File.ReadAllBytes(path);
            return $"data:{mime};base64,{Convert.ToBase64String(bytes)}";
        }
        catch
        {
            return null;
        }
    }

    private static string BuildShortcuts(IReadOnlyList<BookmarkItem> bookmarks, bool enabled)
    {
        if (!enabled)
        {
            return string.Empty;
        }
        var items = bookmarks
            .Where(item => Uri.TryCreate(item.Url, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            .Take(8)
            .ToList();
        if (items.Count == 0)
        {
            return string.Empty;
        }

        var builder = new System.Text.StringBuilder();
        builder.Append("<div class=\"shortcuts\">");
        foreach (var bookmark in items)
        {
            var title = string.IsNullOrWhiteSpace(bookmark.Title) ? bookmark.Url : bookmark.Title.Trim();
            var letter = title[0].ToString().ToUpperInvariant();
            builder.Append("<a class=\"shortcut\" href=\"")
                .Append(WebUtility.HtmlEncode(bookmark.Url))
                .Append("\" title=\"")
                .Append(WebUtility.HtmlEncode(title))
                .Append("\"><span class=\"tile\">")
                .Append(WebUtility.HtmlEncode(letter))
                .Append("</span><span class=\"label\">")
                .Append(WebUtility.HtmlEncode(title))
                .Append("</span></a>");
        }
        builder.Append("</div>");
        return builder.ToString();
    }
}
