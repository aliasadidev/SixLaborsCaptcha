using System;
using Microsoft.Extensions.DependencyInjection;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLaborsCaptcha.Core;
using Xunit;

namespace SixLaborsCaptcha.Mvc.Core.Tests;

public class SixLaborsCaptchaBuilderExtensionsTests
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
  public void AddSixLabCaptcha_RegistersModuleAsSingleton()
  {
    var services = new ServiceCollection();
    services.AddSixLabCaptcha();

    using var provider = services.BuildServiceProvider();
    var first = provider.GetRequiredService<ISixLaborsCaptchaModule>();
    var second = provider.GetRequiredService<ISixLaborsCaptchaModule>();

    Assert.IsType<SixLaborsCaptchaModule>(first);
    Assert.Same(first, second);
  }

  [Fact]
  public void AddSixLabCaptcha_WithSetupAction_AppliesConfiguredOptions()
  {
    var services = new ServiceCollection();
    services.AddSixLabCaptcha(options =>
    {
      options.FontFamilies = [AvailableFontFamily];
      options.Width = 240;
      options.Height = 64;
      options.EncoderType = EncoderTypes.Jpeg;
      options.DrawLines = 2;
      options.NoiseRate = 50;
    });

    using var provider = services.BuildServiceProvider();
    var module = provider.GetRequiredService<ISixLaborsCaptchaModule>();

    var bytes = module.Generate("MVC10");
    var info = Image.Identify(bytes);

    Assert.Equal(JpegFormat.Instance, info.Metadata.DecodedImageFormat);
    Assert.Equal(240, info.Width);
    Assert.Equal(64, info.Height);
  }

  [Fact]
  public void AddSixLabCaptcha_CalledTwice_PreservesFirstRegistration()
  {
    var services = new ServiceCollection();
    services.AddSixLabCaptcha(options =>
    {
      options.FontFamilies = [AvailableFontFamily];
      options.Width = 200;
      options.Height = 60;
    });
    services.AddSixLabCaptcha(options =>
    {
      options.FontFamilies = [AvailableFontFamily];
      options.Width = 300;
      options.Height = 90;
    });

    using var provider = services.BuildServiceProvider();
    var module = provider.GetRequiredService<ISixLaborsCaptchaModule>();

    var bytes = module.Generate("FIRST");
    var info = Image.Identify(bytes);

    Assert.Equal(200, info.Width);
    Assert.Equal(60, info.Height);
  }
}
