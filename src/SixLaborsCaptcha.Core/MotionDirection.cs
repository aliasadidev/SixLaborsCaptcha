namespace SixLaborsCaptcha.Core;

/// <summary>
/// Directions the characters' noise may move in a motion captcha. Combine flags to allow several directions;
/// each captcha then picks one of them at random.
/// </summary>
[Flags]
public enum MotionDirection
{
  /// <summary>Top to bottom.</summary>
  Down = 1,

  /// <summary>Bottom to top.</summary>
  Up = 2,

  /// <summary>Right to left.</summary>
  Left = 4,

  /// <summary>Left to right.</summary>
  Right = 8,

  /// <summary>Up or down, chosen at random per captcha.</summary>
  Vertical = Down | Up,

  /// <summary>Left or right, chosen at random per captcha.</summary>
  Horizontal = Left | Right,

  /// <summary>Any of the four directions, chosen at random per captcha.</summary>
  Any = Vertical | Horizontal,
}
