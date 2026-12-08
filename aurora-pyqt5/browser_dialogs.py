import datetime
import os

from PyQt5.QtCore import Qt, QTimer, QUrl
from PyQt5.QtGui import QDesktopServices
from PyQt5.QtWidgets import (
    QCheckBox,
    QComboBox,
    QDialog,
    QFileDialog,
    QFormLayout,
    QHBoxLayout,
    QHeaderView,
    QLabel,
    QLineEdit,
    QMessageBox,
    QPushButton,
    QSpinBox,
    QTableWidget,
    QTableWidgetItem,
    QTabWidget,
    QVBoxLayout,
    QWidget,
)

from browser_assets import SEARCH_ENGINES


class BookmarkEditDialog(QDialog):
    def __init__(self, parent=None, title="", url=""):
        super().__init__(parent)
        self.setWindowTitle("编辑书签" if title else "添加书签")
        self.setMinimumWidth(480)
        layout = QVBoxLayout(self)
        form = QFormLayout()
        self.title_edit = QLineEdit(title)
        self.url_edit = QLineEdit(url)
        form.addRow("名称", self.title_edit)
        form.addRow("网址", self.url_edit)
        layout.addLayout(form)
        buttons = QHBoxLayout()
        buttons.addStretch(1)
        cancel = QPushButton("取消")
        save = QPushButton("保存")
        save.setObjectName("PrimaryButton")
        cancel.clicked.connect(self.reject)
        save.clicked.connect(self._save)
        buttons.addWidget(cancel)
        buttons.addWidget(save)
        layout.addLayout(buttons)

    def _save(self):
        if not self.url_edit.text().strip():
            QMessageBox.warning(self, "添加书签", "请输入网址。")
            return
        self.accept()


class BookmarkManagerDialog(QDialog):
    def __init__(self, store, open_url, parent=None):
        super().__init__(parent)
        self.store = store
        self.open_url = open_url
        self.setWindowTitle("书签管理器")
        self.resize(780, 520)
        layout = QVBoxLayout(self)
        self.search_edit = QLineEdit()
        self.search_edit.setPlaceholderText("搜索书签")
        self.search_edit.textChanged.connect(self.refresh)
        layout.addWidget(self.search_edit)
        self.table = QTableWidget(0, 2)
        self.table.setHorizontalHeaderLabels(["名称", "网址"])
        self.table.setSelectionBehavior(QTableWidget.SelectRows)
        self.table.setSelectionMode(QTableWidget.ExtendedSelection)
        self.table.setEditTriggers(QTableWidget.NoEditTriggers)
        self.table.setAlternatingRowColors(True)
        self.table.horizontalHeader().setSectionResizeMode(0, QHeaderView.ResizeToContents)
        self.table.horizontalHeader().setSectionResizeMode(1, QHeaderView.Stretch)
        self.table.doubleClicked.connect(self.open_selected)
        layout.addWidget(self.table, 1)
        buttons = QHBoxLayout()
        for text, callback in (
            ("添加", self.add_bookmark),
            ("编辑", self.edit_selected),
            ("删除", self.delete_selected),
            ("新标签页打开", self.open_selected),
        ):
            button = QPushButton(text)
            button.clicked.connect(callback)
            buttons.addWidget(button)
        buttons.addStretch(1)
        close = QPushButton("关闭")
        close.clicked.connect(self.accept)
        buttons.addWidget(close)
        layout.addLayout(buttons)
        self.store.changed.connect(self.refresh)
        self.refresh()

    def refresh(self):
        query = self.search_edit.text().lower()
        items = [
            item
            for item in self.store.all()
            if query in item["title"].lower() or query in item["url"].lower()
        ]
        self.table.setRowCount(len(items))
        for row, item in enumerate(items):
            title = QTableWidgetItem(item["title"])
            title.setData(Qt.UserRole, item["id"])
            self.table.setItem(row, 0, title)
            self.table.setItem(row, 1, QTableWidgetItem(item["url"]))

    def selected_ids(self):
        return sorted(
            {
                index.row()
                for index in self.table.selectionModel().selectedRows()
            }
        )

    def _item(self, row):
        cell = self.table.item(row, 0)
        return self.store.find(cell.data(Qt.UserRole)) if cell else None

    def add_bookmark(self):
        dialog = BookmarkEditDialog(self)
        if dialog.exec_() == QDialog.Accepted:
            self.store.add(dialog.title_edit.text(), dialog.url_edit.text().strip())

    def edit_selected(self):
        rows = self.selected_ids()
        if len(rows) != 1:
            return
        item = self._item(rows[0])
        if not item:
            return
        dialog = BookmarkEditDialog(self, item["title"], item["url"])
        if dialog.exec_() == QDialog.Accepted:
            self.store.update(
                item["id"], dialog.title_edit.text(), dialog.url_edit.text().strip()
            )

    def delete_selected(self):
        rows = self.selected_ids()
        if not rows:
            return
        answer = QMessageBox.question(
            self, "删除书签", "确定删除选中的 {} 个书签吗？".format(len(rows))
        )
        if answer != QMessageBox.Yes:
            return
        for row in rows:
            item = self._item(row)
            if item:
                self.store.remove(item["id"])

    def open_selected(self):
        for row in self.selected_ids():
            item = self._item(row)
            if item:
                self.open_url(item["url"])


class HistoryDialog(QDialog):
    def __init__(self, store, open_url, parent=None):
        super().__init__(parent)
        self.store = store
        self.open_url = open_url
        self.setWindowTitle("历史记录")
        self.resize(900, 560)
        layout = QVBoxLayout(self)
        self.search_edit = QLineEdit()
        self.search_edit.setPlaceholderText("搜索历史记录")
        self.search_edit.textChanged.connect(self.refresh)
        layout.addWidget(self.search_edit)
        self.table = QTableWidget(0, 3)
        self.table.setHorizontalHeaderLabels(["时间", "标题", "网址"])
        self.table.setSelectionBehavior(QTableWidget.SelectRows)
        self.table.setSelectionMode(QTableWidget.ExtendedSelection)
        self.table.setEditTriggers(QTableWidget.NoEditTriggers)
        self.table.setAlternatingRowColors(True)
        self.table.horizontalHeader().setSectionResizeMode(0, QHeaderView.ResizeToContents)
        self.table.horizontalHeader().setSectionResizeMode(1, QHeaderView.ResizeToContents)
        self.table.horizontalHeader().setSectionResizeMode(2, QHeaderView.Stretch)
        self.table.doubleClicked.connect(self.open_selected)
        layout.addWidget(self.table, 1)
        self.summary = QLabel()
        self.summary.setObjectName("MutedLabel")
        layout.addWidget(self.summary)
        buttons = QHBoxLayout()
        for text, callback in (
            ("新标签页打开", self.open_selected),
            ("删除所选", self.delete_selected),
            ("清空历史记录", self.clear_history),
        ):
            button = QPushButton(text)
            button.clicked.connect(callback)
            buttons.addWidget(button)
        buttons.addStretch(1)
        close = QPushButton("关闭")
        close.clicked.connect(self.accept)
        buttons.addWidget(close)
        layout.addLayout(buttons)
        self.refresh()

    def refresh(self):
        rows = self.store.search(self.search_edit.text().strip())
        self.table.setRowCount(len(rows))
        for row, (visit_id, url, title, timestamp) in enumerate(rows):
            time_text = datetime.datetime.fromtimestamp(timestamp / 1000).strftime(
                "%Y-%m-%d %H:%M:%S"
            )
            time_item = QTableWidgetItem(time_text)
            time_item.setData(Qt.UserRole, visit_id)
            self.table.setItem(row, 0, time_item)
            self.table.setItem(row, 1, QTableWidgetItem(title))
            self.table.setItem(row, 2, QTableWidgetItem(url))
        self.summary.setText("共 {} 条访问记录".format(self.store.count()))

    def selected_rows(self):
        return sorted({index.row() for index in self.table.selectionModel().selectedRows()})

    def open_selected(self):
        for row in self.selected_rows():
            cell = self.table.item(row, 2)
            if cell:
                self.open_url(cell.text())

    def delete_selected(self):
        ids = []
        for row in self.selected_rows():
            cell = self.table.item(row, 0)
            if cell:
                ids.append(cell.data(Qt.UserRole))
        if not ids:
            return
        answer = QMessageBox.question(
            self, "删除历史记录", "确定删除选中的 {} 条记录吗？".format(len(ids))
        )
        if answer != QMessageBox.Yes:
            return
        self.store.delete(ids)
        self.refresh()

    def clear_history(self):
        answer = QMessageBox.question(
            self, "清空历史记录", "确定删除全部浏览历史吗？此操作无法撤销。"
        )
        if answer == QMessageBox.Yes:
            self.store.clear()
            self.refresh()


class DownloadsDialog(QDialog):
    def __init__(self, manager, parent=None):
        super().__init__(parent)
        self.manager = manager
        self.setWindowTitle("下载内容")
        self.resize(850, 450)
        layout = QVBoxLayout(self)
        self.table = QTableWidget(0, 4)
        self.table.setHorizontalHeaderLabels(["文件", "状态", "进度", "保存位置"])
        self.table.setSelectionBehavior(QTableWidget.SelectRows)
        self.table.setSelectionMode(QTableWidget.SingleSelection)
        self.table.setEditTriggers(QTableWidget.NoEditTriggers)
        self.table.setAlternatingRowColors(True)
        self.table.horizontalHeader().setSectionResizeMode(0, QHeaderView.ResizeToContents)
        self.table.horizontalHeader().setSectionResizeMode(1, QHeaderView.ResizeToContents)
        self.table.horizontalHeader().setSectionResizeMode(2, QHeaderView.ResizeToContents)
        self.table.horizontalHeader().setSectionResizeMode(3, QHeaderView.Stretch)
        self.table.doubleClicked.connect(self.open_file)
        layout.addWidget(self.table, 1)
        buttons = QHBoxLayout()
        for text, callback in (
            ("暂停", self.pause),
            ("继续", self.resume),
            ("取消", self.cancel),
            ("打开文件", self.open_file),
            ("打开所在文件夹", self.open_folder),
            ("清除已完成记录", self.clear_finished),
        ):
            button = QPushButton(text)
            button.clicked.connect(callback)
            buttons.addWidget(button)
        buttons.addStretch(1)
        close = QPushButton("关闭")
        close.clicked.connect(self.accept)
        buttons.addWidget(close)
        layout.addLayout(buttons)
        self.timer = QTimer(self)
        self.timer.timeout.connect(self.refresh)
        self.timer.start(400)
        self.refresh()

    def refresh(self):
        selected = self.selected_entry()
        selected_id = selected["id"] if selected else None
        entries = self.manager.entries
        self.table.setRowCount(len(entries))
        for row, entry in enumerate(entries):
            received = entry["received"]
            total = entry["total"]
            if total > 0:
                progress = "{:.0f}%（{} / {}）".format(
                    received * 100 / total,
                    self._size(received),
                    self._size(total),
                )
            else:
                progress = self._size(received)
            values = (entry["name"], entry["state"], progress, entry["path"])
            for column, value in enumerate(values):
                item = QTableWidgetItem(value)
                if column == 0:
                    item.setData(Qt.UserRole, entry["id"])
                self.table.setItem(row, column, item)
            if entry["id"] == selected_id:
                self.table.selectRow(row)

    @staticmethod
    def _size(value):
        value = float(value or 0)
        for unit in ("B", "KB", "MB", "GB"):
            if value < 1024 or unit == "GB":
                return "{:.1f} {}".format(value, unit)
            value /= 1024

    def selected_entry(self):
        rows = self.table.selectionModel().selectedRows()
        if not rows:
            return None
        cell = self.table.item(rows[0].row(), 0)
        if not cell:
            return None
        entry_id = cell.data(Qt.UserRole)
        return next((entry for entry in self.manager.entries if entry["id"] == entry_id), None)

    def pause(self):
        entry = self.selected_entry()
        if entry:
            self.manager.pause(entry)

    def resume(self):
        entry = self.selected_entry()
        if entry:
            self.manager.resume(entry)

    def cancel(self):
        entry = self.selected_entry()
        if entry:
            self.manager.cancel(entry)

    def open_file(self):
        entry = self.selected_entry()
        if entry and entry["state"] == "已完成" and os.path.isfile(entry["path"]):
            QDesktopServices.openUrl(QUrl.fromLocalFile(entry["path"]))

    def open_folder(self):
        entry = self.selected_entry()
        if entry:
            directory = os.path.dirname(entry["path"])
            if os.path.isdir(directory):
                QDesktopServices.openUrl(QUrl.fromLocalFile(directory))

    def clear_finished(self):
        self.manager.clear_finished()
        self.refresh()


class SettingsDialog(QDialog):
    def __init__(self, window):
        super().__init__(window)
        self.window = window
        self.settings = window.settings
        self.setWindowTitle("设置")
        self.resize(650, 560)
        layout = QVBoxLayout(self)
        tabs = QTabWidget()
        tabs.addTab(self._general_page(), "常规")
        tabs.addTab(self._privacy_page(), "隐私与安全")
        tabs.addTab(self._appearance_page(), "外观")
        tabs.addTab(self._network_page(), "网络")
        layout.addWidget(tabs, 1)
        buttons = QHBoxLayout()
        self.restart_label = QLabel("代理设置在下次启动浏览器后生效。")
        self.restart_label.setObjectName("MutedLabel")
        buttons.addWidget(self.restart_label)
        buttons.addStretch(1)
        cancel = QPushButton("取消")
        save = QPushButton("保存")
        save.setObjectName("PrimaryButton")
        cancel.clicked.connect(self.reject)
        save.clicked.connect(self.save)
        buttons.addWidget(cancel)
        buttons.addWidget(save)
        layout.addLayout(buttons)

    def _general_page(self):
        page = QWidget()
        form = QFormLayout(page)
        self.search_combo = QComboBox()
        self.search_combo.addItems(SEARCH_ENGINES.keys())
        self.search_combo.setCurrentText(
            self.settings.value("search/engine", "Yandex")
        )
        form.addRow("默认搜索引擎", self.search_combo)
        self.homepage_edit = QLineEdit(
            self.settings.value("home/page", "https://yandex.com")
        )
        form.addRow("主页地址", self.homepage_edit)
        self.startup_combo = QComboBox()
        for label, value in (
            ("打开新标签页", "newtab"),
            ("继续上次会话", "restore"),
            ("打开主页", "home"),
        ):
            self.startup_combo.addItem(label, value)
        index = self.startup_combo.findData(
            self.settings.value("startup/mode", "newtab")
        )
        self.startup_combo.setCurrentIndex(max(0, index))
        form.addRow("启动时", self.startup_combo)
        directory_widget = QWidget()
        directory_layout = QHBoxLayout(directory_widget)
        directory_layout.setContentsMargins(0, 0, 0, 0)
        self.download_edit = QLineEdit(self.window.default_download_directory())
        browse = QPushButton("浏览…")
        browse.clicked.connect(self._browse_download)
        directory_layout.addWidget(self.download_edit, 1)
        directory_layout.addWidget(browse)
        form.addRow("下载位置", directory_widget)
        self.ask_download = QCheckBox("每次下载前询问保存位置")
        self.ask_download.setChecked(self._bool("download/ask", True))
        form.addRow("", self.ask_download)
        self.show_bookmarks = QCheckBox("显示书签栏")
        self.show_bookmarks.setChecked(self._bool("ui/bookmarksBar", True))
        form.addRow("", self.show_bookmarks)
        return page

    def _privacy_page(self):
        page = QWidget()
        layout = QVBoxLayout(page)
        note = QLabel("清除操作会立即执行，且无法撤销。Cookie 清除后网站登录状态会失效。")
        note.setWordWrap(True)
        layout.addWidget(note)
        for text, callback in (
            ("清除 Cookie（网站登录状态）", self.window.clear_cookies),
            ("清除网页缓存", self.window.clear_cache),
            ("清除全部浏览历史", self.window.clear_history),
        ):
            button = QPushButton(text)
            button.clicked.connect(callback)
            layout.addWidget(button)
        self.javascript = QCheckBox("允许网站运行 JavaScript")
        self.javascript.setChecked(self._bool("web/javascript", True))
        self.images = QCheckBox("自动加载网页图片")
        self.images.setChecked(self._bool("web/images", True))
        self.popups = QCheckBox("阻止网页弹出式窗口（普通新标签页链接不受影响）")
        self.popups.setChecked(self._bool("web/blockPopups", True))
        layout.addWidget(self.javascript)
        layout.addWidget(self.images)
        layout.addWidget(self.popups)
        permissions = QLabel(
            "摄像头、麦克风、地理位置、通知等权限会在网站请求时逐个询问。"
        )
        permissions.setWordWrap(True)
        permissions.setObjectName("MutedLabel")
        layout.addWidget(permissions)
        layout.addStretch(1)
        return page

    def _appearance_page(self):
        page = QWidget()
        form = QFormLayout(page)
        self.dark = QCheckBox("使用深色浏览器界面")
        self.dark.setChecked(self._bool("ui/dark", False))
        form.addRow("", self.dark)
        self.zoom = QSpinBox()
        self.zoom.setRange(50, 200)
        self.zoom.setSingleStep(10)
        self.zoom.setSuffix(" %")
        self.zoom.setValue(int(self.settings.value("web/zoom", 100)))
        form.addRow("新标签页默认缩放", self.zoom)
        self.font_size = QSpinBox()
        self.font_size.setRange(9, 32)
        self.font_size.setValue(int(self.settings.value("web/fontSize", 16)))
        form.addRow("网页默认字体大小", self.font_size)
        note = QLabel("深色模式只改变浏览器界面和新标签页，网页颜色仍由网站决定。")
        note.setWordWrap(True)
        note.setObjectName("MutedLabel")
        form.addRow(note)
        return page

    def _network_page(self):
        page = QWidget()
        form = QFormLayout(page)
        self.proxy_mode = QComboBox()
        for label, value in (
            ("使用系统代理", "system"),
            ("不使用代理（直连）", "direct"),
            ("手动 HTTP 代理", "manual"),
        ):
            self.proxy_mode.addItem(label, value)
        index = self.proxy_mode.findData(self.settings.value("network/mode", "system"))
        self.proxy_mode.setCurrentIndex(max(0, index))
        form.addRow("代理模式", self.proxy_mode)
        self.proxy_host = QLineEdit(self.settings.value("network/host", "127.0.0.1"))
        form.addRow("代理主机", self.proxy_host)
        self.proxy_port = QSpinBox()
        self.proxy_port.setRange(1, 65535)
        self.proxy_port.setValue(int(self.settings.value("network/port", 8080)))
        form.addRow("代理端口", self.proxy_port)
        note = QLabel("手动代理同时用于 HTTP 和 HTTPS。修改后需要关闭所有浏览器窗口并重新启动。")
        note.setWordWrap(True)
        note.setObjectName("MutedLabel")
        form.addRow(note)
        return page

    def _bool(self, key, default):
        value = self.settings.value(key, default)
        return str(value).lower() not in ("false", "0", "no", "off")

    def _browse_download(self):
        directory = QFileDialog.getExistingDirectory(
            self, "选择下载位置", self.download_edit.text()
        )
        if directory:
            self.download_edit.setText(directory)

    def save(self):
        host = self.proxy_host.text().strip()
        if self.proxy_mode.currentData() == "manual":
            if not host or any(char.isspace() for char in host) or "://" in host or ";" in host:
                QMessageBox.warning(self, "代理设置", "请输入有效的代理主机名或 IP 地址。")
                return
        if not self.download_edit.text().strip():
            QMessageBox.warning(self, "下载设置", "请选择下载位置。")
            return
        values = {
            "search/engine": self.search_combo.currentText(),
            "home/page": self.homepage_edit.text().strip(),
            "startup/mode": self.startup_combo.currentData(),
            "download/directory": self.download_edit.text().strip(),
            "download/ask": self.ask_download.isChecked(),
            "ui/bookmarksBar": self.show_bookmarks.isChecked(),
            "ui/dark": self.dark.isChecked(),
            "web/javascript": self.javascript.isChecked(),
            "web/images": self.images.isChecked(),
            "web/blockPopups": self.popups.isChecked(),
            "web/zoom": self.zoom.value(),
            "web/fontSize": self.font_size.value(),
            "network/mode": self.proxy_mode.currentData(),
            "network/host": host,
            "network/port": self.proxy_port.value(),
        }
        for key, value in values.items():
            self.settings.setValue(key, value)
        self.settings.sync()
        self.window.context.apply_settings()
        self.accept()
