namespace SixLaborsCaptcha.Mvc.Core;

/// <summary>
/// <see cref="ICaptchaStore"/> backed by <see cref="IDistributedCache"/> (Redis, SQL Server, ...) for multi-server deployments.
/// </summary>
/// <remarks>
/// <see cref="IDistributedCache"/> has no atomic read-modify-write or get-and-delete, so attempt counting and
/// single-use redemption are <b>best-effort</b> when several requests for the same challenge race each other
/// (a correct answer sent in parallel may be accepted more than once). For strict guarantees implement
/// <see cref="ICaptchaStore"/> with atomic operations (e.g. Redis <c>GETDEL</c> / a Lua script) and keep rate limiting on.
/// Configure the same <see cref="CaptchaServiceOptions.HmacKey"/> on every server.
/// </remarks>
public sealed class DistributedCacheCaptchaStore(IDistributedCache cache, TimeProvider timeProvider = null) : ICaptchaStore
{
  private const string KeyPrefix = "sixlabors-captcha:";

  private readonly IDistributedCache _cache = cache ?? throw new ArgumentNullException(nameof(cache));
  private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

  /// <inheritdoc/>
  public Task SaveAsync(CaptchaStoreEntry entry, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(entry);
    return WriteAsync(entry, cancellationToken);
  }

  /// <inheritdoc/>
  public async Task<CaptchaStoreEntry> RegisterAttemptAsync(string id, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(id);

    var bytes = await _cache.GetAsync(KeyPrefix + id, cancellationToken).ConfigureAwait(false);
    if (bytes is null)
      return null;

    var entry = JsonSerializer.Deserialize<CaptchaStoreEntry>(bytes);
    if (entry is null || entry.ExpiresAt <= _timeProvider.GetUtcNow())
    {
      _ = await RemoveAsync(id, cancellationToken).ConfigureAwait(false);
      return null;
    }

    var updated = entry with { Attempts = entry.Attempts + 1 };
    await WriteAsync(updated, cancellationToken).ConfigureAwait(false);
    return updated;
  }

  /// <inheritdoc/>
  public async Task<bool> RemoveAsync(string id, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(id);

    // Best-effort "only one caller wins": skip callers that no longer see the entry.
    if (await _cache.GetAsync(KeyPrefix + id, cancellationToken).ConfigureAwait(false) is null)
      return false;

    await _cache.RemoveAsync(KeyPrefix + id, cancellationToken).ConfigureAwait(false);
    return true;
  }

  private Task WriteAsync(CaptchaStoreEntry entry, CancellationToken cancellationToken)
    => _cache.SetAsync(
      KeyPrefix + entry.Id,
      JsonSerializer.SerializeToUtf8Bytes(entry),
      new DistributedCacheEntryOptions { AbsoluteExpiration = entry.ExpiresAt },
      cancellationToken);
}
