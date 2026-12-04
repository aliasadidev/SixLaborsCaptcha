using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLaborsCaptcha.Core;
using Xunit;

namespace SixLaborsCaptcha.Mvc.Core.Tests;

public class SixLaborsCaptchaBuilderExtensionsTests
{
  private static string GetAvailableFontFamily()
    => SystemFonts.Collection.Families.First().Name;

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
      options.FontFamilies = [GetAvailableFontFamily()];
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
      options.FontFamilies = [GetAvailableFontFamily()];
      options.Width = 200;
      options.Height = 60;
    });
    services.AddSixLabCaptcha(options =>
    {
      options.FontFamilies = [GetAvailableFontFamily()];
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
