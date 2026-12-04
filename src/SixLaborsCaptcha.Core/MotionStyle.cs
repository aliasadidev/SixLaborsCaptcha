namespace SixLaborsCaptcha.Core;

/// <summary>
/// How the noise moves in motion captchas (<see cref="SixLaborsCaptchaOptions.AnimationFrames"/> &gt; 0).
/// Either way, every single frame is uniform noise.
/// </summary>
public enum MotionStyle
{
  /// <summary>Background noise stands still and only the characters' noise moves. Easiest for humans to read.</summary>
  StaticBackground = 0,

  /// <summary>
  /// Characters' noise and background noise scroll in opposite directions. Frame differences and averages leak less,
  /// but the whole image flickers, which makes the text noticeably harder for humans to see.
  /// </summary>
  OppositeScroll = 1,
}
