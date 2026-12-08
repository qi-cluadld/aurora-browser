# Aurora Next

基于 **PyQt6 + QtWebEngine** 的新项目，Chromium 内核版本为 **140**，用于替代旧 PyQt5 项目中过旧的 Chromium 87。

## 当前版本

- 项目版本：0.2.0
- QtWebEngine：6.140.0
- Chromium：**140.0.0.0**
- Python：3.12
- UI：Chrome 风格、微软雅黑

## 已打包

- 项目内：`D:\AuroraNext\dist\AuroraNext.exe`
- 工作区副本：`D:\浏览器\AuroraNext.exe`
- 单文件版约 192 MB；已实测可在中文路径下启动并加载 `https://example.com`

## 已实现

- Chrome 风格顶部标签栏（拖动排序、关闭按钮、新建标签）
- 后退、前进、刷新、地址栏
- 地址栏网址直达 / 搜索词自动识别
- 搜索引擎切换：Yandex、Google、Bing、Baidu、DuckDuckGo、Sogou
- 新标签页搜索主页（显示当前 Chromium 版本）
- 多标签页、`target="_blank"` 新标签页打开
- 持久化 Cookie、缓存、窗口大小和搜索引擎选择
- 下载时弹出保存位置
- **书签**：星标收藏、书签栏、书签管理器
- **历史记录**：自动记录、搜索、删除、清空
- **导入浏览器数据**：从 Edge / Chrome / Firefox 导入书签和历史记录
- 快捷键：`Ctrl+T`、`Ctrl+W`、`Ctrl+L`、`Ctrl+D`、`Ctrl+H`、`Ctrl+Shift+O`、`F5`、`Ctrl+R`、`Alt+←/→`、`Ctrl+Tab`、`Esc`

## 数据位置

- 书签：`%APPDATA%\AuroraNext\bookmarks.json`
- 历史：`%APPDATA%\AuroraNext\history.json`
- 导入入口：菜单 →「导入浏览器数据」

## 运行

源码需要放在纯英文路径（当前为 `D:\AuroraNext`）：

```powershell
cd D:\AuroraNext
.\.venv\Scripts\Activate.ps1
python main.py
```

也可以带起始地址：

```powershell
python main.py https://example.com
```

## 与旧项目的区别

| | 旧项目 | Aurora Next |
| --- | --- | --- |
| UI 框架 | PyQt5 | **PyQt6** |
| QtWebEngine | 5.15 | **6.140** |
| Chromium | 87 | **140** |
| 项目目录 | `D:\浏览器` | `D:\AuroraNext` |

旧项目中的书签、历史记录已迁移到 Aurora Next，并新增了从 Edge / Chrome / Firefox 导入数据的能力；下载管理器、设置页、无痕窗口等后续继续迁移。

## 后续可迁移功能

- 下载管理器
- 设置页（深色模式、代理、字体大小等）
- 无痕窗口、页内查找、开发者工具
