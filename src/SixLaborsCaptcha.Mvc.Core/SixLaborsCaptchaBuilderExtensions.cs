namespace SixLaborsCaptcha.Mvc.Core;

/// <summary>
/// Dependency-injection registration for SixLaborsCaptcha in ASP.NET Core and other <see cref="IServiceCollection"/> hosts.
/// </summary>
public static class SixLaborsCaptchaBuilderExtensions
{
  /// <summary>
  /// Registers <see cref="ISixLaborsCaptchaModule"/> (image generator) and <see cref="ICaptchaService"/>
  /// (single-use, expiring, attempt-limited challenges backed by an in-memory store).
  /// </summary>
  public static IServiceCollection AddSixLabCaptcha(
     this IServiceCollection services,
     Action<SixLaborsCaptchaOptions> setupAction = null)
    => services.AddSixLabCaptcha(setupAction, null);

  /// <inheritdoc cref="AddSixLabCaptcha(IServiceCollection, Action{SixLaborsCaptchaOptions})"/>
  /// <param name="services">The service collection.</param>
  /// <param name="setupAction">Configures image generation (difficulty preset, fonts, colors, ...).</param>
  /// <param name="serviceSetupAction">Configures the challenge lifecycle (expiration, attempts, answer length, ...).</param>
  public static IServiceCollection AddSixLabCaptcha(
     this IServiceCollection services,
     Action<SixLaborsCaptchaOptions> setupAction,
     Action<CaptchaServiceOptions> serviceSetupAction)
  {
    ArgumentNullException.ThrowIfNull(services);

    var options = new SixLaborsCaptchaOptions();
    setupAction?.Invoke(options);

    var serviceOptions = new CaptchaServiceOptions();
    serviceSetupAction?.Invoke(serviceOptions);

    services.TryAddSingleton<ISixLaborsCaptchaModule>(new SixLaborsCaptchaModule(options));
    services.TryAddSingleton(serviceOptions);
    services.TryAddSingleton(TimeProvider.System);
    services.TryAddSingleton<ICaptchaStore>(sp => new InMemoryCaptchaStore(
      sp.GetRequiredService<TimeProvider>(),
      sp.GetRequiredService<CaptchaServiceOptions>().InMemoryStoreCapacity));
    services.TryAddSingleton<ICaptchaService>(sp => new CaptchaService(
      sp.GetRequiredService<ISixLaborsCaptchaModule>(),
      sp.GetRequiredService<ICaptchaStore>(),
      sp.GetRequiredService<CaptchaServiceOptions>(),
      sp.GetRequiredService<TimeProvider>()));
    return services;
  }

  /// <summary>
  /// Replaces the in-memory challenge store with <see cref="DistributedCacheCaptchaStore"/>.
  /// Requires an <see cref="IDistributedCache"/> registration (e.g. <c>AddStackExchangeRedisCache</c>) and
  /// the same <see cref="CaptchaServiceOptions.HmacKey"/> on every server.
  /// </summary>
  public static IServiceCollection AddSixLabCaptchaDistributedStore(this IServiceCollection services)
  {
    ArgumentNullException.ThrowIfNull(services);

    services.TryAddSingleton(TimeProvider.System);
    _ = services.Replace(ServiceDescriptor.Singleton<ICaptchaStore>(sp => new DistributedCacheCaptchaStore(
      sp.GetRequiredService<IDistributedCache>(),
      sp.GetRequiredService<TimeProvider>())));
    return services;
  }
}
