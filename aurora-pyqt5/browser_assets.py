import html
import json
import math

from PyQt5.QtCore import QPointF, QRectF, QSize, Qt
from PyQt5.QtGui import QColor, QIcon, QPainter, QPen, QPixmap, QPolygonF


SEARCH_ENGINES = {
    "Yandex": "https://yandex.com/search/?text={}",
    "Google": "https://www.google.com/search?q={}",
    "Bing": "https://www.bing.com/search?q={}",
    "Baidu": "https://www.baidu.com/s?wd={}",
    "DuckDuckGo": "https://duckduckgo.com/?q={}",
    "Sogou": "https://www.sogou.com/web?query={}",
}
DEFAULT_SEARCH_ENGINE = "Yandex"


def make_app_icon(size=64):
    pixmap = QPixmap(size, size)
    pixmap.fill(Qt.transparent)
    painter = QPainter(pixmap)
    painter.setRenderHint(QPainter.Antialiasing)
    rect = QRectF(3, 3, size - 6, size - 6)
    for color, start in (("#EA4335", 90), ("#FBBC05", -30), ("#34A853", -150)):
        painter.setPen(Qt.NoPen)
        painter.setBrush(QColor(color))
        painter.drawPie(rect, int(start * 16), int(120 * 16))
    painter.setBrush(QColor("#ffffff"))
    painter.drawEllipse(QRectF(size * 0.25, size * 0.25, size * 0.5, size * 0.5))
    painter.setBrush(QColor("#4285F4"))
    painter.drawEllipse(QRectF(size * 0.31, size * 0.31, size * 0.38, size * 0.38))
    painter.end()
    return QIcon(pixmap)


def make_icon(name, color="#5f6368", size=24):
    scale = 3
    pixmap = QPixmap(size * scale, size * scale)
    pixmap.fill(Qt.transparent)
    painter = QPainter(pixmap)
    painter.setRenderHint(QPainter.Antialiasing)
    painter.scale(scale, scale)
    pen = QPen(QColor(color), 1.9, Qt.SolidLine, Qt.RoundCap, Qt.RoundJoin)
    painter.setPen(pen)
    painter.setBrush(Qt.NoBrush)

    if name in ("back", "forward"):
        if name == "forward":
            painter.translate(size, 0)
            painter.scale(-1, 1)
        painter.drawLine(QPointF(18, 12), QPointF(6, 12))
        painter.drawPolyline(
            QPolygonF([QPointF(11, 6), QPointF(5, 12), QPointF(11, 18)])
        )
    elif name == "reload":
        painter.drawArc(QRectF(5, 5, 14, 14), 35 * 16, 285 * 16)
        painter.drawPolyline(
            QPolygonF([QPointF(16, 3), QPointF(20, 7), QPointF(15, 8)])
        )
    elif name == "home":
        painter.drawPolyline(
            QPolygonF([QPointF(3, 11), QPointF(12, 4), QPointF(21, 11)])
        )
        painter.drawPolyline(
            QPolygonF(
                [QPointF(6, 10), QPointF(6, 20), QPointF(18, 20), QPointF(18, 10)]
            )
        )
        painter.drawLine(QPointF(10, 20), QPointF(10, 14))
        painter.drawLine(QPointF(14, 20), QPointF(14, 14))
    elif name in ("star", "star-filled"):
        points = []
        for index in range(10):
            angle = -math.pi / 2 + index * math.pi / 5
            radius = 9 if index % 2 == 0 else 4.2
            points.append(
                QPointF(12 + math.cos(angle) * radius, 12 + math.sin(angle) * radius)
            )
        if name == "star-filled":
            painter.setBrush(QColor(color))
        painter.drawPolygon(QPolygonF(points))
    elif name == "plus":
        painter.drawLine(QPointF(12, 5), QPointF(12, 19))
        painter.drawLine(QPointF(5, 12), QPointF(19, 12))
    elif name == "close":
        painter.drawLine(QPointF(6, 6), QPointF(18, 18))
        painter.drawLine(QPointF(18, 6), QPointF(6, 18))
    elif name == "menu":
        painter.setBrush(QColor(color))
        for y in (5, 12, 19):
            painter.drawEllipse(QPointF(12, y), 1.25, 1.25)
    elif name == "download":
        painter.drawLine(QPointF(12, 3), QPointF(12, 15))
        painter.drawPolyline(
            QPolygonF([QPointF(7, 10), QPointF(12, 15), QPointF(17, 10)])
        )
        painter.drawPolyline(
            QPolygonF([QPointF(4, 16), QPointF(4, 20), QPointF(20, 20), QPointF(20, 16)])
        )
    elif name == "history":
        painter.drawArc(QRectF(4, 4, 16, 16), 40 * 16, 300 * 16)
        painter.drawPolyline(
            QPolygonF([QPointF(3, 4), QPointF(3, 10), QPointF(9, 9)])
        )
        painter.drawLine(QPointF(12, 7), QPointF(12, 13))
        painter.drawLine(QPointF(12, 13), QPointF(16, 15))
    elif name == "settings":
        painter.drawEllipse(QPointF(12, 12), 3, 3)
        painter.drawEllipse(QPointF(12, 12), 7, 7)
        for index in range(8):
            angle = index * math.pi / 4
            painter.drawLine(
                QPointF(12 + math.cos(angle) * 7, 12 + math.sin(angle) * 7),
                QPointF(12 + math.cos(angle) * 10, 12 + math.sin(angle) * 10),
            )
    elif name == "search":
        painter.drawEllipse(QPointF(10, 10), 6, 6)
        painter.drawLine(QPointF(14.5, 14.5), QPointF(20, 20))
    elif name == "incognito":
        painter.drawArc(QRectF(4, 8, 16, 12), 180 * 16, 180 * 16)
        painter.drawLine(QPointF(4, 14), QPointF(20, 14))
        painter.drawEllipse(QPointF(8, 15), 2, 2)
        painter.drawEllipse(QPointF(16, 15), 2, 2)
        painter.drawLine(QPointF(10, 15), QPointF(14, 15))
    elif name == "devtools":
        painter.drawPolyline(
            QPolygonF([QPointF(8, 5), QPointF(3, 12), QPointF(8, 19)])
        )
        painter.drawPolyline(
            QPolygonF([QPointF(16, 5), QPointF(21, 12), QPointF(16, 19)])
        )
        painter.drawLine(QPointF(14, 4), QPointF(10, 20))
    painter.end()
    return QIcon(pixmap.scaled(QSize(size, size), Qt.KeepAspectRatio, Qt.SmoothTransformation))


_STYLE = """
QWidget { background: $BG; color: $TEXT; font-size: 16px; }
QMainWindow, QDialog { background: $BG; }
QWidget#TabStrip { background: $TABSTRIP; }
QTabBar#BrowserTabs { background: transparent; }
QTabBar#BrowserTabs::tab {
    background: transparent; color: $MUTED; border: none;
    border-top-left-radius: 10px; border-top-right-radius: 10px;
    padding: 8px 6px 9px 12px; margin: 0px; min-width: 140px;
    max-width: 240px; text-align: left;
}
QTabBar#BrowserTabs::tab:selected { background: $BG; color: $TEXT; }
QTabBar#BrowserTabs::tab:hover:!selected { background: $HOVER; }
QToolButton#TabCloseButton {
    background: transparent; border: none; border-radius: 10px;
    color: $MUTED; font-size: 19px; padding: 0px 0px 2px 0px;
}
QToolButton#TabCloseButton:hover { background: $HOVER; color: $TEXT; }
QToolBar#NavigationToolbar, QToolBar#BookmarksBar {
    background: $BG; border: none; padding: 4px 10px; spacing: 2px;
}
QToolBar#BookmarksBar { padding: 2px 10px; border-bottom: 1px solid $BORDER; }
QToolBar#BookmarksBar QToolButton {
    background: transparent; border: none; border-radius: 5px;
    color: $TEXT; padding: 4px 8px; max-width: 180px;
}
QToolBar QToolButton {
    background: transparent; border: none; border-radius: 16px; padding: 6px;
}
QToolBar QToolButton:hover { background: $HOVER; }
QToolBar QToolButton:pressed { background: $ACTIVE; }
QToolBar QToolButton:disabled { background: transparent; }
QToolButton#NewTabButton, QToolButton#MenuButton {
    background: transparent; border: none; border-radius: 15px;
    color: $MUTED; padding: 5px;
}
QToolButton#NewTabButton:hover, QToolButton#MenuButton:hover { background: $HOVER; }
QToolButton#MenuButton::menu-indicator { image: none; width: 0px; }
QLineEdit, QComboBox, QSpinBox {
    background: $INPUT; border: 1px solid $BORDER; border-radius: 6px;
    color: $TEXT; padding: 6px 9px; selection-background-color: $BLUE;
}
QLineEdit#Omnibox {
    background: $OMNIBOX; border: 1px solid $OMNIBOX; border-radius: 17px;
    color: $TEXT; font-size: 13px; padding: 1px 12px;
}
QLineEdit#Omnibox:focus { background: $BG; border: 1px solid $BLUE; }
QComboBox::drop-down { border: none; width: 22px; }
QComboBox QAbstractItemView {
    background: $BG; border: 1px solid $BORDER;
    selection-background-color: $SELECTION; selection-color: $TEXT; padding: 4px;
}
QMenu {
    background: $BG; border: 1px solid $BORDER; border-radius: 8px; padding: 6px;
}
QMenu::item { padding: 7px 28px 7px 12px; border-radius: 4px; }
QMenu::item:selected { background: $HOVER; }
QMenu::separator { background: $BORDER; height: 1px; margin: 5px 8px; }
QLabel#StatusBubble {
    background: $BUBBLE; color: $BUBBLETEXT; border-radius: 8px;
    padding: 5px 10px; font-size: 11px;
}
QLabel#MutedLabel { color: $MUTED; }
QWidget#FindBar { background: $BG; border-bottom: 1px solid $BORDER; }
QProgressBar#LoadProgress {
    background: transparent; border: none; max-height: 3px; min-height: 3px;
}
QProgressBar#LoadProgress::chunk { background: $BLUE; }
QPushButton {
    background: $INPUT; border: 1px solid $BORDER; border-radius: 6px; padding: 7px 14px;
}
QPushButton:hover { background: $HOVER; }
QPushButton:pressed { background: $ACTIVE; }
QPushButton#PrimaryButton { background: $BLUE; color: white; border-color: $BLUE; }
QTableWidget, QTreeWidget, QListWidget {
    background: $BG; alternate-background-color: $INPUT; border: 1px solid $BORDER;
    border-radius: 6px; gridline-color: $BORDER; selection-background-color: $SELECTION;
    selection-color: $TEXT;
}
QHeaderView::section {
    background: $INPUT; color: $TEXT; border: none; border-bottom: 1px solid $BORDER;
    padding: 7px;
}
QTabWidget::pane { border: 1px solid $BORDER; border-radius: 6px; }
QTabBar::tab { background: $INPUT; color: $TEXT; padding: 8px 14px; }
QTabBar::tab:selected { background: $SELECTION; }
QCheckBox { spacing: 8px; }
QScrollBar:vertical { background: $BG; width: 12px; }
QScrollBar::handle:vertical { background: $BORDER; border-radius: 5px; min-height: 30px; }
QToolTip { background: $BUBBLE; color: $BUBBLETEXT; border: none; padding: 4px; }
"""


def build_stylesheet(dark=False, incognito=False):
    palette = {
        "$BG": "#202124" if dark else "#ffffff",
        "$TEXT": "#e8eaed" if dark else "#202124",
        "$MUTED": "#bdc1c6" if dark else "#5f6368",
        "$TABSTRIP": "#292a2d" if incognito else ("#171717" if dark else "#dee1e6"),
        "$HOVER": "#3c4043" if dark else "#e8eaed",
        "$ACTIVE": "#4a4d51" if dark else "#dadce0",
        "$BORDER": "#5f6368" if dark else "#dadce0",
        "$INPUT": "#303134" if dark else "#f8f9fa",
        "$OMNIBOX": "#303134" if dark else "#f1f3f4",
        "$SELECTION": "#174ea6" if dark else "#e8f0fe",
        "$BLUE": "#8ab4f8" if dark else "#1a73e8",
        "$BUBBLE": "#e8eaed" if dark else "#202124",
        "$BUBBLETEXT": "#202124" if dark else "#ffffff",
    }
    style = _STYLE
    for key, value in sorted(palette.items(), key=lambda item: -len(item[0])):
        style = style.replace(key, value)
    return style


def new_tab_html(bookmarks, engine_name, search_template, dark=False):
    cards = []
    for bookmark in bookmarks[:12]:
        if not bookmark["url"].lower().startswith(("http://", "https://", "file://")):
            continue
        title = html.escape(bookmark["title"])
        url = html.escape(bookmark["url"], quote=True)
        initial = html.escape((bookmark["title"] or "?")[0].upper())
        cards.append(
            '<a class="card" href="{}"><span class="icon">{}</span>'
            '<span class="label">{}</span></a>'.format(url, initial, title)
        )
    if not cards:
        cards.append(
            '<div class="empty">按 Ctrl+D 收藏网页后，常用网站会显示在这里</div>'
        )
    background = "#202124" if dark else "#f8f9fa"
    foreground = "#e8eaed" if dark else "#202124"
    muted = "#9aa0a6" if dark else "#5f6368"
    card = "#303134" if dark else "#ffffff"
    template_js = json.dumps(search_template)
    return """<!doctype html>
<html lang="zh-CN"><head><meta charset="utf-8"><title>新标签页</title>
<style>
* {{ box-sizing: border-box; }}
body {{ margin: 0; background: {background}; color: {foreground};
  font-family: "Microsoft YaHei UI", "Segoe UI", sans-serif; }}
main {{ max-width: 850px; margin: 9vh auto 40px; padding: 0 28px; text-align: center; }}
.logo {{ width: 68px; height: 68px; margin: 0 auto 22px; border-radius: 50%;
  background: conic-gradient(#ea4335 0 33%, #fbbc05 0 66%, #34a853 0); position: relative; }}
.logo:after {{ content: ""; position: absolute; inset: 18px; border-radius: 50%;
  background: #4285f4; border: 7px solid {background}; }}
h1 {{ font-size: 22px; font-weight: 500; margin: 0 0 26px; }}
form {{ display: flex; max-width: 620px; margin: 0 auto 50px; }}
input {{ flex: 1; min-width: 0; height: 48px; padding: 0 20px; border-radius: 24px;
  border: 1px solid {muted}; outline: none; background: {card}; color: {foreground};
  font-size: 15px; box-shadow: 0 2px 8px #00000012; }}
input:focus {{ border-color: #4285f4; }}
.grid {{ display: grid; grid-template-columns: repeat(auto-fill, 112px);
  justify-content: center; gap: 14px; }}
.card {{ display: flex; min-height: 104px; padding: 14px 8px; border-radius: 12px;
  background: {card}; color: {foreground}; text-decoration: none;
  flex-direction: column; align-items: center; gap: 10px; }}
.card:hover {{ filter: brightness(1.08); box-shadow: 0 2px 10px #00000018; }}
.icon {{ display: grid; place-items: center; width: 42px; height: 42px;
  border-radius: 50%; background: #4285f4; color: white; font-size: 19px; }}
.label {{ width: 100%; overflow: hidden; text-overflow: ellipsis; white-space: nowrap;
  font-size: 12px; }}
.empty {{ grid-column: 1 / -1; color: {muted}; padding: 30px; }}
.hint {{ color: {muted}; font-size: 12px; margin-top: 50px; }}
</style></head><body><main>
<div class="logo"></div><h1>Aurora Browser</h1>
<form id="search"><input id="query" autofocus placeholder="使用 {engine} 搜索或输入网址"
  aria-label="搜索"></form>
<div class="grid">{cards}</div>
<div class="hint">Ctrl+L 地址栏 · Ctrl+D 收藏 · Ctrl+H 历史 · Ctrl+J 下载</div>
</main><script>
document.getElementById('search').addEventListener('submit', function(event) {{
  event.preventDefault();
  var query = document.getElementById('query').value.trim();
  if (query) location.href = {template}.replace('{{}}', encodeURIComponent(query));
}});
</script></body></html>""".format(
        background=background,
        foreground=foreground,
        muted=muted,
        card=card,
        engine=html.escape(engine_name),
        cards="".join(cards),
        template=template_js,
    )
