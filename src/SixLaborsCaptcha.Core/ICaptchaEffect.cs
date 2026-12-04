namespace SixLaborsCaptcha.Core;

/// <summary>
/// A custom post-processing stage executed on the final-size captcha image right before encoding.
/// Register implementations through <see cref="SixLaborsCaptchaOptions.CustomEffects"/>.
/// </summary>
public interface ICaptchaEffect
{
  /// <summary>Modifies <paramref name="image"/> in place.</summary>
  void Apply(Image<Rgba32> image, CaptchaEffectContext context);
}

/// <summary>
/// Per-generation information passed to <see cref="ICaptchaEffect"/> implementations.
/// </summary>
/// <param name="Text">The captcha answer being rendered.</param>
/// <param name="Options">The options used for this captcha.</param>
/// <param name="Random">The random source for this generation (honours <see cref="SixLaborsCaptchaOptions.Seed"/>).</param>
public sealed record CaptchaEffectContext(string Text, SixLaborsCaptchaOptions Options, Random Random);
