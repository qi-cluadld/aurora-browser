#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Aurora Next 数据存储与浏览器数据导入模块。

本模块负责：
- 书签数据（bookmarks.json）与历史记录（history.json）的读写；
- 自动检测 Edge / Chrome / Firefox 的用户配置；
- 从 Chromium 系（Bookmarks、History）与 Firefox（places.sqlite）
  导入书签和历史记录，并与现有数据去重合并。

数据目录固定为 %APPDATA%\\AuroraNext（Windows：C:\\Users\\<用户>\\AppData\\Roaming\\AuroraNext）。
"""

import configparser
import json
import os
import shutil
import sqlite3
import tempfile
import time
from urllib.parse import urlsplit

APP_ID = "AuroraNext"
BOOKMARKS_FILE = "bookmarks.json"
HISTORY_FILE = "history.json"

HISTORY_LIMIT = 5000
HISTORY_DEDUPE_MS = 10 * 1000

# Chromium 时间：1601-01-01 起的微秒数；换算 Unix 毫秒需减去该偏移。
CHROMIUM_EPOCH_OFFSET_MS = 11644473600000

# (浏览器名称, 相对 %LOCALAPPDATA% 的用户数据目录)
CHROMIUM_BROWSERS = (
    ("Edge", os.path.join("Microsoft", "Edge", "User Data")),
    ("Chrome", os.path.join("Google", "Chrome", "User Data")),
)

BOOKMARKABLE_SCHEMES = ("http", "https", "file")
HTTP_SCHEMES = ("http", "https")


# ---------------------------------------------------------------------------
# 基础工具
# ---------------------------------------------------------------------------


def now_ms():
    """当前 Unix 时间（毫秒）。"""
    return int(time.time() * 1000)


def _appdata_local():
    value = os.environ.get("LOCALAPPDATA")
    if value:
        return value
    return os.path.join(os.path.expanduser("~"), "AppData", "Local")


def _appdata_roaming():
    value = os.environ.get("APPDATA")
    if value:
        return value
    return os.path.join(os.path.expanduser("~"), "AppData", "Roaming")


def data_dir():
    """返回 Aurora Next 的数据目录（%APPDATA%\\AuroraNext），并确保目录存在。"""
    location = os.path.join(_appdata_roaming(), APP_ID)
    os.makedirs(location, exist_ok=True)
    return location


def _load_json(path, expected_type):
    try:
        with open(path, "r", encoding="utf-8") as handle:
            data = json.load(handle)
    except (OSError, ValueError):
        return expected_type()
    return data if isinstance(data, expected_type) else expected_type()


def _save_json(path, data):
    """原子写入 JSON，避免进程被中断时留下损坏文件。"""
    directory = os.path.dirname(path)
    if directory:
        os.makedirs(directory, exist_ok=True)
    temporary = path + ".tmp"
    with open(temporary, "w", encoding="utf-8") as handle:
        json.dump(data, handle, ensure_ascii=False, indent=2)
    os.replace(temporary, path)


def _scheme(url):
    try:
        return urlsplit(str(url or "")).scheme.lower()
    except ValueError:
        return ""


def is_http_url(url):
    """是否为 http/https 地址（历史记录只记录这类地址）。"""
    return _scheme(url) in HTTP_SCHEMES


def is_bookmarkable_url(url):
    """地址栏当前页是否可收藏。"""
    return _scheme(url) in BOOKMARKABLE_SCHEMES


def format_timestamp(milliseconds):
    """把 Unix 毫秒格式化为可读文本（供对话框使用）。"""
    try:
        milliseconds = int(milliseconds)
    except (TypeError, ValueError):
        return ""
    if milliseconds <= 0:
        return ""
    from PyQt6.QtCore import QDateTime

    return QDateTime.fromMSecsSinceEpoch(milliseconds).toString("yyyy-MM-dd HH:mm")


# ---------------------------------------------------------------------------
# 书签存储
# ---------------------------------------------------------------------------


class BookmarkStore:
    """书签存储，按 URL 去重，列表按添加顺序保存（新书签追加在末尾）。"""

    def __init__(self, path=None):
        self.path = path or os.path.join(data_dir(), BOOKMARKS_FILE)
        self._items = self._load()

    def __len__(self):
        return len(self._items)

    def _load(self):
        data = _load_json(self.path, dict)
        raw = data.get("items")
        if not isinstance(raw, list):
            return []
        items = []
        seen = set()
        for entry in raw:
            if not isinstance(entry, dict):
                continue
            url = str(entry.get("url") or "").strip()
            if not url or url in seen:
                continue
            seen.add(url)
            try:
                added = int(entry.get("added") or 0)
            except (TypeError, ValueError):
                added = 0
            items.append(
                {
                    "title": self._clean_title(entry.get("title"), url),
                    "url": url,
                    "added": added or now_ms(),
                }
            )
        return items

    @staticmethod
    def _clean_title(title, url):
        text = str(title or "").strip()
        return text or url

    def items(self):
        """返回书签副本列表（按添加顺序）。"""
        return [dict(item) for item in self._items]

    def contains(self, url):
        url = str(url or "").strip()
        return any(item["url"] == url for item in self._items)

    def add(self, title, url):
        """添加书签；已存在或地址无效时返回 False。"""
        url = str(url or "").strip()
        if not url or self.contains(url):
            return False
        self._items.append(
            {
                "title": self._clean_title(title, url),
                "url": url,
                "added": now_ms(),
            }
        )
        self.save()
        return True

    def remove(self, url):
        url = str(url or "").strip()
        for index, item in enumerate(self._items):
            if item["url"] == url:
                del self._items[index]
                self.save()
                return True
        return False

    def toggle(self, title, url):
        """切换收藏状态，返回切换后是否为已收藏。"""
        if self.contains(url):
            self.remove(url)
            return False
        self.add(title, url)
        return True

    def add_many(self, entries):
        """批量导入书签，返回 (新增数, 跳过数)。"""
        existing = {item["url"] for item in self._items}
        added = 0
        skipped = 0
        stamp = now_ms()
        for title, url in entries:
            url = str(url or "").strip()
            if not url or url in existing:
                skipped += 1
                continue
            self._items.append(
                {
                    "title": self._clean_title(title, url),
                    "url": url,
                    "added": stamp,
                }
            )
            existing.add(url)
            added += 1
        if added:
            self.save()
        return added, skipped

    def save(self):
        _save_json(self.path, {"version": 1, "items": self._items})


# ---------------------------------------------------------------------------
# 历史记录存储
# ---------------------------------------------------------------------------


class HistoryStore:
    """历史记录存储（最新的在前，最多 5000 条）。"""

    def __init__(self, path=None):
        self.path = path or os.path.join(data_dir(), HISTORY_FILE)
        self._items = self._load()

    def __len__(self):
        return len(self._items)

    def _load(self):
        data = _load_json(self.path, dict)
        raw = data.get("items")
        if not isinstance(raw, list):
            return []
        items = []
        for entry in raw:
            if not isinstance(entry, dict):
                continue
            url = str(entry.get("url") or "").strip()
            if not is_http_url(url):
                continue
            try:
                visited = int(entry.get("visited") or 0)
            except (TypeError, ValueError):
                visited = 0
            items.append(
                {
                    "url": url,
                    "title": self._clean_title(entry.get("title"), url),
                    "visited": visited or now_ms(),
                }
            )
        items.sort(key=lambda item: item["visited"], reverse=True)
        return items[:HISTORY_LIMIT]

    @staticmethod
    def _clean_title(title, url):
        text = str(title or "").strip()
        return text or url

    def items(self):
        return [dict(item) for item in self._items]

    def search(self, query):
        """按标题或网址过滤历史记录，返回副本列表。"""
        query = str(query or "").strip().lower()
        if not query:
            return self.items()
        return [
            dict(item)
            for item in self._items
            if query in item["title"].lower() or query in item["url"].lower()
        ]

    def add(self, url, title="", visited=None):
        """记录一次访问；10 秒内同一 URL 只保留一条。"""
        url = str(url or "").strip()
        if not is_http_url(url):
            return False
        try:
            visited = int(visited if visited is not None else now_ms())
        except (TypeError, ValueError):
            visited = now_ms()
        if visited <= 0:
            visited = now_ms()
        title = self._clean_title(title, url)
        for item in self._items:
            if item["url"] == url and abs(visited - item["visited"]) <= HISTORY_DEDUPE_MS:
                changed = False
                if title and title != item["title"]:
                    item["title"] = title
                    changed = True
                if visited > item["visited"]:
                    item["visited"] = visited
                    changed = True
                if changed:
                    self._sort_and_trim()
                    self.save()
                return False
        self._items.append({"url": url, "title": title, "visited": visited})
        self._sort_and_trim()
        self.save()
        return True

    def add_many(self, entries):
        """批量合并历史记录，按 URL 去重（保留最新访问时间）。

        entries 为 (url, title, visited_ms) 元组序列。
        返回 (新增数, 已存在跳过数)。
        """
        by_url = {item["url"]: item for item in self._items}
        added = 0
        skipped = 0
        changed = False
        for url, title, visited in entries:
            url = str(url or "").strip()
            if not is_http_url(url):
                continue
            try:
                visited = int(visited or 0)
            except (TypeError, ValueError):
                visited = 0
            if visited <= 0:
                visited = now_ms()
            title = self._clean_title(title, url)
            existing = by_url.get(url)
            if existing is None:
                item = {"url": url, "title": title, "visited": visited}
                self._items.append(item)
                by_url[url] = item
                added += 1
                changed = True
            else:
                skipped += 1
                if visited > existing["visited"]:
                    existing["visited"] = visited
                    changed = True
                    if title:
                        existing["title"] = title
        if changed:
            self._sort_and_trim()
            self.save()
        return added, skipped

    def delete(self, entries):
        """删除指定的历史记录条目（按 url + visited 匹配）。"""
        targets = {
            (str(entry.get("url") or ""), int(entry.get("visited") or 0))
            for entry in entries
        }
        before = len(self._items)
        self._items = [
            item
            for item in self._items
            if (item["url"], item["visited"]) not in targets
        ]
        removed = before - len(self._items)
        if removed:
            self.save()
        return removed

    def clear(self):
        self._items = []
        self.save()

    def _sort_and_trim(self):
        self._items.sort(key=lambda item: item["visited"], reverse=True)
        if len(self._items) > HISTORY_LIMIT:
            del self._items[HISTORY_LIMIT:]

    def save(self):
        _save_json(self.path, {"version": 1, "items": self._items})


# ---------------------------------------------------------------------------
# 浏览器配置检测
# ---------------------------------------------------------------------------


def _natural_profile_key(name):
    if name == "Default":
        return (0, 0)
    suffix = name[len("Profile "):] if name.startswith("Profile ") else ""
    try:
        return (1, int(suffix))
    except ValueError:
        return (2, name.lower())


def _chromium_profile_names(base):
    """Default 以及 Profile *，按自然顺序排列。"""
    if not os.path.isdir(base):
        return []
    try:
        names = os.listdir(base)
    except OSError:
        return []
    profiles = []
    for name in names:
        path = os.path.join(base, name)
        if not os.path.isdir(path):
            continue
        if name == "Default" or name.startswith("Profile "):
            profiles.append(name)
    profiles.sort(key=_natural_profile_key)
    return profiles


def _firefox_display_names(firefox_root):
    """读取 profiles.ini，把文件夹名映射为友好的配置名。"""
    names = {}
    ini_path = os.path.join(firefox_root, "profiles.ini")
    if not os.path.isfile(ini_path):
        return names
    parser = configparser.ConfigParser(strict=False)
    try:
        with open(ini_path, "r", encoding="utf-8", errors="ignore") as handle:
            text = handle.read()
    except OSError:
        return names
    try:
        parser.read_string(text)
    except configparser.Error:
        return names
    for section in parser.sections():
        if not section.lower().startswith("profile"):
            continue
        path = parser.get(section, "Path", fallback="").strip()
        name = parser.get(section, "Name", fallback="").strip()
        if not path:
            continue
        folder = os.path.basename(path.replace("/", os.sep).replace("\\", os.sep))
        if folder:
            names[folder] = name or folder
    return names


def detect_profiles():
    """检测本机可导入的 Edge / Chrome / Firefox 配置。

    返回字典列表，每项包含 browser、name、profile、path、bookmarks、
    history 以及对应的文件路径字段。
    """
    profiles = []
    local = _appdata_local()
    roaming = _appdata_roaming()

    for browser, relative in CHROMIUM_BROWSERS:
        base = os.path.join(local, relative)
        for name in _chromium_profile_names(base):
            path = os.path.join(base, name)
            bookmarks_file = os.path.join(path, "Bookmarks")
            history_file = os.path.join(path, "History")
            has_bookmarks = os.path.isfile(bookmarks_file)
            has_history = os.path.isfile(history_file)
            if not (has_bookmarks or has_history):
                continue
            profiles.append(
                {
                    "browser": browser,
                    "name": "{} - {}".format(browser, name),
                    "profile": name,
                    "path": path,
                    "bookmarks": has_bookmarks,
                    "history": has_history,
                    "bookmarks_file": bookmarks_file,
                    "history_file": history_file,
                    "places_file": "",
                }
            )

    firefox_root = os.path.join(roaming, "Mozilla", "Firefox")
    firefox_profiles = os.path.join(firefox_root, "Profiles")
    if os.path.isdir(firefox_profiles):
        display_names = _firefox_display_names(firefox_root)
        try:
            folders = sorted(os.listdir(firefox_profiles))
        except OSError:
            folders = []
        for folder in folders:
            path = os.path.join(firefox_profiles, folder)
            if not os.path.isdir(path):
                continue
            places_file = os.path.join(path, "places.sqlite")
            if not os.path.isfile(places_file):
                continue
            try:
                if os.path.getsize(places_file) <= 0:
                    continue
            except OSError:
                continue
            display = display_names.get(folder) or folder
            profiles.append(
                {
                    "browser": "Firefox",
                    "name": "Firefox - {}".format(display),
                    "profile": folder,
                    "path": path,
                    "bookmarks": True,
                    "history": True,
                    "bookmarks_file": "",
                    "history_file": "",
                    "places_file": places_file,
                }
            )

    return profiles


# ---------------------------------------------------------------------------
# SQLite 读取（数据库被占用时先复制到临时目录）
# ---------------------------------------------------------------------------


def _copy_database(source, copy_sidecars=True):
    """把 SQLite 数据库复制到临时目录，返回 (临时目录, 副本路径)。"""
    temp_dir = tempfile.mkdtemp(prefix="aurora_next_sqlite_")
    target = os.path.join(temp_dir, os.path.basename(source))
    shutil.copy2(source, target)
    if copy_sidecars:
        for suffix in ("-wal", "-shm"):
            sidecar = source + suffix
            if os.path.isfile(sidecar):
                try:
                    shutil.copy2(sidecar, target + suffix)
                except OSError:
                    pass
    return temp_dir, target


def _query_sqlite(source, query):
    """复制数据库后执行只读查询，自动清理临时文件。"""
    last_error = None
    # 先连同 -wal/-shm 一起复制；个别环境 shm 不一致时退回只复制主文件。
    for copy_sidecars in (True, False):
        temp_dir = None
        try:
            temp_dir, target = _copy_database(source, copy_sidecars)
            connection = sqlite3.connect(target, timeout=5)
            try:
                connection.execute("PRAGMA query_only = ON")
                return connection.execute(query).fetchall()
            finally:
                connection.close()
        except sqlite3.Error as error:
            last_error = error
        except OSError:
            raise
        finally:
            if temp_dir:
                shutil.rmtree(temp_dir, ignore_errors=True)
    if last_error is not None:
        raise last_error
    return []


def chromium_time_to_ms(value):
    """Chromium 时间（1601 纪元的微秒）转 Unix 毫秒。"""
    try:
        value = int(value)
    except (TypeError, ValueError):
        return 0
    if value <= 0:
        return 0
    milliseconds = value // 1000 - CHROMIUM_EPOCH_OFFSET_MS
    return milliseconds if milliseconds > 0 else 0


def firefox_time_to_ms(value):
    """Firefox 时间（Unix 纪元的微秒）转 Unix 毫秒。"""
    try:
        value = int(value)
    except (TypeError, ValueError):
        return 0
    if value <= 0:
        return 0
    return value // 1000


# ---------------------------------------------------------------------------
# 数据读取
# ---------------------------------------------------------------------------


def _walk_chromium_bookmarks(node, entries):
    if not isinstance(node, dict):
        return
    if node.get("type") == "url":
        url = str(node.get("url") or "").strip()
        if is_bookmarkable_url(url):
            entries.append((str(node.get("name") or "").strip(), url))
        return
    children = node.get("children")
    if isinstance(children, list):
        for child in children:
            _walk_chromium_bookmarks(child, entries)


def read_chromium_bookmarks(path):
    """读取 Chromium 系 Bookmarks JSON，返回 (标题, URL) 列表。"""
    if os.path.isdir(path):
        path = os.path.join(path, "Bookmarks")
    with open(path, "r", encoding="utf-8") as handle:
        data = json.load(handle)
    entries = []
    roots = data.get("roots") if isinstance(data, dict) else None
    if isinstance(roots, dict):
        for key in ("bookmark_bar", "other", "synced"):
            _walk_chromium_bookmarks(roots.get(key), entries)
    return entries


def read_chromium_history(path):
    """读取 Chromium 系 History 数据库，返回 (url, title, visited_ms) 列表。"""
    if os.path.isdir(path):
        path = os.path.join(path, "History")
    rows = _query_sqlite(
        path,
        "SELECT url, title, last_visit_time FROM urls "
        "WHERE last_visit_time > 0",
    )
    entries = []
    for url, title, visited in rows:
        url = str(url or "").strip()
        if not is_http_url(url):
            continue
        stamp = chromium_time_to_ms(visited)
        if stamp <= 0:
            continue
        entries.append((url, str(title or "").strip(), stamp))
    return entries


def read_firefox_bookmarks(places_file):
    """读取 Firefox places.sqlite 中的书签，返回 (标题, URL) 列表。"""
    rows = _query_sqlite(
        places_file,
        "SELECT b.title, p.url FROM moz_bookmarks AS b "
        "JOIN moz_places AS p ON b.fk = p.id "
        "WHERE b.type = 1 AND p.url IS NOT NULL",
    )
    entries = []
    for title, url in rows:
        url = str(url or "").strip()
        if not is_bookmarkable_url(url):
            continue
        entries.append((str(title or "").strip(), url))
    return entries


def read_firefox_history(places_file):
    """读取 Firefox places.sqlite 中的历史记录。"""
    rows = _query_sqlite(
        places_file,
        "SELECT p.url, p.title, MAX(v.visit_date) FROM moz_places AS p "
        "JOIN moz_historyvisits AS v ON v.place_id = p.id "
        "WHERE p.url IS NOT NULL GROUP BY p.id",
    )
    entries = []
    for url, title, visited in rows:
        url = str(url or "").strip()
        if not is_http_url(url):
            continue
        stamp = firefox_time_to_ms(visited)
        if stamp <= 0:
            continue
        entries.append((url, str(title or "").strip(), stamp))
    return entries


def read_profile(profile, want_bookmarks=True, want_history=True):
    """读取一个配置的书签与历史，返回 (书签列表, 历史列表, 错误列表)。"""
    bookmarks = []
    history = []
    errors = []
    is_firefox = profile.get("browser") == "Firefox"

    if want_bookmarks and profile.get("bookmarks"):
        try:
            if is_firefox:
                bookmarks = read_firefox_bookmarks(profile["places_file"])
            else:
                bookmarks = read_chromium_bookmarks(profile["bookmarks_file"])
        except (OSError, ValueError, sqlite3.Error) as error:
            errors.append("读取书签失败：{}".format(error))

    if want_history and profile.get("history"):
        try:
            if is_firefox:
                history = read_firefox_history(profile["places_file"])
            else:
                history = read_chromium_history(profile["history_file"])
        except (OSError, ValueError, sqlite3.Error) as error:
            errors.append("读取历史记录失败：{}".format(error))

    return bookmarks, history, errors


def import_profile(
    profile,
    bookmark_store,
    history_store,
    want_bookmarks=True,
    want_history=True,
):
    """把一个配置的书签/历史合并到现有存储，返回导入统计结果。"""
    result = {
        "name": profile.get("name") or profile.get("profile") or "未知配置",
        "bookmarks_added": 0,
        "bookmarks_skipped": 0,
        "history_added": 0,
        "history_skipped": 0,
        "errors": [],
    }
    if not (want_bookmarks or want_history):
        return result

    bookmarks, history, errors = read_profile(
        profile, want_bookmarks=want_bookmarks, want_history=want_history
    )
    result["errors"].extend(errors)

    if want_bookmarks and bookmarks:
        added, skipped = bookmark_store.add_many(bookmarks)
        result["bookmarks_added"] = added
        result["bookmarks_skipped"] = skipped
    if want_history and history:
        added, skipped = history_store.add_many(history)
        result["history_added"] = added
        result["history_skipped"] = skipped
    return result
