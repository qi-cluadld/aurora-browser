#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Aurora Next - a Chrome-style browser built with PyQt6 + QtWebEngine."""

import html
import json
import math
import os
import re
import sys
from urllib.parse import quote_plus

from PyQt6.QtCore import QPointF, QRectF, QSettings, QSize, Qt, QStandardPaths, QUrl
from PyQt6.QtGui import (
    QAction,
    QColor,
    QFont,
    QFontDatabase,
    QIcon,
    QKeySequence,
    QPainter,
    QPen,
    QPixmap,
    QPolygonF,
    QShortcut,
)
from PyQt6.QtWidgets import (
    QApplication,
    QComboBox,
    QFileDialog,
    QHBoxLayout,
    QLineEdit,
    QMainWindow,
    QMenu,
    QSizePolicy,
    QStackedWidget,
    QTabBar,
    QToolBar,
    QToolButton,
    QVBoxLayout,
    QWidget,
)
from PyQt6.QtWebEngineCore import QWebEnginePage, QWebEngineProfile, QWebEngineSettings
from PyQt6.QtWebEngineWidgets import QWebEngineView

import browser_data
from browser_dialogs import BookmarkManagerDialog, HistoryDialog, ImportDialog

APP_NAME = "Aurora Next"
APP_ID = "AuroraNext"
VERSION = "0.1.0"
NAV_COLOR = "#5f6368"
NAV_DISABLED = "#c6c9cc"

SEARCH_ENGINES = {
    "Yandex": "https://yandex.com/search/?text={}",
    "Google": "https://www.google.com/search?q={}",
    "Bing": "https://www.bing.com/search?q={}",
    "Baidu": "https://www.baidu.com/s?wd={}",
    "DuckDuckGo": "https://duckduckgo.com/?q={}",
    "Sogou": "https://www.sogou.com/web?query={}",
}
DEFAULT_SEARCH_ENGINE = "Yandex"

ALLOWED_SCHEMES = {"http", "https", "file", "about", "data", "view-source"}
DOMAIN_RE = re.compile(
    r"^(?:[A-Za-z0-9\u0080-\uffff]"
    r"(?:[A-Za-z0-9\u0080-\uffff-]{0,61}[A-Za-z0-9\u0080-\uffff])?\.)+"
    r"[A-Za-z\u0080-\uffff]{2,63}\.?$"
)
HOSTNAME_RE = re.compile(r"^[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?$")
IPV4_RE = re.compile(r"^\d{1,3}(?:\.\d{1,3}){3}$")

BACK_POINTS = (
    (3.4, 10.0),
    (10.6, 2.8),
    (10.6, 6.0),
    (17.4, 6.0),
    (17.4, 14.0),
    (10.6, 14.0),
    (10.6, 17.2),
)

STAR_POINTS = (
    (10.0, 1.9),
    (12.2, 7.3),
    (18.0, 7.7),
    (13.5, 11.4),
    (14.9, 17.1),
    (10.0, 14.0),
    (5.1, 17.1),
    (6.5, 11.4),
    (2.0, 7.7),
    (7.8, 7.3),
)

STYLE = """
QMainWindow { background: #ffffff; }
QWidget#TabStrip { background: #dee1e6; }
QTabBar#BrowserTabs { background: transparent; }
QTabBar#BrowserTabs::tab {
    background: transparent; color: #5f6368; border: none;
    border-top-left-radius: 10px; border-top-right-radius: 10px;
    padding: 8px 6px 9px 12px; margin: 0px; min-width: 140px;
    max-width: 240px; text-align: left;
}
QTabBar#BrowserTabs::tab:selected { background: #ffffff; color: #202124; }
QTabBar#BrowserTabs::tab:hover:!selected { background: #d3d6da; }
QToolButton#TabCloseButton {
    background: transparent; border: none; border-radius: 10px;
    color: #5f6368; font-size: 19px; padding: 0px 0px 2px 0px;
}
QToolButton#TabCloseButton:hover { background: #dadce0; color: #202124; }
QToolBar#NavigationToolbar {
    background: #ffffff; border: none; padding: 4px 10px; spacing: 2px;
}
QToolBar QToolButton {
    background: transparent; border: none; border-radius: 16px; padding: 6px;
}
QToolBar QToolButton:hover { background: #f1f3f4; }
QToolBar QToolButton:pressed { background: #e8eaed; }
QToolBar QToolButton:disabled { background: transparent; }
QToolButton#NewTabButton, QToolButton#MenuButton {
    background: transparent; border: none; border-radius: 15px;
    color: #5f6368; padding: 5px;
}
QToolButton#NewTabButton:hover, QToolButton#MenuButton:hover { background: #cfd3d8; }
QToolButton#MenuButton::menu-indicator { image: none; width: 0px; }
QLineEdit#Omnibox {
    background: #f1f3f4; border: 1px solid #f1f3f4; border-radius: 17px;
    color: #202124; font-size: 13px; padding: 1px 12px;
}
QLineEdit#Omnibox:focus { background: #ffffff; border: 1px solid #1a73e8; }
QComboBox#SearchEngine {
    background: transparent; border: 1px solid transparent; border-radius: 8px;
    color: #3c4043; font-size: 13px; padding: 2px 22px 2px 8px;
}
QComboBox#SearchEngine:hover { background: #f1f3f4; }
QComboBox#SearchEngine::drop-down { border: none; width: 22px; }
QComboBox QAbstractItemView {
    background: #ffffff; border: 1px solid #dadce0;
    selection-background-color: #e8f0fe; selection-color: #1967d2; padding: 4px;
}
QMenu {
    background: #ffffff; border: 1px solid #dadce0; border-radius: 8px; padding: 6px;
}
QMenu::item { padding: 7px 28px 7px 12px; border-radius: 4px; }
QMenu::item:selected { background: #f1f3f4; }
QMenu::separator { background: #e8eaed; height: 1px; margin: 5px 8px; }
QToolBar#BookmarkBar {
    background: #ffffff; border: none; padding: 0px 10px 4px 10px; spacing: 2px;
}
QToolBar#BookmarkBar QToolButton {
    background: transparent; border: none; border-radius: 6px;
    color: #3c4043; font-size: 12px; padding: 3px 8px;
}
QToolBar#BookmarkBar QToolButton:hover { background: #f1f3f4; }
QToolBar#BookmarkBar QToolButton:pressed { background: #e8eaed; }
QToolBar#BookmarkBar QToolButton:disabled { background: transparent; color: #9aa0a6; }
"""


def _qurl(value):
    return QUrl(value, QUrl.ParsingMode.TolerantMode)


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
    if IPV4_RE.fullmatch(host):
        return all(0 <= int(part) <= 255 for part in host.split("."))
    if DOMAIN_RE.fullmatch(host):
        return True
    return bool(port and HOSTNAME_RE.fullmatch(host))


def _use_http_for(value):
    host = _host_name(value)
    if host in ("localhost", "[::1]") or host.endswith(".localhost"):
        return True
    if IPV4_RE.fullmatch(host):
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
    if scheme_match and scheme_match.group(1).lower() in ALLOWED_SCHEMES:
        return _qurl(raw)
    if re.match(r"^[A-Za-z]:[\\/]", raw) and os.path.exists(raw):
        return QUrl.fromLocalFile(raw)
    if _looks_like_host(raw):
        return _qurl(("http" if _use_http_for(raw) else "https") + "://" + raw)
    return search_url(raw, engine)


def make_app_icon():
    icon = QIcon()
    for size in (16, 24, 32, 48, 64, 128, 256):
        pixmap = QPixmap(size, size)
        pixmap.fill(Qt.GlobalColor.transparent)
        painter = QPainter(pixmap)
        painter.setRenderHint(QPainter.RenderHint.Antialiasing)
        radius = size * 0.22
        painter.setPen(Qt.PenStyle.NoPen)
        painter.setBrush(QColor("#1a73e8"))
        painter.drawRoundedRect(QRectF(1, 1, size - 2, size - 2), radius, radius)
        painter.setBrush(QColor("#ffffff"))
        font = QFont("Arial", int(size * 0.48))
        font.setBold(True)
        painter.setFont(font)
        painter.drawText(QRectF(0, -size * 0.04, size, size), Qt.AlignmentFlag.AlignCenter, "A")
        painter.end()
        icon.addPixmap(pixmap)
    return icon


def _arrow_pixmap(forward, color, size=40):
    pixmap = QPixmap(size, size)
    pixmap.fill(Qt.GlobalColor.transparent)
    painter = QPainter(pixmap)
    painter.setRenderHint(QPainter.RenderHint.Antialiasing)
    painter.setPen(Qt.PenStyle.NoPen)
    painter.setBrush(QColor(color))
    scale = size / 20.0
    points = []
    for x, y in BACK_POINTS:
        if forward:
            x = 20.0 - x
        points.append(QPointF(x * scale, y * scale))
    painter.drawPolygon(QPolygonF(points))
    painter.end()
    return pixmap


def _reload_pixmap(color, size=40):
    pixmap = QPixmap(size, size)
    pixmap.fill(Qt.GlobalColor.transparent)
    painter = QPainter(pixmap)
    painter.setRenderHint(QPainter.RenderHint.Antialiasing)
    scale = size / 20.0
    pen = QPen(QColor(color), 1.9 * scale)
    pen.setCapStyle(Qt.PenCapStyle.RoundCap)
    painter.setPen(pen)
    painter.setBrush(Qt.BrushStyle.NoBrush)
    painter.drawArc(QRectF(3 * scale, 3 * scale, 14 * scale, 14 * scale), 35 * 16, 285 * 16)
    ex, ey = 16 * scale, 3 * scale
    tip = QPointF(20 * scale, 7 * scale)
    base1 = QPointF(15 * scale, 8 * scale)
    base2 = QPointF(16 * scale, 2 * scale)
    painter.setPen(Qt.PenStyle.NoPen)
    painter.setBrush(QColor(color))
    painter.drawPolygon(QPolygonF([tip, base1, base2]))
    painter.end()
    return pixmap


def _nav_icon(kind):
    icon = QIcon()
    if kind == "back":
        icon.addPixmap(_arrow_pixmap(False, NAV_COLOR), QIcon.Mode.Normal)
        icon.addPixmap(_arrow_pixmap(False, NAV_DISABLED), QIcon.Mode.Disabled)
    elif kind == "forward":
        icon.addPixmap(_arrow_pixmap(True, NAV_COLOR), QIcon.Mode.Normal)
        icon.addPixmap(_arrow_pixmap(True, NAV_DISABLED), QIcon.Mode.Disabled)
    elif kind == "reload":
        icon.addPixmap(_reload_pixmap(NAV_COLOR), QIcon.Mode.Normal)
    return icon


def _dots_icon(color=NAV_COLOR, size=40):
    pixmap = QPixmap(size, size)
    pixmap.fill(Qt.GlobalColor.transparent)
    painter = QPainter(pixmap)
    painter.setRenderHint(QPainter.RenderHint.Antialiasing)
    painter.setPen(Qt.PenStyle.NoPen)
    painter.setBrush(QColor(color))
    scale = size / 20.0
    for y in (5.5, 10, 14.5):
        painter.drawEllipse(QPointF(10 * scale, y * scale), 1.4 * scale, 1.4 * scale)
    painter.end()
    return QIcon(pixmap)


def _plus_icon(color=NAV_COLOR, size=40):
    pixmap = QPixmap(size, size)
    pixmap.fill(Qt.GlobalColor.transparent)
    painter = QPainter(pixmap)
    painter.setRenderHint(QPainter.RenderHint.Antialiasing)
    pen = QPen(QColor(color), 1.9 * (size / 20.0))
    pen.setCapStyle(Qt.PenCapStyle.RoundCap)
    painter.setPen(pen)
    scale = size / 20.0
    painter.drawLine(QPointF(10 * scale, 4 * scale), QPointF(10 * scale, 16 * scale))
    painter.drawLine(QPointF(4 * scale, 10 * scale), QPointF(16 * scale, 10 * scale))
    painter.end()
    return QIcon(pixmap)


def _star_pixmap(filled, color, size=40):
    """绘制星标图标；filled=True 为实心（已收藏）。"""
    pixmap = QPixmap(size, size)
    pixmap.fill(Qt.GlobalColor.transparent)
    painter = QPainter(pixmap)
    painter.setRenderHint(QPainter.RenderHint.Antialiasing)
    scale = size / 20.0
    polygon = QPolygonF([QPointF(x * scale, y * scale) for x, y in STAR_POINTS])
    if filled:
        painter.setPen(Qt.PenStyle.NoPen)
        painter.setBrush(QColor(color))
    else:
        pen = QPen(QColor(color), 1.6 * scale)
        pen.setJoinStyle(Qt.PenJoinStyle.RoundJoin)
        pen.setCapStyle(Qt.PenCapStyle.RoundCap)
        painter.setPen(pen)
        painter.setBrush(Qt.BrushStyle.NoBrush)
    painter.drawPolygon(polygon)
    painter.end()
    return pixmap


def _star_icon(filled):
    icon = QIcon()
    color = "#1a73e8" if filled else NAV_COLOR
    icon.addPixmap(_star_pixmap(filled, color), QIcon.Mode.Normal)
    icon.addPixmap(_star_pixmap(filled, NAV_DISABLED), QIcon.Mode.Disabled)
    return icon


def chromium_version(profile):
    match = re.search(r"Chrome/([\d.]+)", profile.httpUserAgent())
    return match.group(1).split(".")[0] if match else "140"


def start_page_html(engine, chromium="140"):
    template = json.dumps(SEARCH_ENGINES[engine])
    name = html.escape(engine)
    return """<!doctype html>
<html lang="zh-CN"><head><meta charset="utf-8"><title>新标签页</title>
<style>
* {{ box-sizing: border-box; }}
body {{ margin: 0; min-height: 100vh; display: flex; align-items: center;
  justify-content: center; font-family: "Microsoft YaHei UI", "Segoe UI", sans-serif;
  background: #f8f9fa; color: #202124; }}
main {{ width: min(620px, 86vw); text-align: center; }}
.logo {{ width: 72px; height: 72px; margin: 0 auto 20px; border-radius: 20px;
  background: #1a73e8; color: white; display: grid; place-items: center;
  font-size: 42px; font-weight: 700; box-shadow: 0 8px 24px #1a73e833; }}
h1 {{ font-size: 26px; font-weight: 600; margin: 0 0 8px; }}
.sub {{ color: #5f6368; font-size: 14px; margin-bottom: 28px; }}
form {{ display: flex; }}
input {{ flex: 1; height: 48px; border: 1px solid #dadce0; border-radius: 24px;
  padding: 0 20px; font-size: 15px; outline: none; background: white;
  box-shadow: 0 2px 10px #00000010; }}
input:focus {{ border-color: #1a73e8; }}
.hint {{ margin-top: 30px; color: #80868b; font-size: 12px; }}
</style></head><body><main>
<div class="logo">A</div><h1>Aurora Next</h1>
<div class="sub">Chromium {chromium} · PyQt6</div>
<form id="search"><input id="query" autofocus placeholder="使用 {name} 搜索或输入网址"></form>
<div class="hint">Ctrl+L 地址栏 · Ctrl+T 新建标签 · Ctrl+W 关闭标签</div>
</main><script>
document.getElementById('search').addEventListener('submit', function(event) {{
  event.preventDefault();
  var query = document.getElementById('query').value.trim();
  if (query) location.href = {template}.replace('{{}}', encodeURIComponent(query));
}});
</script></body></html>""".format(
        name=name, template=template, chromium=chromium
    )


class BrowserView(QWebEngineView):
    def __init__(self, profile, window, parent=None):
        super().__init__(parent)
        self.browser_window = window
        self.setPage(QWebEnginePage(profile, self))

    def createWindow(self, _window_type):
        return self.browser_window.add_tab(focus_address=False)


class BrowserWindow(QMainWindow):
    def __init__(self):
        super().__init__()
        self.settings = QSettings(APP_ID, APP_ID)
        self.search_engine = str(
            self.settings.value("search/engine", DEFAULT_SEARCH_ENGINE)
        )
        if self.search_engine not in SEARCH_ENGINES:
            self.search_engine = DEFAULT_SEARCH_ENGINE
        self.profile = self._create_profile()
        self.bookmark_store = browser_data.BookmarkStore()
        self.history_store = browser_data.HistoryStore()
        self._create_actions()
        self._build_ui()
        self._restore_geometry()
        self.profile.downloadRequested.connect(self._download_requested)

    def _create_profile(self):
        data_dir = QStandardPaths.writableLocation(
            QStandardPaths.StandardLocation.AppDataLocation
        )
        if not data_dir:
            data_dir = os.path.join(os.path.expanduser("~"), ".aurora-next")
        profile_dir = os.path.join(data_dir, "profile")
        cache_dir = os.path.join(data_dir, "cache")
        os.makedirs(profile_dir, exist_ok=True)
        os.makedirs(cache_dir, exist_ok=True)

        profile = QWebEngineProfile(APP_ID, self)
        profile.setPersistentStoragePath(profile_dir)
        profile.setCachePath(cache_dir)
        profile.setHttpCacheType(QWebEngineProfile.HttpCacheType.DiskHttpCache)
        profile.setPersistentCookiesPolicy(
            QWebEngineProfile.PersistentCookiesPolicy.ForcePersistentCookies
        )
        return profile

    def _create_actions(self):
        self.back_action = QAction(_nav_icon("back"), "后退", self)
        self.back_action.setShortcut(QKeySequence("Alt+Left"))
        self.back_action.setToolTip("后退 (Alt+Left)")
        self.back_action.setEnabled(False)
        self.back_action.triggered.connect(self.go_back)

        self.forward_action = QAction(_nav_icon("forward"), "前进", self)
        self.forward_action.setShortcut(QKeySequence("Alt+Right"))
        self.forward_action.setToolTip("前进 (Alt+Right)")
        self.forward_action.setEnabled(False)
        self.forward_action.triggered.connect(self.go_forward)

        self.reload_action = QAction(_nav_icon("reload"), "刷新", self)
        self.reload_action.setShortcuts(
            [QKeySequence("F5"), QKeySequence("Ctrl+R")]
        )
        self.reload_action.setToolTip("刷新 (F5 / Ctrl+R)")
        self.reload_action.triggered.connect(self.reload_page)

        for action in (self.back_action, self.forward_action, self.reload_action):
            self.addAction(action)

        self.new_tab_action = QAction("新建标签页", self)
        self.new_tab_action.setShortcut(QKeySequence("Ctrl+T"))
        self.new_tab_action.triggered.connect(lambda: self.add_tab())
        self.addAction(self.new_tab_action)

        self.close_tab_action = QAction("关闭标签页", self)
        self.close_tab_action.setShortcut(QKeySequence("Ctrl+W"))
        self.close_tab_action.triggered.connect(self.close_current_tab)
        self.addAction(self.close_tab_action)

        self.focus_address_action = QAction("聚焦地址栏", self)
        self.focus_address_action.setShortcut(QKeySequence("Ctrl+L"))
        self.focus_address_action.triggered.connect(self.focus_address_bar)
        self.addAction(self.focus_address_action)

        self.stop_action = QAction("停止加载", self)
        self.stop_action.setShortcut(QKeySequence("Esc"))
        self.stop_action.triggered.connect(self.stop_loading)
        self.addAction(self.stop_action)

        self.quit_action = QAction("退出", self)
        self.quit_action.triggered.connect(self.close)

        self.bookmark_action = QAction(_star_icon(False), "收藏此页", self)
        self.bookmark_action.setShortcut(QKeySequence("Ctrl+D"))
        self.bookmark_action.setToolTip("收藏此页 (Ctrl+D)")
        self.bookmark_action.triggered.connect(self.toggle_bookmark)
        self.addAction(self.bookmark_action)

        self.bookmark_manager_action = QAction("书签管理器", self)
        self.bookmark_manager_action.setShortcut(QKeySequence("Ctrl+Shift+O"))
        self.bookmark_manager_action.triggered.connect(self.open_bookmark_manager)
        self.addAction(self.bookmark_manager_action)

        self.history_action = QAction("历史记录", self)
        self.history_action.setShortcut(QKeySequence("Ctrl+H"))
        self.history_action.triggered.connect(self.open_history)
        self.addAction(self.history_action)

        self.import_action = QAction("导入浏览器数据", self)
        self.import_action.triggered.connect(self.open_import_dialog)
        self.addAction(self.import_action)

        for sequence, slot in (
            ("Ctrl+Tab", self.next_tab),
            ("Ctrl+PageDown", self.next_tab),
            ("Ctrl+Shift+Tab", self.previous_tab),
            ("Ctrl+PageUp", self.previous_tab),
        ):
            shortcut = QShortcut(QKeySequence(sequence), self)
            shortcut.activated.connect(slot)

    def _build_ui(self):
        self.setWindowTitle(APP_NAME)
        self.setWindowIcon(make_app_icon())
        screen = QApplication.primaryScreen()
        width, height = 1280, 840
        if screen is not None:
            available = screen.availableGeometry()
            width = min(1280, max(1000, available.width() - 40))
            height = min(840, max(600, available.height() - 60))
        self.resize(width, height)
        self.setStyleSheet(STYLE)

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
        self.tab_bar.setElideMode(Qt.TextElideMode.ElideRight)
        self.tab_bar.setExpanding(False)
        self.tab_bar.setUsesScrollButtons(True)
        self.tab_bar.setDrawBase(False)
        self.tab_bar.setFixedHeight(40)
        self.tab_bar.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Fixed)
        self.tab_bar.currentChanged.connect(self._on_current_tab_changed)
        self.tab_bar.tabMoved.connect(self._on_tab_moved)
        tab_layout.addWidget(self.tab_bar, 0, Qt.AlignmentFlag.AlignBottom)

        self.new_tab_button = QToolButton(self.tab_strip)
        self.new_tab_button.setObjectName("NewTabButton")
        self.new_tab_button.setIcon(_plus_icon())
        self.new_tab_button.setIconSize(QSize(20, 20))
        self.new_tab_button.setToolTip("新建标签页 (Ctrl+T)")
        self.new_tab_button.setCursor(Qt.CursorShape.PointingHandCursor)
        self.new_tab_button.setFixedSize(30, 30)
        self.new_tab_button.clicked.connect(lambda: self.add_tab())
        tab_layout.addWidget(self.new_tab_button, 0, Qt.AlignmentFlag.AlignBottom)
        tab_layout.addStretch(1)
        root.addWidget(self.tab_strip)

        self.toolbar = QToolBar("导航", self)
        self.toolbar.setObjectName("NavigationToolbar")
        self.toolbar.setMovable(False)
        self.toolbar.setFloatable(False)
        self.toolbar.setIconSize(QSize(20, 20))
        self.toolbar.setToolButtonStyle(Qt.ToolButtonStyle.ToolButtonIconOnly)
        self.toolbar.setFixedHeight(50)
        self.toolbar.addAction(self.back_action)
        self.toolbar.addAction(self.forward_action)
        self.toolbar.addAction(self.reload_action)

        self.address_bar = QLineEdit(self)
        self.address_bar.setObjectName("Omnibox")
        self.address_bar.setClearButtonEnabled(True)
        self.address_bar.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.address_bar.setMinimumWidth(160)
        self.address_bar.setFixedHeight(36)
        self.address_bar.returnPressed.connect(self.navigate_to_address)
        self.toolbar.addWidget(self.address_bar)

        self.toolbar.addAction(self.bookmark_action)

        self.search_combo = QComboBox(self)
        self.search_combo.setObjectName("SearchEngine")
        self.search_combo.setToolTip("选择搜索引擎")
        self.search_combo.setMinimumWidth(105)
        self.search_combo.setMaximumWidth(145)
        self.search_combo.setFixedHeight(30)
        self.search_combo.addItems(SEARCH_ENGINES.keys())
        self.search_combo.setCurrentIndex(
            max(0, self.search_combo.findText(self.search_engine))
        )
        self.search_combo.currentTextChanged.connect(self._on_engine_changed)
        self.toolbar.addWidget(self.search_combo)

        self.menu_button = QToolButton(self)
        self.menu_button.setObjectName("MenuButton")
        self.menu_button.setIcon(_dots_icon())
        self.menu_button.setIconSize(QSize(20, 20))
        self.menu_button.setToolTip("菜单")
        self.menu_button.setCursor(Qt.CursorShape.PointingHandCursor)
        self.menu_button.setFixedSize(34, 34)
        self.menu_button.setPopupMode(QToolButton.ToolButtonPopupMode.InstantPopup)
        menu = QMenu(self)
        menu.addAction(self.new_tab_action)
        menu.addAction(self.close_tab_action)
        menu.addSeparator()
        menu.addAction(self.reload_action)
        menu.addSeparator()
        menu.addAction(self.bookmark_manager_action)
        menu.addAction(self.history_action)
        menu.addAction(self.import_action)
        menu.addSeparator()
        menu.addAction(self.quit_action)
        self.menu_button.setMenu(menu)
        self.toolbar.addWidget(self.menu_button)
        root.addWidget(self.toolbar)

        self.bookmark_bar = QToolBar("书签栏", self)
        self.bookmark_bar.setObjectName("BookmarkBar")
        self.bookmark_bar.setMovable(False)
        self.bookmark_bar.setFloatable(False)
        self.bookmark_bar.setIconSize(QSize(16, 16))
        self.bookmark_bar.setToolButtonStyle(Qt.ToolButtonStyle.ToolButtonTextOnly)
        self.bookmark_bar.setFixedHeight(32)
        self.bookmark_bar.setSizePolicy(
            QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed
        )
        self._bookmark_actions = []
        self._refresh_bookmark_bar()
        root.addWidget(self.bookmark_bar)

        self.stack = QStackedWidget(central)
        root.addWidget(self.stack, 1)
        self.setCentralWidget(central)
        self._update_placeholder()

    def _update_placeholder(self):
        self.address_bar.setPlaceholderText(
            "使用 {} 搜索或输入网址".format(self.search_engine)
        )

    def _restore_geometry(self):
        geometry = self.settings.value("window/geometry")
        if geometry is not None:
            self.restoreGeometry(geometry)

    def _load_start_page(self, view):
        view.setHtml(
            start_page_html(self.search_engine, chromium_version(self.profile)),
            QUrl("about:blank"),
        )

    def add_tab(self, url=None, focus_address=True):
        view = BrowserView(self.profile, self, self.stack)
        self.stack.addWidget(view)
        index = self.tab_bar.addTab("新标签页")
        self.tab_bar.setTabToolTip(index, "新标签页")
        self._add_close_button(index, view)
        self.tab_bar.setCurrentIndex(index)

        view.urlChanged.connect(lambda changed, v=view: self._on_url_changed(v, changed))
        view.titleChanged.connect(lambda title, v=view: self._on_title_changed(v, title))
        view.iconChanged.connect(lambda icon, v=view: self._on_icon_changed(v, icon))
        view.loadFinished.connect(lambda ok, v=view: self._on_load_finished(v, ok))

        if url is None:
            self._load_start_page(view)
        else:
            target = url if isinstance(url, QUrl) else resolve_input(str(url), self.search_engine)
            if target.isValid() and not target.isEmpty():
                view.setUrl(target)

        if focus_address:
            self.address_bar.setFocus()
            self.address_bar.selectAll()
        else:
            view.setFocus()
        return view

    def _add_close_button(self, index, view):
        button = QToolButton(self.tab_bar)
        button.setObjectName("TabCloseButton")
        button.setText("×")
        button.setToolTip("关闭标签页")
        button.setFocusPolicy(Qt.FocusPolicy.NoFocus)
        button.setFixedSize(17, 17)
        button.clicked.connect(lambda _checked=False, v=view: self._close_view(v))
        self.tab_bar.setTabButton(
            index, QTabBar.ButtonPosition.RightSide, button
        )

    def current_view(self):
        widget = self.stack.currentWidget()
        return widget if isinstance(widget, BrowserView) else None

    def close_tab(self, index):
        if index < 0 or index >= self.tab_bar.count():
            return
        view = self.stack.widget(index)
        if isinstance(view, QWebEngineView):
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
            self.tab_bar.setCurrentIndex(
                (self.tab_bar.currentIndex() + 1) % self.tab_bar.count()
            )

    def previous_tab(self):
        if self.tab_bar.count() > 1:
            self.tab_bar.setCurrentIndex(
                (self.tab_bar.currentIndex() - 1) % self.tab_bar.count()
            )

    def navigate_to_address(self):
        if self.tab_bar.count() == 0:
            self.add_tab()
        view = self.current_view()
        if view is None:
            return
        target = resolve_input(self.address_bar.text(), self.search_engine)
        self.address_bar.setText(target.toDisplayString())
        view.setUrl(target)
        view.setFocus()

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
            view.reload()

    def stop_loading(self):
        view = self.current_view()
        if view is not None:
            view.stop()

    def focus_address_bar(self):
        self.address_bar.setFocus()
        self.address_bar.selectAll()

    # ------------------------------------------------------------------
    # 书签 / 历史记录
    # ------------------------------------------------------------------

    def open_url_in_new_tab(self, url):
        if not url:
            return
        self.add_tab(url, focus_address=False)

    def toggle_bookmark(self):
        view = self.current_view()
        if view is None:
            return
        url = view.url().toString()
        if not browser_data.is_bookmarkable_url(url):
            return
        title = (view.title() or "").strip() or url
        self.bookmark_store.toggle(title, url)
        self._update_bookmark_state()
        self._refresh_bookmark_bar()

    def _update_bookmark_state(self):
        view = self.current_view()
        url = view.url().toString() if view is not None else ""
        enabled = bool(url) and browser_data.is_bookmarkable_url(url)
        bookmarked = enabled and self.bookmark_store.contains(url)
        self.bookmark_action.setEnabled(enabled)
        self.bookmark_action.setIcon(_star_icon(bookmarked))
        if bookmarked:
            self.bookmark_action.setText("取消收藏")
            self.bookmark_action.setToolTip("取消收藏当前页面 (Ctrl+D)")
        else:
            self.bookmark_action.setText("收藏此页")
            self.bookmark_action.setToolTip(
                "收藏当前页面 (Ctrl+D)" if enabled else "当前页面无法收藏"
            )

    def _refresh_bookmark_bar(self):
        for action in getattr(self, "_bookmark_actions", []):
            self.bookmark_bar.removeAction(action)
            action.deleteLater()
        self._bookmark_actions = []

        items = self.bookmark_store.items()
        if not items:
            empty_action = QAction("暂无书签，点击地址栏右侧的星标即可收藏", self.bookmark_bar)
            empty_action.setEnabled(False)
            self.bookmark_bar.addAction(empty_action)
            self._bookmark_actions.append(empty_action)
            return

        for entry in items:
            title = entry.get("title") or entry.get("url") or ""
            label = title if len(title) <= 28 else title[:27] + "…"
            action = QAction(label.replace("&", "&&"), self.bookmark_bar)
            action.setToolTip("{}\n{}".format(title, entry.get("url", "")))
            action.triggered.connect(
                lambda _checked=False, url=entry.get("url"): self.open_url_in_new_tab(url)
            )
            self.bookmark_bar.addAction(action)
            self._bookmark_actions.append(action)

    def _record_history(self, view):
        if view is None:
            return
        url = view.url().toString()
        if not browser_data.is_http_url(url):
            return
        self.history_store.add(url, (view.title() or "").strip())

    def open_bookmark_manager(self):
        dialog = BookmarkManagerDialog(
            self.bookmark_store, self.open_url_in_new_tab, self
        )
        dialog.exec()
        self._refresh_bookmark_bar()
        self._update_bookmark_state()

    def open_history(self):
        dialog = HistoryDialog(self.history_store, self.open_url_in_new_tab, self)
        dialog.exec()

    def open_import_dialog(self):
        dialog = ImportDialog(self.bookmark_store, self.history_store, self)
        dialog.exec()
        if dialog.imported_any:
            self._refresh_bookmark_bar()
            self._update_bookmark_state()

    # ------------------------------------------------------------------

    def _on_engine_changed(self, name):
        if name not in SEARCH_ENGINES or name == self.search_engine:
            return
        self.search_engine = name
        self.settings.setValue("search/engine", name)
        self.settings.sync()
        self._update_placeholder()
        view = self.current_view()
        if view is not None and view.url().toString() in ("", "about:blank"):
            self._load_start_page(view)

    def _on_current_tab_changed(self, index):
        if index < 0:
            self.address_bar.clear()
            self.back_action.setEnabled(False)
            self.forward_action.setEnabled(False)
            self.bookmark_action.setEnabled(False)
            self.setWindowTitle(APP_NAME)
            return
        if index < self.stack.count():
            self.stack.setCurrentIndex(index)
        view = self.current_view()
        if view is None:
            return
        self._show_url(view.url())
        self._update_navigation()
        self._update_title()
        self._update_bookmark_state()

    def _on_url_changed(self, view, url):
        if view is self.current_view():
            self._show_url(url)
            self._update_navigation()
            self._update_bookmark_state()

    def _on_title_changed(self, view, title):
        index = self.stack.indexOf(view)
        if index == -1:
            return
        title = (title or "").strip() or "新标签页"
        self.tab_bar.setTabText(index, title)
        self.tab_bar.setTabToolTip(index, title)
        if view is self.current_view():
            self._update_title()
            self._update_bookmark_state()
        self._record_history(view)

    def _on_icon_changed(self, view, icon):
        index = self.stack.indexOf(view)
        if index != -1 and not icon.isNull():
            self.tab_bar.setTabIcon(index, icon)

    def _on_load_finished(self, view, _ok):
        self._record_history(view)
        if view is self.current_view():
            self._update_navigation()
            self._update_bookmark_state()

    def _window_title(self):
        view = self.current_view()
        title = (view.title() if view is not None else "").strip()
        return "{} - {}".format(title, APP_NAME) if title else APP_NAME

    def _update_title(self):
        self.setWindowTitle(self._window_title())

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

    def _download_requested(self, item):
        name = item.downloadFileName() or "download"
        directory = QStandardPaths.writableLocation(
            QStandardPaths.StandardLocation.DownloadLocation
        )
        path, _ = QFileDialog.getSaveFileName(
            self, "保存文件", os.path.join(directory, name)
        )
        if not path:
            item.cancel()
            return
        item.setDownloadDirectory(os.path.dirname(path))
        item.setDownloadFileName(os.path.basename(path))
        item.accept()

    def closeEvent(self, event):
        self.settings.setValue("window/geometry", self.saveGeometry())
        while self.stack.count():
            view = self.stack.widget(0)
            self.stack.removeWidget(view)
            if isinstance(view, QWebEngineView):
                view.stop()
                view.deleteLater()
        super().closeEvent(event)


def apply_ui_font(app):
    available = set(QFontDatabase.families())
    for family in (
        "Microsoft YaHei UI",
        "Microsoft YaHei",
        "Segoe UI",
        "Noto Sans CJK SC",
        "Arial",
    ):
        if family in available:
            font = QFont(family, 9)
            font.setStyleHint(QFont.StyleHint.SansSerif)
            app.setFont(font)
            return


def main():
    QApplication.setAttribute(
        Qt.ApplicationAttribute.AA_ShareOpenGLContexts, True
    )
    app = QApplication(sys.argv)
    apply_ui_font(app)
    app.setApplicationName(APP_ID)
    app.setApplicationDisplayName(APP_NAME)
    app.setOrganizationName(APP_ID)
    app.setApplicationVersion(VERSION)
    app.setWindowIcon(make_app_icon())

    window = BrowserWindow()
    startup = " ".join(sys.argv[1:]).strip()
    if startup:
        window.add_tab(resolve_input(startup, window.search_engine), focus_address=False)
    else:
        window.add_tab()
    window.show()
    return app.exec()


if __name__ == "__main__":
    sys.exit(main())
