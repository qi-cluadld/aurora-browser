# Aurora CEF

Windows 桌面浏览器项目，使用 **C# WinForms + CefSharp 156**，真正把 Chromium 嵌入应用并自绘浏览器 UI。

## 内核

- CefSharp.WinForms.NETCore **156.0.300**
- Chromium **156.0.8078.80**
- .NET 8
- 平台：Windows x64

比 Aurora Next（PyQt6 QtWebEngine，Chromium 140）更新，并且是真正的嵌入式 Chromium，不是“Chromium 换启动页”。

## 已发布

- 便携版目录：`D:\AuroraCef\publish`
- 主程序：`D:\AuroraCef\publish\AuroraCef.exe`
- 工作区快捷方式：`D:\浏览器\Aurora CEF.lnk`
- 发布目录约 570 MB（自包含 .NET 8 + CEF 156 二进制）
- 已实测可加载 `https://example.com`，窗口标题为 `Example Domain - Aurora CEF`

## 当前功能

- 自绘 Chrome 风格标签栏：新建、关闭、切换
- 后退 / 前进 / 刷新 / 地址栏
- 地址栏网址直达与搜索词识别
- 搜索引擎切换：Yandex、Google、Bing、Baidu、DuckDuckGo、Sogou
- Aurora CEF 新标签页（带搜索框）
- **书签**：星标收藏、书签栏、书签管理器
- **历史记录**：自动记录、搜索、删除、清空
- **导入浏览器数据**：从 Edge / Chrome / Firefox 导入书签和历史记录
- **下载管理器**：进度、暂停/继续/取消、打开文件/文件夹
- **设置页**：搜索引擎、主页、启动方式、下载目录、书签栏
- **页内查找**：Ctrl+F，上一个/下一个
- **全屏、开发者工具**
- **个性化**：浅色 / 深色主题、4 种强调色、6 种新标签页渐变背景、自定义背景图片、起始页书签快捷方式
- **新标签页**：显示最多 8 个书签快捷方式，右下角“个性化”入口
- 自绘“新建标签页 +”按钮，与标签栏垂直居中对齐
- 2.1.1：去掉标签栏/工具栏默认外边距，修复标签标题偏低、刷新/导航图标与地址栏不居中的问题
- 独立 Cookie / 缓存目录
- 启动时可恢复上次会话
- `target=_blank` 新标签页打开
- 常用快捷键

## 后续可补充

- 无痕窗口
- 页面缩放、打印为 PDF、查看源代码
- 网站权限询问、清除浏览数据
- 代理设置

## 构建

本机 .NET 8 SDK 位于 `D:\Dotnet8`：

```powershell
D:\Dotnet8\dotnet.exe restore D:\AuroraCef\AuroraCef.csproj
D:\Dotnet8\dotnet.exe build D:\AuroraCef\AuroraCef.csproj -c Release
```

运行：

```powershell
D:\AuroraCef\bin\Release\net8.0-windows\win-x64\AuroraCef.exe
```

也可以带起始地址：

```powershell
AuroraCef.exe https://example.com
```

NuGet 使用华为云镜像 + NuGet 官方源，配置见 `nuget.config`。

## 发布便携版

```powershell
D:\Dotnet8\dotnet.exe publish D:\AuroraCef\AuroraCef.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=false -p:PublishReadyToRun=false `
  -o D:\AuroraCef\publish
```

发布目录中必须保留 CEF 的 DLL、`CefSharp.BrowserSubprocess.exe`、locales、resources 等文件，不能只复制 exe。

## MSI 安装包

- 安装包：`D:\AuroraCef\AuroraCef-2.1.1-x64.msi`
- 安装方式：**per-user**，不需要管理员权限
- 安装位置：`%LOCALAPPDATA%\Programs\Aurora CEF`
- 会创建开始菜单快捷方式，并写入“应用和功能”卸载项
- 已实测：静默安装、启动、卸载均正常

重新构建（以 2.1.1 为例）：

```powershell
# 安装 WiX 5（v7 需要接受 OSMF EULA，不建议）
D:\Dotnet8\dotnet.exe tool install wix --version 5.0.2 --tool-path D:\WiX5

# 先完成便携版发布，再构建 MSI
.\installer\build-msi.ps1 -Wix D:\WiX5\wix.exe
```

## 源码结构

- `Program.cs`：CEF 初始化、应用入口
- `MainForm.cs`：主窗口、标签页、导航、地址栏、菜单
- `Controls.cs`：自绘标签、导航按钮、圆角地址栏
- `UrlResolver.cs`：网址/搜索词解析与搜索引擎配置
- `StartPage.cs`：Aurora CEF 起始页

## 说明

- CefSharp 156 是当前可用的稳定嵌入式 Chromium 156；不是 Chromium 161。
- 本项目使用 CefSharp 官方 NuGet 包，CEF 二进制会随输出目录分发。
- 首次启动需要初始化 CEF，速度会比普通 WinForms 慢几秒。
