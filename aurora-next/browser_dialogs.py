#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Aurora Next 对话框：书签管理器、历史记录、导入浏览器数据。

所有对话框均使用与主界面一致的浅色 Google 风格样式。
"""

from PyQt6.QtCore import Qt
from PyQt6.QtWidgets import (
    QAbstractItemView,
    QCheckBox,
    QDialog,
    QHBoxLayout,
    QHeaderView,
    QLabel,
    QLineEdit,
    QMessageBox,
    QPlainTextEdit,
    QPushButton,
    QTableWidget,
    QTableWidgetItem,
    QVBoxLayout,
)

import browser_data


DIALOG_STYLE = """
QDialog { background: #ffffff; }
QLabel { color: #202124; font-size: 13px; }
QLabel#DialogTitle { font-size: 16px; font-weight: 600; }
QLabel#HintLabel { color: #5f6368; font-size: 12px; }
QLineEdit {
    background: #f1f3f4; border: 1px solid #f1f3f4; border-radius: 16px;
    color: #202124; font-size: 13px; padding: 5px 12px;
}
QLineEdit:focus { background: #ffffff; border: 1px solid #1a73e8; }
QTableWidget {
    background: #ffffff; border: 1px solid #dadce0; border-radius: 8px;
    gridline-color: #f1f3f4; selection-background-color: #e8f0fe;
    selection-color: #1967d2; font-size: 13px;
}
QHeaderView::section {
    background: #f8f9fa; color: #5f6368; border: none;
    border-bottom: 1px solid #dadce0; padding: 6px 8px; font-size: 12px;
    font-weight: 600;
}
QTableWidget::item { padding: 4px 6px; }
QPlainTextEdit {
    background: #f8f9fa; border: 1px solid #dadce0; border-radius: 8px;
    color: #202124; font-size: 12px;
}
QPushButton {
    background: #1a73e8; color: #ffffff; border: none; border-radius: 6px;
    padding: 7px 16px; font-size: 13px;
}
QPushButton:hover { background: #1765cc; }
QPushButton:pressed { background: #185abc; }
QPushButton:disabled { background: #e8eaed; color: #9aa0a6; }
QPushButton#SecondaryButton {
    background: #ffffff; color: #1a73e8; border: 1px solid #dadce0;
}
QPushButton#SecondaryButton:hover { background: #f1f3f4; }
QPushButton#DangerButton {
    background: #ffffff; color: #d93025; border: 1px solid #dadce0;
}
QPushButton#DangerButton:hover { background: #fce8e6; }
QCheckBox { color: #202124; font-size: 13px; spacing: 6px; }
"""


def _primary_button(text):
    button = QPushButton(text)
    button.setCursor(Qt.CursorShape.PointingHandCursor)
    return button


def _secondary_button(text):
    button = QPushButton(text)
    button.setObjectName("SecondaryButton")
    button.setCursor(Qt.CursorShape.PointingHandCursor)
    return button


def _danger_button(text):
    button = QPushButton(text)
    button.setObjectName("DangerButton")
    button.setCursor(Qt.CursorShape.PointingHandCursor)
    return button


def _make_table(headers, stretch_column=1, widths=None):
    table = QTableWidget(0, len(headers))
    table.setHorizontalHeaderLabels(headers)
    table.setSelectionBehavior(QAbstractItemView.SelectionBehavior.SelectRows)
    table.setSelectionMode(QAbstractItemView.SelectionMode.ExtendedSelection)
    table.setEditTriggers(QAbstractItemView.EditTrigger.NoEditTriggers)
    table.setWordWrap(False)
    table.verticalHeader().setVisible(False)
    table.horizontalHeader().setHighlightSections(False)
    header = table.horizontalHeader()
    for column in range(len(headers)):
        if column == stretch_column:
            header.setSectionResizeMode(column, QHeaderView.ResizeMode.Stretch)
        else:
            header.setSectionResizeMode(column, QHeaderView.ResizeMode.Interactive)
    if widths:
        for column, width in widths.items():
            table.setColumnWidth(column, width)
    return table


def _selected_rows(table):
    return sorted({index.row() for index in table.selectedIndexes()})


# ---------------------------------------------------------------------------
# 书签管理器
# ---------------------------------------------------------------------------


class BookmarkManagerDialog(QDialog):
    """书签列表：打开、删除、搜索。双击条目也可打开。"""

    def __init__(self, store, open_url=None, parent=None):
        super().__init__(parent)
        self._store = store
        self._open_url = open_url
        self._entries = []
        self.setWindowTitle("书签管理器")
        self.resize(840, 560)
        self.setStyleSheet(DIALOG_STYLE)

        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 18, 20, 18)
        layout.setSpacing(10)

        title = QLabel("书签管理器")
        title.setObjectName("DialogTitle")
        layout.addWidget(title)

        self._count_label = QLabel("")
        self._count_label.setObjectName("HintLabel")
        layout.addWidget(self._count_label)

        self._search = QLineEdit()
        self._search.setPlaceholderText("搜索书签（标题或网址）")
        self._search.setClearButtonEnabled(True)
        self._search.textChanged.connect(self._refresh)
        layout.addWidget(self._search)

        self._table = _make_table(
            ["标题", "网址", "收藏时间"], stretch_column=1, widths={0: 300, 2: 140}
        )
        self._table.doubleClicked.connect(self._open_selected)
        self._table.itemSelectionChanged.connect(self._update_buttons)
        layout.addWidget(self._table, 1)

        buttons = QHBoxLayout()
        buttons.setSpacing(8)
        buttons.addStretch(1)
        self._open_button = _primary_button("打开")
        self._open_button.clicked.connect(self._open_selected)
        buttons.addWidget(self._open_button)
        self._delete_button = _danger_button("删除")
        self._delete_button.clicked.connect(self._delete_selected)
        buttons.addWidget(self._delete_button)
        self._close_button = _secondary_button("关闭")
        self._close_button.clicked.connect(self.accept)
        buttons.addWidget(self._close_button)
        layout.addLayout(buttons)

        self._refresh()

    def _refresh(self):
        query = self._search.text().strip().lower()
        items = self._store.items()
        items.reverse()  # 最新的在最前
        if query:
            items = [
                item
                for item in items
                if query in item["title"].lower() or query in item["url"].lower()
            ]
        self._entries = items
        self._table.setRowCount(0)
        self._table.setRowCount(len(items))
        for row, entry in enumerate(items):
            title_item = QTableWidgetItem(entry["title"])
            title_item.setToolTip(entry["title"])
            self._table.setItem(row, 0, title_item)
            url_item = QTableWidgetItem(entry["url"])
            url_item.setToolTip(entry["url"])
            self._table.setItem(row, 1, url_item)
            time_item = QTableWidgetItem(
                browser_data.format_timestamp(entry.get("added", 0))
            )
            time_item.setToolTip("添加到书签的时间")
            self._table.setItem(row, 2, time_item)
        total = len(self._store)
        if query:
            self._count_label.setText(
                "共 {} 个书签，当前显示 {} 个".format(total, len(items))
            )
        else:
            self._count_label.setText("共 {} 个书签".format(total))
        self._update_buttons()

    def _update_buttons(self):
        has_selection = bool(self._table.selectedIndexes())
        self._open_button.setEnabled(has_selection)
        self._delete_button.setEnabled(has_selection)

    def _selected_entries(self):
        return [
            self._entries[row]
            for row in _selected_rows(self._table)
            if 0 <= row < len(self._entries)
        ]

    def _open_selected(self):
        entries = self._selected_entries()
        if not entries:
            return
        if callable(self._open_url):
            self._open_url(entries[0]["url"])

    def _delete_selected(self):
        entries = self._selected_entries()
        if not entries:
            return
        for entry in entries:
            self._store.remove(entry["url"])
        self._refresh()


# ---------------------------------------------------------------------------
# 历史记录
# ---------------------------------------------------------------------------


class HistoryDialog(QDialog):
    """历史记录列表：搜索、打开、删除所选、清空。"""

    def __init__(self, store, open_url=None, parent=None):
        super().__init__(parent)
        self._store = store
        self._open_url = open_url
        self._entries = []
        self.setWindowTitle("历史记录")
        self.resize(900, 600)
        self.setStyleSheet(DIALOG_STYLE)

        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 18, 20, 18)
        layout.setSpacing(10)

        title = QLabel("历史记录")
        title.setObjectName("DialogTitle")
        layout.addWidget(title)

        self._count_label = QLabel("")
        self._count_label.setObjectName("HintLabel")
        layout.addWidget(self._count_label)

        self._search = QLineEdit()
        self._search.setPlaceholderText("搜索历史记录（标题或网址）")
        self._search.setClearButtonEnabled(True)
        self._search.textChanged.connect(self._refresh)
        layout.addWidget(self._search)

        self._table = _make_table(
            ["标题", "网址", "访问时间"], stretch_column=1, widths={0: 300, 2: 140}
        )
        self._table.doubleClicked.connect(self._open_selected)
        self._table.itemSelectionChanged.connect(self._update_buttons)
        layout.addWidget(self._table, 1)

        buttons = QHBoxLayout()
        buttons.setSpacing(8)
        buttons.addStretch(1)
        self._open_button = _primary_button("打开")
        self._open_button.clicked.connect(self._open_selected)
        buttons.addWidget(self._open_button)
        self._delete_button = _danger_button("删除所选")
        self._delete_button.clicked.connect(self._delete_selected)
        buttons.addWidget(self._delete_button)
        self._clear_button = _danger_button("清空历史")
        self._clear_button.clicked.connect(self._clear_all)
        buttons.addWidget(self._clear_button)
        self._close_button = _secondary_button("关闭")
        self._close_button.clicked.connect(self.accept)
        buttons.addWidget(self._close_button)
        layout.addLayout(buttons)

        self._refresh()

    def _refresh(self):
        query = self._search.text()
        entries = self._store.search(query)
        self._entries = entries
        self._table.setRowCount(0)
        self._table.setRowCount(len(entries))
        for row, entry in enumerate(entries):
            title_item = QTableWidgetItem(entry["title"])
            title_item.setToolTip(entry["title"])
            self._table.setItem(row, 0, title_item)
            url_item = QTableWidgetItem(entry["url"])
            url_item.setToolTip(entry["url"])
            self._table.setItem(row, 1, url_item)
            time_item = QTableWidgetItem(
                browser_data.format_timestamp(entry.get("visited", 0))
            )
            time_item.setToolTip("最近访问时间")
            self._table.setItem(row, 2, time_item)
        total = len(self._store)
        self._count_label.setText(
            "共 {} 条历史记录{}".format(
                total, "，当前显示 {} 条".format(len(entries)) if query else ""
            )
        )
        self._clear_button.setEnabled(total > 0)
        self._update_buttons()

    def _update_buttons(self):
        has_selection = bool(self._table.selectedIndexes())
        self._open_button.setEnabled(has_selection)
        self._delete_button.setEnabled(has_selection)

    def _selected_entries(self):
        return [
            self._entries[row]
            for row in _selected_rows(self._table)
            if 0 <= row < len(self._entries)
        ]

    def _open_selected(self):
        entries = self._selected_entries()
        if not entries:
            return
        if callable(self._open_url):
            self._open_url(entries[0]["url"])

    def _delete_selected(self):
        entries = self._selected_entries()
        if not entries:
            return
        self._store.delete(entries)
        self._refresh()

    def _clear_all(self):
        if len(self._store) == 0:
            return
        answer = QMessageBox.question(
            self,
            "清空历史记录",
            "确定要清空全部历史记录吗？此操作无法撤销。",
            QMessageBox.StandardButton.Yes | QMessageBox.StandardButton.No,
            QMessageBox.StandardButton.No,
        )
        if answer == QMessageBox.StandardButton.Yes:
            self._store.clear()
            self._refresh()


# ---------------------------------------------------------------------------
# 导入浏览器数据
# ---------------------------------------------------------------------------


class ImportDialog(QDialog):
    """列出检测到的浏览器配置，勾选后导入书签和/或历史记录。"""

    def __init__(self, bookmark_store, history_store, parent=None):
        super().__init__(parent)
        self._bookmark_store = bookmark_store
        self._history_store = history_store
        self._profiles = []
        self.imported_any = False
        self.setWindowTitle("导入浏览器数据")
        self.resize(900, 620)
        self.setStyleSheet(DIALOG_STYLE)

        layout = QVBoxLayout(self)
        layout.setContentsMargins(20, 18, 20, 18)
        layout.setSpacing(10)

        title = QLabel("导入浏览器数据")
        title.setObjectName("DialogTitle")
        layout.addWidget(title)

        self._hint = QLabel("")
        self._hint.setObjectName("HintLabel")
        layout.addWidget(self._hint)

        self._table = _make_table(
            ["选择", "浏览器", "配置文件", "书签", "历史记录", "数据位置"],
            stretch_column=5,
            widths={0: 54, 1: 90, 2: 170, 3: 70, 4: 80},
        )
        self._table.setSelectionMode(QAbstractItemView.SelectionMode.NoSelection)
        self._table.verticalHeader().setDefaultSectionSize(28)
        layout.addWidget(self._table, 2)

        select_row = QHBoxLayout()
        select_row.setSpacing(8)
        self._select_all_button = _secondary_button("全选")
        self._select_all_button.clicked.connect(lambda: self._set_all_checked(True))
        select_row.addWidget(self._select_all_button)
        self._select_none_button = _secondary_button("全不选")
        self._select_none_button.clicked.connect(lambda: self._set_all_checked(False))
        select_row.addWidget(self._select_none_button)
        select_row.addStretch(1)
        layout.addLayout(select_row)

        options = QHBoxLayout()
        options.setSpacing(18)
        self._bookmarks_check = QCheckBox("导入书签")
        self._bookmarks_check.setChecked(True)
        self._bookmarks_check.toggled.connect(self._update_import_enabled)
        options.addWidget(self._bookmarks_check)
        self._history_check = QCheckBox("导入历史记录")
        self._history_check.setChecked(True)
        self._history_check.toggled.connect(self._update_import_enabled)
        options.addWidget(self._history_check)
        options.addStretch(1)
        layout.addLayout(options)

        result_label = QLabel("导入结果")
        result_label.setObjectName("HintLabel")
        layout.addWidget(result_label)

        self._result_box = QPlainTextEdit()
        self._result_box.setReadOnly(True)
        self._result_box.setMinimumHeight(120)
        self._result_box.setPlainText("尚未开始导入。")
        layout.addWidget(self._result_box, 1)

        buttons = QHBoxLayout()
        buttons.setSpacing(8)
        buttons.addStretch(1)
        self._import_button = _primary_button("开始导入")
        self._import_button.clicked.connect(self._start_import)
        buttons.addWidget(self._import_button)
        self._close_button = _secondary_button("关闭")
        self._close_button.clicked.connect(self.accept)
        buttons.addWidget(self._close_button)
        layout.addLayout(buttons)

        self._load_profiles()

    def _load_profiles(self):
        try:
            self._profiles = browser_data.detect_profiles()
        except Exception as error:  # 检测失败不应让对话框无法打开
            self._profiles = []
            self._result_box.setPlainText("检测浏览器配置失败：{}".format(error))
        self._table.setRowCount(0)
        self._table.setRowCount(len(self._profiles))
        for row, profile in enumerate(self._profiles):
            check_item = QTableWidgetItem()
            check_item.setFlags(
                Qt.ItemFlag.ItemIsUserCheckable
                | Qt.ItemFlag.ItemIsEnabled
                | Qt.ItemFlag.ItemIsSelectable
            )
            check_item.setCheckState(Qt.CheckState.Checked)
            self._table.setItem(row, 0, check_item)
            self._table.setItem(row, 1, QTableWidgetItem(profile["browser"]))
            self._table.setItem(row, 2, QTableWidgetItem(profile["profile"]))
            bookmarks_text = "可导入" if profile.get("bookmarks") else "无"
            self._table.setItem(row, 3, QTableWidgetItem(bookmarks_text))
            history_text = "可导入" if profile.get("history") else "无"
            self._table.setItem(row, 4, QTableWidgetItem(history_text))
            path_item = QTableWidgetItem(profile["path"])
            path_item.setToolTip(profile["path"])
            self._table.setItem(row, 5, path_item)
        if self._profiles:
            self._hint.setText(
                "检测到 {} 个浏览器配置，勾选后点击“开始导入”。".format(
                    len(self._profiles)
                )
            )
        else:
            self._hint.setText(
                "未检测到可导入的 Edge / Chrome / Firefox 配置。"
                "请确认浏览器已安装且至少使用过一次。"
            )
        self._update_import_enabled()

    def _set_all_checked(self, checked):
        state = Qt.CheckState.Checked if checked else Qt.CheckState.Unchecked
        for row in range(self._table.rowCount()):
            item = self._table.item(row, 0)
            if item is not None:
                item.setCheckState(state)

    def _selected_profiles(self):
        profiles = []
        for row in range(self._table.rowCount()):
            item = self._table.item(row, 0)
            if item is not None and item.checkState() == Qt.CheckState.Checked:
                if 0 <= row < len(self._profiles):
                    profiles.append(self._profiles[row])
        return profiles

    def _update_import_enabled(self):
        enabled = bool(self._profiles) and (
            self._bookmarks_check.isChecked() or self._history_check.isChecked()
        )
        self._import_button.setEnabled(enabled)
        self._select_all_button.setEnabled(bool(self._profiles))
        self._select_none_button.setEnabled(bool(self._profiles))

    def _start_import(self):
        profiles = self._selected_profiles()
        want_bookmarks = self._bookmarks_check.isChecked()
        want_history = self._history_check.isChecked()
        if not profiles:
            QMessageBox.information(self, "导入浏览器数据", "请先勾选要导入的浏览器配置。")
            return
        if not (want_bookmarks or want_history):
            QMessageBox.information(
                self, "导入浏览器数据", "请至少选择“导入书签”或“导入历史记录”。"
            )
            return

        self._import_button.setEnabled(False)
        self._import_button.setText("正在导入…")
        self._result_box.setPlainText("正在读取数据，请稍候…")
        _process_events()

        lines = []
        self.imported_any = False
        total_bookmarks = 0
        total_history = 0
        try:
            for profile in profiles:
                result = browser_data.import_profile(
                    profile,
                    self._bookmark_store,
                    self._history_store,
                    want_bookmarks=want_bookmarks,
                    want_history=want_history,
                )
                parts = []
                if want_bookmarks:
                    parts.append(
                        "书签 新增 {} 条、重复 {} 条".format(
                            result["bookmarks_added"], result["bookmarks_skipped"]
                        )
                    )
                    total_bookmarks += result["bookmarks_added"]
                if want_history:
                    parts.append(
                        "历史 新增 {} 条、重复 {} 条".format(
                            result["history_added"], result["history_skipped"]
                        )
                    )
                    total_history += result["history_added"]
                lines.append("【{}】{}".format(result["name"], "；".join(parts)))
                for error in result["errors"]:
                    lines.append("    错误：{}".format(error))
                if result["bookmarks_added"] or result["history_added"]:
                    self.imported_any = True
        finally:
            self._import_button.setText("开始导入")
            self._update_import_enabled()

        lines.append("")
        lines.append(
            "导入完成：共新增书签 {} 条、历史记录 {} 条。".format(
                total_bookmarks, total_history
            )
        )
        self._result_box.setPlainText("\n".join(lines))


def _process_events():
    """局部处理界面事件，避免导入时窗口假死（延迟导入避免循环依赖）。"""
    from PyQt6.QtWidgets import QApplication

    QApplication.processEvents()
