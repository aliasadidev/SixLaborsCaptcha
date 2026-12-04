namespace AspNetCoreWebAppSample.Models;

public class CaptchaAnswerRequest
{
  public string ChallengeId { get; set; }
  public string Answer { get; set; }
}
