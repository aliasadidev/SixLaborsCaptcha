namespace SixLaborsCaptcha.Core;

/// <summary>
/// Issues and validates single-use, expiring, attempt-limited captcha challenges.
/// </summary>
public interface ICaptchaService
{
  /// <summary>Generates a random answer, renders it, stores its hash and returns the image with a challenge id.</summary>
  Task<CaptchaChallenge> CreateChallengeAsync(CancellationToken cancellationToken = default);

  /// <summary>
  /// Checks <paramref name="answer"/> for <paramref name="challengeId"/>. Each call consumes one attempt; the challenge is
  /// discarded once solved, expired or out of attempts.
  /// </summary>
  Task<CaptchaValidationResult> ValidateAsync(string challengeId, string answer, CancellationToken cancellationToken = default);
}
