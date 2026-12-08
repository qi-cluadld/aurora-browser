using System.Text.RegularExpressions;

namespace AuroraCef;

public static class UrlResolver
{
    public static readonly Dictionary<string, string> SearchEngines = new()
    {
        ["Yandex"] = "https://yandex.com/search/?text=",
        ["Google"] = "https://www.google.com/search?q=",
        ["Bing"] = "https://www.bing.com/search?q=",
        ["Baidu"] = "https://www.baidu.com/s?wd=",
        ["DuckDuckGo"] = "https://duckduckgo.com/?q=",
        ["Sogou"] = "https://www.sogou.com/web?query=",
    };

    public const string DefaultEngine = "Yandex";

    private static readonly HashSet<string> AllowedSchemes = new(StringComparer.OrdinalIgnoreCase)
    {
        "http", "https", "file", "about", "data", "view-source",
    };

    private static readonly Regex SchemeRegex = new(
        @"^([A-Za-z][A-Za-z0-9+.-]*):",
        RegexOptions.Compiled);

    private static readonly Regex DomainRegex = new(
        @"^(?:[A-Za-z0-9\u0080-\uffff](?:[A-Za-z0-9\u0080-\uffff-]{0,61}[A-Za-z0-9\u0080-\uffff])?\.)+[A-Za-z\u0080-\uffff]{2,63}\.?$",
        RegexOptions.Compiled);

    private static readonly Regex HostnameRegex = new(
        @"^[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?$",
        RegexOptions.Compiled);

    private static readonly Regex Ipv4Regex = new(
        @"^\d{1,3}(?:\.\d{1,3}){3}$",
        RegexOptions.Compiled);

    public static string Search(string query, string engine)
    {
        var key = SearchEngines.ContainsKey(engine) ? engine : DefaultEngine;
        return SearchEngines[key] + Uri.EscapeDataString(query.Trim());
    }

    public static string Resolve(string text, string engine)
    {
        var raw = (text ?? string.Empty).Trim();
        if (raw.Length == 0)
        {
            return Search(string.Empty, engine);
        }

        if (raw.StartsWith("//", StringComparison.Ordinal))
        {
            return "https:" + raw;
        }

        var schemeMatch = SchemeRegex.Match(raw);
        if (schemeMatch.Success && AllowedSchemes.Contains(schemeMatch.Groups[1].Value))
        {
            return raw;
        }

        if (raw.Length >= 3 && char.IsLetter(raw[0]) && raw[1] == ':' && (raw[2] == '\\' || raw[2] == '/'))
        {
            if (File.Exists(raw))
            {
                return new Uri(raw).AbsoluteUri;
            }
        }

        if (LooksLikeHost(raw))
        {
            var scheme = UseHttpFor(raw) ? "http" : "https";
            return scheme + "://" + raw;
        }

        return Search(raw, engine);
    }

    private static string Authority(string value)
    {
        var authority = Regex.Split(value, @"[/?#]", RegexOptions.None)[0];
        var at = authority.LastIndexOf('@');
        if (at >= 0)
        {
            authority = authority[(at + 1)..];
        }
        return authority;
    }

    private static string HostName(string value)
    {
        var authority = Authority(value);
        if (authority.StartsWith("[", StringComparison.Ordinal))
        {
            var end = authority.IndexOf(']');
            return end >= 0 ? authority[..(end + 1)].ToLowerInvariant() : authority.ToLowerInvariant();
        }
        var colon = authority.LastIndexOf(':');
        if (colon > 0 && int.TryParse(authority[(colon + 1)..], out _))
        {
            return authority[..colon].ToLowerInvariant();
        }
        return authority.ToLowerInvariant();
    }

    private static bool LooksLikeHost(string value)
    {
        if (value.Length == 0 || value.Any(char.IsWhiteSpace))
        {
            return false;
        }

        var authority = Authority(value);
        if (authority.Length == 0)
        {
            return false;
        }

        if (authority.StartsWith("[", StringComparison.Ordinal))
        {
            return Regex.IsMatch(authority, @"^\[[0-9A-Fa-f:.]+\](?::\d{1,5})?$");
        }

        string host;
        string port = string.Empty;
        var colon = authority.LastIndexOf(':');
        if (colon >= 0)
        {
            host = authority[..colon];
            port = authority[(colon + 1)..];
            if (host.Length == 0 || port.Length == 0 || !port.All(char.IsDigit))
            {
                return false;
            }
            if (!int.TryParse(port, out var portNumber) || portNumber < 1 || portNumber > 65535)
            {
                return false;
            }
        }
        else
        {
            host = authority;
        }

        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        if (Ipv4Regex.IsMatch(host))
        {
            return host.Split('.').All(part => int.TryParse(part, out var n) && n >= 0 && n <= 255);
        }
        if (DomainRegex.IsMatch(host))
        {
            return true;
        }
        return port.Length > 0 && HostnameRegex.IsMatch(host);
    }

    private static bool UseHttpFor(string value)
    {
        var host = HostName(value);
        if (host is "localhost" or "[::1]" || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        if (Ipv4Regex.IsMatch(host))
        {
            var parts = host.Split('.').Select(int.Parse).ToArray();
            return parts[0] == 127
                || parts[0] == 10
                || (parts[0] == 192 && parts[1] == 168)
                || (parts[0] == 172 && parts[1] >= 16 && parts[1] <= 31);
        }
        return !host.Contains('.');
    }
}
