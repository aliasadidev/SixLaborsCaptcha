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

    // Behind a reverse proxy / load balancer, take the client IP from X-Forwarded-For. Only proxies listed in
    // KnownProxies/KnownNetworks are trusted (loopback by default): add yours, otherwise all clients share one IP.
    _ = services.Configure<ForwardedHeadersOptions>(options =>
      options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

    // Limit how many challenges / answers a single client can request: makes brute force and solver farms expensive.
    _ = services.AddRateLimiter(options =>
    {
      options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
      _ = options.AddPolicy(CaptchaRateLimitPolicy, httpContext => RateLimitPartition.GetFixedWindowLimiter(
        ClientPartitionKey(httpContext),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));

      // Cap concurrent work for everyone, so rotating addresses can't exhaust the CPU with GIF rendering.
      options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(_ => RateLimitPartition.GetConcurrencyLimiter(
        "global",
        _ => new ConcurrencyLimiterOptions { PermitLimit = Environment.ProcessorCount * 4, QueueLimit = 200 }));
    });

    _ = services.AddRazorPages();
  }

  /// <summary>
  /// Rate-limit key per client: the IPv4 address, or the /64 prefix for IPv6 (one host usually controls a whole /64,
  /// so per-address limits would be trivial to bypass).
  /// </summary>
  public static string ClientPartitionKey(HttpContext context)
  {
    var address = context.Connection.RemoteIpAddress;
    if (address is null)
      return "unknown";

    if (address.IsIPv4MappedToIPv6)
      address = address.MapToIPv4();

    if (address.AddressFamily != AddressFamily.InterNetworkV6)
      return address.ToString();

    var bytes = address.GetAddressBytes();
    Array.Clear(bytes, 8, 8);
    return $"{new IPAddress(bytes)}/64";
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

    _ = app.UseForwardedHeaders();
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
