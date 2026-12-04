namespace SixLaborsCaptcha.Core;

/// <summary>
/// Character sets for captcha answers. Each property returns a new array, so callers may modify it safely.
/// </summary>
public static class CaptchaAlphabets
{
  /// <summary>Mixed-case letters and digits (the original alphabet, without 0/O/1/l/I/o).</summary>
  public static char[] Default => "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVXYZW23456789".ToCharArray();

  /// <summary>
  /// Upper-case letters and digits with visually confusable characters removed
  /// (0/O/Q/D-like, 1/I/L, 2/Z, 5/S, 8/B, 6/G, U/V).
  /// Use with case-insensitive validation so users never fail on ambiguous glyphs,
  /// which matters once heavy distortion is enabled.
  /// </summary>
  public static char[] ConfusableFree => "ACEFHJKMNPRTVWXY34679".ToCharArray();
}
