using System;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using Xunit;

namespace SixLaborsCaptcha.Core.Tests;

public class SixLaborsCaptchaModuleTests
{
  private static readonly string[] PreferredFontFamilies =
  [
    "DejaVu Sans",
    "Liberation Sans",
    "Noto Sans",
    "Arial",
    "Verdana",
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

    Assert.Throws<FontFamilyNotFoundException>(() => module.Generate("TEST"));
  }
}
