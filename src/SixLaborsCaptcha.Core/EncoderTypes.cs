namespace SixLaborsCaptcha;

/// <summary>
/// Output image formats.
/// </summary>
public enum EncoderTypes : byte
{
  /// <summary>JPEG (lossy, smaller; compression artifacts add a little extra noise).</summary>
  Jpeg,

  /// <summary>PNG (lossless). The default.</summary>
  Png,

  /// <summary>GIF. Motion captchas are always GIF regardless of this setting.</summary>
  Gif,
}
