namespace SixLaborsCaptcha.Core.Tests;

public class SixLaborsCaptchaModuleTests
{
  private static readonly string[] PreferredFontFamilies =
  [
    "DejaVu Sans",
    "Liberation Sans",
    "Noto Sans",
    "Arial",
    "ubuntu",
    "Times New Roman",
    "Helvetica",
  ];

  private static readonly string AvailableFontFamily = ResolveAvailableFontFamily();

  private static string ResolveAvailableFontFamily()
  {
    foreach (var fontName in PreferredFontFamilies)
      if (SystemFonts.TryGet(fontName, out var preferredFamily) && CanMeasureSampleText(preferredFamily))
        return preferredFamily.Name;

    foreach (var family in SystemFonts.Collection.Families)
      if (CanMeasureSampleText(family))
        return family.Name;

    throw new InvalidOperationException("No usable system font with outline tables was found for captcha rendering tests.");
  }

  private static bool CanMeasureSampleText(FontFamily family)
  {
    try
    {
      var font = family.CreateFont(29, FontStyle.Regular);
      var size = TextMeasurer.MeasureSize("AB12", new TextOptions(font));
      return size.Width > 0 && size.Height > 0;
    }
    catch
    {
      return false;
    }
  }

  [Fact]
  public void Generate_WithPngEncoder_ReturnsValidPngWithConfiguredDimensions()
  {
    var options = new SixLaborsCaptchaOptions
    {
      FontFamilies = [AvailableFontFamily],
      EncoderType = EncoderTypes.Png,
    };
    var module = new SixLaborsCaptchaModule(options);

    var bytes = module.Generate("AB12CD");

    Assert.NotNull(bytes);
    Assert.NotEmpty(bytes);
    var info = Image.Identify(bytes);
    Assert.Equal(PngFormat.Instance, info.Metadata.DecodedImageFormat);
    Assert.Equal(options.Width, info.Width);
    Assert.Equal(options.Height, info.Height);
  }

  [Fact]
  public void Generate_WithJpegEncoder_ReturnsValidJpegWithConfiguredDimensions()
  {
    var options = new SixLaborsCaptchaOptions
    {
      FontFamilies = [AvailableFontFamily],
      EncoderType = EncoderTypes.Jpeg,
    };
    var module = new SixLaborsCaptchaModule(options);

    var bytes = module.Generate("XY98ZW");

    Assert.NotNull(bytes);
    Assert.NotEmpty(bytes);
    var info = Image.Identify(bytes);
    Assert.Equal(JpegFormat.Instance, info.Metadata.DecodedImageFormat);
    Assert.Equal(options.Width, info.Width);
    Assert.Equal(options.Height, info.Height);
  }

  [Fact]
  public void Generate_WithCustomOptions_ReturnsImageWithCustomDimensions()
  {
    var options = new SixLaborsCaptchaOptions
    {
      FontFamilies = [AvailableFontFamily],
      Width = 220,
      Height = 70,
      DrawLines = 3,
      NoiseRate = 100,
      MaxRotationDegrees = 8,
      TextColor = [Color.DarkBlue, Color.DarkRed],
      BackgroundColor = [Color.LightGray],
    };
    var module = new SixLaborsCaptchaModule(options);

    var bytes = module.Generate(Extensions.GetUniqueKey(6));
    var info = Image.Identify(bytes);

    Assert.Equal(220, info.Width);
    Assert.Equal(70, info.Height);
  }

  [Fact]
  public void Generate_WithUnknownFontFamily_ThrowsFontFamilyNotFoundException()
  {
    var options = new SixLaborsCaptchaOptions
    {
      FontFamilies = ["NonExistentFontFamily_SixLaborsCaptcha_Test"],
    };
    var module = new SixLaborsCaptchaModule(options);

    _ = Assert.Throws<FontFamilyNotFoundException>(() => module.Generate("TEST"));
  }

  [Theory]
  [InlineData(CaptchaDifficulty.Legacy)]
  [InlineData(CaptchaDifficulty.Easy)]
  [InlineData(CaptchaDifficulty.Medium)]
  [InlineData(CaptchaDifficulty.Hard)]
  public void Generate_WithPreset_ReturnsImageWithConfiguredDimensions(CaptchaDifficulty difficulty)
  {
    var options = new SixLaborsCaptchaOptions { FontFamilies = [AvailableFontFamily] }.ApplyPreset(difficulty);
    var module = new SixLaborsCaptchaModule(options);

    foreach (var length in new[] { 4, 6, 8 })
    {
      var info = Image.Identify(module.Generate(Extensions.GetUniqueKey(length, CaptchaAlphabets.ConfusableFree)));
      Assert.Equal(options.Width, info.Width);
      Assert.Equal(options.Height, info.Height);
    }
  }

  public static TheoryData<string> Techniques =>
  [
    "per-character", "overlap", "warp", "curves", "background", "decoys", "pixel-noise", "hollow", "occlusion",
  ];

  [Theory]
  [MemberData(nameof(Techniques))]
  public void Generate_WithSingleTechniqueEnabled_ChangesOutputAndKeepsDimensions(string technique)
  {
    var baseline = new SixLaborsCaptchaOptions { FontFamilies = [AvailableFontFamily], Seed = 42 };
    var options = new SixLaborsCaptchaOptions { FontFamilies = [AvailableFontFamily], Seed = 42 };
    switch (technique)
    {
      case "per-character":
        options.MaxCharacterRotationDegrees = 30;
        options.MinCharacterScale = 0.8f;
        options.MaxCharacterScale = 1.2f;
        options.MaxCharacterSkewDegrees = 15;
        options.MaxBaselineJitter = 5;
        break;
      case "overlap":
        options.CharacterOverlap = 0.3f;
        break;
      case "warp":
        options.WarpAmplitude = 3;
        options.RippleAmplitude = 2;
        break;
      case "curves":
        options.InterferenceCurves = 3;
        break;
      case "background":
        options.BackgroundGradient = true;
        options.BackgroundTextureIntensity = 0.5f;
        break;
      case "decoys":
        options.DecoyCharacters = 4;
        break;
      case "pixel-noise":
        options.GaussianNoiseSigma = 15;
        options.SaltPepperRate = 0.02f;
        break;
      case "hollow":
        options.HollowCharacterProbability = 1;
        break;
      case "occlusion":
        options.OcclusionShapes = 5;
        break;
      default:
        throw new ArgumentOutOfRangeException(nameof(technique));
    }

    var expected = new SixLaborsCaptchaModule(baseline).Generate("AB3CD7");
    var actual = new SixLaborsCaptchaModule(options).Generate("AB3CD7");

    Assert.NotEqual(expected, actual);
    var info = Image.Identify(actual);
    Assert.Equal(options.Width, info.Width);
    Assert.Equal(options.Height, info.Height);
  }

  [Fact]
  public void Generate_WithSeed_IsDeterministic()
  {
    var options = new SixLaborsCaptchaOptions { FontFamilies = [AvailableFontFamily], Seed = 1234 }.ApplyPreset(CaptchaDifficulty.Hard);

    var first = new SixLaborsCaptchaModule(options).Generate("HARD42");
    var second = new SixLaborsCaptchaModule(options).Generate("HARD42");

    Assert.Equal(first, second);
  }

  [Fact]
  public void Generate_WithoutSeed_ProducesDifferentImagesForSameText()
  {
    var module = new SixLaborsCaptchaModule(new SixLaborsCaptchaOptions { FontFamilies = [AvailableFontFamily] }.ApplyPreset(CaptchaDifficulty.Medium));

    Assert.NotEqual(module.Generate("SAME12"), module.Generate("SAME12"));
  }

  [Fact]
  public void Generate_CalledConcurrently_DoesNotThrow()
  {
    var options = new SixLaborsCaptchaOptions { FontFamilies = [AvailableFontFamily] }.ApplyPreset(CaptchaDifficulty.Hard);
    var module = new SixLaborsCaptchaModule(options);
    var results = new byte[32][];

    _ = Parallel.For(0, results.Length, i => results[i] = module.Generate(Extensions.GetUniqueKey(6)));

    Assert.All(results, bytes => Assert.Equal(options.Width, Image.Identify(bytes).Width));
  }

  [Fact]
  public void Generate_WithCustomEffect_InvokesEffectOnFinalImage()
  {
    var effect = new RecordingEffect();
    var options = new SixLaborsCaptchaOptions { FontFamilies = [AvailableFontFamily], CustomEffects = [effect] };

    using var image = Image.Load<Rgba32>(new SixLaborsCaptchaModule(options).Generate("FX42"));

    Assert.Equal("FX42", effect.Text);
    Assert.Equal((options.Width, options.Height), effect.Size);
    Assert.Equal(new Rgba32(255, 0, 0, 255), image[0, 0]);
  }

  [Theory]
  [InlineData(0, 1)]
  [InlineData(14, 4)]
  public void Generate_WithCharacterSpacing_SeparatesOverlappingCharacters(float spacing, int expectedGlyphColumns)
  {
    var options = new SixLaborsCaptchaOptions
    {
      FontFamilies = [AvailableFontFamily],
      TextColor = [Color.Black],
      DrawLines = 0,
      NoiseRate = 0,
      MaxRotationDegrees = 0,
      CharacterOverlap = 0.3f,
      CharacterSpacing = spacing,
      Seed = 1,
    };

    using var image = Image.Load<Rgba32>(new SixLaborsCaptchaModule(options).Generate("HHHH"));

    // Count groups of adjacent columns containing ink: one group per character when they don't touch.
    var inked = Enumerable.Range(0, image.Width).Select(x => Enumerable.Range(0, image.Height).Any(y => image[x, y].R < 160)).ToArray();
    var groups = inked.Where((ink, x) => ink && (x == 0 || !inked[x - 1])).Count();
    Assert.Equal(expectedGlyphColumns, groups);
  }

  [Fact]
  public void Generate_WithAnimationFrames_ReturnsGifWhoseFramesAreUniformNoise()
  {
    var options = new SixLaborsCaptchaOptions
    {
      FontFamilies = [AvailableFontFamily],
      TextColor = [Color.Black],
      BackgroundColor = [Color.White],
      AnimationFrames = 12,
      Seed = 5,
    };

    using var gif = Image.Load<Rgba32>(new SixLaborsCaptchaModule(options).Generate("MOTION"));

    Assert.Equal(GifFormat.Instance, gif.Metadata.DecodedImageFormat);
    Assert.Equal(12, gif.Frames.Count);
    Assert.Equal((options.Width, options.Height), (gif.Width, gif.Height));

    // No frame contains solid glyphs: every row is ~50% dark dots, inside and outside the text alike.
    for (var f = 0; f < gif.Frames.Count; f++)
    {
      var frame = gif.Frames[f];
      for (var y = 0; y < gif.Height; y++)
      {
        var dark = Enumerable.Range(0, gif.Width).Count(x => frame[x, y].R < 128);
        Assert.InRange(dark / (double)gif.Width, 0.3, 0.7);
      }
    }
  }

  [Fact]
  public void Generate_WithAnimationFrames_EncodesTextInMotion()
  {
    var options = new SixLaborsCaptchaOptions
    {
      FontFamilies = [AvailableFontFamily],
      TextColor = [Color.Black],
      BackgroundColor = [Color.White],
      AnimationFrames = 12,
      MotionNoiseRefreshRate = 0,
      MotionDotSize = 1,
      MotionSpeed = 1,
      MotionDirection = MotionDirection.Down,
      Seed = 9,
    };

    using var withText = Image.Load<Rgba32>(new SixLaborsCaptchaModule(options).Generate("WWWW"));
    using var empty = Image.Load<Rgba32>(new SixLaborsCaptchaModule(options).Generate(""));

    Assert.True(DownwardMotionShare(withText) > DownwardMotionShare(empty) + 0.05);
  }

  [Theory]
  [InlineData(MotionStyle.StaticBackground, false)]
  [InlineData(MotionStyle.OppositeScroll, true)]
  public void Generate_WithMotionStyle_MovesBackgroundOnlyForOppositeScroll(MotionStyle style, bool backgroundMoves)
  {
    var options = new SixLaborsCaptchaOptions
    {
      FontFamilies = [AvailableFontFamily],
      TextColor = [Color.Black],
      BackgroundColor = [Color.White],
      AnimationFrames = 4,
      MotionStyle = style,
      Seed = 3,
    };

    // No text: every pixel belongs to the background.
    using var gif = Image.Load<Rgba32>(new SixLaborsCaptchaModule(options).Generate(""));
    var changed = Enumerable.Range(0, gif.Width).Any(x => Enumerable.Range(0, gif.Height).Any(y => gif.Frames[0][x, y] != gif.Frames[3][x, y]));

    Assert.Equal(backgroundMoves, changed);
  }

  [Theory]
  [InlineData(MotionDirection.Down, CaptchaDifficulty.Legacy)]
  [InlineData(MotionDirection.Up, CaptchaDifficulty.Legacy)]
  [InlineData(MotionDirection.Left, CaptchaDifficulty.Legacy)]
  [InlineData(MotionDirection.Right, CaptchaDifficulty.Easy)]
  public void Generate_WithMotionDirection_MovesTextThatWayAndLoopsSeamlessly(MotionDirection direction, CaptchaDifficulty distortion)
  {
    var options = new SixLaborsCaptchaOptions { FontFamilies = [AvailableFontFamily], Seed = 4 }.ApplyMotionPreset(distortion);
    options.MotionDirection = direction;
    var (dx, dy) = Step(direction);

    using var gif = Image.Load<Rgba32>(new SixLaborsCaptchaModule(options).Generate("K7MP"));
    var last = gif.Frames.Count - 1;

    var forward = MotionCoherence(gif, 0, 1, dx, dy);
    var backward = MotionCoherence(gif, 0, 1, -dx, -dy);
    Assert.True(forward > backward + 0.03, $"forward {forward:F3} vs backward {backward:F3}");

    // The jump from the last frame back to the first must look like any other step of the animation.
    Assert.InRange(Math.Abs(forward - MotionCoherence(gif, last, 0, dx, dy)), 0, 0.01);
  }

  [Fact]
  public void Generate_WithAnyMotionDirection_VariesDirectionBetweenCaptchas()
  {
    MotionDirection[] candidates = [MotionDirection.Down, MotionDirection.Up, MotionDirection.Left, MotionDirection.Right];
    var seen = new HashSet<MotionDirection>();
    for (var seed = 0; seed < 12; seed++)
    {
      var options = new SixLaborsCaptchaOptions { FontFamilies = [AvailableFontFamily], Seed = seed }.ApplyMotionPreset();
      options.AnimationFrames = 8;
      using var gif = Image.Load<Rgba32>(new SixLaborsCaptchaModule(options).Generate("K7MP"));
      _ = seen.Add(candidates.MaxBy(d => MotionCoherence(gif, 0, 1, Step(d).X, Step(d).Y)));
    }

    Assert.True(seen.Count >= 3, $"only saw {string.Join(", ", seen)}");
  }

  private static (int X, int Y) Step(MotionDirection direction) => direction switch
  {
    MotionDirection.Down => (0, 1),
    MotionDirection.Up => (0, -1),
    MotionDirection.Left => (-1, 0),
    MotionDirection.Right => (1, 0),
    MotionDirection.Vertical or MotionDirection.Horizontal or MotionDirection.Any => throw new ArgumentOutOfRangeException(nameof(direction)),
    _ => throw new ArgumentOutOfRangeException(nameof(direction)),
  };

  // Fraction of pixels whose value in frame "to" equals frame "from" shifted by (dx, dy).
  private static double MotionCoherence(Image<Rgba32> gif, int from, int to, int dx, int dy)
  {
    var same = 0;
    for (var y = 0; y < gif.Height; y++)
    {
      for (var x = 0; x < gif.Width; x++)
      {
        var shiftedX = (x + dx + gif.Width) % gif.Width;
        var shiftedY = (y + dy + gif.Height) % gif.Height;
        if ((gif.Frames[from][x, y].R < 128) == (gif.Frames[to][shiftedX, shiftedY].R < 128))
          same++;
      }
    }

    return same / (double)(gif.Width * gif.Height);
  }

  // Fraction of pixels whose value moves down one row between consecutive frames (the text's motion direction).
  private static double DownwardMotionShare(Image<Rgba32> gif)
  {
    var moving = 0;
    var total = 0;
    for (var f = 0; f + 1 < gif.Frames.Count; f++)
    {
      for (var y = 0; y + 1 < gif.Height; y++)
      {
        for (var x = 0; x < gif.Width; x++)
        {
          total++;
          if ((gif.Frames[f][x, y].R < 128) == (gif.Frames[f + 1][x, y + 1].R < 128))
            moving++;
        }
      }
    }

    return moving / (double)total;
  }

  private sealed class RecordingEffect : ICaptchaEffect
  {
    public string Text { get; private set; }
    public (int Width, int Height) Size { get; private set; }

    public void Apply(Image<Rgba32> image, CaptchaEffectContext context)
    {
      Text = context.Text;
      Size = (image.Width, image.Height);
      image[0, 0] = new Rgba32(255, 0, 0, 255);
    }
  }
}
