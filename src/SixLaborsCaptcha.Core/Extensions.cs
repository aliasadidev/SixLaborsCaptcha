namespace SixLaborsCaptcha.Core;

public static class Extensions
{
  public static IImageEncoder GetEncoder(EncoderTypes encoderType)
  {
    IImageEncoder encoder = encoderType switch
    {
      EncoderTypes.Png => new PngEncoder(),
      EncoderTypes.Jpeg => new JpegEncoder(),
      _ => throw new ArgumentException($"Encoder '{encoderType}' not found!"),
    };
    return encoder;
  }


  private static readonly char[] Chars = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVXYZW23456789".ToCharArray();
  public static string GetUniqueKey(int size)
  {
    var data = new byte[4 * size];
    RandomNumberGenerator.Fill(data);
    var result = new StringBuilder(size);
    for (var i = 0; i < size; i++)
    {
      var rnd = BitConverter.ToUInt32(data, i * 4);
      var idx = rnd % Chars.Length;
      _ = result.Append(Chars[idx]);
    }

    return result.ToString();
  }

  public static string GetUniqueKey(int size, char[] chars)
  {
    var data = new byte[4 * size];
    RandomNumberGenerator.Fill(data);
    var result = new StringBuilder(size);
    for (var i = 0; i < size; i++)
    {
      var rnd = BitConverter.ToUInt32(data, i * 4);
      var idx = rnd % chars.Length;
      _ = result.Append(chars[idx]);
    }

    return result.ToString();
  }

  public static float GenerateNextFloat(double min = -3.40282347E+38, double max = 3.40282347E+38)
  {
    var random = new Random();
    var range = max - min;
    var sample = random.NextDouble();
    var scaled = (sample * range) + min;
    var result = (float)scaled;
    return result;
  }
}
