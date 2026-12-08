using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace AuroraCef;

public enum BrowserKind
{
    Edge,
    Chrome,
    Firefox,
}

public sealed class BrowserProfile
{
    public BrowserKind Kind { get; set; }
    public string BrowserName { get; set; } = string.Empty;
    public string ProfileName { get; set; } = string.Empty;
    public string Directory { get; set; } = string.Empty;
    public string BookmarksPath { get; set; } = string.Empty;
    public string HistoryPath { get; set; } = string.Empty;

    public string DisplayName => $"{BrowserName} · {ProfileName}";
}

public sealed class ImportResult
{
    public int Bookmarks { get; set; }
    public int History { get; set; }
}

public static class BrowserDataImporter
{
    public static List<BrowserProfile> DetectProfiles()
    {
        var profiles = new List<BrowserProfile>();
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        AddChromiumProfiles(profiles, BrowserKind.Edge, "Edge",
            Path.Combine(local, "Microsoft", "Edge", "User Data"));
        AddChromiumProfiles(profiles, BrowserKind.Chrome, "Chrome",
            Path.Combine(local, "Google", "Chrome", "User Data"));

        var firefoxRoot = Path.Combine(roaming, "Mozilla", "Firefox", "Profiles");
        if (Directory.Exists(firefoxRoot))
        {
            foreach (var dir in Directory.GetDirectories(firefoxRoot))
            {
                var places = Path.Combine(dir, "places.sqlite");
                if (!File.Exists(places))
                {
                    continue;
                }
                profiles.Add(new BrowserProfile
                {
                    Kind = BrowserKind.Firefox,
                    BrowserName = "Firefox",
                    ProfileName = Path.GetFileName(dir),
                    Directory = dir,
                    HistoryPath = places,
                });
            }
        }

        return profiles
            .OrderBy(profile => profile.BrowserName)
            .ThenBy(profile => profile.ProfileName)
            .ToList();
    }

    private static void AddChromiumProfiles(
        List<BrowserProfile> profiles,
        BrowserKind kind,
        string browserName,
        string root)
    {
        if (!Directory.Exists(root))
        {
            return;
        }

        foreach (var dir in Directory.GetDirectories(root))
        {
            var name = Path.GetFileName(dir);
            if (name != "Default" && !name.StartsWith("Profile ", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            var bookmarks = Path.Combine(dir, "Bookmarks");
            var history = Path.Combine(dir, "History");
            if (!File.Exists(bookmarks) && !File.Exists(history))
            {
                continue;
            }
            profiles.Add(new BrowserProfile
            {
                Kind = kind,
                BrowserName = browserName,
                ProfileName = name == "Default" ? "默认配置" : name,
                Directory = dir,
                BookmarksPath = File.Exists(bookmarks) ? bookmarks : string.Empty,
                HistoryPath = File.Exists(history) ? history : string.Empty,
            });
        }
    }

    public static ImportResult Import(BrowserProfile profile, bool importBookmarks, bool importHistory)
    {
        var result = new ImportResult();
        if (importBookmarks)
        {
            var bookmarks = profile.Kind == BrowserKind.Firefox
                ? ReadFirefoxBookmarks(profile.HistoryPath)
                : ReadChromiumBookmarks(profile.BookmarksPath);
            result.Bookmarks = AppData.MergeBookmarks(bookmarks);
        }
        if (importHistory)
        {
            var history = profile.Kind == BrowserKind.Firefox
                ? ReadFirefoxHistory(profile.HistoryPath)
                : ReadChromiumHistory(profile.HistoryPath);
            result.History = AppData.MergeHistory(history);
        }
        return result;
    }

    private static List<(string Title, string Url)> ReadChromiumBookmarks(string path)
    {
        var results = new List<(string, string)>();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return results;
        }
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            if (!document.RootElement.TryGetProperty("roots", out var roots))
            {
                return results;
            }
            foreach (var rootName in new[] { "bookmark_bar", "other", "synced" })
            {
                if (roots.TryGetProperty(rootName, out var root))
                {
                    CollectChromiumNodes(root, results, 0);
                }
            }
        }
        catch
        {
            // 忽略损坏或无法读取的书签文件。
        }
        return results;
    }

    private static void CollectChromiumNodes(
        JsonElement node,
        List<(string, string)> results,
        int depth)
    {
        if (depth > 30)
        {
            return;
        }
        if (node.TryGetProperty("type", out var type)
            && type.GetString() == "url"
            && node.TryGetProperty("url", out var urlElement))
        {
            var url = urlElement.GetString() ?? string.Empty;
            var title = node.TryGetProperty("name", out var nameElement)
                ? nameElement.GetString() ?? url
                : url;
            if (!string.IsNullOrWhiteSpace(url))
            {
                results.Add((title, url));
            }
        }
        if (node.TryGetProperty("children", out var children)
            && children.ValueKind == JsonValueKind.Array)
        {
            foreach (var child in children.EnumerateArray())
            {
                CollectChromiumNodes(child, results, depth + 1);
            }
        }
    }

    private static List<(string Title, string Url)> ReadFirefoxBookmarks(string database)
    {
        var results = new List<(string, string)>();
        WithSqliteCopy(database, temp =>
        {
            using var connection = new SqliteConnection($"Data Source={temp};Mode=ReadOnly");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT COALESCE(b.title, p.url), p.url
                FROM moz_bookmarks b
                JOIN moz_places p ON p.id = b.fk
                WHERE b.type = 1 AND p.url IS NOT NULL
                """;
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var title = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
                var url = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                if (!string.IsNullOrWhiteSpace(url))
                {
                    results.Add((title, url));
                }
            }
        });
        return results;
    }

    private static List<(string Url, string Title, long Time)> ReadChromiumHistory(string path)
    {
        var results = new List<(string, string, long)>();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return results;
        }
        WithSqliteCopy(path, temp =>
        {
            using var connection = new SqliteConnection($"Data Source={temp};Mode=ReadOnly");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT url, COALESCE(title, ''), last_visit_time
                FROM urls
                WHERE last_visit_time > 0
                ORDER BY last_visit_time DESC
                LIMIT 5000
                """;
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var url = reader.GetString(0);
                var title = reader.GetString(1);
                var chromiumTime = reader.GetInt64(2);
                var unixMs = chromiumTime / 1000 - 11644473600000L;
                if (unixMs > 0)
                {
                    results.Add((url, title, unixMs));
                }
            }
        });
        return results;
    }

    private static List<(string Url, string Title, long Time)> ReadFirefoxHistory(string database)
    {
        var results = new List<(string, string, long)>();
        WithSqliteCopy(database, temp =>
        {
            using var connection = new SqliteConnection($"Data Source={temp};Mode=ReadOnly");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT p.url, COALESCE(p.title, ''), MAX(v.visit_date) AS last_visit
                FROM moz_places p
                JOIN moz_historyvisits v ON v.place_id = p.id
                GROUP BY p.id
                ORDER BY last_visit DESC
                LIMIT 5000
                """;
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var url = reader.GetString(0);
                var title = reader.GetString(1);
                var visitDate = reader.GetInt64(2);
                var unixMs = visitDate / 1000;
                if (unixMs > 0)
                {
                    results.Add((url, title, unixMs));
                }
            }
        });
        return results;
    }

    private static void WithSqliteCopy(string source, Action<string> action)
    {
        if (string.IsNullOrWhiteSpace(source) || !File.Exists(source))
        {
            return;
        }
        var token = Guid.NewGuid().ToString("N");
        var temp = Path.Combine(Path.GetTempPath(), $"auroracef_import_{token}.sqlite");
        try
        {
            CopyShared(source, temp);
            foreach (var suffix in new[] { "-wal", "-shm" })
            {
                if (File.Exists(source + suffix))
                {
                    CopyShared(source + suffix, temp + suffix);
                }
            }
            action(temp);
        }
        catch
        {
            // 数据库可能正在被浏览器占用或格式不兼容，跳过该配置文件。
        }
        finally
        {
            foreach (var suffix in new[] { "", "-wal", "-shm" })
            {
                try
                {
                    if (File.Exists(temp + suffix))
                    {
                        File.Delete(temp + suffix);
                    }
                }
                catch
                {
                }
            }
        }
    }

    private static void CopyShared(string source, string destination)
    {
        using var input = new FileStream(
            source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var output = File.Create(destination);
        input.CopyTo(output);
    }
}
