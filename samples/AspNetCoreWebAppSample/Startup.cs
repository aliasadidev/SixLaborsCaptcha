namespace AspNetCoreWebAppSample;

public class Startup(IConfiguration configuration)
{
  public const string CaptchaRateLimitPolicy = "captcha";

  public IConfiguration Configuration { get; } = configuration;

  // This method gets called by the runtime. Use this method to add services to the container.
  public void ConfigureServices(IServiceCollection services)
  {
    _ = services.AddSixLabCaptcha(
      captcha =>
      {
        // Motion-only animated GIF: every single frame is pure noise, so screenshot-based AI solvers see no text.
        // For a static image instead, use captcha.ApplyPreset(CaptchaDifficulty.Medium) and override any technique.
        _ = captcha.ApplyMotionPreset();
        captcha.FontFamilies = SampleFonts.Available;
        captcha.MotionStyle = MotionStyle.OppositeScroll;
        captcha.MotionDirection = MotionDirection.Up; // letters move left or right, background the other way
      },
      challenge =>
      {
        challenge.Expiration = TimeSpan.FromMinutes(2);
        challenge.MaxAttempts = 1;
        // Short answers keep motion text easy to read; single-use + expiry + rate limiting do the heavy lifting.
        challenge.MinLength = 4;
        challenge.MaxLength = 5;
      });

    // Limit how many challenges / answers a single client can request: makes brute force and solver farms expensive.
    _ = services.AddRateLimiter(options =>
    {
      options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
      _ = options.AddPolicy(CaptchaRateLimitPolicy, httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    });

    _ = services.AddRazorPages();
  }

  // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
  public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
  {
    if (env.IsDevelopment())
    {
      _ = app.UseDeveloperExceptionPage();
    }
    else
    {
      _ = app.UseExceptionHandler("/Error");
    }

    _ = app.UseRouting();
    _ = app.UseRateLimiter();

    _ = app.UseEndpoints(endpoints =>
    {
      _ = endpoints.MapRazorPages();
      _ = endpoints.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}");
    });
  }
}
