using System;
using System.Linq;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using Xunit;

namespace SixLaborsCaptcha.Core.Tests;

public class ExtensionsTests
{
  [Fact]
  public void GetEncoder_WithPng_ReturnsPngEncoder()
  {
    var encoder = Extensions.GetEncoder(EncoderTypes.Png);
    Assert.IsType<PngEncoder>(encoder);
  }

  [Fact]
  public void GetEncoder_WithJpeg_ReturnsJpegEncoder()
  {
    var encoder = Extensions.GetEncoder(EncoderTypes.Jpeg);
    Assert.IsType<JpegEncoder>(encoder);
  }

  [Fact]
  public void GetEncoder_WithInvalidEncoderType_ThrowsArgumentException()
  {
    var invalidType = (EncoderTypes)255;
    Assert.Throws<ArgumentException>(() => Extensions.GetEncoder(invalidType));
  }

  [Theory]
  [InlineData(0)]
  [InlineData(1)]
  [InlineData(6)]
  [InlineData(12)]
  public void GetUniqueKey_ReturnsStringWithExpectedLength(int size)
  {
    var key = Extensions.GetUniqueKey(size);
    Assert.Equal(size, key.Length);
  }

  [Fact]
  public void GetUniqueKey_WithCustomChars_UsesOnlyProvidedCharacters()
  {
    var allowedChars = new[] { 'A', 'B', '1', '2' };
    var key = Extensions.GetUniqueKey(32, allowedChars);

    Assert.Equal(32, key.Length);
    Assert.All(key, c => Assert.Contains(c, allowedChars));
  }

  [Fact]
  public void GenerateNextFloat_ReturnsValueWithinRequestedRange()
  {
    var min = 0.5;
    var max = 2.0;

    foreach (var _ in Enumerable.Range(0, 50))
    {
      var value = Extensions.GenerateNextFloat(min, max);
      Assert.InRange(value, (float)min, (float)max);
    }
  }
}

