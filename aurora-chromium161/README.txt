Aurora Chromium 161
====================

独立便携浏览器，使用 Chromium 161.0.8200.0。

目录结构
--------
chrome-win\                     Chromium 161 本体
home\index.html                 Aurora 起始页
profile\                        本浏览器专用配置、Cookie、缓存、书签
启动 Aurora Chromium 161.bat    启动器

启动
----
双击“启动 Aurora Chromium 161.bat”。

启动器会使用 profile 目录作为独立用户数据目录，并打开 Aurora 起始页。
不会影响系统里已安装的 Chrome / Edge。

导入 Edge / Chrome / Firefox 数据
---------------------------------
双击“导入浏览器数据.bat”，会打开 Chromium 自带的导入页面
chrome://settings/importData，可选择 Edge、Chrome 或 Firefox 导入书签等数据。
（Chromium 原生界面，导入功能由 Chromium 提供。）

版本
----
Chromium 161.0.8200.0
来源：npmmirror chromium-browser-snapshots Win_x64 revision 1762220
https://registry.npmmirror.com/-/binary/chromium-browser-snapshots/Win_x64/1762220/chrome-win.zip

重要说明
--------
1. 这是 Chromium 原生界面，不是 Aurora Next 的自绘 UI。
   Chromium 161 无法嵌入 PyQt/QtWebEngine；PyQt6 的 QtWebEngine 目前是
   Chromium 140（Aurora Next 项目）。
2. 这是 Chromium 快照版，不包含 Google 服务、专有编解码器和自动更新。
3. 新标签页仍使用 Chromium 默认页；启动时会打开 Aurora 起始页。
4. 删除 profile 目录即可重置浏览器数据。
5. 如果启动时提示沙盒无法访问程序目录（部分受限环境），可临时在启动器
   chrome.exe 后面加 --no-sandbox 测试，但不建议日常使用。
