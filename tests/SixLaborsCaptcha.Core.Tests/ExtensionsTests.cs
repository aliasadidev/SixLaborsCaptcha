namespace SixLaborsCaptcha.Core.Tests;

public class ExtensionsTests
{
  [Fact]
  public void GetEncoder_WithPng_ReturnsPngEncoder()
  {
    var encoder = Extensions.GetEncoder(EncoderTypes.Png);
    _ = Assert.IsType<PngEncoder>(encoder);
  }

  [Fact]
  public void GetEncoder_WithJpeg_ReturnsJpegEncoder()
  {
    var encoder = Extensions.GetEncoder(EncoderTypes.Jpeg);
    _ = Assert.IsType<JpegEncoder>(encoder);
  }

  [Fact]
  public void GetEncoder_WithInvalidEncoderType_ThrowsArgumentException()
  {
    var invalidType = (EncoderTypes)255;
    _ = Assert.Throws<ArgumentException>(() => Extensions.GetEncoder(invalidType));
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

  [Fact]
  public void GetUniqueKey_WithLengthRange_ReturnsKeysWithinRangeFromAlphabet()
  {
    var alphabet = CaptchaAlphabets.ConfusableFree;
    var keys = Enumerable.Range(0, 300).Select(_ => Extensions.GetUniqueKey(4, 7, alphabet)).ToList();

    Assert.All(keys, key =>
    {
      Assert.InRange(key.Length, 4, 7);
      Assert.All(key, c => Assert.Contains(c, alphabet));
    });
    Assert.Equal([4, 5, 6, 7], keys.Select(k => k.Length).Distinct().Order());
  }

  [Fact]
  public void GetUniqueKey_WithMaxSizeBelowMinSize_Throws()
    => Assert.Throws<ArgumentOutOfRangeException>(() => Extensions.GetUniqueKey(6, 5));

  [Fact]
  public void GetUniqueKey_WithEmptyAlphabet_Throws()
    => Assert.Throws<ArgumentException>(() => Extensions.GetUniqueKey(6, []));
}

