using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class PosterCache : MonoBehaviour
{
    private readonly Dictionary<string, CacheEntry> _entries = new();

    // Most recently used entries are at the front.
    // Least recently used entries are at the back.
    private readonly LinkedList<CacheEntry> _lruList = new();
    private long _currentMemoryBytes;
    private long MaxMemoryBytes;
    private bool _isDisposed;
    private TMDBClient _tMDBClient;
    private MovieSearchConfigs _searchConfigs;

    private class CacheEntry
    {
        public string PosterPath;
        public Task<Sprite> DownloadTask;

        public Sprite Sprite;
        public Texture2D Texture;

        public long MemoryBytes;
        public int ReferenceCount;

        public LinkedListNode<CacheEntry> LruNode;
    }

    public sealed class PosterLease : IDisposable
    {
        public Sprite Sprite { get; }

        private Action _releaseAction;

        internal PosterLease(Sprite sprite, Action releaseAction)
        {
            Sprite = sprite;
            _releaseAction = releaseAction;
        }

        public void Dispose()
        {
            if (_releaseAction == null)
                return;

            _releaseAction();
            _releaseAction = null;
        }
    }

    public void Initialize(TMDBClient tMDBClient, MovieSearchConfigs searchConfigs)
    {
        _tMDBClient = tMDBClient;
        _searchConfigs = searchConfigs;

        MaxMemoryBytes = (long)_searchConfigs.posterCacheMaxMemoryInMB * 1024 * 1024;
    }

    public async Task<PosterLease> AcquirePosterAsync(string posterPath)
    {
        if (string.IsNullOrWhiteSpace(posterPath) || _isDisposed)
            return null;

        if (!_entries.TryGetValue(posterPath, out CacheEntry entry))
        {
            entry = new CacheEntry
            {
                PosterPath = posterPath
            };

            entry.LruNode = _lruList.AddFirst(entry);
            _entries.Add(posterPath, entry);

            // Start one download for this poster.
            entry.DownloadTask = DownloadPosterAsync(entry);
        }
        else
        {
            // This poster is being accessed again.
            MoveToFront(entry);
        }

        // Pin the entry so it cannot be evicted while
        // this caller is waiting for its download.
        entry.ReferenceCount++;

        try
        {
            Sprite sprite = await entry.DownloadTask;

            if (_isDisposed || sprite == null)
            {
                Release(entry);
                return null;
            }

            return new PosterLease(
                sprite,
                () => Release(entry)
            );
        }
        catch
        {
            Release(entry);
            throw;
        }
    }

    private async Task<Sprite> DownloadPosterAsync(CacheEntry entry)
    {
        Texture2D texture = null;

        try
        {
            texture = await _tMDBClient.LoadMoviePosterAsync(entry.PosterPath, _searchConfigs.moviePosterSizeFormat);

            if (texture == null)
                throw new Exception("Downloaded poster texture is null.");

            if (_isDisposed)
            {
                Destroy(texture);
                throw new OperationCanceledException(
                    "Poster cache was destroyed."
                );
            }

            // The default mesh type traces the outline of the whole image, which stalls the game when many posters load
            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect
            );

            entry.Texture = texture;
            entry.Sprite = sprite;

            // Approximate memory usage: 4 bytes per pixel.
            entry.MemoryBytes =
                (long)texture.width * texture.height * 4;

            _currentMemoryBytes += entry.MemoryBytes;

            TrimCache();

            return sprite;
        }
        catch
        {
            if (texture != null && entry.Texture == null)
                Destroy(texture);

            RemoveEntry(entry);

            throw;
        }
    }

    private void Release(CacheEntry entry)
    {
        if (_isDisposed || entry.ReferenceCount <= 0)
            return;

        entry.ReferenceCount--;

        MoveToFront(entry);

        // Releasing a poster may make it eligible for eviction.
        TrimCache();
    }

    private void MoveToFront(CacheEntry entry)
    {
        if (entry.LruNode == null)
            return;

        _lruList.Remove(entry.LruNode);
        _lruList.AddFirst(entry.LruNode);
    }

    private void TrimCache()
    {
        while (_currentMemoryBytes > MaxMemoryBytes)
        {
            LinkedListNode<CacheEntry> node = _lruList.Last;

            // Find the least recently used entry that is not
            // currently being used by any UI element.
            while (node != null && node.Value.ReferenceCount > 0)
                node = node.Previous;

            // All entries are currently in use.
            // Temporarily allow the budget to be exceeded.
            if (node == null)
                return;

            RemoveEntry(node.Value);
        }
    }

    private void RemoveEntry(CacheEntry entry)
    {
        if (!_entries.TryGetValue(entry.PosterPath, out CacheEntry current)
            || current != entry)
            return;

        _entries.Remove(entry.PosterPath);

        if (entry.LruNode != null)
        {
            _lruList.Remove(entry.LruNode);
            entry.LruNode = null;
        }

        _currentMemoryBytes -= entry.MemoryBytes;

        if (entry.Sprite != null)
            Destroy(entry.Sprite);

        if (entry.Texture != null)
            Destroy(entry.Texture);

        entry.Sprite = null;
        entry.Texture = null;
        entry.MemoryBytes = 0;
    }

    private void OnDestroy()
    {
        _isDisposed = true;

        foreach (CacheEntry entry in _entries.Values)
        {
            if (entry.Sprite != null)
                Destroy(entry.Sprite);

            if (entry.Texture != null)
                Destroy(entry.Texture);
        }

        _entries.Clear();
        _lruList.Clear();

        _currentMemoryBytes = 0;
    }
}
