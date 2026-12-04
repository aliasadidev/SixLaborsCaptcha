namespace SixLaborsCaptcha.Core;

/// <summary>
/// Server-side challenge settings used by <see cref="CaptchaService"/>.
/// </summary>
public class CaptchaServiceOptions
{
  /// <summary>How long a challenge can be answered. Short lifetimes limit the time available to a (human or AI) solving farm.</summary>
  public TimeSpan Expiration { get; set; } = TimeSpan.FromMinutes(2);

  /// <summary>Number of answers accepted per challenge before it is discarded. The default (1) makes challenges strictly single-use.</summary>
  public int MaxAttempts { get; set; } = 1;

  /// <summary>Whether answers are compared case-sensitively. Whitespace is always ignored.</summary>
  public bool CaseSensitive { get; set; }

  /// <summary>Minimum answer length. A length range prevents solvers from relying on a fixed character count.</summary>
  public int MinLength { get; set; } = 5;

  /// <summary>Maximum answer length.</summary>
  public int MaxLength { get; set; } = 7;

  /// <summary>Characters used to build answers.</summary>
  public char[] Alphabet { get; set; } = CaptchaAlphabets.ConfusableFree;

  /// <summary>
  /// Secret key used to HMAC answers before they are stored. When not set, a random key is generated per
  /// <see cref="CaptchaService"/> instance. Set it explicitly (32+ random bytes, loaded from a secret store)
  /// when several servers share a distributed <see cref="ICaptchaStore"/>.
  /// </summary>
  public byte[] HmacKey { get; set; }

  /// <summary>Maximum number of pending challenges kept by <see cref="InMemoryCaptchaStore"/>.</summary>
  public int InMemoryStoreCapacity { get; set; } = InMemoryCaptchaStore.DefaultCapacity;
}
