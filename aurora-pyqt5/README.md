# Aurora Browser（极光浏览器）2.0

基于 Python、PyQt5 和 QtWebEngine（Chromium 内核）的 Windows 桌面浏览器。界面采用 Chrome 风格，默认使用 Yandex 搜索。

![浏览器界面](screenshot.png)

## 功能

### 浏览与标签页

- 后退、前进、刷新、主页、停止加载、多标签页和标签拖动排序
- 地址栏支持网址直达和搜索词输入，自动区分公网域名、IP、localhost 和内网地址
- `target="_blank"` / `window.open()` 新标签页打开，支持弹窗拦截
- 新标签页包含搜索框和书签快捷方式
- 启动时可选择新标签页、主页或恢复上次会话
- 网页查找、页面缩放、全屏、查看源代码、打开本地文件、打印为 PDF
- 网页右键菜单和开发者工具

### 书签、历史与下载

- 地址栏星标收藏网页，书签栏快速打开
- 书签管理器支持搜索、添加、编辑、删除和新标签页打开
- 历史记录使用 SQLite 持久化，支持搜索、删除所选和清空
- 下载管理器显示进度、状态和保存位置，支持暂停、继续、取消、打开文件和所在文件夹
- 可设置固定下载目录，或每次下载前询问；同名文件不会直接覆盖

### 隐私、权限与外观

- 普通窗口共享持久化 Cookie 和缓存；无痕窗口使用独立临时 Profile，不写历史记录
- 摄像头、麦克风、地理位置、通知、屏幕共享等网站权限逐项询问，默认拒绝
- 可清除 Cookie、缓存和历史记录
- 可控制 JavaScript、图片加载和弹出式窗口
- 浅色 / 深色浏览器界面、默认网页缩放和默认字体大小
- 系统代理、直连或手动 HTTP 代理（代理修改后重启生效）
- 自绘 Chrome 风格导航图标和程序图标，界面默认使用微软雅黑，不使用宋体

## 直接使用已打包程序

- 单文件版：`D:\浏览器\AuroraBrowser.exe`，可放在中文路径下，首次启动需要解压，速度稍慢
- 目录版：`D:\AuroraBuild\dist\AuroraBrowser\AuroraBrowser.exe`，启动更快，但整个目录必须保持在纯英文路径下

本机构建环境：Python 3.12.10、PyQt5 5.15.11、PyQtWebEngine 5.15.7、PyInstaller 6.22.3。

## 常用快捷键

| 快捷键 | 功能 |
| --- | --- |
| `Ctrl+T` / `Ctrl+W` | 新建 / 关闭标签页 |
| `Ctrl+N` / `Ctrl+Shift+N` | 新窗口 / 无痕窗口 |
| `Ctrl+L` | 聚焦地址栏 |
| `Alt+←` / `Alt+→` | 后退 / 前进 |
| `F5` / `Ctrl+R` | 刷新 |
| `Ctrl+Tab` / `Ctrl+Shift+Tab` | 下一个 / 上一个标签页 |
| `Ctrl+1…8` / `Ctrl+9` | 切换到指定 / 最后一个标签页 |
| `Ctrl+Shift+T` | 恢复最近关闭的标签页 |
| `Ctrl+D` | 收藏 / 取消收藏当前网页 |
| `Ctrl+Shift+O` | 书签管理器 |
| `Ctrl+Shift+B` | 显示 / 隐藏书签栏 |
| `Ctrl+H` | 历史记录 |
| `Ctrl+J` | 下载内容 |
| `Ctrl+F` | 页内查找；`Esc` 关闭查找 |
| `Ctrl++` / `Ctrl+-` / `Ctrl+0` | 放大 / 缩小 / 重置缩放 |
| `Ctrl+P` | 打印为 PDF |
| `Ctrl+U` | 查看源代码 |
| `F12` / `Ctrl+Shift+I` | 开发者工具 |
| `F11` | 全屏 |
| `Ctrl+Shift+Delete` | 清除浏览数据 |

## 搜索引擎

设置 → 常规 → 默认搜索引擎，可选择：

| 名称 | 搜索 URL 格式 |
| --- | --- |
| Yandex（默认） | `https://yandex.com/search/?text={}` |
| Google | `https://www.google.com/search?q={}` |
| Bing | `https://www.bing.com/search?q={}` |
| Baidu | `https://www.baidu.com/s?wd={}` |
| DuckDuckGo | `https://duckduckgo.com/?q={}` |
| Sogou | `https://www.sogou.com/web?query={}` |

## 从源码运行

建议使用 **64 位 Python 3.11 或 3.12**。PyQt5 对 Python 3.13/3.14 的支持不完整。

```powershell
D:\Python312\python.exe -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
pip install -r requirements.txt
python main.py https://example.com
```

最小运行依赖：

```powershell
pip install PyQt5==5.15.11 PyQtWebEngine==5.15.7
```

源码由以下模块组成：

- `main.py`：主窗口、标签页、导航、权限、下载协调、无痕窗口和程序入口
- `browser_assets.py`：自绘图标、浅色/深色样式、新标签页和搜索引擎配置
- `browser_store.py`：书签 JSON 持久化和历史记录 SQLite 数据库
- `browser_dialogs.py`：书签、历史、下载管理器和设置界面

### 中文路径限制

Qt 5.15 的 QtWebEngine 对中文源码路径支持不完整。请在纯英文目录（例如 `D:\AuroraBuild`）运行和打包源码，不要直接从 `D:\浏览器` 构建。打包后的单文件 exe 可以放在中文路径下。

## 重新打包

把 `main.py`、三个 `browser_*.py` 模块、`requirements.txt`、`browser.spec` 和 `app.ico` 同步到 `D:\AuroraBuild`，然后执行：

```powershell
cd D:\AuroraBuild
.\.venv\Scripts\Activate.ps1

# 目录版
python -m PyInstaller --noconfirm --clean browser.spec

# 单文件版
python -m PyInstaller --noconfirm --clean --onefile --windowed --name AuroraBrowser --icon=app.ico main.py
```

目录版发布时必须复制整个 `dist\AuroraBrowser` 文件夹，不能只复制 exe。单文件版位于 `dist\AuroraBrowser.exe`。

## 数据与限制

- 书签、历史、Cookie、缓存和设置保存在当前 Windows 用户的应用数据目录中。
- 删除历史或 Cookie 前会要求确认；下载管理器的“清除记录”只移除列表，不删除磁盘文件。
- QtWebEngine 对应的 Chromium 版本较旧，不等同于最新版 Chrome。
- 不支持 Chrome 网上应用店扩展、Google 账号同步和 Chrome 原生密码管理器。
- 深色模式只改变浏览器界面和新标签页，网页颜色仍由网站决定。
