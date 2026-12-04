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
    _ = Assert.IsType<PngEncoder>(options.Encoder);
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

  [Fact]
  public void ApplyPreset_Legacy_ResetsAntiAiSettingsButKeepsAppearance()
  {
    var defaults = new SixLaborsCaptchaOptions();
    var options = new SixLaborsCaptchaOptions { FontFamilies = ["Custom"], Width = 300 }.ApplyPreset(CaptchaDifficulty.Hard);

    _ = options.ApplyPreset(CaptchaDifficulty.Legacy);

    Assert.Equal(["Custom"], options.FontFamilies);
    Assert.Equal((ushort)300, options.Width);
    Assert.Equal(defaults.DrawLines, options.DrawLines);
    Assert.Equal(defaults.NoiseRate, options.NoiseRate);
    Assert.False(options.RandomFontPerCharacter);
    Assert.Equal(0, options.MaxCharacterRotationDegrees);
    Assert.Equal(0, options.CharacterOverlap);
    Assert.Equal(0, options.WarpAmplitude);
    Assert.Equal(0, options.InterferenceCurves);
    Assert.Equal(0, options.DecoyCharacters);
    Assert.Equal(0, options.GaussianNoiseSigma);
    Assert.Equal(0, options.HollowCharacterProbability);
    Assert.Equal(0, options.OcclusionShapes);
  }

  [Fact]
  public void ApplyPreset_AllowsOverridingIndividualSettings()
  {
    var options = new SixLaborsCaptchaOptions().ApplyPreset(CaptchaDifficulty.Hard);
    options.DecoyCharacters = 0;

    Assert.Equal(0, options.DecoyCharacters);
    Assert.True(options.InterferenceCurves > 0);
  }

  [Fact]
  public void ApplyPreset_WithUnknownDifficulty_Throws()
    => Assert.Throws<ArgumentOutOfRangeException>(() => new SixLaborsCaptchaOptions().ApplyPreset((CaptchaDifficulty)99));
}

