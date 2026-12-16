using System.Text.Json;

namespace AuroraCef;

public sealed class BookmarkItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

public sealed class HistoryItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Url { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public long Time { get; set; }
}

public sealed class AppSettings
{
    public string SearchEngine { get; set; } = "Yandex";
    public string Homepage { get; set; } = "https://yandex.com";
    public string StartupMode { get; set; } = "newtab";
    public string DownloadDirectory { get; set; } = string.Empty;
    public bool AskDownloadPath { get; set; } = true;
    public bool ShowBookmarksBar { get; set; } = true;
    public string Theme { get; set; } = "light";
    public string Accent { get; set; } = "blue";
    public string StartBackground { get; set; } = "aurora";
    public string CustomBackgroundPath { get; set; } = string.Empty;
    public bool ShowStartShortcuts { get; set; } = true;
    public int WindowWidth { get; set; } = 1280;
    public int WindowHeight { get; set; } = 840;
    public List<string> SessionUrls { get; set; } = new();
}

public static class AppData
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AuroraCef");

    public static AppSettings Settings { get; private set; } = new();
    public static List<BookmarkItem> Bookmarks { get; private set; } = new();
    public static List<HistoryItem> History { get; private set; } = new();

    public static event EventHandler BookmarksChanged;
    public static event EventHandler HistoryChanged;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    static AppData()
    {
        Directory.CreateDirectory(Root);
        Settings = Load("settings.json", new AppSettings());
        Bookmarks = Load("bookmarks.json", new List<BookmarkItem>());
        History = Load("history.json", new List<HistoryItem>());
        if (string.IsNullOrWhiteSpace(Settings.DownloadDirectory))
        {
            Settings.DownloadDirectory = DefaultDownloadDirectory();
        }
    }

    public static string DefaultDownloadDirectory()
    {
        var path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads");
        Directory.CreateDirectory(path);
        return path;
    }

    public static string SettingsPath => Path.Combine(Root, "settings.json");

    public static void SaveSettings()
    {
        Save("settings.json", Settings);
    }

    public static void SaveBookmarks()
    {
        Save("bookmarks.json", Bookmarks);
    }

    public static void SaveHistory()
    {
        Save("history.json", History);
    }

    public static bool IsBookmarked(string url)
    {
        return Bookmarks.Any(item => string.Equals(item.Url, url, StringComparison.OrdinalIgnoreCase));
    }

    public static bool ToggleBookmark(string url, string title)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }
        var existing = Bookmarks.FirstOrDefault(
            item => string.Equals(item.Url, url, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            Bookmarks.Remove(existing);
            SaveBookmarks();
            BookmarksChanged?.Invoke(null, EventArgs.Empty);
            return false;
        }
        Bookmarks.Insert(0, new BookmarkItem
        {
            Title = string.IsNullOrWhiteSpace(title) ? url : title,
            Url = url,
        });
        SaveBookmarks();
        BookmarksChanged?.Invoke(null, EventArgs.Empty);
        return true;
    }

    public static void RemoveBookmark(BookmarkItem item)
    {
        if (item != null && Bookmarks.Remove(item))
        {
            SaveBookmarks();
            BookmarksChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    public static void AddHistory(string url, string title)
    {
        if (string.IsNullOrWhiteSpace(url)
            || !(url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var latest = History.FirstOrDefault();
        if (latest != null
            && string.Equals(latest.Url, url, StringComparison.OrdinalIgnoreCase)
            && now - latest.Time < 10000)
        {
            latest.Title = title;
            latest.Time = now;
        }
        else
        {
            History.Insert(0, new HistoryItem
            {
                Url = url,
                Title = title,
                Time = now,
            });
            if (History.Count > 5000)
            {
                History.RemoveRange(5000, History.Count - 5000);
            }
        }
        SaveHistory();
        HistoryChanged?.Invoke(null, EventArgs.Empty);
    }

    public static int MergeBookmarks(IEnumerable<(string Title, string Url)> items)
    {
        var existing = new HashSet<string>(
            Bookmarks.Select(item => item.Url),
            StringComparer.OrdinalIgnoreCase);
        var added = 0;
        foreach (var (title, url) in items)
        {
            if (string.IsNullOrWhiteSpace(url) || !existing.Add(url))
            {
                continue;
            }
            Bookmarks.Add(new BookmarkItem
            {
                Title = string.IsNullOrWhiteSpace(title) ? url : title,
                Url = url,
            });
            added++;
        }
        if (added > 0)
        {
            SaveBookmarks();
            BookmarksChanged?.Invoke(null, EventArgs.Empty);
        }
        return added;
    }

    public static int MergeHistory(IEnumerable<(string Url, string Title, long Time)> items)
    {
        var existing = new HashSet<string>(
            History.Select(item => item.Url),
            StringComparer.OrdinalIgnoreCase);
        var added = 0;
        foreach (var (url, title, time) in items)
        {
            if (string.IsNullOrWhiteSpace(url) || !existing.Add(url))
            {
                continue;
            }
            History.Add(new HistoryItem
            {
                Url = url,
                Title = title,
                Time = time,
            });
            added++;
        }
        if (added > 0)
        {
            History.Sort((left, right) => right.Time.CompareTo(left.Time));
            if (History.Count > 5000)
            {
                History.RemoveRange(5000, History.Count - 5000);
            }
            SaveHistory();
            HistoryChanged?.Invoke(null, EventArgs.Empty);
        }
        return added;
    }

    public static void DeleteHistory(IEnumerable<HistoryItem> items)
    {
        var set = new HashSet<string>(items.Select(item => item.Id));
        History.RemoveAll(item => set.Contains(item.Id));
        SaveHistory();
        HistoryChanged?.Invoke(null, EventArgs.Empty);
    }

    public static void ClearHistory()
    {
        History.Clear();
        SaveHistory();
        HistoryChanged?.Invoke(null, EventArgs.Empty);
    }

    private static T Load<T>(string fileName, T fallback)
    {
        try
        {
            var path = Path.Combine(Root, fileName);
            if (!File.Exists(path))
            {
                return fallback;
            }
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path)) ?? fallback;
        }
        catch
        {
            return fallback;
        }
    }

    private static void Save<T>(string fileName, T value)
    {
        try
        {
            File.WriteAllText(
                Path.Combine(Root, fileName),
                JsonSerializer.Serialize(value, JsonOptions));
        }
        catch
        {
            // 数据保存失败不应影响浏览。
        }
    }
}
