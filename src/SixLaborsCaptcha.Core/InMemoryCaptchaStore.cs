namespace SixLaborsCaptcha.Core;

/// <summary>
/// Thread-safe, bounded, single-process <see cref="ICaptchaStore"/>. Expired challenges are swept periodically and,
/// when the capacity is reached, the challenges closest to expiry are evicted first.
/// </summary>
public sealed class InMemoryCaptchaStore : ICaptchaStore
{
  /// <summary>Default maximum number of pending challenges.</summary>
  public const int DefaultCapacity = 100_000;

  private static readonly TimeSpan SweepInterval = TimeSpan.FromMinutes(1);

  private readonly ConcurrentDictionary<string, CaptchaStoreEntry> _entries = new(StringComparer.Ordinal);
  private readonly TimeProvider _timeProvider;
  private readonly int _capacity;
  private long _nextSweepTicks;

  /// <summary>Creates a store.</summary>
  /// <param name="timeProvider">Clock used for expiry (defaults to <see cref="TimeProvider.System"/>).</param>
  /// <param name="capacity">Maximum number of pending challenges; the ones closest to expiry are evicted first.</param>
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

    var now = _timeProvider.GetUtcNow();
    if (now.UtcTicks >= Interlocked.Read(ref _nextSweepTicks) || _entries.Count >= _capacity)
    {
      Interlocked.Exchange(ref _nextSweepTicks, (now + SweepInterval).UtcTicks);
      RemoveExpired(now);
    }

    var overflow = _entries.Count - _capacity + 1;
    if (overflow > 0)
    {
      foreach (var victim in _entries.Values.OrderBy(e => e.ExpiresAt).Take(overflow))
        _ = _entries.TryRemove(victim.Id, out _);
    }

    _entries[entry.Id] = entry;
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
  }
}
