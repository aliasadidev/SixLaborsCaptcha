namespace SixLaborsCaptcha.Core;

/// <summary>
/// A pending challenge. Only an HMAC of the answer is stored, never the answer itself.
/// </summary>
public sealed record CaptchaStoreEntry(string Id, byte[] AnswerHash, DateTimeOffset ExpiresAt, int Attempts);

/// <summary>
/// Persistence for pending challenges. Implement it on top of Redis, a database, etc. for multi-server deployments.
/// </summary>
public interface ICaptchaStore
{
  /// <summary>Stores a new challenge until its <see cref="CaptchaStoreEntry.ExpiresAt"/>.</summary>
  Task SaveAsync(CaptchaStoreEntry entry, CancellationToken cancellationToken = default);

  /// <summary>
  /// Increments the attempt counter of a challenge and returns the updated entry,
  /// or <c>null</c> when the challenge is unknown or expired. Implementations should make this atomic.
  /// </summary>
  Task<CaptchaStoreEntry> RegisterAttemptAsync(string id, CancellationToken cancellationToken = default);

  /// <summary>
  /// Removes a challenge. Returns <c>true</c> only for the caller that actually removed it; implementations should make
  /// this atomic (e.g. Redis <c>GETDEL</c>) because a correct answer is accepted only when this returns <c>true</c>.
  /// </summary>
  Task<bool> RemoveAsync(string id, CancellationToken cancellationToken = default);
}
