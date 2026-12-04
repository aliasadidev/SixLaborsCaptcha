namespace SixLaborsCaptcha.Core;

/// <summary>
/// Outcome of <see cref="ICaptchaService.ValidateAsync"/>.
/// </summary>
public enum CaptchaValidationStatus
{
  /// <summary>The answer is correct. The challenge has been consumed.</summary>
  Valid = 0,

  /// <summary>The answer is wrong.</summary>
  Invalid = 1,

  /// <summary>The challenge does not exist, has expired, or has already been used.</summary>
  NotFoundOrExpired = 2,
}

/// <param name="Status">Outcome of the validation.</param>
/// <param name="RemainingAttempts">Attempts left for this challenge. When 0 the client must request a new challenge.</param>
public sealed record CaptchaValidationResult(CaptchaValidationStatus Status, int RemainingAttempts)
{
  /// <summary>True when the answer was correct.</summary>
  public bool IsValid => Status == CaptchaValidationStatus.Valid;

  /// <summary>True when the challenge can no longer be answered and a new one must be issued.</summary>
  public bool RequiresNewChallenge => RemainingAttempts == 0;
}
