namespace SixLaborsCaptcha.Core;

/// <summary>
/// Settings for <see cref="SixLaborsCaptchaModule"/>: size, fonts, colors, the classic noise (lines/dots) and the
/// composable anti-AI techniques. Start from <see cref="ApplyPreset(CaptchaDifficulty)"/> or
/// <see cref="ApplyMotionPreset(CaptchaDifficulty)"/> and override individual properties as needed.
/// </summary>
public class SixLaborsCaptchaOptions
{
  /// <summary>
  /// Font families used for the characters. The defaults ("Arial", "Verdana", "Times New Roman") ship with Windows;
  /// on Linux/Docker set installed fonts (e.g. "DejaVu Sans").
  /// </summary>
  public string[] FontFamilies { get; set; } = ["Arial", "Verdana", "Times New Roman"];
  /// <summary>Candidate colors for the characters (one is picked per image or per character).</summary>
  public Color[] TextColor { get; set; } = [Color.Blue, Color.Black, Color.Black, Color.Brown, Color.Gray, Color.Green];
  /// <summary>Candidate colors for the random distraction lines.</summary>
  public Color[] DrawLinesColor { get; set; } = [Color.Blue, Color.Black, Color.Black, Color.Brown, Color.Gray, Color.Green];
  /// <summary>Minimum thickness (pixels) of the random distraction lines.</summary>
  public float MinLineThickness { get; set; } = 0.7f;

  /// <summary>Maximum thickness (pixels) of the random distraction lines.</summary>
  public float MaxLineThickness { get; set; } = 2.0f;

  /// <summary>Output image width in pixels.</summary>
  public ushort Width { get; set; } = 180;

  /// <summary>Output image height in pixels.</summary>
  public ushort Height { get; set; } = 50;

  /// <summary>Number of random noise dots.</summary>
  public ushort NoiseRate { get; set; } = 800;

  /// <summary>Candidate colors for the noise dots.</summary>
  public Color[] NoiseRateColor { get; set; } = [Color.Gray];

  /// <summary>Character font size. The rendered text is scaled to <see cref="Width"/> x <see cref="Height"/>.</summary>
  public byte FontSize { get; set; } = 29;

  /// <summary>Font style (Regular, Bold, Italic, BoldItalic).</summary>
  public FontStyle FontStyle { get; set; } = FontStyle.Regular;

  /// <summary>Output format of static images. Motion captchas (<see cref="AnimationFrames"/> &gt; 0) are always GIF.</summary>
  public EncoderTypes EncoderType { get; set; } = EncoderTypes.Png;

  /// <summary>The ImageSharp encoder matching <see cref="EncoderType"/>.</summary>
  public IImageEncoder Encoder => Extensions.GetEncoder(EncoderType);

  /// <summary>Number of random straight distraction lines.</summary>
  public byte DrawLines { get; set; } = 5;

  /// <summary>Maximum rotation (degrees) applied to the whole text.</summary>
  public byte MaxRotationDegrees { get; set; } = 5;

  /// <summary>Candidate background colors.</summary>
  public Color[] BackgroundColor { get; set; } = [Color.White];

  #region Per-character transforms

  /// <summary>Pick a random font from <see cref="FontFamilies"/> for every character instead of one per image.</summary>
  public bool RandomFontPerCharacter { get; set; }

  /// <summary>Maximum independent rotation (±degrees) applied to each character.</summary>
  public float MaxCharacterRotationDegrees { get; set; }

  /// <summary>Minimum random scale factor applied to each character.</summary>
  public float MinCharacterScale { get; set; } = 1f;

  /// <summary>Maximum random scale factor applied to each character.</summary>
  public float MaxCharacterScale { get; set; } = 1f;

  /// <summary>Maximum horizontal shear (±degrees) applied to each character.</summary>
  public float MaxCharacterSkewDegrees { get; set; }

  /// <summary>Maximum vertical offset (±pixels) applied to each character's baseline.</summary>
  public float MaxBaselineJitter { get; set; }

  #endregion

  #region Overlap

  /// <summary>
  /// Fraction (0..0.6) of each character's width that the next character overlaps.
  /// Touching / overlapping glyphs defeat the character-segmentation step of OCR pipelines.
  /// </summary>
  public float CharacterOverlap { get; set; }

  /// <summary>
  /// Extra space (pixels, at font scale) added after every character. Use it to keep characters clearly separated,
  /// e.g. for motion captchas. Applied after <see cref="CharacterOverlap"/>.
  /// </summary>
  public float CharacterSpacing { get; set; }

  #endregion

  #region Warp

  /// <summary>Amplitude (pixels) of the vertical sine-wave displacement applied to the final image.</summary>
  public float WarpAmplitude { get; set; }

  /// <summary>Base wavelength (pixels) of the sine-wave warp. Each image randomises it by ±25%.</summary>
  public float WarpWavelength { get; set; } = 40f;

  /// <summary>Amplitude (pixels) of the horizontal ripple displacement applied to the final image.</summary>
  public float RippleAmplitude { get; set; }

  #endregion

  #region Interference curves

  /// <summary>Number of Bézier curves drawn through the text (on top of the glyphs).</summary>
  public byte InterferenceCurves { get; set; }

  /// <summary>Minimum thickness (pixels) of the interference curves.</summary>
  public float InterferenceCurveMinThickness { get; set; } = 1.5f;

  /// <summary>Maximum thickness (pixels) of the interference curves.</summary>
  public float InterferenceCurveMaxThickness { get; set; } = 2.5f;

  /// <summary>Use <see cref="TextColor"/> for the curves (instead of <see cref="DrawLinesColor"/>) so they cannot be filtered by color.</summary>
  public bool InterferenceCurvesUseTextColor { get; set; } = true;

  #endregion

  #region Background clutter

  /// <summary>Fill the background with a random linear gradient made of two <see cref="BackgroundGradientColors"/>.</summary>
  public bool BackgroundGradient { get; set; }

  /// <summary>Candidate colors for <see cref="BackgroundGradient"/>; two are picked per image. Keep them light.</summary>
  public Color[] BackgroundGradientColors { get; set; } =
    [Color.White, Color.WhiteSmoke, Color.LightYellow, Color.Honeydew, Color.AliceBlue, Color.MistyRose, Color.Lavender, Color.LightGray];

  /// <summary>Intensity (0..1) of random translucent blotches and strokes painted on the background.</summary>
  public float BackgroundTextureIntensity { get; set; }

  /// <summary>Number of faint fake characters drawn in the background to mislead vision models.</summary>
  public byte DecoyCharacters { get; set; }

  /// <summary>Opacity (0..1) of decoy characters. Keep it low so humans can tell them apart.</summary>
  public float DecoyOpacity { get; set; } = 0.25f;

  /// <summary>Characters used for decoys. When empty, characters are taken from <see cref="CaptchaAlphabets.Default"/>.</summary>
  public char[] DecoyAlphabet { get; set; } = [];

  #endregion

  #region Pixel noise

  /// <summary>Standard deviation (0..255) of per-pixel Gaussian noise applied to the final image.</summary>
  public float GaussianNoiseSigma { get; set; }

  /// <summary>Fraction (0..1) of pixels replaced by salt-and-pepper noise in the final image.</summary>
  public float SaltPepperRate { get; set; }

  /// <summary>Random per-character color shift (0..1) so glyphs don't share one exact color.</summary>
  public float ColorJitter { get; set; }

  #endregion

  #region Hollow glyphs & occlusion

  /// <summary>Probability (0..1) that a character is drawn as an outline only.</summary>
  public float HollowCharacterProbability { get; set; }

  /// <summary>Outline thickness (pixels) of hollow characters.</summary>
  public float HollowOutlineThickness { get; set; } = 2f;

  /// <summary>Number of background-colored strokes that cut through the characters (partial occlusion).</summary>
  public byte OcclusionShapes { get; set; }

  #endregion

  #region Motion (animated)

  /// <summary>
  /// Number of frames of a motion-only animated GIF (0 = static image, the default). When enabled, every single frame is
  /// uniform random noise: only the characters' noise moves (see <see cref="MotionStyle"/>), so text is
  /// only visible through motion. Screenshots and single frames show no text, which
  /// defeats "send the image to a vision model" attacks. Output is always GIF. Use <see cref="ApplyMotionPreset"/>
  /// for a readable setup. The loop is seamless (no jump) when <c>AnimationFrames * MotionSpeed</c> is at least 64 pixels
  /// and a multiple of <see cref="MotionDotSize"/>.
  /// </summary>
  public byte AnimationFrames { get; set; }

  /// <summary>
  /// Delay between animation frames in milliseconds (GIF resolution is 10 ms). Speed = <see cref="MotionSpeed"/> / delay;
  /// to slow motion down prefer a smaller <see cref="MotionSpeed"/> (smooth) over a longer delay (choppy).
  /// </summary>
  public ushort AnimationFrameDelayMilliseconds { get; set; } = 40;

  /// <summary>Fraction (0.1..0.9) of dark dots in the motion noise.</summary>
  public float MotionNoiseDensity { get; set; } = 0.5f;

  /// <summary>How the noise moves. <see cref="MotionStyle.StaticBackground"/> is much easier for humans to read.</summary>
  public MotionStyle MotionStyle { get; set; } = MotionStyle.StaticBackground;

  /// <summary>
  /// Allowed directions for the characters' noise. Combine flags (e.g. <c>MotionDirection.Left | MotionDirection.Right</c>);
  /// each captcha picks one at random. <see cref="MotionDirection.Any"/> varies the direction between captchas.
  /// </summary>
  public MotionDirection MotionDirection { get; set; } = MotionDirection.Any;

  /// <summary>Pixels the noise moves per frame.</summary>
  public byte MotionSpeed { get; set; } = 2;

  /// <summary>Size (pixels) of each noise dot. Bigger dots make the motion much easier for humans to see.</summary>
  public byte MotionDotSize { get; set; } = 2;

  /// <summary>
  /// Fraction (0..0.9) of dots re-randomized every frame (limited dot lifetime). Reduces what frame averaging reveals,
  /// but makes the moving text "boil" and harder for humans to read. Keep it at 0 unless you need it.
  /// </summary>
  public float MotionNoiseRefreshRate { get; set; }

  #endregion

  #region Advanced

  /// <summary>
  /// Fixed random seed for reproducible images (tests, evaluation).
  /// Do NOT set in production: identical answers would produce identical images.
  /// </summary>
  public int? Seed { get; set; }

  /// <summary>Custom post-processing effects applied to the final image in order.</summary>
  public IList<ICaptchaEffect> CustomEffects { get; set; } = [];

  #endregion

  /// <summary>
  /// Readable motion captcha: large bold upright letters, black-on-white noise, only the letters' noise moves,
  /// slow coherent motion (1 px per 40 ms frame) and a seamless 3.2 s loop. Overwrites size, font size/style, colors, distortion and motion settings
  /// (fonts and encoder are kept). Pair it with short answers (4-5 characters). Individual properties can be overridden afterwards.
  /// </summary>
  /// <param name="distortion">
  /// Glyph distortion applied on top of the motion (rotation, scale, warp; characters are always kept separated). <see cref="CaptchaDifficulty.Legacy"/>
  /// (default) uses mild per-character jitter; <see cref="CaptchaDifficulty.Easy"/> adds more. Medium/Hard make moving text hard to read.
  /// </param>
  public SixLaborsCaptchaOptions ApplyMotionPreset(CaptchaDifficulty distortion = CaptchaDifficulty.Legacy)
  {
    _ = ApplyPreset(distortion);
    if (distortion == CaptchaDifficulty.Legacy)
    {
      MaxCharacterRotationDegrees = 8;
      MinCharacterScale = 0.95f;
      MaxCharacterScale = 1.05f;
      MaxBaselineJitter = 3;
    }

    Width = 240;
    Height = 80;
    FontSize = 52;
    FontStyle = FontStyle.Bold;
    TextColor = [Color.Black];
    BackgroundColor = [Color.White];
    MaxRotationDegrees = 3;

    // Clean, separated characters: moving text is much easier to read when glyphs never touch.
    CharacterOverlap = 0;
    CharacterSpacing = 10;
    InterferenceCurves = 0;
    AnimationFrames = 80;
    AnimationFrameDelayMilliseconds = 40;
    MotionStyle = MotionStyle.StaticBackground;
    MotionDirection = MotionDirection.Any;
    MotionDotSize = 2;
    MotionSpeed = 1;
    MotionNoiseDensity = 0.5f;
    MotionNoiseRefreshRate = 0;
    return this;
  }

  /// <summary>
  /// Overwrites the anti-OCR / anti-AI settings (and <see cref="DrawLines"/>, <see cref="NoiseRate"/>)
  /// with the given preset. Fonts, colors, size and encoder are left untouched.
  /// Individual properties can be overridden after calling this method.
  /// </summary>
  public SixLaborsCaptchaOptions ApplyPreset(CaptchaDifficulty difficulty)
  {
    var defaults = new SixLaborsCaptchaOptions();
    DrawLines = defaults.DrawLines;
    NoiseRate = defaults.NoiseRate;
    RandomFontPerCharacter = defaults.RandomFontPerCharacter;
    MaxCharacterRotationDegrees = defaults.MaxCharacterRotationDegrees;
    MinCharacterScale = defaults.MinCharacterScale;
    MaxCharacterScale = defaults.MaxCharacterScale;
    MaxCharacterSkewDegrees = defaults.MaxCharacterSkewDegrees;
    MaxBaselineJitter = defaults.MaxBaselineJitter;
    CharacterOverlap = defaults.CharacterOverlap;
    WarpAmplitude = defaults.WarpAmplitude;
    WarpWavelength = defaults.WarpWavelength;
    RippleAmplitude = defaults.RippleAmplitude;
    InterferenceCurves = defaults.InterferenceCurves;
    BackgroundGradient = defaults.BackgroundGradient;
    BackgroundTextureIntensity = defaults.BackgroundTextureIntensity;
    DecoyCharacters = defaults.DecoyCharacters;
    DecoyOpacity = defaults.DecoyOpacity;
    GaussianNoiseSigma = defaults.GaussianNoiseSigma;
    SaltPepperRate = defaults.SaltPepperRate;
    ColorJitter = defaults.ColorJitter;
    HollowCharacterProbability = defaults.HollowCharacterProbability;
    OcclusionShapes = defaults.OcclusionShapes;

    switch (difficulty)
    {
      case CaptchaDifficulty.Legacy:
        break;

      case CaptchaDifficulty.Easy:
        DrawLines = 3;
        NoiseRate = 400;
        RandomFontPerCharacter = true;
        MaxCharacterRotationDegrees = 12;
        MinCharacterScale = 0.9f;
        MaxCharacterScale = 1.1f;
        MaxCharacterSkewDegrees = 5;
        MaxBaselineJitter = 2;
        CharacterOverlap = 0.05f;
        WarpAmplitude = 1.2f;
        WarpWavelength = 80;
        InterferenceCurves = 1;
        GaussianNoiseSigma = 6;
        ColorJitter = 0.05f;
        break;

      case CaptchaDifficulty.Medium:
        DrawLines = 1;
        NoiseRate = 150;
        RandomFontPerCharacter = true;
        MaxCharacterRotationDegrees = 20;
        MinCharacterScale = 0.85f;
        MaxCharacterScale = 1.15f;
        MaxCharacterSkewDegrees = 10;
        MaxBaselineJitter = 3;
        CharacterOverlap = 0.12f;
        WarpAmplitude = 2f;
        WarpWavelength = 70;
        RippleAmplitude = 1f;
        InterferenceCurves = 2;
        BackgroundGradient = true;
        BackgroundTextureIntensity = 0.25f;
        DecoyCharacters = 3;
        DecoyOpacity = 0.18f;
        GaussianNoiseSigma = 10;
        SaltPepperRate = 0.005f;
        ColorJitter = 0.1f;
        HollowCharacterProbability = 0.15f;
        OcclusionShapes = 3;
        break;

      case CaptchaDifficulty.Hard:
        DrawLines = 1;
        NoiseRate = 150;
        RandomFontPerCharacter = true;
        MaxCharacterRotationDegrees = 25;
        MinCharacterScale = 0.8f;
        MaxCharacterScale = 1.2f;
        MaxCharacterSkewDegrees = 12;
        MaxBaselineJitter = 4;
        CharacterOverlap = 0.18f;
        WarpAmplitude = 2.5f;
        WarpWavelength = 60;
        RippleAmplitude = 1.5f;
        InterferenceCurves = 2;
        BackgroundGradient = true;
        BackgroundTextureIntensity = 0.3f;
        DecoyCharacters = 5;
        DecoyOpacity = 0.22f;
        GaussianNoiseSigma = 14;
        SaltPepperRate = 0.01f;
        ColorJitter = 0.15f;
        HollowCharacterProbability = 0.2f;
        OcclusionShapes = 4;
        break;

      default:
        throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "Unknown captcha difficulty.");
    }

    return this;
  }
}
