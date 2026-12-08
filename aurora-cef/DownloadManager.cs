using CefSharp;

namespace AuroraCef;

public sealed class DownloadEntry
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public long Received { get; set; }
    public long Total { get; set; }
    public string State { get; set; } = "下载中";
    public bool Finished { get; set; }
    public DownloadItem Item { get; set; }
    public IDownloadItemCallback Callback { get; set; }
}

public sealed class DownloadManager : IDownloadHandler
{
    private readonly MainForm _form;

    public List<DownloadEntry> Entries { get; } = new();
    public event EventHandler Changed;

    public DownloadManager(MainForm form)
    {
        _form = form;
    }

    public bool CanDownload(IWebBrowser browserControl, IBrowser browser, string url, string requestMethod)
    {
        return true;
    }

    public bool OnBeforeDownload(
        IWebBrowser browserControl,
        IBrowser browser,
        DownloadItem downloadItem,
        IBeforeDownloadCallback callback)
    {
        var suggested = string.IsNullOrWhiteSpace(downloadItem.SuggestedFileName)
            ? "download"
            : Path.GetFileName(downloadItem.SuggestedFileName);
        suggested = string.Join("_", suggested.Split(Path.GetInvalidFileNameChars()));

        string path;
        if (AppData.Settings.AskDownloadPath)
        {
            using var dialog = new SaveFileDialog
            {
                Title = "保存文件",
                FileName = suggested,
                InitialDirectory = AppData.Settings.DownloadDirectory,
                Filter = "所有文件 (*.*)|*.*",
            };
            if (dialog.ShowDialog(_form) != DialogResult.OK)
            {
                callback.Dispose();
                return true;
            }
            path = dialog.FileName;
        }
        else
        {
            Directory.CreateDirectory(AppData.Settings.DownloadDirectory);
            path = UniquePath(Path.Combine(AppData.Settings.DownloadDirectory, suggested));
        }

        var entry = new DownloadEntry
        {
            Id = downloadItem.Id,
            Name = Path.GetFileName(path),
            Path = path,
            Total = downloadItem.TotalBytes,
            Item = downloadItem,
        };
        Entries.Insert(0, entry);
        Changed?.Invoke(this, EventArgs.Empty);

        callback.Continue(path, false);
        return true;
    }

    public void OnDownloadUpdated(
        IWebBrowser browserControl,
        IBrowser browser,
        DownloadItem downloadItem,
        IDownloadItemCallback callback)
    {
        var entry = Entries.FirstOrDefault(item => item.Id == downloadItem.Id);
        if (entry == null)
        {
            return;
        }

        entry.Received = downloadItem.ReceivedBytes;
        entry.Total = downloadItem.TotalBytes;
        entry.Callback = callback;
        entry.Finished = downloadItem.IsComplete || downloadItem.IsCancelled;

        if (downloadItem.IsComplete)
        {
            entry.State = "已完成";
        }
        else if (downloadItem.IsCancelled)
        {
            entry.State = "已取消";
        }
        else if (downloadItem.IsPaused)
        {
            entry.State = "已暂停";
        }
        else
        {
            entry.State = "下载中";
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Pause(DownloadEntry entry)
    {
        if (entry?.Callback != null && !entry.Callback.IsDisposed)
        {
            entry.Callback.Pause();
            entry.State = "已暂停";
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Resume(DownloadEntry entry)
    {
        if (entry?.Callback != null && !entry.Callback.IsDisposed)
        {
            entry.Callback.Resume();
            entry.State = "下载中";
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Cancel(DownloadEntry entry)
    {
        if (entry?.Callback != null && !entry.Callback.IsDisposed)
        {
            entry.Callback.Cancel();
        }
    }

    public void ClearFinished()
    {
        Entries.RemoveAll(entry => entry.Finished);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static string UniquePath(string path)
    {
        if (!File.Exists(path))
        {
            return path;
        }
        var directory = Path.GetDirectoryName(path) ?? string.Empty;
        var name = Path.GetFileNameWithoutExtension(path);
        var extension = Path.GetExtension(path);
        for (var i = 1; ; i++)
        {
            var candidate = Path.Combine(directory, $"{name} ({i}){extension}");
            if (!File.Exists(candidate))
            {
                return candidate;
            }
        }
    }
}
