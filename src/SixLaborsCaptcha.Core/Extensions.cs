namespace SixLaborsCaptcha.Core;

/// <summary>
/// Helpers for encoders, random answers and random numbers.
/// </summary>
public static class Extensions
{
  /// <summary>Returns the ImageSharp encoder for <paramref name="encoderType"/>.</summary>
  /// <exception cref="ArgumentException">The encoder type is unknown.</exception>
  public static IImageEncoder GetEncoder(EncoderTypes encoderType)
  {
    IImageEncoder encoder = encoderType switch
    {
      EncoderTypes.Png => new PngEncoder(),
      EncoderTypes.Jpeg => new JpegEncoder(),
      EncoderTypes.Gif => new GifEncoder(),
      _ => throw new ArgumentException($"Encoder '{encoderType}' not found!"),
    };
    return encoder;
  }


  private static readonly char[] Chars = CaptchaAlphabets.Default;

  /// <summary>
  /// Generates a cryptographically random answer of <paramref name="size"/> characters from <see cref="CaptchaAlphabets.Default"/>.
  /// </summary>
  public static string GetUniqueKey(int size) => GetUniqueKey(size, Chars);

  /// <summary>
  /// Generates a cryptographically random answer of <paramref name="size"/> characters from <paramref name="chars"/>
  /// (uniform, no modulo bias).
  /// </summary>
  /// <exception cref="ArgumentException"><paramref name="chars"/> is empty.</exception>
  public static string GetUniqueKey(int size, char[] chars)
  {
    ArgumentNullException.ThrowIfNull(chars);
    ArgumentOutOfRangeException.ThrowIfNegative(size);
    if (chars.Length == 0)
      throw new ArgumentException("The alphabet must contain at least one character.", nameof(chars));

    var result = new StringBuilder(size);
    for (var i = 0; i < size; i++)
      _ = result.Append(chars[RandomNumberGenerator.GetInt32(chars.Length)]);

    return result.ToString();
  }

  /// <summary>
  /// Generates a cryptographically random key whose length is chosen uniformly in [<paramref name="minSize"/>, <paramref name="maxSize"/>].
  /// A variable length prevents solvers from relying on a fixed character count.
  /// </summary>
  public static string GetUniqueKey(int minSize, int maxSize) => GetUniqueKey(minSize, maxSize, Chars);

  /// <inheritdoc cref="GetUniqueKey(int, int)"/>
  public static string GetUniqueKey(int minSize, int maxSize, char[] chars)
  {
    ArgumentOutOfRangeException.ThrowIfNegative(minSize);
    ArgumentOutOfRangeException.ThrowIfLessThan(maxSize, minSize);
    return GetUniqueKey(RandomNumberGenerator.GetInt32(minSize, maxSize + 1), chars);
  }

  /// <summary>Returns a random float in [<paramref name="min"/>, <paramref name="max"/>). Not cryptographically secure.</summary>
  public static float GenerateNextFloat(double min = -3.40282347E+38, double max = 3.40282347E+38)
  {
    var random = new Random();
    var range = max - min;
    var sample = random.NextDouble();
    var scaled = (sample * range) + min;
    var result = (float)scaled;
    return result;
  }
}
