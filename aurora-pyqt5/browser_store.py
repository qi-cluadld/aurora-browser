import json
import os
import sqlite3
import time
import uuid

from PyQt5.QtCore import QObject, QStandardPaths, pyqtSignal


def app_data_dir():
    path = QStandardPaths.writableLocation(QStandardPaths.AppDataLocation)
    if not path:
        path = os.path.join(os.path.expanduser("~"), ".yandex-browser")
    os.makedirs(path, exist_ok=True)
    return path


class BookmarkStore(QObject):
    changed = pyqtSignal()

    def __init__(self, path=None):
        super().__init__()
        self.path = path or os.path.join(app_data_dir(), "bookmarks.json")
        self.items = []
        self._load()

    def _load(self):
        try:
            with open(self.path, "r", encoding="utf-8") as handle:
                data = json.load(handle)
            self.items = [
                item
                for item in data
                if isinstance(item, dict)
                and item.get("id")
                and item.get("url")
            ]
        except (OSError, ValueError):
            self.items = []

    def _save(self):
        temporary = self.path + ".tmp"
        with open(temporary, "w", encoding="utf-8") as handle:
            json.dump(self.items, handle, ensure_ascii=False, indent=2)
        os.replace(temporary, self.path)

    def all(self):
        return list(self.items)

    def find(self, bookmark_id):
        return next((item for item in self.items if item["id"] == bookmark_id), None)

    def find_url(self, url):
        normalized = url.rstrip("/")
        return next(
            (item for item in self.items if item["url"].rstrip("/") == normalized),
            None,
        )

    def add(self, title, url):
        existing = self.find_url(url)
        if existing:
            return existing
        item = {
            "id": uuid.uuid4().hex,
            "title": title.strip() or url,
            "url": url,
            "added": int(time.time() * 1000),
        }
        self.items.append(item)
        self._save()
        self.changed.emit()
        return item

    def update(self, bookmark_id, title, url):
        item = self.find(bookmark_id)
        if item is None:
            return
        item["title"] = title.strip() or url
        item["url"] = url.strip()
        self._save()
        self.changed.emit()

    def remove(self, bookmark_id):
        old_length = len(self.items)
        self.items = [item for item in self.items if item["id"] != bookmark_id]
        if len(self.items) != old_length:
            self._save()
            self.changed.emit()


class HistoryStore:
    def __init__(self, path=None):
        self.path = path or os.path.join(app_data_dir(), "history.sqlite3")
        self.connection = sqlite3.connect(self.path)
        self.connection.execute(
            """
            CREATE TABLE IF NOT EXISTS visits (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                url TEXT NOT NULL,
                title TEXT NOT NULL,
                visited_at INTEGER NOT NULL
            )
            """
        )
        self.connection.execute(
            "CREATE INDEX IF NOT EXISTS visits_url ON visits(url)"
        )
        self.connection.commit()

    def add(self, url, title):
        if not url.startswith(("http://", "https://")):
            return
        now = int(time.time() * 1000)
        recent = self.connection.execute(
            "SELECT id, title, visited_at FROM visits WHERE url = ? "
            "ORDER BY visited_at DESC LIMIT 1",
            (url,),
        ).fetchone()
        if recent and now - recent[2] < 3000:
            self.connection.execute(
                "UPDATE visits SET title = ?, visited_at = ? WHERE id = ?",
                (title or url, now, recent[0]),
            )
        else:
            self.connection.execute(
                "INSERT INTO visits(url, title, visited_at) VALUES (?, ?, ?)",
                (url, title or url, now),
            )
        self.connection.commit()

    def search(self, text="", limit=500):
        query = """
            SELECT id, url, title, visited_at FROM visits
            WHERE id IN (
                SELECT MAX(id) FROM visits GROUP BY url
            )
        """
        parameters = []
        if text:
            query += " AND (url LIKE ? OR title LIKE ?)"
            pattern = "%" + text + "%"
            parameters.extend((pattern, pattern))
        query += " ORDER BY visited_at DESC LIMIT ?"
        parameters.append(limit)
        return self.connection.execute(query, parameters).fetchall()

    def delete(self, visit_ids):
        ids = list(visit_ids)
        if not ids:
            return
        placeholders = ",".join("?" for _ in ids)
        self.connection.execute(
            "DELETE FROM visits WHERE url IN "
            "(SELECT url FROM visits WHERE id IN ({}))".format(placeholders),
            ids,
        )
        self.connection.commit()

    def clear(self):
        self.connection.execute("DELETE FROM visits")
        self.connection.commit()

    def count(self):
        return self.connection.execute("SELECT COUNT(*) FROM visits").fetchone()[0]

    def close(self):
        self.connection.close()
