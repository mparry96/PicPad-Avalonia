using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;

namespace AvaloniaWPF.Helper;

public static class ThumbnailCache
{
    private const int ThumbnailWidth = 480;
    private const long MaximumCacheBytes = 64L * 1024 * 1024;
    private static readonly SemaphoreSlim DecodeSemaphore = new(2);
    private static readonly object CacheLock = new();
    private static readonly Dictionary<string, LinkedListNode<CacheEntry>> Entries =
        new(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
    private static readonly LinkedList<CacheEntry> LeastRecentlyUsed = new();
    private static long _cachedBytes;

    public static async Task<ThumbnailLease> AcquireAsync(string path, CancellationToken cancellationToken)
    {
        string key = Path.GetFullPath(path);
        CacheEntry? cached = AcquireCachedEntry(key);
        if (cached != null)
            return new ThumbnailLease(cached);

        await DecodeSemaphore.WaitAsync(cancellationToken);
        try
        {
            cached = AcquireCachedEntry(key);
            if (cached != null)
                return new ThumbnailLease(cached);

            Bitmap bitmap = await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var stream = File.OpenRead(key);
                return Bitmap.DecodeToWidth(stream, ThumbnailWidth, BitmapInterpolationMode.HighQuality);
            }, cancellationToken);

            bool cacheOwnsBitmap = false;
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                lock (CacheLock)
                {
                    if (Entries.TryGetValue(key, out LinkedListNode<CacheEntry>? existing))
                    {
                        existing.Value.ReferenceCount++;
                        LeastRecentlyUsed.Remove(existing);
                        LeastRecentlyUsed.AddFirst(existing);
                        return new ThumbnailLease(existing.Value);
                    }

                    long bytes = (long)bitmap.PixelSize.Width * bitmap.PixelSize.Height * 4;
                    var entry = new CacheEntry(key, bitmap, bytes) { ReferenceCount = 1 };
                    LinkedListNode<CacheEntry> node = LeastRecentlyUsed.AddFirst(entry);
                    Entries.Add(key, node);
                    _cachedBytes += bytes;
                    cacheOwnsBitmap = true;
                    EvictExcessEntries();
                    return new ThumbnailLease(entry);
                }
            }
            finally
            {
                if (!cacheOwnsBitmap)
                    bitmap.Dispose();
            }
        }
        finally
        {
            DecodeSemaphore.Release();
        }
    }

    public static void Invalidate(string path)
    {
        string key = Path.GetFullPath(path);

        lock (CacheLock)
        {
            if (!Entries.Remove(key, out LinkedListNode<CacheEntry>? node))
                return;

            CacheEntry entry = node.Value;
            LeastRecentlyUsed.Remove(node);
            entry.IsCached = false;
            _cachedBytes -= entry.ByteSize;
            if (entry.ReferenceCount == 0)
                entry.Bitmap.Dispose();
        }
    }

    private static CacheEntry? AcquireCachedEntry(string key)
    {
        lock (CacheLock)
        {
            if (!Entries.TryGetValue(key, out LinkedListNode<CacheEntry>? node))
                return null;

            node.Value.ReferenceCount++;
            LeastRecentlyUsed.Remove(node);
            LeastRecentlyUsed.AddFirst(node);
            return node.Value;
        }
    }

    private static void EvictExcessEntries()
    {
        while (_cachedBytes > MaximumCacheBytes && LeastRecentlyUsed.Last is { } node)
        {
            CacheEntry entry = node.Value;
            LeastRecentlyUsed.RemoveLast();
            Entries.Remove(entry.Key);
            entry.IsCached = false;
            _cachedBytes -= entry.ByteSize;
            if (entry.ReferenceCount == 0)
                entry.Bitmap.Dispose();
        }
    }

    private static void Release(CacheEntry entry)
    {
        lock (CacheLock)
        {
            entry.ReferenceCount--;
            if (!entry.IsCached && entry.ReferenceCount == 0)
                entry.Bitmap.Dispose();
        }
    }

    internal sealed class CacheEntry(string key, Bitmap bitmap, long byteSize)
    {
        public string Key { get; } = key;
        public Bitmap Bitmap { get; } = bitmap;
        public long ByteSize { get; } = byteSize;
        public int ReferenceCount { get; set; }
        public bool IsCached { get; set; } = true;
    }

    public sealed class ThumbnailLease : IDisposable
    {
        private CacheEntry? _entry;

        internal ThumbnailLease(CacheEntry entry)
        {
            _entry = entry;
        }

        public Bitmap Bitmap => _entry?.Bitmap ?? throw new ObjectDisposedException(nameof(ThumbnailLease));

        public void Dispose()
        {
            CacheEntry? entry = Interlocked.Exchange(ref _entry, null);
            if (entry != null)
                Release(entry);
        }
    }
}
