namespace SixLaborsCaptcha.Mvc.Core.Tests;

public class SixLaborsCaptchaBuilderExtensionsTests
{
  private static readonly string[] PreferredFontFamilies =
  [
    "DejaVu Sans",
    "Liberation Sans",
    "Noto Sans",
    "Arial",
    "ubuntu",
    "Times New Roman",
    "Helvetica",
  ];

  private static readonly string AvailableFontFamily = ResolveAvailableFontFamily();

  private static string ResolveAvailableFontFamily()
  {
    foreach (var fontName in PreferredFontFamilies)
      if (SystemFonts.TryGet(fontName, out var preferredFamily) && CanMeasureSampleText(preferredFamily))
        return preferredFamily.Name;

    foreach (var family in SystemFonts.Collection.Families)
      if (CanMeasureSampleText(family))
        return family.Name;

    throw new InvalidOperationException("No usable system font with outline tables was found for captcha rendering tests.");
  }

  private static bool CanMeasureSampleText(FontFamily family)
  {
    try
    {
      var font = family.CreateFont(29, FontStyle.Regular);
      var size = TextMeasurer.MeasureSize("AB12", new TextOptions(font));
      return size.Width > 0 && size.Height > 0;
    }
    catch
    {
      return false;
    }
  }

  [Fact]
  public void AddSixLabCaptcha_RegistersModuleAsSingleton()
  {
    var services = new ServiceCollection();
    _ = services.AddSixLabCaptcha();

    using var provider = services.BuildServiceProvider();
    var first = provider.GetRequiredService<ISixLaborsCaptchaModule>();
    var second = provider.GetRequiredService<ISixLaborsCaptchaModule>();

    _ = Assert.IsType<SixLaborsCaptchaModule>(first);
    Assert.Same(first, second);
  }

  [Fact]
  public void AddSixLabCaptcha_WithSetupAction_AppliesConfiguredOptions()
  {
    var services = new ServiceCollection();
    _ = services.AddSixLabCaptcha(options =>
    {
      options.FontFamilies = [AvailableFontFamily];
      options.Width = 240;
      options.Height = 64;
      options.EncoderType = EncoderTypes.Jpeg;
      options.DrawLines = 2;
      options.NoiseRate = 50;
    });

    using var provider = services.BuildServiceProvider();
    var module = provider.GetRequiredService<ISixLaborsCaptchaModule>();

    var bytes = module.Generate("MVC10");
    var info = Image.Identify(bytes);

    Assert.Equal(JpegFormat.Instance, info.Metadata.DecodedImageFormat);
    Assert.Equal(240, info.Width);
    Assert.Equal(64, info.Height);
  }

  [Fact]
  public void AddSixLabCaptcha_CalledTwice_PreservesFirstRegistration()
  {
    var services = new ServiceCollection();
    _ = services.AddSixLabCaptcha(options =>
    {
      options.FontFamilies = [AvailableFontFamily];
      options.Width = 200;
      options.Height = 60;
    });
    _ = services.AddSixLabCaptcha(options =>
    {
      options.FontFamilies = [AvailableFontFamily];
      options.Width = 300;
      options.Height = 90;
    });

    using var provider = services.BuildServiceProvider();
    var module = provider.GetRequiredService<ISixLaborsCaptchaModule>();

    var bytes = module.Generate("FIRST");
    var info = Image.Identify(bytes);

    Assert.Equal(200, info.Width);
    Assert.Equal(60, info.Height);
  }

  [Fact]
  public async Task AddSixLabCaptcha_RegistersChallengeServiceWithInMemoryStore()
  {
    var services = new ServiceCollection();
    _ = services.AddSixLabCaptcha(
      options => options.FontFamilies = [AvailableFontFamily],
      challenge => challenge.MaxAttempts = 2);

    using var provider = services.BuildServiceProvider();
    var service = provider.GetRequiredService<ICaptchaService>();
    _ = Assert.IsType<InMemoryCaptchaStore>(provider.GetRequiredService<ICaptchaStore>());
    Assert.Same(service, provider.GetRequiredService<ICaptchaService>());

    var challenge = await service.CreateChallengeAsync();
    var result = await service.ValidateAsync(challenge.Id, "wrong");

    Assert.Equal(PngFormat.Instance, Image.Identify(challenge.Image).Metadata.DecodedImageFormat);
    Assert.Equal(CaptchaValidationStatus.Invalid, result.Status);
    Assert.Equal(1, result.RemainingAttempts);
  }

  [Fact]
  public void AddSixLabCaptchaDistributedStore_ReplacesInMemoryStoreRegardlessOfOrder()
  {
    var before = new ServiceCollection().AddSingleton<IDistributedCache, DictionaryDistributedCache>();
    _ = before.AddSixLabCaptchaDistributedStore().AddSixLabCaptcha();

    var after = new ServiceCollection().AddSingleton<IDistributedCache, DictionaryDistributedCache>();
    _ = after.AddSixLabCaptcha().AddSixLabCaptchaDistributedStore();

    using var beforeProvider = before.BuildServiceProvider();
    using var afterProvider = after.BuildServiceProvider();
    _ = Assert.IsType<DistributedCacheCaptchaStore>(beforeProvider.GetRequiredService<ICaptchaStore>());
    _ = Assert.IsType<DistributedCacheCaptchaStore>(afterProvider.GetRequiredService<ICaptchaStore>());
  }

  [Fact]
  public async Task DistributedCacheCaptchaStore_TracksAttemptsAndExpiry()
  {
    var cache = new DictionaryDistributedCache();
    var store = new DistributedCacheCaptchaStore(cache);
    var hash = new byte[] { 1, 2, 3 };
    await store.SaveAsync(new CaptchaStoreEntry("live", hash, DateTimeOffset.UtcNow.AddMinutes(1), 0));
    await store.SaveAsync(new CaptchaStoreEntry("expired", hash, DateTimeOffset.UtcNow.AddMinutes(-1), 0));

    var first = await store.RegisterAttemptAsync("live");
    var second = await store.RegisterAttemptAsync("live");
    var removed = await store.RemoveAsync("live");
    var removedAgain = await store.RemoveAsync("live");

    Assert.Equal(1, first.Attempts);
    Assert.Equal(hash, first.AnswerHash);
    Assert.Equal(2, second.Attempts);
    Assert.True(removed);
    Assert.False(removedAgain);
    Assert.Null(await store.RegisterAttemptAsync("live"));
    Assert.Null(await store.RegisterAttemptAsync("expired"));
  }

  private sealed class DictionaryDistributedCache : IDistributedCache
  {
    private readonly ConcurrentDictionary<string, byte[]> _items = new();

    public byte[] Get(string key) => _items.TryGetValue(key, out var value) ? value : null;

    public Task<byte[]> GetAsync(string key, CancellationToken token = default) => Task.FromResult(Get(key));

    public void Refresh(string key)
    {
    }

    public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;

    public void Remove(string key) => _items.TryRemove(key, out _);

    public Task RemoveAsync(string key, CancellationToken token = default)
    {
      Remove(key);
      return Task.CompletedTask;
    }

    public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => _items[key] = value;

    public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
    {
      Set(key, value, options);
      return Task.CompletedTask;
    }
  }
}
