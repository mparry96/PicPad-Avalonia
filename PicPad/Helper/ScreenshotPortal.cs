using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Tmds.DBus.Protocol;

namespace PicPad.Helper;

public static class ScreenshotPortal
{
    private const string PortalService =
        "org.freedesktop.portal.Desktop";

    private const string PortalPath =
        "/org/freedesktop/portal/desktop";

    private const string ScreenshotInterface =
        "org.freedesktop.portal.Screenshot";

    private const string RequestInterface =
        "org.freedesktop.portal.Request";

    public static async Task<string?> TakeScreenshotAsync()
    {
        using var timeout = new CancellationTokenSource(
            TimeSpan.FromMinutes(5));

        var address = DBusAddress.Session
            ?? throw new InvalidOperationException(
                "D-Bus session bus is unavailable.");

        using var connection = new DBusConnection(address);

        try
        {
            await connection.ConnectAsync()
                .AsTask()
                .WaitAsync(timeout.Token);

            string uniqueName = connection.UniqueName
                ?? throw new InvalidOperationException(
                    "D-Bus connection has no unique name.");

            // Generate a unique request token.
            string token = "picpad_" + Guid.NewGuid().ToString("N");

            string sender = uniqueName
                .TrimStart(':')
                .Replace('.', '_');

            string expectedPath =
                $"{PortalPath}/request/{sender}/{token}";

            Debug.WriteLine($"Screenshot request: {expectedPath}");

            var response = new TaskCompletionSource<string?>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            // Explicitly typed handler prevents overload ambiguity.
            Action<Notification<(
                uint Code,
                Dictionary<string, VariantValue> Results)>> handler =
                notification =>
                {
                    if (notification.IsCompletion)
                    {
                        response.TrySetException(
                            new InvalidOperationException(
                                "D-Bus signal subscription ended unexpectedly."));
                        return;
                    }

                    if (!notification.HasValue)
                        return;

                    var (code, results) = notification.Value;

                    Debug.WriteLine(
                        $"Screenshot response code: {code}");

                    // 0 = success
                    // 1 = cancelled
                    // 2 = failed
                    if (code != 0)
                    {
                        response.TrySetResult(null);
                        return;
                    }

                    if (results.TryGetValue("uri", out var uri))
                    {
                        string screenshotUri = uri.GetString();

                        Debug.WriteLine(
                            $"Screenshot URI: {screenshotUri}");

                        response.TrySetResult(screenshotUri);
                    }
                    else
                    {
                        response.TrySetException(
                            new InvalidOperationException(
                                "Screenshot response contained no URI."));
                    }
                };

            // Subscribe before initiating the screenshot.
            using var subscription = await connection.WatchSignalAsync(
                sender: PortalService,
                path: expectedPath,
                @interface: RequestInterface,
                signal: "Response",

                reader: (Message message, object? state) =>
                {
                    var reader = message.GetBodyReader();

                    uint code = reader.ReadUInt32();

                    Dictionary<string, VariantValue> results =
                        reader.ReadDictionaryOfStringToVariantValue();

                    return (Code: code, Results: results);
                },

                handler: handler,
                flags: ObserverFlags.None,
                emitOnCapturedContext: false);

            // Construct the screenshot request.
            MessageBuffer message;

            using (var writer = connection.GetMessageWriter())
            {
                writer.WriteMethodCallHeader(
                    destination: PortalService,
                    path: PortalPath,
                    @interface: ScreenshotInterface,
                    member: "Screenshot",
                    signature: "sa{sv}");

                // No parent window.
                writer.WriteString("");

                // Screenshot options.
                writer.WriteDictionary(
                    new Dictionary<string, VariantValue>
                    {
                        ["interactive"] = VariantValue.Bool(true),
                        ["handle_token"] = VariantValue.String(token)
                    });

                message = writer.CreateMessage();
            }

            // Initiate screenshot.
            ObjectPath returnedPath = await connection.CallMethodAsync(
                message,
                (Message reply, object? state) =>
                {
                    return reply.GetBodyReader().ReadObjectPath();
                }).WaitAsync(timeout.Token);

            Debug.WriteLine(
                $"Screenshot returned path: {returnedPath}");

            if (returnedPath.ToString() != expectedPath)
            {
                throw new InvalidOperationException(
                    $"Unexpected screenshot request path: {returnedPath}");
            }

            // Wait for screenshot completion.
            return await response.Task.WaitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            Debug.WriteLine("Screenshot portal timed out.");
            return null;
        }
    }
}