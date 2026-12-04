namespace AspNetCoreWebAppSample.Controllers;

public class HomeController(ICaptchaService captchaService) : Controller
{
  [HttpGet]
  [EnableRateLimiting(Startup.CaptchaRateLimitPolicy)]
  public async Task<IActionResult> Index(CancellationToken cancellationToken)
    => View(await CreateViewModelAsync(cancellationToken));

  [HttpPost]
  [ValidateAntiForgeryToken]
  [EnableRateLimiting(Startup.CaptchaRateLimitPolicy)]
  public async Task<IActionResult> Index(string challengeId, string answer, CancellationToken cancellationToken)
  {
    var result = await captchaService.ValidateAsync(challengeId, answer, cancellationToken);

    // The image is never re-served: every answer (right or wrong) gets a brand-new challenge.
    var model = await CreateViewModelAsync(cancellationToken);
    model.LastAnswerValid = result.IsValid;
    model.Message = result.Status switch
    {
      CaptchaValidationStatus.Valid => "Correct! You are (probably) human.",
      CaptchaValidationStatus.Invalid => "Wrong answer, try this new one.",
      CaptchaValidationStatus.NotFoundOrExpired => "That captcha expired or was already used, try this new one.",
      _ => throw new InvalidOperationException($"Unexpected status {result.Status}."),
    };
    return View(model);
  }

  /// <summary>JSON API for SPA / mobile clients: issues a challenge.</summary>
  [HttpGet("api/captcha")]
  [EnableRateLimiting(Startup.CaptchaRateLimitPolicy)]
  public async Task<IActionResult> CreateChallenge(CancellationToken cancellationToken)
  {
    var challenge = await captchaService.CreateChallengeAsync(cancellationToken);
    return Ok(new { challenge.Id, Image = challenge.ToDataUrl(), challenge.ExpiresAt });
  }

  /// <summary>JSON API for SPA / mobile clients: validates an answer.</summary>
  [HttpPost("api/captcha/validate")]
  [EnableRateLimiting(Startup.CaptchaRateLimitPolicy)]
  public async Task<IActionResult> ValidateChallenge([FromBody] CaptchaAnswerRequest request, CancellationToken cancellationToken)
  {
    var result = await captchaService.ValidateAsync(request?.ChallengeId, request?.Answer, cancellationToken);
    return Ok(new { result.IsValid, Status = result.Status.ToString(), result.RemainingAttempts, result.RequiresNewChallenge });
  }

  /// <summary>
  /// Preview of each difficulty preset. Demo only: in production, never serve images that are not tied to a stored challenge.
  /// </summary>
  [HttpGet]
  [Route("[action]")]
  [EnableRateLimiting(Startup.CaptchaRateLimitPolicy)]
  public FileResult GetCaptchaImage(CaptchaDifficulty difficulty = CaptchaDifficulty.Hard, bool motion = false)
  {
    var options = new SixLaborsCaptchaOptions { FontFamilies = SampleFonts.Available };
    _ = motion ? options.ApplyMotionPreset() : options.ApplyPreset(difficulty);

    var answer = motion ? Extensions.GetUniqueKey(4, 5, CaptchaAlphabets.ConfusableFree) : Extensions.GetUniqueKey(5, 7, CaptchaAlphabets.ConfusableFree);
    var image = new SixLaborsCaptchaModule(options).Generate(answer);
    return File(image, motion ? "image/gif" : "image/png");
  }

  private async Task<CaptchaViewModel> CreateViewModelAsync(CancellationToken cancellationToken)
  {
    var challenge = await captchaService.CreateChallengeAsync(cancellationToken);
    return new CaptchaViewModel { ChallengeId = challenge.Id, ImageDataUrl = challenge.ToDataUrl() };
  }
}
