namespace SixLaborsCaptcha.Core;

/// <summary>
/// A freshly issued captcha. Send <see cref="Id"/> and <see cref="Image"/> to the client; the answer itself never leaves the server.
/// </summary>
public sealed record CaptchaChallenge(string Id, byte[] Image, string ContentType, DateTimeOffset ExpiresAt)
{
  /// <summary>Returns the image as a <c>data:</c> URL that can be used directly in an <c>&lt;img src&gt;</c>.</summary>
  public string ToDataUrl() => $"data:{ContentType};base64,{Convert.ToBase64String(Image)}";
}
