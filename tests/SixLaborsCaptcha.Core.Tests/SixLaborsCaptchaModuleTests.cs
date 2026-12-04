using System.Linq;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using Xunit;

namespace SixLaborsCaptcha.Core.Tests;

public class SixLaborsCaptchaModuleTests
{
  private static string GetAvailableFontFamily()
    => SystemFonts.Collection.Families.First().Name;

  [Fact]
  public void Generate_WithPngEncoder_ReturnsValidPngWithConfiguredDimensions()
  {
    var options = new SixLaborsCaptchaOptions
    {
      FontFamilies = [GetAvailableFontFamily()],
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
      FontFamilies = [GetAvailableFontFamily()],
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
      FontFamilies = [GetAvailableFontFamily()],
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
