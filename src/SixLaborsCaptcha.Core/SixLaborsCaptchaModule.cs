namespace SixLaborsCaptcha.Core;

/// <summary>
/// Default <see cref="ISixLaborsCaptchaModule"/> built on SixLabors.ImageSharp. Thread-safe: register it as a singleton.
/// </summary>
/// <param name="options">Rendering settings. They are read on every call, so don't mutate them while generating.</param>
public class SixLaborsCaptchaModule(SixLaborsCaptchaOptions options) : ISixLaborsCaptchaModule
{
  private const float TextLayerOpacity = 0.80f;

  private static readonly DrawingOptions EraseOptions = new()
  {
    GraphicsOptions = new GraphicsOptions { AlphaCompositionMode = PixelAlphaCompositionMode.DestOut },
  };

  private readonly SixLaborsCaptchaOptions _options = options;

  /// <inheritdoc/>
  /// <exception cref="ArgumentNullException"><paramref name="stringText"/> is null.</exception>
  /// <exception cref="FontFamilyNotFoundException">A font in <see cref="SixLaborsCaptchaOptions.FontFamilies"/> isn't installed.</exception>
  public byte[] Generate(string stringText)
  {
    ArgumentNullException.ThrowIfNull(stringText);

    // One RNG per call: generation is thread-safe and reproducible when a seed is configured.
    var random = _options.Seed is { } seed ? new Random(seed) : new Random();

    var glyphs = LayoutGlyphs(stringText, random, out var canvasWidth, out var canvasHeight, out var textBand);

    if (_options.AnimationFrames > 0)
      return GenerateMotion(glyphs, canvasWidth, canvasHeight, textBand, random);

    using var img = new Image<Rgba32>(canvasWidth, canvasHeight);
    DrawBackground(img, random);
    DrawDecoys(img, random);
    DrawLegacyLines(img, random);

    using (var textLayer = new Image<Rgba32>(canvasWidth, canvasHeight))
    {
      DrawGlyphs(textLayer, glyphs);
      DrawInterferenceCurves(textLayer, random, textBand);
      DrawOcclusion(textLayer, random, textBand);
      img.Mutate(ctx => ctx.DrawImage(textLayer, TextLayerOpacity));
    }

    DrawLegacyNoise(img, random);

    img.Mutate(x => x.Resize(_options.Width, _options.Height));

    ApplyWarp(img, random);
    ApplyPixelNoise(img, random);

    if (_options.CustomEffects is { Count: > 0 } effects)
    {
      var context = new CaptchaEffectContext(stringText, _options, random);
      foreach (var effect in effects)
        effect.Apply(img, context);
    }

    using var ms = new MemoryStream();
    img.Save(ms, _options.Encoder);
    return ms.ToArray();
  }

  private sealed record GlyphShape(IPathCollection Paths, Color Color, bool Hollow);

  private byte[] GenerateMotion(List<GlyphShape> glyphs, int canvasWidth, int canvasHeight, RectangleF textBand, Random random)
  {
    var width = (int)_options.Width;
    var height = (int)_options.Height;

    // Binary text mask at the final size. Glyphs are always filled: outlines and small occlusion holes are
    // anti-OCR tricks for static images and only make motion-defined text harder for humans.
    var mask = new bool[width * height];
    using (var textLayer = new Image<Rgba32>(canvasWidth, canvasHeight))
    {
      DrawGlyphs(textLayer, [.. glyphs.Select(g => g with { Hollow = false })]);
      DrawInterferenceCurves(textLayer, random, textBand);
      textLayer.Mutate(x => x.Resize(width, height));
      ApplyWarp(textLayer, random);
      textLayer.ProcessPixelRows(accessor =>
      {
        for (var y = 0; y < accessor.Height; y++)
        {
          var row = accessor.GetRowSpan(y);
          for (var x = 0; x < row.Length; x++)
            mask[(y * width) + x] = row[x].A >= 128;
        }
      });
    }

    // Two independent dot textures (in cells of dotSize x dotSize pixels) with identical density,
    // so a single frame is uniform noise everywhere. Only the characters' texture moves unless OppositeScroll is chosen.
    var dotSize = Math.Max(1, (int)_options.MotionDotSize);
    var speed = Math.Max(1, (int)_options.MotionSpeed);
    var (directionX, directionY) = PickDirection(random);

    // Along the motion axis both textures repeat every AnimationFrames * MotionSpeed pixels, so the animation loops
    // seamlessly. Both textures share the same period, so the repetition doesn't distinguish text from background.
    // Very short animations would repeat visibly, so they use the full image size instead (with a small jump on loop).
    const int minimumSeamlessPeriod = 64;
    var fullWidth = (width + dotSize - 1) / dotSize * dotSize;
    var fullHeight = (height + dotSize - 1) / dotSize * dotSize;
    var travel = _options.AnimationFrames * speed;
    var seamless = travel >= minimumSeamlessPeriod && travel % dotSize == 0;
    var textureWidth = directionX != 0 && seamless ? travel : fullWidth;
    var textureHeight = directionY != 0 && seamless ? travel : fullHeight;
    var cellsX = textureWidth / dotSize;
    var cellsY = textureHeight / dotSize;
    var density = Math.Clamp(_options.MotionNoiseDensity, 0.1f, 0.9f);
    var foreground = new bool[cellsX * cellsY];
    var background = new bool[cellsX * cellsY];
    for (var i = 0; i < foreground.Length; i++)
    {
      foreground[i] = random.NextDouble() < density;
      background[i] = random.NextDouble() < density;
    }

    var dark = Pick(random, _options.TextColor).ToPixel<Rgba32>();
    var light = Pick(random, _options.BackgroundColor).ToPixel<Rgba32>();
    var refreshRate = Math.Clamp(_options.MotionNoiseRefreshRate, 0f, 0.9f);
    var backgroundMoves = _options.MotionStyle == MotionStyle.OppositeScroll;
    var frameDelay = Math.Max(2, _options.AnimationFrameDelayMilliseconds / 10);

    using var gif = new Image<Rgba32>(width, height);
    gif.Metadata.GetGifMetadata().RepeatCount = 0;
    for (var f = 0; f < _options.AnimationFrames; f++)
    {
      var frame = f == 0 ? gif.Frames.RootFrame : gif.Frames.CreateFrame();
      frame.Metadata.GetGifMetadata().FrameDelay = frameDelay;
      var shiftX = f * speed * directionX;
      var shiftY = f * speed * directionY;
      if (f > 0 && refreshRate > 0)
      {
        for (var i = 0; i < foreground.Length; i++)
        {
          if (random.NextDouble() < refreshRate)
            foreground[i] = random.NextDouble() < density;
          if (backgroundMoves && random.NextDouble() < refreshRate)
            background[i] = random.NextDouble() < density;
        }
      }

      frame.ProcessPixelRows(accessor =>
      {
        for (var y = 0; y < height; y++)
        {
          var row = accessor.GetRowSpan(y);
          var foregroundRow = Mod(y - shiftY, textureHeight) / dotSize * cellsX;
          var backgroundRow = Mod(backgroundMoves ? y + shiftY : y, textureHeight) / dotSize * cellsX;
          for (var x = 0; x < width; x++)
          {
            var on = mask[(y * width) + x]
              ? foreground[foregroundRow + (Mod(x - shiftX, textureWidth) / dotSize)]
              : background[backgroundRow + (Mod(backgroundMoves ? x + shiftX : x, textureWidth) / dotSize)];
            row[x] = on ? dark : light;
          }
        }
      });
    }

    using var ms = new MemoryStream();
    gif.Save(ms, new GifEncoder { ColorTableMode = GifColorTableMode.Global });
    return ms.ToArray();
  }

  private static readonly (MotionDirection Direction, int X, int Y)[] Directions =
  [
    (MotionDirection.Down, 0, 1),
    (MotionDirection.Up, 0, -1),
    (MotionDirection.Left, -1, 0),
    (MotionDirection.Right, 1, 0),
  ];

  private (int X, int Y) PickDirection(Random random)
  {
    var allowed = Directions.Where(d => _options.MotionDirection.HasFlag(d.Direction)).ToArray();
    var (_, x, y) = allowed.Length == 0 ? Directions[0] : Pick(random, allowed);
    return (x, y);
  }

  private static int Mod(int value, int modulus) => ((value % modulus) + modulus) % modulus;

  private List<GlyphShape> LayoutGlyphs(string text, Random random, out int canvasWidth, out int canvasHeight, out RectangleF textBand)
  {
    var startWith = random.Next(5, 10);
    var baseFont = CreateFont(Pick(random, _options.FontFamilies));
    var overlap = Math.Clamp(_options.CharacterOverlap, 0f, 0.6f);
    var hollowProbability = Math.Clamp(_options.HollowCharacterProbability, 0f, 1f);

    var glyphs = new List<GlyphShape>(text.Length);
    float position = 0;

    foreach (var c in text)
    {
      var font = _options.RandomFontPerCharacter ? CreateFont(Pick(random, _options.FontFamilies)) : baseFont;
      var character = c.ToString();
      var location = new PointF(startWith + position, 0);
      var color = JitterColor(Pick(random, _options.TextColor), random);
      var paths = TextBuilder.GenerateGlyphs(character, new TextOptions(font) { Origin = location });

      var scale = NextFloat(random, _options.MinCharacterScale, _options.MaxCharacterScale);
      var transform = BuildCharacterTransform(paths.Bounds, scale, random);
      if (!transform.IsIdentity)
        paths = paths.Transform(transform);

      var hollow = hollowProbability > 0 && random.NextDouble() < hollowProbability;
      glyphs.Add(new GlyphShape(paths, color, hollow));

      position += (TextMeasurer.MeasureSize(character, new TextOptions(font)).Width * scale * (1 - overlap)) + _options.CharacterSpacing;
    }

    // Whole-text rotation is applied to the vector paths (not the raster) so it never clips glyphs.
    TransformAll(glyphs, GetRotation(random));

    float minTop = float.MaxValue, maxBottom = float.MinValue, maxRight = 0;
    foreach (var bounds in glyphs.Select(g => g.Paths.Bounds).Where(b => b.Width > 0 || b.Height > 0))
    {
      minTop = Math.Min(minTop, bounds.Top);
      maxBottom = Math.Max(maxBottom, bounds.Bottom);
      maxRight = Math.Max(maxRight, bounds.Right);
    }

    if (minTop > maxBottom)
    {
      minTop = 0;
      maxBottom = 0;
    }

    // Place the glyph band at a random vertical position inside the canvas (growing it when glyphs don't fit).
    const int margin = 2;
    var bandHeight = maxBottom - minTop;
    canvasHeight = Math.Max(_options.Height, (int)Math.Ceiling(bandHeight) + (2 * margin));
    var slack = canvasHeight - bandHeight - (2 * margin);
    var top = margin + (slack * NextFloat(random, 0.25f, 0.75f));
    TransformAll(glyphs, Matrix3x2.CreateTranslation(0, top - minTop));

    canvasWidth = Math.Max((int)position + 10 + 5, (int)Math.Ceiling(maxRight) + 5);
    textBand = new RectangleF(0, top, canvasWidth, bandHeight);
    return glyphs;
  }

  private static void TransformAll(List<GlyphShape> glyphs, Matrix3x2 matrix)
  {
    if (matrix.IsIdentity)
      return;

    for (var i = 0; i < glyphs.Count; i++)
      glyphs[i] = glyphs[i] with { Paths = glyphs[i].Paths.Transform(matrix) };
  }

  private Matrix3x2 BuildCharacterTransform(RectangleF bounds, float scale, Random random)
  {
    var rotation = SymmetricFloat(random, _options.MaxCharacterRotationDegrees);
    var skew = SymmetricFloat(random, _options.MaxCharacterSkewDegrees);
    var jitter = SymmetricFloat(random, _options.MaxBaselineJitter);

    if (rotation == 0 && skew == 0 && jitter == 0 && scale == 1f)
      return Matrix3x2.Identity;

    var center = new Vector2(bounds.Left + (bounds.Width / 2), bounds.Top + (bounds.Height / 2));
    return Matrix3x2.CreateTranslation(-center) *
           Matrix3x2.CreateScale(scale) *
           Matrix3x2.CreateSkew(DegreesToRadians(skew), 0) *
           Matrix3x2.CreateRotation(DegreesToRadians(rotation)) *
           Matrix3x2.CreateTranslation(center + new Vector2(0, jitter));
  }

  private void DrawBackground(Image<Rgba32> img, Random random)
  {
    var background = Pick(random, _options.BackgroundColor);
    img.Mutate(ctx =>
    {
      _ = ctx.BackgroundColor(background);

      if (_options.BackgroundGradient && _options.BackgroundGradientColors is { Length: > 0 } gradientColors)
      {
        var angle = random.NextDouble() * Math.PI * 2;
        var center = new PointF(img.Width / 2f, img.Height / 2f);
        var radius = Math.Max(img.Width, img.Height) / 2f;
        var direction = new PointF((float)Math.Cos(angle) * radius, (float)Math.Sin(angle) * radius);
        var brush = new LinearGradientBrush(
          center - direction,
          center + direction,
          GradientRepetitionMode.None,
          new ColorStop(0, Pick(random, gradientColors)),
          new ColorStop(1, Pick(random, gradientColors)));
        _ = ctx.Fill(brush);
      }

      var intensity = Math.Clamp(_options.BackgroundTextureIntensity, 0f, 1f);
      if (intensity <= 0)
        return;

      var palette = _options.TextColor.Concat(_options.DrawLinesColor).ToArray();
      var blotches = (int)(img.Width * img.Height / 150f * intensity);
      for (var i = 0; i < blotches; i++)
      {
        var color = Pick(random, palette).WithAlpha(NextFloat(random, 0.05f, 0.3f) * intensity);
        var ellipse = new EllipsePolygon(
          random.Next(0, img.Width),
          random.Next(0, img.Height),
          NextFloat(random, 2, 12),
          NextFloat(random, 2, 8));
        _ = ctx.Fill(color, ellipse.Transform(Matrix3x2.CreateRotation((float)(random.NextDouble() * Math.PI), ellipse.Bounds.Location + (ellipse.Bounds.Size / 2))));
      }

      var strokes = (int)(img.Width / 6f * intensity);
      for (var i = 0; i < strokes; i++)
      {
        var start = new PointF(random.Next(0, img.Width), random.Next(0, img.Height));
        var end = start + new PointF(NextFloat(random, -25, 25), NextFloat(random, -15, 15));
        var color = Pick(random, palette).WithAlpha(NextFloat(random, 0.15f, 0.5f) * intensity);
        _ = ctx.DrawLine(color, NextFloat(random, 0.5f, 1.5f), start, end);
      }
    });
  }

  private void DrawDecoys(Image<Rgba32> img, Random random)
  {
    if (_options.DecoyCharacters == 0)
      return;

    var alphabet = _options.DecoyAlphabet is { Length: > 0 } custom ? custom : CaptchaAlphabets.Default;
    var opacity = Math.Clamp(_options.DecoyOpacity, 0f, 1f);
    img.Mutate(ctx =>
    {
      for (var i = 0; i < _options.DecoyCharacters; i++)
      {
        var font = CreateFont(Pick(random, _options.FontFamilies), _options.FontSize * NextFloat(random, 0.5f, 1.1f));
        var origin = new PointF(random.Next(-5, img.Width - 5), random.Next(-5, Math.Max(img.Height - 15, -4)));
        var paths = TextBuilder.GenerateGlyphs(Pick(random, alphabet).ToString(), new TextOptions(font) { Origin = origin });
        var center = paths.Bounds.Location + (paths.Bounds.Size / 2);
        paths = paths.Transform(Matrix3x2.CreateRotation(DegreesToRadians(SymmetricFloat(random, 45)), center));
        _ = ctx.Fill(Pick(random, _options.TextColor).WithAlpha(opacity), paths);
      }
    });
  }

  private void DrawLegacyLines(Image<Rgba32> img, Random random)
  {
    if (_options.DrawLines == 0)
      return;

    img.Mutate(ctx =>
    {
      for (var i = 0; i < _options.DrawLines; i++)
      {
        var x0 = random.Next(0, random.Next(0, 30));
        var y0 = random.Next(10, img.Height);
        var x1 = random.Next(img.Width - random.Next(0, (int)(img.Width * 0.25)), img.Width);
        var y1 = random.Next(0, img.Height);
        _ = ctx.DrawLine(
          Pick(random, _options.DrawLinesColor),
          NextFloat(random, _options.MinLineThickness, _options.MaxLineThickness),
          new PointF(x0, y0),
          new PointF(x1, y1));
      }
    });
  }

  private void DrawGlyphs(Image<Rgba32> layer, List<GlyphShape> glyphs)
    => layer.Mutate(ctx =>
    {
      foreach (var glyph in glyphs)
      {
        if (glyph.Hollow)
          _ = ctx.Draw(glyph.Color, Math.Max(0.5f, _options.HollowOutlineThickness), glyph.Paths);
        else
          _ = ctx.Fill(glyph.Color, glyph.Paths);
      }
    });

  private void DrawInterferenceCurves(Image<Rgba32> layer, Random random, RectangleF band)
  {
    if (_options.InterferenceCurves == 0)
      return;

    var palette = _options.InterferenceCurvesUseTextColor ? _options.TextColor : _options.DrawLinesColor;
    var top = band.Top + (band.Height * 0.15f);
    var bottom = band.Bottom - (band.Height * 0.15f);
    layer.Mutate(ctx =>
    {
      for (var i = 0; i < _options.InterferenceCurves; i++)
      {
        var path = new PathBuilder()
          .AddCubicBezier(
            new PointF(NextFloat(random, 0, layer.Width * 0.1f), NextFloat(random, top, bottom)),
            new PointF(NextFloat(random, layer.Width * 0.2f, layer.Width * 0.45f), NextFloat(random, band.Top - 10, band.Bottom + 10)),
            new PointF(NextFloat(random, layer.Width * 0.55f, layer.Width * 0.8f), NextFloat(random, band.Top - 10, band.Bottom + 10)),
            new PointF(NextFloat(random, layer.Width * 0.9f, layer.Width), NextFloat(random, top, bottom)))
          .Build();
        var thickness = NextFloat(random, _options.InterferenceCurveMinThickness, _options.InterferenceCurveMaxThickness);
        _ = ctx.Draw(Pick(random, palette), thickness, path);
      }
    });
  }

  private void DrawOcclusion(Image<Rgba32> layer, Random random, RectangleF band)
  {
    if (_options.OcclusionShapes == 0)
      return;

    // Erase parts of the glyphs so whatever is behind them (gradient, texture, lines) shows through.
    layer.Mutate(ctx =>
    {
      for (var i = 0; i < _options.OcclusionShapes; i++)
      {
        var center = new PointF(NextFloat(random, 0, layer.Width), NextFloat(random, band.Top, band.Bottom));
        if (random.Next(2) == 0)
        {
          var length = _options.FontSize * NextFloat(random, 0.4f, 0.9f);
          var angle = random.NextDouble() * Math.PI;
          var delta = new PointF((float)Math.Cos(angle) * length / 2, (float)Math.Sin(angle) * length / 2);
          _ = ctx.DrawLine(EraseOptions, Color.Black, NextFloat(random, 1.5f, 3f), center - delta, center + delta);
        }
        else
        {
          _ = ctx.Fill(EraseOptions, Color.Black, new EllipsePolygon(center, NextFloat(random, 1.5f, 3.5f)));
        }
      }
    });
  }

  private void DrawLegacyNoise(Image<Rgba32> img, Random random)
  {
    if (_options.NoiseRate == 0)
      return;

    img.Mutate(ctx =>
    {
      for (var i = 0; i < _options.NoiseRate; i++)
      {
        var point = new PointF(random.Next(0, img.Width), random.Next(0, img.Height));
        _ = ctx.DrawLine(Pick(random, _options.NoiseRateColor), NextFloat(random, 0.5f, 1.5f), point, point);
      }
    });
  }

  private void ApplyWarp(Image<Rgba32> img, Random random)
  {
    var amplitude = Math.Max(0, _options.WarpAmplitude);
    var rippleAmplitude = Math.Max(0, _options.RippleAmplitude);
    if (amplitude == 0 && rippleAmplitude == 0)
      return;

    var width = img.Width;
    var height = img.Height;
    var source = new Rgba32[width * height];
    img.CopyPixelDataTo(source);

    var waveLength = Math.Max(4f, _options.WarpWavelength * NextFloat(random, 0.75f, 1.25f));
    var rippleLength = Math.Max(4f, height * NextFloat(random, 0.6f, 1.2f));
    var phase = random.NextDouble() * Math.PI * 2;
    var ripplePhase = random.NextDouble() * Math.PI * 2;

    img.ProcessPixelRows(accessor =>
    {
      for (var y = 0; y < accessor.Height; y++)
      {
        var row = accessor.GetRowSpan(y);
        var dx = rippleAmplitude * Math.Sin((2 * Math.PI * y / rippleLength) + ripplePhase);
        for (var x = 0; x < row.Length; x++)
        {
          var dy = amplitude * Math.Sin((2 * Math.PI * x / waveLength) + phase);
          row[x] = SampleBilinear(source, width, height, x + dx, y + dy);
        }
      }
    });
  }

  private void ApplyPixelNoise(Image<Rgba32> img, Random random)
  {
    var sigma = Math.Clamp(_options.GaussianNoiseSigma, 0f, 255f);
    var saltPepperRate = Math.Clamp(_options.SaltPepperRate, 0f, 1f);
    if (sigma == 0 && saltPepperRate == 0)
      return;

    img.ProcessPixelRows(accessor =>
    {
      if (sigma > 0)
      {
        for (var y = 0; y < accessor.Height; y++)
        {
          var row = accessor.GetRowSpan(y);
          for (var x = 0; x < row.Length; x++)
          {
            ref var pixel = ref row[x];
            pixel.R = ClampByte(pixel.R + (NextGaussian(random) * sigma));
            pixel.G = ClampByte(pixel.G + (NextGaussian(random) * sigma));
            pixel.B = ClampByte(pixel.B + (NextGaussian(random) * sigma));
          }
        }
      }

      var count = (int)(accessor.Width * accessor.Height * saltPepperRate);
      for (var i = 0; i < count; i++)
      {
        var row = accessor.GetRowSpan(random.Next(accessor.Height));
        var value = random.Next(2) == 0 ? byte.MinValue : byte.MaxValue;
        row[random.Next(row.Length)] = new Rgba32(value, value, value, byte.MaxValue);
      }
    });
  }

  private Color JitterColor(Color color, Random random)
  {
    var jitter = Math.Clamp(_options.ColorJitter, 0f, 1f);
    if (jitter == 0)
      return color;

    var pixel = color.ToPixel<Rgba32>();
    var range = jitter * 255;
    return Color.FromPixel(new Rgba32(
      ClampByte(pixel.R + SymmetricFloat(random, range)),
      ClampByte(pixel.G + SymmetricFloat(random, range)),
      ClampByte(pixel.B + SymmetricFloat(random, range)),
      pixel.A));
  }

  private Matrix3x2 GetRotation(Random random)
  {
    var pivot = new Vector2(random.Next(10, _options.Width), random.Next(10, _options.Height));
    var rotationDegrees = random.Next(0, _options.MaxRotationDegrees);
    return rotationDegrees == 0 ? Matrix3x2.Identity : Matrix3x2.CreateRotation(DegreesToRadians(rotationDegrees), pivot);
  }

  private Font CreateFont(string family) => CreateFont(family, _options.FontSize);

  private Font CreateFont(string family, float size) => SystemFonts.CreateFont(family, size, _options.FontStyle);

  private static Rgba32 SampleBilinear(Rgba32[] source, int width, int height, double x, double y)
  {
    x = Math.Clamp(x, 0, width - 1);
    y = Math.Clamp(y, 0, height - 1);
    var x0 = (int)x;
    var y0 = (int)y;
    var x1 = Math.Min(x0 + 1, width - 1);
    var y1 = Math.Min(y0 + 1, height - 1);
    var fx = (float)(x - x0);
    var fy = (float)(y - y0);

    var top = Vector4.Lerp(source[(y0 * width) + x0].ToVector4(), source[(y0 * width) + x1].ToVector4(), fx);
    var bottom = Vector4.Lerp(source[(y1 * width) + x0].ToVector4(), source[(y1 * width) + x1].ToVector4(), fx);
    var result = new Rgba32();
    result.FromVector4(Vector4.Lerp(top, bottom, fy));
    return result;
  }

  private static T Pick<T>(Random random, IReadOnlyList<T> items) => items[random.Next(0, items.Count)];

  private static float NextFloat(Random random, float min, float max)
  {
    if (max < min)
      (min, max) = (max, min);
    return min + ((float)random.NextDouble() * (max - min));
  }

  private static float SymmetricFloat(Random random, float maxMagnitude)
    => maxMagnitude <= 0 ? 0 : NextFloat(random, -maxMagnitude, maxMagnitude);

  // Box-Muller transform.
  private static float NextGaussian(Random random)
  {
    var u1 = 1.0 - random.NextDouble();
    var u2 = random.NextDouble();
    return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2));
  }

  private static byte ClampByte(float value) => (byte)Math.Clamp(MathF.Round(value), 0, 255);

  private static float DegreesToRadians(float degrees) => degrees * MathF.PI / 180f;
}
