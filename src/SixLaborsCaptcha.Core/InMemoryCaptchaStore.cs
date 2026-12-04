namespace SixLaborsCaptcha.Core;

/// <summary>
/// Thread-safe, bounded, single-process <see cref="ICaptchaStore"/>. Expired challenges are swept periodically and,
/// when the capacity is reached, the oldest challenges are evicted first in O(1) (challenges share the same lifetime,
/// so insertion order matches expiry order). Combine with rate limiting so a flood can't push out real users' challenges.
/// </summary>
public sealed class InMemoryCaptchaStore : ICaptchaStore
{
  /// <summary>Default maximum number of pending challenges.</summary>
  public const int DefaultCapacity = 100_000;

  private static readonly TimeSpan SweepInterval = TimeSpan.FromMinutes(1);

  private readonly ConcurrentDictionary<string, CaptchaStoreEntry> _entries = new(StringComparer.Ordinal);
  private readonly ConcurrentQueue<(string Id, DateTimeOffset ExpiresAt)> _insertionOrder = new();
  private readonly TimeProvider _timeProvider;
  private readonly int _capacity;
  private long _nextSweepTicks;

  /// <summary>Creates a store.</summary>
  /// <param name="timeProvider">Clock used for expiry (defaults to <see cref="TimeProvider.System"/>).</param>
  /// <param name="capacity">Maximum number of pending challenges; the oldest are evicted first.</param>
  public InMemoryCaptchaStore(TimeProvider timeProvider = null, int capacity = DefaultCapacity)
  {
    ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
    _timeProvider = timeProvider ?? TimeProvider.System;
    _capacity = capacity;
  }

  /// <summary>Number of pending challenges (including expired ones not swept yet).</summary>
  public int Count => _entries.Count;

  /// <inheritdoc/>
  public Task SaveAsync(CaptchaStoreEntry entry, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(entry);

    // Full O(n) sweep at most once per interval, never per request.
    var now = _timeProvider.GetUtcNow();
    var nextSweep = Interlocked.Read(ref _nextSweepTicks);
    if (now.UtcTicks >= nextSweep && Interlocked.CompareExchange(ref _nextSweepTicks, (now + SweepInterval).UtcTicks, nextSweep) == nextSweep)
      RemoveExpired(now);

    while (_entries.Count >= _capacity && _insertionOrder.TryDequeue(out var oldest))
      TryRemoveExact(oldest.Id, oldest.ExpiresAt);

    _entries[entry.Id] = entry;
    _insertionOrder.Enqueue((entry.Id, entry.ExpiresAt));
    return Task.CompletedTask;
  }

  /// <inheritdoc/>
  public Task<CaptchaStoreEntry> RegisterAttemptAsync(string id, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(id);

    while (_entries.TryGetValue(id, out var current))
    {
      if (current.ExpiresAt <= _timeProvider.GetUtcNow())
      {
        _ = _entries.TryRemove(new KeyValuePair<string, CaptchaStoreEntry>(id, current));
        break;
      }

      var updated = current with { Attempts = current.Attempts + 1 };
      if (_entries.TryUpdate(id, updated, current))
        return Task.FromResult(updated);
    }

    return Task.FromResult<CaptchaStoreEntry>(null);
  }

  /// <inheritdoc/>
  public Task<bool> RemoveAsync(string id, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(id);
    return Task.FromResult(_entries.TryRemove(id, out _));
  }

  private void RemoveExpired(DateTimeOffset now)
  {
    foreach (var pair in _entries)
    {
      if (pair.Value.ExpiresAt <= now)
        _ = _entries.TryRemove(pair);
    }

    // Drop queue entries for challenges that expired or were already consumed.
    while (_insertionOrder.TryPeek(out var head) &&
           (head.ExpiresAt <= now || !_entries.TryGetValue(head.Id, out var current) || current.ExpiresAt != head.ExpiresAt))
      _ = _insertionOrder.TryDequeue(out _);
  }

  // Removes the entry only if it is still the same challenge (an id could have been saved again).
  private void TryRemoveExact(string id, DateTimeOffset expiresAt)
  {
    if (_entries.TryGetValue(id, out var current) && current.ExpiresAt == expiresAt)
      _ = _entries.TryRemove(new KeyValuePair<string, CaptchaStoreEntry>(id, current));
  }
}
