using SixLabors.Fonts;
using SixLabors.ImageSharp.Formats.Png;
using Xunit;

namespace SixLaborsCaptcha.Core.Tests;

public class SixLaborsCaptchaOptionsTests
{
  [Fact]
  public void DefaultOptions_HaveExpectedValues()
  {
    var options = new SixLaborsCaptchaOptions();

    Assert.Equal((ushort)180, options.Width);
    Assert.Equal((ushort)50, options.Height);
    Assert.Equal((byte)29, options.FontSize);
    Assert.Equal(FontStyle.Regular, options.FontStyle);
    Assert.Equal(EncoderTypes.Png, options.EncoderType);
    Assert.IsType<PngEncoder>(options.Encoder);
    Assert.Equal((byte)5, options.DrawLines);
    Assert.Equal((ushort)800, options.NoiseRate);
    Assert.Equal((byte)5, options.MaxRotationDegrees);
    Assert.Equal(0.7f, options.MinLineThickness);
    Assert.Equal(2.0f, options.MaxLineThickness);
    Assert.NotEmpty(options.FontFamilies);
    Assert.NotEmpty(options.TextColor);
    Assert.NotEmpty(options.DrawLinesColor);
    Assert.NotEmpty(options.NoiseRateColor);
    Assert.NotEmpty(options.BackgroundColor);
  }
}

