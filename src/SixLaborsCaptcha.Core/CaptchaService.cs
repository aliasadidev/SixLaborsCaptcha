namespace SixLaborsCaptcha.Core;

/// <summary>
/// Default <see cref="ICaptchaService"/>: random variable-length answers, HMAC-hashed storage,
/// constant-time comparison, expiry and attempt limiting. A challenge is discarded as soon as it is
/// solved, expires, or runs out of attempts, so every new try requires a new image.
/// </summary>
public class CaptchaService : ICaptchaService
{
  private readonly ISixLaborsCaptchaModule _module;
  private readonly ICaptchaStore _store;
  private readonly CaptchaServiceOptions _options;
  private readonly TimeProvider _timeProvider;
  private readonly byte[] _hmacKey;

  /// <summary>Creates the service.</summary>
  /// <param name="module">Renders the challenge images.</param>
  /// <param name="store">Persists pending challenges.</param>
  /// <param name="options">Challenge settings (expiry, attempts, answer length, HMAC key).</param>
  /// <param name="timeProvider">Clock used for expiry (defaults to <see cref="TimeProvider.System"/>).</param>
  /// <exception cref="ArgumentException">The options are invalid.</exception>
  public CaptchaService(ISixLaborsCaptchaModule module, ICaptchaStore store, CaptchaServiceOptions options, TimeProvider timeProvider = null)
  {
    ArgumentNullException.ThrowIfNull(module);
    ArgumentNullException.ThrowIfNull(store);
    ArgumentNullException.ThrowIfNull(options);
    ArgumentOutOfRangeException.ThrowIfLessThan(options.MaxAttempts, 1, nameof(options.MaxAttempts));
    ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(options.Expiration, TimeSpan.Zero, nameof(options.Expiration));
    ArgumentOutOfRangeException.ThrowIfLessThan(options.MinLength, 1, nameof(options.MinLength));
    ArgumentOutOfRangeException.ThrowIfLessThan(options.MaxLength, options.MinLength, nameof(options.MaxLength));
    if (options.Alphabet is not { Length: > 0 })
      throw new ArgumentException("The alphabet must contain at least one character.", nameof(options));

    _module = module;
    _store = store;
    _options = options;
    _timeProvider = timeProvider ?? TimeProvider.System;
    _hmacKey = options.HmacKey is { Length: > 0 } key ? (byte[])key.Clone() : RandomNumberGenerator.GetBytes(32);
  }

  /// <inheritdoc/>
  public async Task<CaptchaChallenge> CreateChallengeAsync(CancellationToken cancellationToken = default)
  {
    var answer = Extensions.GetUniqueKey(_options.MinLength, _options.MaxLength, _options.Alphabet);
    var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
    var image = _module.Generate(answer);
    var expiresAt = _timeProvider.GetUtcNow() + _options.Expiration;

    await _store.SaveAsync(new CaptchaStoreEntry(id, ComputeHash(id, answer), expiresAt, 0), cancellationToken).ConfigureAwait(false);
    return new CaptchaChallenge(id, image, DetectContentType(image), expiresAt);
  }

  /// <inheritdoc/>
  public async Task<CaptchaValidationResult> ValidateAsync(string challengeId, string answer, CancellationToken cancellationToken = default)
  {
    if (string.IsNullOrWhiteSpace(challengeId))
      return new CaptchaValidationResult(CaptchaValidationStatus.NotFoundOrExpired, 0);

    var entry = await _store.RegisterAttemptAsync(challengeId, cancellationToken).ConfigureAwait(false);
    if (entry is null)
      return new CaptchaValidationResult(CaptchaValidationStatus.NotFoundOrExpired, 0);

    if (entry.ExpiresAt <= _timeProvider.GetUtcNow())
    {
      _ = await _store.RemoveAsync(challengeId, cancellationToken).ConfigureAwait(false);
      return new CaptchaValidationResult(CaptchaValidationStatus.NotFoundOrExpired, 0);
    }

    // Over-limit attempts (concurrent requests) are rejected without removing the entry, so they cannot
    // knock out an in-flight attempt that is still within the limit; that attempt (or expiry) removes it.
    if (entry.Attempts > _options.MaxAttempts)
      return new CaptchaValidationResult(CaptchaValidationStatus.NotFoundOrExpired, 0);

    var isMatch = answer is not null &&
                  CryptographicOperations.FixedTimeEquals(ComputeHash(challengeId, answer), entry.AnswerHash);
    if (isMatch)
    {
      // Only the request that actually removes the challenge wins, so concurrent correct answers can't all redeem it.
      var consumed = await _store.RemoveAsync(challengeId, cancellationToken).ConfigureAwait(false);
      return consumed
        ? new CaptchaValidationResult(CaptchaValidationStatus.Valid, 0)
        : new CaptchaValidationResult(CaptchaValidationStatus.NotFoundOrExpired, 0);
    }

    var remaining = _options.MaxAttempts - entry.Attempts;
    if (remaining == 0)
      _ = await _store.RemoveAsync(challengeId, cancellationToken).ConfigureAwait(false);

    return new CaptchaValidationResult(CaptchaValidationStatus.Invalid, remaining);
  }

  private byte[] ComputeHash(string id, string answer)
  {
    var normalized = string.Concat(answer.Where(c => !char.IsWhiteSpace(c)));
    if (!_options.CaseSensitive)
      normalized = normalized.ToUpperInvariant();

    // Binding the id into the MAC prevents re-using a known hash for another challenge.
    return HMACSHA256.HashData(_hmacKey, Encoding.UTF8.GetBytes($"{id}:{normalized}"));
  }

  private static string DetectContentType(byte[] image)
  {
    try
    {
      return Image.DetectFormat(image).DefaultMimeType;
    }
    catch (UnknownImageFormatException)
    {
      return "application/octet-stream";
    }
  }
}
