namespace AvaloniaWPF.Helper;

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Tmds.DBus;

public static class ScreenshotPortal
{
    private const string PortalName = "org.freedesktop.portal.Desktop";
    private const string PortalPath = "/org/freedesktop/portal/desktop";

    public static async Task<string?> TakeScreenshotPathAsync()
    {
        var connection = new Connection(Address.Session);
        await connection.ConnectAsync();

        var screenshot = connection.CreateProxy<IScreenshotPortal>(
            PortalName,
            PortalPath);

        var options = new Dictionary<string, object>
        {
            ["interactive"] = false
        };

        ObjectPath requestPath = await screenshot.ScreenshotAsync("", options);

        var request = connection.CreateProxy<IRequest>(
            PortalName,
            requestPath);

        var tcs = new TaskCompletionSource<string?>();

        IDisposable watcher = await request.WatchResponseAsync(response =>
        {
            uint responseCode = response.response;
            IDictionary<string, object> results = response.results;

            if (responseCode != 0)
            {
                tcs.TrySetResult(null);
                return;
            }

            if (!results.TryGetValue("uri", out object? uriObj))
            {
                tcs.TrySetResult(null);
                return;
            }

            string uri = uriObj.ToString() ?? "";

            if (string.IsNullOrWhiteSpace(uri))
            {
                tcs.TrySetResult(null);
                return;
            }

            string localPath = new Uri(uri).LocalPath;
            tcs.TrySetResult(localPath);
        });

        try
        {
            return await tcs.Task;
        }
        finally
        {
            watcher.Dispose();
            connection.Dispose();
        }
    }

    public static async Task<Bitmap?> TakeScreenshotBitmapAsync()
    {
        string? path = await TakeScreenshotPathAsync();

        if (path == null || !File.Exists(path))
            return null;

        return new Bitmap(path);
    }
}

[DBusInterface("org.freedesktop.portal.Screenshot")]
public interface IScreenshotPortal : IDBusObject
{
    Task<ObjectPath> ScreenshotAsync(
        string parentWindow,
        IDictionary<string, object> options);
}

[DBusInterface("org.freedesktop.portal.Request")]
public interface IRequest : IDBusObject
{
    Task<IDisposable> WatchResponseAsync(
        Action<(uint response, IDictionary<string, object> results)> handler);
}