using CefSharp;

namespace AuroraCef;

public static class StartPage
{
    public static string Build(string engine)
    {
        var baseUrl = UrlResolver.SearchEngines.TryGetValue(engine, out var value)
            ? value
            : UrlResolver.SearchEngines[UrlResolver.DefaultEngine];
        var name = System.Net.WebUtility.HtmlEncode(engine);
        var chromium = Cef.ChromiumVersion ?? "156";

        return """
<!doctype html>
<html lang="zh-CN">
<head>
<meta charset="utf-8">
<title>新标签页</title>
<style>
* { box-sizing: border-box; }
body { margin: 0; min-height: 100vh; display: flex; align-items: center; justify-content: center;
  font-family: "Microsoft YaHei UI", "Segoe UI", sans-serif; color: #202124;
  background: radial-gradient(circle at 18% 12%, #dbeafe 0, transparent 34%),
              radial-gradient(circle at 82% 88%, #dcfce7 0, transparent 36%), #f8fafc; }
main { width: min(640px, 86vw); text-align: center; }
.logo { width: 76px; height: 76px; margin: 0 auto 18px; border-radius: 22px;
  display: grid; place-items: center; color: white; font-size: 46px; font-weight: 700;
  background: linear-gradient(145deg, #1a73e8, #0b57d0); box-shadow: 0 10px 26px #1a73e833; }
h1 { margin: 0 0 8px; font-size: 28px; font-weight: 600; }
.sub { margin: 0 0 28px; color: #5f6368; font-size: 14px; }
form { display: flex; gap: 8px; }
input { flex: 1; height: 48px; border: 1px solid #dadce0; border-radius: 24px; padding: 0 20px;
  font-size: 15px; outline: none; background: white; box-shadow: 0 3px 14px #00000010; }
input:focus { border-color: #1a73e8; }
button { height: 48px; border: 0; border-radius: 24px; padding: 0 22px; background: #1a73e8;
  color: white; font-size: 14px; font-weight: 600; cursor: pointer; }
.hint { margin-top: 28px; color: #80868b; font-size: 12px; line-height: 1.8; }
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
</main>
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
""".Replace("__BASE__", baseUrl)
   .Replace("__ENGINE__", name)
   .Replace("__CHROMIUM__", chromium);
    }
}
