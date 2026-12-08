# Aurora Browser

多版本 Chromium 桌面浏览器项目集合。包含 PyQt5、PyQt6、C# CefSharp 以及独立 Chromium 便携版四个版本。

| 目录 | 技术栈 | 内核 | 说明 |
| --- | --- | --- | --- |
| `aurora-pyqt5/` | Python + PyQt5 | Chromium 87 | 初代版本，功能完整但内核较旧 |
| `aurora-next/` | Python + PyQt6 | Chromium 140 | 自绘 Chrome 风格 UI，支持书签、历史、Edge/Chrome/Firefox 数据导入 |
| `aurora-cef/` | C# WinForms + CefSharp 156 | Chromium 156 | 真正嵌入式 Chromium，自绘标签栏/地址栏，功能最完整 |
| `aurora-chromium161/` | 独立 Chromium 便携版 | Chromium 161 | Chromium 原生界面 + Aurora 起始页/启动器 |

## 功能概览

- Chrome 风格自绘界面、圆角标签、地址栏、搜索切换
- 多标签页、前进后退、刷新、下载
- 书签、历史记录、设置、页内查找
- Edge / Chrome / Firefox 书签与历史记录导入
- 独立 Cookie/缓存、会话恢复、常用快捷键

## 构建

### aurora-pyqt5

```powershell
cd aurora-pyqt5
python -m venv .venv
.\.venv\Scripts\Activate.ps1
pip install -r requirements.txt
python main.py
```

### aurora-next

```powershell
cd aurora-next
python -m venv .venv
.\.venv\Scripts\Activate.ps1
pip install -r requirements.txt
python main.py
```

### aurora-cef

需要 .NET 8 SDK：

```powershell
cd aurora-cef
dotnet restore
dotnet build -c Release
dotnet run -c Release
```

### aurora-chromium161

该目录只包含 Aurora 起始页、启动器和说明；Chromium 二进制不在仓库中（体积约 1.1 GB）。请下载 Chromium 161 的 `chrome-win` 放到 `aurora-chromium161/chrome-win/`，然后运行启动器。

## 说明

- 仓库不包含虚拟环境、构建产物、exe、CEF/Chromium 二进制。
- 早期 PyQt5 版本使用 Chromium 87；需要现代网站兼容性请使用 `aurora-next` 或 `aurora-cef`。
- CefSharp 版本当前为 156；Chromium 161 为独立便携版，不作为嵌入式内核。
