#!/usr/bin/env python3
# -*- coding: utf-8 -*-

import os
import re
import sys
from urllib.parse import quote_plus

import PyQt5
from PyQt5.QtCore import (
    QEvent,
    QObject,
    QSettings,
    QSize,
    QStandardPaths,
    Qt,
    QTimer,
    QUrl,
    pyqtSignal,
)
from PyQt5.QtGui import QDesktopServices, QFont, QFontDatabase, QKeySequence
from PyQt5.QtWidgets import (
    QAction,
    QApplication,
    QFileDialog,
    QHBoxLayout,
    QLabel,
    QLineEdit,
    QMainWindow,
    QMenu,
    QMessageBox,
    QProgressBar,
    QPushButton,
    QShortcut,
    QSizePolicy,
    QStackedWidget,
    QTabBar,
    QToolBar,
    QToolButton,
    QVBoxLayout,
    QWidget,
)

try:
    from PyQt5.QtWebEngineWidgets import (
        QWebEngineDownloadItem,
        QWebEnginePage,
        QWebEngineProfile,
        QWebEngineSettings,
        QWebEngineView,
    )
except ImportError:
    sys.stderr.write(
        "缺少 QtWebEngine 组件。请先执行：\n"
        "    pip install PyQt5 PyQtWebEngine\n"
    )
    raise

from browser_assets import (
    DEFAULT_SEARCH_ENGINE,
    SEARCH_ENGINES,
    build_stylesheet,
    make_app_icon,
    make_icon,
    new_tab_html,
)
from browser_dialogs import (
    BookmarkManagerDialog,
    DownloadsDialog,
    HistoryDialog,
    SettingsDialog,
)
from browser_store import BookmarkStore, HistoryStore, app_data_dir

APP_NAME = "Aurora Browser"
_ALLOWED_SCHEMES = {"http", "https", "file", "about", "data", "view-source"}
_DOMAIN_RE = re.compile(
    r"^(?:[A-Za-z0-9\u0080-\uffff]"
    r"(?:[A-Za-z0-9\u0080-\uffff-]{0,61}[A-Za-z0-9\u0080-\uffff])?\.)+"
    r"[A-Za-z\u0080-\uffff]{2,63}\.?$"
)
_HOSTNAME_RE = re.compile(r"^[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?$")
_IPV4_RE = re.compile(r"^\d{1,3}(?:\.\d{1,3}){3}$")


def _qurl(value):
    return QUrl(value, QUrl.TolerantMode)


def search_url(query, engine=None):
    name = engine if engine in SEARCH_ENGINES else DEFAULT_SEARCH_ENGINE
    return _qurl(SEARCH_ENGINES[name].format(quote_plus(query.strip())))


def _authority(value):
    authority = re.split(r"[/?#]", value, 1)[0]
    if "@" in authority:
        authority = authority.rsplit("@", 1)[1]
    return authority


def _host_name(value):
    authority = _authority(value)
    if authority.startswith("["):
        end = authority.find("]")
        return authority[: end + 1].lower() if end != -1 else authority.lower()
    host, separator, port = authority.rpartition(":")
    if separator and port.isdigit():
        return host.lower()
    return authority.lower()


def _looks_like_host(value):
    if not value or any(character.isspace() for character in value):
        return False
    authority = _authority(value)
    if not authority:
        return False
    if authority.startswith("["):
        return bool(re.fullmatch(r"\[[0-9A-Fa-f:.]+\](?::\d{1,5})?", authority))
    host, separator, port = authority.rpartition(":")
    if separator:
        if not host or not port.isdigit() or not 1 <= int(port) <= 65535:
            return False
    else:
        host = authority
        port = ""
    if host.lower() == "localhost":
        return True
    if _IPV4_RE.fullmatch(host):
        return all(0 <= int(part) <= 255 for part in host.split("."))
    if _DOMAIN_RE.fullmatch(host):
        return True
    return bool(port and _HOSTNAME_RE.fullmatch(host))


def _use_http_for(value):
    host = _host_name(value)
    if host in ("localhost", "[::1]") or host.endswith(".localhost"):
        return True
    if _IPV4_RE.fullmatch(host):
        parts = [int(part) for part in host.split(".")]
        return (
            parts[0] == 127
            or parts[0] == 10
            or (parts[0] == 192 and parts[1] == 168)
            or (parts[0] == 172 and 16 <= parts[1] <= 31)
        )
    return "." not in host


def resolve_input(text, engine=None):
    raw = (text or "").strip()
    if not raw:
        return search_url("", engine)
    if raw.startswith("//"):
        return _qurl("https:" + raw)
    scheme_match = re.match(r"^([A-Za-z][A-Za-z0-9+.-]*):", raw)
    if scheme_match and scheme_match.group(1).lower() in _ALLOWED_SCHEMES:
        return _qurl(raw)
    if re.match(r"^[A-Za-z]:[\\/]", raw) and os.path.exists(raw):
        return QUrl.fromLocalFile(raw)
    if _looks_like_host(raw):
        return _qurl(("http" if _use_http_for(raw) else "https") + "://" + raw)
    return search_url(raw, engine)


def settings_bool(settings, key, default=False):
    return str(settings.value(key, default)).lower() not in ("false", "0", "no", "off")


def unique_path(path):
    if not os.path.exists(path):
        return path
    directory, filename = os.path.split(path)
    stem, extension = os.path.splitext(filename)
    counter = 1
    while True:
        candidate = os.path.join(directory, "{} ({}){}".format(stem, counter, extension))
        if not os.path.exists(candidate):
            return candidate
        counter += 1


class DownloadManager(QObject):
    changed = pyqtSignal()

    def __init__(self, settings):
        super().__init__()
        self.settings = settings
        self.entries = []
        self.counter = 0

    def request(self, download, incognito=False):
        filename = os.path.basename(download.downloadFileName().replace("\\", "/"))
        filename = re.sub(r'[<>:"/\\|?*]', "_", filename).strip(" .") or "download"
        if settings_bool(self.settings, "download/ask", True):
            suggested = os.path.join(self.default_directory(), filename)
            path, _ = QFileDialog.getSaveFileName(
                QApplication.activeWindow(), "保存文件", suggested
            )
            if not path:
                download.cancel()
                return
        else:
            path = unique_path(os.path.join(self.default_directory(), filename))
        self.counter += 1
        entry = {
            "id": self.counter,
            "name": os.path.basename(path),
            "path": path,
            "received": 0,
            "total": 0,
            "state": "下载中",
            "item": download,
            "finished": False,
            "incognito": incognito,
        }
        self.entries.insert(0, entry)
        download.setPath(path)
        download.downloadProgress.connect(
            lambda received, total, item=entry: self._progress(item, received, total)
        )
        download.stateChanged.connect(
            lambda state, item=entry: self._state_changed(item, state)
        )
        download.accept()
        self.changed.emit()

    def default_directory(self):
        configured = str(self.settings.value("download/directory", "")).strip()
        directory = configured or QStandardPaths.writableLocation(
            QStandardPaths.DownloadLocation
        )
        if not directory:
            directory = os.path.join(os.path.expanduser("~"), "Downloads")
        os.makedirs(directory, exist_ok=True)
        return directory

    def _progress(self, entry, received, total):
        entry["received"] = received
        entry["total"] = total
        item = entry.get("item")
        if item is not None and item.isPaused():
            entry["state"] = "已暂停"
        self.changed.emit()

    def _state_changed(self, entry, state):
        if state == QWebEngineDownloadItem.DownloadCompleted:
            entry["state"] = "已完成"
            entry["finished"] = True
            entry["item"] = None
        elif state == QWebEngineDownloadItem.DownloadCancelled:
            entry["state"] = "已取消"
            entry["finished"] = True
            entry["item"] = None
        elif state == QWebEngineDownloadItem.DownloadInterrupted:
            entry["state"] = "已中断"
            entry["finished"] = True
            entry["item"] = None
        else:
            entry["state"] = "下载中"
        self.changed.emit()

    def pause(self, entry):
        if entry.get("item") is not None:
            entry["item"].pause()
            entry["state"] = "已暂停"
            self.changed.emit()

    def resume(self, entry):
        if entry.get("item") is not None:
            entry["item"].resume()
            entry["state"] = "下载中"
            self.changed.emit()

    def cancel(self, entry):
        if entry.get("item") is not None:
            entry["item"].cancel()

    def clear_finished(self):
        self.entries = [entry for entry in self.entries if not entry["finished"]]
        self.changed.emit()


class BrowserContext(QObject):
    def __init__(self):
        super().__init__()
        self.settings = QSettings("YandexBrowser", "YandexBrowser")
        self.bookmarks = BookmarkStore()
        self.history = HistoryStore()
        self.downloads = DownloadManager(self.settings)
        self.windows = []
        self.profile = self._create_profile()

    def _create_profile(self):
        data_dir = app_data_dir()
        profile_dir = os.path.join(data_dir, "profile")
        cache_dir = os.path.join(data_dir, "cache")
        os.makedirs(profile_dir, exist_ok=True)
        os.makedirs(cache_dir, exist_ok=True)
        profile = QWebEngineProfile("YandexBrowser", self)
        profile.setPersistentStoragePath(profile_dir)
        profile.setCachePath(cache_dir)
        profile.setHttpCacheType(QWebEngineProfile.DiskHttpCache)
        profile.setPersistentCookiesPolicy(QWebEngineProfile.ForcePersistentCookies)
        profile.downloadRequested.connect(
            lambda download: self.downloads.request(download, False)
        )
        return profile

    def new_window(self, incognito=False):
        window = BrowserWindow(self, incognito)
        self.windows.append(window)
        window.show()
        window.add_tab()
        return window

    def remove_window(self, window):
        if window in self.windows:
            self.windows.remove(window)

    def apply_settings(self):
        for window in self.windows:
            window.apply_appearance()


class BrowserPage(QWebEnginePage):
    def __init__(self, profile, window, parent=None):
        super().__init__(profile, parent)
        self.browser_window = window
        self.pending_permissions = set()
        self.featurePermissionRequested.connect(self._permission_requested)

    def _permission_requested(self, origin, feature):
        names = []
        for attribute, label in (
            ("Geolocation", "地理位置"),
            ("MediaAudioCapture", "麦克风"),
            ("MediaVideoCapture", "摄像头"),
            ("MediaAudioVideoCapture", "摄像头和麦克风"),
            ("DesktopVideoCapture", "屏幕内容"),
            ("DesktopAudioVideoCapture", "屏幕和音频"),
            ("MouseLock", "鼠标锁定"),
            ("Notifications", "通知"),
        ):
            value = getattr(QWebEnginePage, attribute, None)
            if value is not None and feature == value:
                names.append(label)
        label = "、".join(names) or "此设备功能"
        key = (origin.toString(), int(feature))
        if key in self.pending_permissions:
            return
        self.pending_permissions.add(key)
        answer = QMessageBox.question(
            self.browser_window,
            "网站权限请求",
            "{} 请求使用{}。\n\n是否允许？".format(origin.toString(), label),
            QMessageBox.Yes | QMessageBox.No,
            QMessageBox.No,
        )
        permission = (
            QWebEnginePage.PermissionGrantedByUser
            if answer == QMessageBox.Yes
            else QWebEnginePage.PermissionDeniedByUser
        )
        self.setFeaturePermission(origin, feature, permission)
        self.pending_permissions.discard(key)


class BrowserView(QWebEngineView):
    def __init__(self, profile, window, parent=None):
        super().__init__(parent)
        self.browser_window = window
        self.setPage(BrowserPage(profile, window, self))
        self.setContextMenuPolicy(Qt.DefaultContextMenu)

    def createWindow(self, window_type):
        if (
            window_type == QWebEnginePage.WebDialog
            and settings_bool(self.browser_window.settings, "web/blockPopups", True)
        ):
            self.browser_window.show_status("已阻止弹出式窗口", 3000)
            return None
        return self.browser_window.add_tab(focus_address=False)

    def wheelEvent(self, event):
        if event.modifiers() & Qt.ControlModifier:
            if event.angleDelta().y() > 0:
                self.browser_window.zoom_in()
            else:
                self.browser_window.zoom_out()
            event.accept()
            return
        super().wheelEvent(event)

    def contextMenuEvent(self, event):
        menu = self.page().createStandardContextMenu()
        menu.addSeparator()
        inspect = menu.addAction("检查 / 开发者工具")
        inspect.triggered.connect(self.browser_window.toggle_devtools)
        menu.exec_(event.globalPos())


class BrowserWindow(QMainWindow):
    def __init__(self, context, incognito=False):
        super().__init__()
        self.context = context
        self.settings = context.settings
        self.incognito = incognito
        self.search_engine = str(
            self.settings.value("search/engine", DEFAULT_SEARCH_ENGINE)
        )
        self.profile = context.profile if not incognito else QWebEngineProfile(self)
        if incognito:
            self.profile.downloadRequested.connect(
                lambda download: context.downloads.request(download, True)
            )
        self.closed_tabs = []
        self.dialogs = []
        self.devtools_windows = []
        self.setWindowIcon(make_app_icon())
        self._create_actions()
        self._build_ui()
        self._restore_geometry()
        self.context.bookmarks.changed.connect(self._bookmarks_changed)
        self.apply_appearance()

    def _action(self, text, slot, shortcut=None, icon=None):
        action = QAction(text, self)
        if icon:
            action.setIcon(make_icon(icon))
        if shortcut:
            action.setShortcut(QKeySequence(shortcut))
        if shortcut:
            action.setToolTip("{} ({})".format(text, shortcut))
        action.triggered.connect(slot)
        self.addAction(action)
        return action

    def _create_actions(self):
        self.back_action = self._action("后退", self.go_back, "Alt+Left", "back")
        self.back_action.setEnabled(False)
        self.forward_action = self._action("前进", self.go_forward, "Alt+Right", "forward")
        self.forward_action.setEnabled(False)
        self.reload_action = self._action("刷新", self.reload_page, "F5", "reload")
        self.reload_action.setShortcuts([QKeySequence("F5"), QKeySequence("Ctrl+R")])
        self.home_action = self._action("主页", self.go_home, "Alt+Home", "home")
        self.new_tab_action = self._action("新建标签页", lambda: self.add_tab(), "Ctrl+T", "plus")
        self.close_tab_action = self._action("关闭标签页", self.close_current_tab, "Ctrl+W")
        self.new_window_action = self._action(
            "新建窗口", lambda: self.context.new_window(False), "Ctrl+N"
        )
        self.incognito_action = self._action(
            "新建无痕窗口", lambda: self.context.new_window(True), "Ctrl+Shift+N", "incognito"
        )
        self.focus_address_action = self._action("聚焦地址栏", self.focus_address_bar, "Ctrl+L")
        self.stop_action = self._action("停止加载 / 关闭查找", self.escape_pressed, "Esc")
        self.bookmark_action = self._action("收藏此页", self.bookmark_current, "Ctrl+D", "star")
        self.bookmarks_action = self._action(
            "书签管理器", self.open_bookmarks, "Ctrl+Shift+O", "star"
        )
        self.history_action = self._action("历史记录", self.open_history, "Ctrl+H", "history")
        self.downloads_action = self._action("下载内容", self.open_downloads, "Ctrl+J", "download")
        self.settings_action = self._action("设置", self.open_settings, None, "settings")
        self.find_action = self._action("在网页中查找", self.show_find, "Ctrl+F", "search")
        self.source_action = self._action("查看网页源代码", self.view_source, "Ctrl+U")
        self.pdf_action = self._action("打印为 PDF", self.print_to_pdf, "Ctrl+P")
        self.open_file_action = self._action("打开本地文件", self.open_file, "Ctrl+O")
        self.devtools_action = self._action(
            "开发者工具", self.toggle_devtools, "F12", "devtools"
        )
        self.devtools_action.setShortcuts([QKeySequence("F12"), QKeySequence("Ctrl+Shift+I")])
        self.fullscreen_action = self._action("全屏", self.toggle_fullscreen, "F11")
        self.reopen_action = self._action("重新打开关闭的标签页", self.reopen_closed_tab, "Ctrl+Shift+T")
        self.zoom_in_action = self._action("放大", self.zoom_in, "Ctrl++")
        self.zoom_out_action = self._action("缩小", self.zoom_out, "Ctrl+-")
        self.zoom_reset_action = self._action("重置缩放", self.zoom_reset, "Ctrl+0")
        self.toggle_bookmarks_action = self._action(
            "显示 / 隐藏书签栏", self.toggle_bookmarks_bar, "Ctrl+Shift+B"
        )
        self.clear_data_action = self._action("清除浏览数据", self.clear_browsing_data, "Ctrl+Shift+Delete")
        self.quit_action = self._action("退出", QApplication.closeAllWindows, "Ctrl+Shift+Q")
        for sequence, slot in (
            ("Ctrl+Tab", self.next_tab),
            ("Ctrl+PageDown", self.next_tab),
            ("Ctrl+Shift+Tab", self.previous_tab),
            ("Ctrl+PageUp", self.previous_tab),
            ("Ctrl+9", lambda: self.select_numbered_tab(9)),
        ):
            shortcut = QShortcut(QKeySequence(sequence), self)
            shortcut.activated.connect(slot)
        for number in range(1, 9):
            shortcut = QShortcut(QKeySequence("Ctrl+{}".format(number)), self)
            shortcut.activated.connect(lambda value=number: self.select_numbered_tab(value))

    def _build_ui(self):
        self.setWindowTitle(APP_NAME + ("（无痕）" if self.incognito else ""))
        screen = QApplication.primaryScreen()
        if screen is not None:
            available = screen.availableGeometry()
            width = min(1280, max(1000, int(available.width() * 0.9)))
            height = min(840, max(600, int(available.height() * 0.9)))
            self.resize(width, height)
        else:
            self.resize(1280, 840)
        central = QWidget(self)
        root = QVBoxLayout(central)
        root.setContentsMargins(0, 0, 0, 0)
        root.setSpacing(0)

        self.tab_strip = QWidget(central)
        self.tab_strip.setObjectName("TabStrip")
        self.tab_strip.setFixedHeight(44)
        tab_layout = QHBoxLayout(self.tab_strip)
        tab_layout.setContentsMargins(10, 4, 10, 0)
        tab_layout.setSpacing(3)
        self.tab_bar = QTabBar(self.tab_strip)
        self.tab_bar.setObjectName("BrowserTabs")
        self.tab_bar.setTabsClosable(False)
        self.tab_bar.setMovable(True)
        self.tab_bar.setElideMode(Qt.ElideRight)
        self.tab_bar.setExpanding(False)
        self.tab_bar.setUsesScrollButtons(True)
        self.tab_bar.setDrawBase(False)
        self.tab_bar.setFixedHeight(40)
        self.tab_bar.setSizePolicy(QSizePolicy.Preferred, QSizePolicy.Fixed)
        self.tab_bar.tabCloseRequested.connect(self.close_tab)
        self.tab_bar.currentChanged.connect(self._on_current_tab_changed)
        self.tab_bar.tabMoved.connect(self._on_tab_moved)
        tab_layout.addWidget(self.tab_bar, 0, Qt.AlignBottom)
        self.new_tab_button = QToolButton(self.tab_strip)
        self.new_tab_button.setObjectName("NewTabButton")
        self.new_tab_button.setDefaultAction(self.new_tab_action)
        self.new_tab_button.setFixedSize(30, 30)
        tab_layout.addWidget(self.new_tab_button, 0, Qt.AlignBottom)
        tab_layout.addStretch(1)
        if self.incognito:
            label = QLabel("无痕模式")
            label.setStyleSheet("color: #e8eaed; padding: 0 8px;")
            tab_layout.addWidget(label)
        root.addWidget(self.tab_strip)

        self.toolbar = QToolBar("导航", self)
        self.toolbar.setObjectName("NavigationToolbar")
        self.toolbar.setMovable(False)
        self.toolbar.setFloatable(False)
        self.toolbar.setIconSize(QSize(20, 20))
        self.toolbar.setToolButtonStyle(Qt.ToolButtonIconOnly)
        self.toolbar.setFixedHeight(50)
        for action in (
            self.back_action,
            self.forward_action,
            self.reload_action,
            self.home_action,
        ):
            self.toolbar.addAction(action)
        self.address_bar = QLineEdit(self)
        self.address_bar.setObjectName("Omnibox")
        self.address_bar.setClearButtonEnabled(True)
        self.address_bar.setSizePolicy(QSizePolicy.Expanding, QSizePolicy.Fixed)
        self.address_bar.setMinimumWidth(160)
        self.address_bar.setFixedHeight(36)
        self.address_bar.returnPressed.connect(self.navigate_to_address)
        self.toolbar.addWidget(self.address_bar)
        self.toolbar.addAction(self.bookmark_action)
        self.toolbar.addAction(self.downloads_action)
        self.menu_button = QToolButton(self)
        self.menu_button.setObjectName("MenuButton")
        self.menu_button.setIcon(make_icon("menu"))
        self.menu_button.setToolTip("自定义和控制")
        self.menu_button.setFixedSize(34, 34)
        self.menu_button.setPopupMode(QToolButton.InstantPopup)
        self.menu_button.setMenu(self._build_menu())
        self.toolbar.addWidget(self.menu_button)
        root.addWidget(self.toolbar)

        self.bookmarks_bar = QToolBar("书签栏", self)
        self.bookmarks_bar.setObjectName("BookmarksBar")
        self.bookmarks_bar.setMovable(False)
        self.bookmarks_bar.setFloatable(False)
        self.bookmarks_bar.setToolButtonStyle(Qt.ToolButtonTextBesideIcon)
        self.bookmarks_bar.setIconSize(QSize(14, 14))
        root.addWidget(self.bookmarks_bar)

        self.find_bar = QWidget(central)
        self.find_bar.setObjectName("FindBar")
        find_layout = QHBoxLayout(self.find_bar)
        find_layout.setContentsMargins(12, 5, 12, 5)
        self.find_edit = QLineEdit()
        self.find_edit.setPlaceholderText("在网页中查找")
        self.find_edit.setMaximumWidth(360)
        self.find_edit.returnPressed.connect(lambda: self.find_text(True))
        self.find_edit.textChanged.connect(lambda: self.find_text(True))
        self.find_matches = QLabel()
        self.find_matches.setObjectName("MutedLabel")
        previous = QPushButton("上一个")
        following = QPushButton("下一个")
        close_find = QPushButton("关闭")
        previous.clicked.connect(lambda: self.find_text(False))
        following.clicked.connect(lambda: self.find_text(True))
        close_find.clicked.connect(self.hide_find)
        find_layout.addWidget(self.find_edit)
        find_layout.addWidget(previous)
        find_layout.addWidget(following)
        find_layout.addWidget(self.find_matches)
        find_layout.addStretch(1)
        find_layout.addWidget(close_find)
        self.find_bar.hide()
        root.addWidget(self.find_bar)

        self.load_progress = QProgressBar(central)
        self.load_progress.setObjectName("LoadProgress")
        self.load_progress.setTextVisible(False)
        self.load_progress.setRange(0, 100)
        self.load_progress.hide()
        root.addWidget(self.load_progress)

        self.stack = QStackedWidget(central)
        root.addWidget(self.stack, 1)
        self.setCentralWidget(central)

        self.status_bubble = QLabel(central)
        self.status_bubble.setObjectName("StatusBubble")
        self.status_bubble.setAttribute(Qt.WA_TransparentForMouseEvents, True)
        self.status_bubble.setMaximumWidth(760)
        self.status_bubble.hide()
        self.status_timer = QTimer(self)
        self.status_timer.setSingleShot(True)
        self.status_timer.timeout.connect(self.status_bubble.hide)
        self._refresh_bookmarks_bar()

    def _build_menu(self):
        menu = QMenu(self)
        for action in (
            self.new_tab_action,
            self.new_window_action,
            self.incognito_action,
            self.close_tab_action,
        ):
            menu.addAction(action)
        menu.addSeparator()
        menu.addAction(self.bookmark_action)
        menu.addAction(self.bookmarks_action)
        menu.addAction(self.toggle_bookmarks_action)
        menu.addAction(self.history_action)
        menu.addAction(self.downloads_action)
        menu.addSeparator()
        menu.addAction(self.find_action)
        menu.addAction(self.zoom_in_action)
        menu.addAction(self.zoom_out_action)
        menu.addAction(self.zoom_reset_action)
        menu.addAction(self.fullscreen_action)
        menu.addSeparator()
        menu.addAction(self.open_file_action)
        menu.addAction(self.pdf_action)
        menu.addAction(self.source_action)
        menu.addAction(self.devtools_action)
        menu.addSeparator()
        menu.addAction(self.reopen_action)
        menu.addAction(self.clear_data_action)
        menu.addAction(self.settings_action)
        menu.addAction(self.quit_action)
        return menu

    def _restore_geometry(self):
        geometry = self.settings.value("window/geometry")
        if geometry is not None:
            self.restoreGeometry(geometry)

        # 高分屏缩放下，旧窗口尺寸可能超出屏幕，限制到可用区域。
        screen = self.screen() or QApplication.primaryScreen()
        if screen is not None:
            available = screen.availableGeometry()
            max_width = min(1280, max(1000, available.width() - 40))
            max_height = min(840, max(600, available.height() - 60))
            width = min(self.width(), max_width)
            height = min(self.height(), max_height)
            if width != self.width() or height != self.height():
                self.resize(width, height)

    def apply_appearance(self):
        self.search_engine = str(self.settings.value("search/engine", DEFAULT_SEARCH_ENGINE))
        if self.search_engine not in SEARCH_ENGINES:
            self.search_engine = DEFAULT_SEARCH_ENGINE
        self.address_bar.setPlaceholderText("使用 {} 搜索或输入网址".format(self.search_engine))
        self.setStyleSheet(build_stylesheet(settings_bool(self.settings, "ui/dark", False), self.incognito))
        self.bookmarks_bar.setVisible(settings_bool(self.settings, "ui/bookmarksBar", True))
        for index in range(self.stack.count()):
            view = self.stack.widget(index)
            if isinstance(view, BrowserView):
                self._apply_web_settings(view)
                if view.property("new_tab") and view.url().toString() == "about:blank":
                    self._set_new_tab_page(view)
        self._refresh_bookmarks_bar()

    def _apply_web_settings(self, view):
        web = view.settings()
        web.setAttribute(
            QWebEngineSettings.JavascriptEnabled,
            settings_bool(self.settings, "web/javascript", True),
        )
        web.setAttribute(
            QWebEngineSettings.AutoLoadImages,
            settings_bool(self.settings, "web/images", True),
        )
        web.setAttribute(QWebEngineSettings.JavascriptCanOpenWindows, True)
        web.setAttribute(QWebEngineSettings.LocalStorageEnabled, True)
        web.setAttribute(QWebEngineSettings.ErrorPageEnabled, True)
        web.setFontFamily(QWebEngineSettings.StandardFont, "Microsoft YaHei UI")
        web.setFontSize(
            QWebEngineSettings.DefaultFontSize,
            int(self.settings.value("web/fontSize", 16)),
        )
        if not view.property("customZoom"):
            view.setZoomFactor(int(self.settings.value("web/zoom", 100)) / 100.0)

    def _set_new_tab_page(self, view):
        view.setHtml(
            new_tab_html(
                self.context.bookmarks.all(),
                self.search_engine,
                SEARCH_ENGINES[self.search_engine],
                settings_bool(self.settings, "ui/dark", False),
            ),
            QUrl("about:blank"),
        )

    def _bookmarks_changed(self):
        self._refresh_bookmarks_bar()
        self._update_bookmark_star()

    def _refresh_bookmarks_bar(self):
        self.bookmarks_bar.clear()
        bookmarks = self.context.bookmarks.all()
        if not bookmarks:
            empty = QAction("收藏网页后会显示在这里", self)
            empty.setEnabled(False)
            self.bookmarks_bar.addAction(empty)
        for item in bookmarks:
            action = QAction(make_icon("star", "#f4b400", 16), item["title"], self)
            action.setToolTip(item["url"])
            action.triggered.connect(
                lambda _checked=False, url=item["url"]: self.add_tab(url)
            )
            self.bookmarks_bar.addAction(action)
        self.bookmarks_bar.addSeparator()
        self.bookmarks_bar.addAction(self.bookmarks_action)

    def add_tab(self, url=None, focus_address=True, background=False):
        view = BrowserView(self.profile, self, self.stack)
        self.stack.addWidget(view)
        index = self.tab_bar.addTab("新标签页")
        self.tab_bar.setTabToolTip(index, "新标签页")
        self._add_tab_close_button(index, view)
        if not background:
            self.tab_bar.setCurrentIndex(index)
        view.urlChanged.connect(lambda changed, v=view: self._on_url_changed(v, changed))
        view.titleChanged.connect(lambda title, v=view: self._on_title_changed(v, title))
        view.iconChanged.connect(lambda icon, v=view: self._on_icon_changed(v, icon))
        view.loadStarted.connect(lambda v=view: self._on_load_started(v))
        view.loadProgress.connect(lambda progress, v=view: self._on_load_progress(v, progress))
        view.loadFinished.connect(lambda ok, v=view: self._on_load_finished(v, ok))
        view.page().linkHovered.connect(lambda link, v=view: self._on_link_hovered(v, link))
        view.page().windowCloseRequested.connect(lambda v=view: self._close_view(v))
        view.page().fullScreenRequested.connect(self._fullscreen_requested)
        self._apply_web_settings(view)
        if url is None:
            view.setProperty("new_tab", True)
            self._set_new_tab_page(view)
        else:
            view.setProperty("new_tab", False)
            target = url if isinstance(url, QUrl) else resolve_input(str(url), self.search_engine)
            if target.isValid() and not target.isEmpty():
                view.setUrl(target)
        if focus_address and not background:
            self.address_bar.setFocus()
            self.address_bar.selectAll()
        elif not background:
            view.setFocus()
        return view

    def _add_tab_close_button(self, index, view):
        button = QToolButton(self.tab_bar)
        button.setObjectName("TabCloseButton")
        button.setText("×")
        button.setToolTip("关闭标签页")
        button.setFocusPolicy(Qt.NoFocus)
        button.setFixedSize(17, 17)
        button.clicked.connect(lambda _checked=False, v=view: self._close_view(v))
        self.tab_bar.setTabButton(index, QTabBar.RightSide, button)

    def current_view(self):
        widget = self.stack.currentWidget()
        return widget if isinstance(widget, BrowserView) else None

    def close_tab(self, index):
        if index < 0 or index >= self.tab_bar.count():
            return
        view = self.stack.widget(index)
        if isinstance(view, BrowserView):
            url = view.url()
            if url.isValid() and url.toString() != "about:blank":
                self.closed_tabs.append(url.toString())
                self.closed_tabs = self.closed_tabs[-20:]
            view.stop()
        self.tab_bar.blockSignals(True)
        self.tab_bar.removeTab(index)
        if view is not None:
            self.stack.removeWidget(view)
        self.tab_bar.blockSignals(False)
        if self.tab_bar.count() == 0:
            if view is not None:
                view.deleteLater()
            self.close()
            return
        self.stack.setCurrentIndex(self.tab_bar.currentIndex())
        self._on_current_tab_changed(self.tab_bar.currentIndex())
        if view is not None:
            view.deleteLater()

    def close_current_tab(self):
        self.close_tab(self.tab_bar.currentIndex())

    def _close_view(self, view):
        index = self.stack.indexOf(view)
        if index != -1:
            self.close_tab(index)

    def _on_tab_moved(self, from_index, to_index):
        if from_index == to_index:
            return
        view = self.stack.widget(from_index)
        if view is None:
            return
        self.stack.removeWidget(view)
        self.stack.insertWidget(to_index, view)
        self.stack.setCurrentIndex(self.tab_bar.currentIndex())

    def next_tab(self):
        if self.tab_bar.count() > 1:
            self.tab_bar.setCurrentIndex((self.tab_bar.currentIndex() + 1) % self.tab_bar.count())

    def previous_tab(self):
        if self.tab_bar.count() > 1:
            self.tab_bar.setCurrentIndex((self.tab_bar.currentIndex() - 1) % self.tab_bar.count())

    def select_numbered_tab(self, number):
        index = self.tab_bar.count() - 1 if number == 9 else number - 1
        if 0 <= index < self.tab_bar.count():
            self.tab_bar.setCurrentIndex(index)

    def reopen_closed_tab(self):
        if self.closed_tabs:
            self.add_tab(self.closed_tabs.pop())

    def navigate_to_address(self):
        if self.tab_bar.count() == 0:
            self.add_tab()
        view = self.current_view()
        if view is None:
            return
        target = resolve_input(self.address_bar.text(), self.search_engine)
        self.address_bar.setText(target.toDisplayString())
        view.setProperty("new_tab", False)
        view.setUrl(target)
        view.setFocus()

    def open_url(self, url):
        self.add_tab(url)
        self.show()
        self.raise_()
        self.activateWindow()

    def go_back(self):
        view = self.current_view()
        if view is not None:
            view.back()

    def go_forward(self):
        view = self.current_view()
        if view is not None:
            view.forward()

    def reload_page(self):
        view = self.current_view()
        if view is not None:
            if view.property("new_tab"):
                self._set_new_tab_page(view)
            else:
                view.reload()

    def go_home(self):
        homepage = str(self.settings.value("home/page", "https://yandex.com")).strip()
        view = self.current_view()
        if view is None:
            self.add_tab()
            return
        if homepage:
            view.setProperty("new_tab", False)
            view.setUrl(resolve_input(homepage, self.search_engine))
        else:
            view.setProperty("new_tab", True)
            self._set_new_tab_page(view)

    def stop_loading(self):
        view = self.current_view()
        if view is not None:
            view.stop()

    def focus_address_bar(self):
        self.address_bar.setFocus()
        self.address_bar.selectAll()

    def _on_current_tab_changed(self, index):
        if index < 0:
            return
        if index < self.stack.count():
            self.stack.setCurrentIndex(index)
        view = self.current_view()
        if view is None:
            return
        self._show_url(view.url())
        self._update_navigation()
        self._update_window_title()
        self._update_bookmark_star()
        if view.property("new_tab"):
            self.load_progress.hide()
            self.show_status("")

    def _on_url_changed(self, view, url):
        if url.toString() != "about:blank":
            view.setProperty("new_tab", False)
        if view is self.current_view():
            self._show_url(url)
            self._update_navigation()
            self._update_bookmark_star()

    def _on_title_changed(self, view, title):
        index = self.stack.indexOf(view)
        if index == -1:
            return
        title = (title or "").strip() or "新标签页"
        self.tab_bar.setTabText(index, title)
        self.tab_bar.setTabToolTip(index, title)
        if view is self.current_view():
            self._update_window_title()

    def _on_icon_changed(self, view, icon):
        index = self.stack.indexOf(view)
        if index != -1 and not icon.isNull():
            self.tab_bar.setTabIcon(index, icon)

    def _on_load_started(self, view):
        if view is self.current_view():
            self.load_progress.setValue(0)
            self.load_progress.show()

    def _on_load_progress(self, view, progress):
        if view is self.current_view():
            self.load_progress.setValue(progress)

    def _on_load_finished(self, view, ok):
        if view is self.current_view():
            self._update_navigation()
            self.load_progress.hide()
            if not ok:
                self.show_status("网页加载失败", 3000)
        url = view.url()
        if (
            ok
            and not self.incognito
            and not view.property("new_tab")
            and url.scheme() in ("http", "https")
        ):
            self.context.history.add(url.toString(), view.title())

    def _on_link_hovered(self, view, link):
        if view is self.current_view():
            self.show_status(link, 0)

    def _show_url(self, url):
        text = url.toDisplayString() if url.isValid() else ""
        if text == "about:blank":
            text = ""
        self.address_bar.setText(text)
        self.address_bar.setCursorPosition(0)

    def _update_navigation(self):
        view = self.current_view()
        history = view.history() if view is not None else None
        self.back_action.setEnabled(bool(history and history.canGoBack()))
        self.forward_action.setEnabled(bool(history and history.canGoForward()))

    def _update_window_title(self):
        view = self.current_view()
        title = (view.title() if view is not None else "").strip()
        suffix = APP_NAME + ("（无痕）" if self.incognito else "")
        self.setWindowTitle("{} - {}".format(title, suffix) if title else suffix)

    def _update_bookmark_star(self):
        view = self.current_view()
        url = view.url().toString() if view is not None else ""
        bookmarked = bool(url and self.context.bookmarks.find_url(url))
        self.bookmark_action.setIcon(make_icon("star-filled" if bookmarked else "star", "#f4b400" if bookmarked else "#5f6368"))
        self.bookmark_action.setToolTip("取消收藏此页 (Ctrl+D)" if bookmarked else "收藏此页 (Ctrl+D)")

    def bookmark_current(self):
        view = self.current_view()
        if view is None:
            return
        url = view.url().toString()
        if not url or url == "about:blank":
            self.show_status("新标签页无需收藏", 2000)
            return
        existing = self.context.bookmarks.find_url(url)
        if existing:
            self.context.bookmarks.remove(existing["id"])
            self.show_status("已移除书签", 2500)
        else:
            self.context.bookmarks.add(view.title() or url, url)
            self.show_status("已添加书签", 2500)

    def show_status(self, text, timeout=3000):
        if not text:
            self.status_timer.stop()
            self.status_bubble.hide()
            return
        self.status_bubble.setText(text)
        self._position_status_bubble()
        self.status_bubble.show()
        self.status_bubble.raise_()
        if timeout > 0:
            self.status_timer.start(timeout)
        else:
            self.status_timer.stop()

    def _position_status_bubble(self):
        self.status_bubble.adjustSize()
        self.status_bubble.move(12, max(0, self.centralWidget().height() - self.status_bubble.height() - 12))
        self.status_bubble.raise_()

    def resizeEvent(self, event):
        super().resizeEvent(event)
        self._position_status_bubble()

    def show_find(self):
        self.find_bar.show()
        self.find_edit.setFocus()
        self.find_edit.selectAll()
        self.find_text(True)

    def hide_find(self):
        self.find_bar.hide()
        view = self.current_view()
        if view is not None:
            view.findText("")
            view.setFocus()

    def find_text(self, forward=True):
        view = self.current_view()
        if view is None:
            return
        text = self.find_edit.text()
        flags = QWebEnginePage.FindFlags() if forward else QWebEnginePage.FindBackward

        def finished(found):
            if text:
                self.find_matches.setText("已找到" if found else "无匹配")

        view.findText(text, flags, finished)

    def escape_pressed(self):
        if self.find_bar.isVisible():
            self.hide_find()
        else:
            self.stop_loading()

    def zoom_in(self):
        self._change_zoom(0.1)

    def zoom_out(self):
        self._change_zoom(-0.1)

    def _change_zoom(self, delta):
        view = self.current_view()
        if view is None:
            return
        factor = min(3.0, max(0.25, view.zoomFactor() + delta))
        view.setProperty("customZoom", True)
        view.setZoomFactor(factor)
        self.show_status("缩放：{:.0f}%".format(factor * 100), 2000)

    def zoom_reset(self):
        view = self.current_view()
        if view is not None:
            view.setProperty("customZoom", True)
            view.setZoomFactor(1.0)
            self.show_status("缩放：100%", 2000)

    def toggle_fullscreen(self):
        self.showNormal() if self.isFullScreen() else self.showFullScreen()

    def _fullscreen_requested(self, request):
        request.accept()
        self.showFullScreen() if request.toggleOn() else self.showNormal()

    def open_file(self):
        path, _ = QFileDialog.getOpenFileName(self, "打开文件")
        if path:
            self.add_tab(QUrl.fromLocalFile(path))

    def print_to_pdf(self):
        view = self.current_view()
        if view is None:
            return
        name = re.sub(r"[<>:\"/\\|?*]", "_", view.title() or "page")
        path, _ = QFileDialog.getSaveFileName(
            self, "打印为 PDF", os.path.join(self.default_download_directory(), name + ".pdf"), "PDF 文件 (*.pdf)"
        )
        if not path:
            return
        view.page().pdfPrintingFinished.connect(
            lambda saved, success: self.show_status("PDF 已保存" if success else "PDF 保存失败", 4000),
            Qt.UniqueConnection,
        )
        view.page().printToPdf(path)

    def view_source(self):
        view = self.current_view()
        if view is not None and view.url().isValid() and view.url().toString() != "about:blank":
            self.add_tab("view-source:" + view.url().toString())

    def toggle_devtools(self):
        view = self.current_view()
        if view is None:
            return
        dev_window = QMainWindow(self)
        dev_window.setAttribute(Qt.WA_DeleteOnClose)
        dev_window.setWindowTitle("开发者工具 - " + (view.title() or "网页"))
        dev_window.resize(1100, 720)
        dev_view = QWebEngineView(dev_window)
        dev_view.setPage(QWebEnginePage(self.profile, dev_view))
        view.page().setDevToolsPage(dev_view.page())
        dev_window.setCentralWidget(dev_view)
        self.devtools_windows.append(dev_window)
        dev_window.destroyed.connect(lambda: self.devtools_windows.remove(dev_window) if dev_window in self.devtools_windows else None)
        dev_window.show()

    def _show_dialog(self, dialog):
        self.dialogs.append(dialog)
        dialog.finished.connect(lambda _result, item=dialog: self.dialogs.remove(item) if item in self.dialogs else None)
        dialog.show()
        dialog.raise_()
        dialog.activateWindow()

    def open_bookmarks(self):
        self._show_dialog(BookmarkManagerDialog(self.context.bookmarks, self.open_url, self))

    def open_history(self):
        self._show_dialog(HistoryDialog(self.context.history, self.open_url, self))

    def open_downloads(self):
        self._show_dialog(DownloadsDialog(self.context.downloads, self))

    def open_settings(self):
        self._show_dialog(SettingsDialog(self))

    def default_download_directory(self):
        return self.context.downloads.default_directory()

    def toggle_bookmarks_bar(self):
        visible = not self.bookmarks_bar.isVisible()
        self.settings.setValue("ui/bookmarksBar", visible)
        self.bookmarks_bar.setVisible(visible)

    def clear_cookies(self):
        if self._confirm("清除 Cookie", "确定清除 Cookie 吗？网站登录状态会失效。"):
            self.profile.cookieStore().deleteAllCookies()
            self.show_status("Cookie 已清除")

    def clear_cache(self):
        if self._confirm("清除缓存", "确定清除全部网页缓存吗？"):
            self.profile.clearHttpCache()
            self.show_status("网页缓存已清除")

    def clear_history(self):
        if self._confirm("清空历史记录", "确定删除全部浏览历史吗？此操作无法撤销。"):
            self.context.history.clear()
            self.show_status("浏览历史已清除")

    def clear_browsing_data(self):
        if self._confirm("清除浏览数据", "将清除历史记录、Cookie 和缓存，确定继续吗？"):
            self.context.history.clear()
            self.profile.cookieStore().deleteAllCookies()
            self.profile.clearHttpCache()
            self.show_status("浏览数据已清除")

    def _confirm(self, title, text):
        return QMessageBox.question(self, title, text, QMessageBox.Yes | QMessageBox.No, QMessageBox.No) == QMessageBox.Yes

    def save_session(self):
        if self.incognito:
            return
        urls = []
        for index in range(self.stack.count()):
            view = self.stack.widget(index)
            if isinstance(view, BrowserView):
                url = view.url().toString()
                if url and url != "about:blank":
                    urls.append(url)
        self.settings.setValue("session/urls", urls)

    def closeEvent(self, event):
        self.settings.setValue("window/geometry", self.saveGeometry())
        self.save_session()
        for dialog in list(self.dialogs):
            dialog.close()
        for devtools in list(self.devtools_windows):
            devtools.close()
        while self.stack.count():
            view = self.stack.widget(0)
            self.stack.removeWidget(view)
            if isinstance(view, QWebEngineView):
                view.stop()
                view.deleteLater()
        self.context.remove_window(self)
        QApplication.sendPostedEvents(None, QEvent.DeferredDelete)
        super().closeEvent(event)


def _apply_ui_font(app):
    available = set(QFontDatabase().families())
    for family in ("Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI", "Noto Sans CJK SC", "Arial"):
        if family in available:
            font = QFont(family, 9)
            font.setStyleHint(QFont.SansSerif)
            app.setFont(font)
            return


def _configure_qt_environment():
    qt_root = os.path.join(os.path.dirname(PyQt5.__file__), "Qt5")
    plugin_dir = os.path.join(qt_root, "plugins")
    if os.path.isdir(plugin_dir):
        old_path = os.environ.get("QT_PLUGIN_PATH", "")
        os.environ["QT_PLUGIN_PATH"] = plugin_dir + os.pathsep + old_path if old_path else plugin_dir
        os.environ.setdefault("QT_QPA_PLATFORM_PLUGIN_PATH", os.path.join(plugin_dir, "platforms"))
    process_path = os.path.join(qt_root, "bin", "QtWebEngineProcess.exe")
    if os.path.isfile(process_path):
        os.environ.setdefault("QTWEBENGINEPROCESS_PATH", process_path)
    settings = QSettings("YandexBrowser", "YandexBrowser")
    mode = str(settings.value("network/mode", "system"))
    flags = []
    if mode == "direct":
        flags.append("--no-proxy-server")
    elif mode == "manual":
        host = str(settings.value("network/host", "")).strip()
        try:
            port = int(settings.value("network/port", 0))
        except (TypeError, ValueError):
            port = 0
        if host and 1 <= port <= 65535 and not any(char.isspace() for char in host) and "://" not in host and ";" not in host:
            flags.append("--proxy-server=http://{}:{}".format(host, port))
    if flags:
        existing = os.environ.get("QTWEBENGINE_CHROMIUM_FLAGS", "")
        os.environ["QTWEBENGINE_CHROMIUM_FLAGS"] = (existing + " " + " ".join(flags)).strip()


def main():
    _configure_qt_environment()
    QApplication.setAttribute(Qt.AA_ShareOpenGLContexts, True)
    if hasattr(Qt, "AA_EnableHighDpiScaling"):
        QApplication.setAttribute(Qt.AA_EnableHighDpiScaling, True)
    if hasattr(Qt, "AA_UseHighDpiPixmaps"):
        QApplication.setAttribute(Qt.AA_UseHighDpiPixmaps, True)
    app = QApplication(sys.argv)
    _apply_ui_font(app)
    # 内部存储标识保持原值，避免已保存的书签、历史、Cookie 和设置丢失。
    # 对外显示名称使用 APP_NAME（Aurora Browser）。
    app.setApplicationName("YandexBrowser")
    app.setApplicationDisplayName(APP_NAME)
    app.setOrganizationName("YandexBrowser")
    app.setApplicationVersion("2.0.0")
    app.setWindowIcon(make_app_icon())

    context = BrowserContext()
    window = BrowserWindow(context)
    context.windows.append(window)
    startup = " ".join(sys.argv[1:]).strip()
    if startup:
        window.add_tab(resolve_input(startup, window.search_engine), focus_address=False)
    else:
        mode = str(context.settings.value("startup/mode", "newtab"))
        session = context.settings.value("session/urls", []) if mode == "restore" else []
        if isinstance(session, str):
            session = [session]
        if session:
            for url in session:
                window.add_tab(url, background=True)
            window.tab_bar.setCurrentIndex(0)
        elif mode == "home":
            window.add_tab(resolve_input(context.settings.value("home/page", "https://yandex.com"), window.search_engine), focus_address=False)
        else:
            window.add_tab()
    window.show()
    app.aboutToQuit.connect(context.history.close)
    return app.exec_()


if __name__ == "__main__":
    sys.exit(main())
