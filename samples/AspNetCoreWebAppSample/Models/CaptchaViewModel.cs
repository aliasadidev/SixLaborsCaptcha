namespace AspNetCoreWebAppSample.Models;

public class CaptchaViewModel
{
  public string ChallengeId { get; set; }
  public string ImageDataUrl { get; set; }
  public string Message { get; set; }
  public bool? LastAnswerValid { get; set; }
}
