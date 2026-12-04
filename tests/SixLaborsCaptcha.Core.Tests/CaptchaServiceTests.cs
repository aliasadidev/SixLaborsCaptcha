namespace SixLaborsCaptcha.Core.Tests;

public class CaptchaServiceTests
{
  private readonly RecordingModule _module = new();
  private readonly ManualTimeProvider _time = new();

  private CaptchaService CreateService(Action<CaptchaServiceOptions> configure = null, ICaptchaStore store = null)
  {
    var options = new CaptchaServiceOptions();
    configure?.Invoke(options);
    return new CaptchaService(_module, store ?? new InMemoryCaptchaStore(_time), options, _time);
  }

  [Fact]
  public async Task CreateChallengeAsync_IssuesImageForRandomAnswerWithinConfiguredRange()
  {
    var service = CreateService(o =>
    {
      o.MinLength = 4;
      o.MaxLength = 6;
      o.Expiration = TimeSpan.FromSeconds(90);
    });

    var challenge = await service.CreateChallengeAsync();

    Assert.InRange(_module.LastText.Length, 4, 6);
    Assert.All(_module.LastText, c => Assert.Contains(c, CaptchaAlphabets.ConfusableFree));
    Assert.Equal(32, challenge.Id.Length);
    Assert.Equal("image/png", challenge.ContentType);
    Assert.Equal(_time.Now + TimeSpan.FromSeconds(90), challenge.ExpiresAt);
    Assert.StartsWith("data:image/png;base64,", challenge.ToDataUrl());
  }

  [Fact]
  public async Task ValidateAsync_CorrectAnswer_IsValidOnlyOnce()
  {
    var service = CreateService();
    var challenge = await service.CreateChallengeAsync();
    var answer = _module.LastText;

    var first = await service.ValidateAsync(challenge.Id, answer);
    var replay = await service.ValidateAsync(challenge.Id, answer);

    Assert.True(first.IsValid);
    Assert.Equal(CaptchaValidationStatus.NotFoundOrExpired, replay.Status);
  }

  [Fact]
  public async Task ValidateAsync_IgnoresCaseAndWhitespaceByDefault()
  {
    var service = CreateService(o => o.Alphabet = ['A', 'B']);
    var challenge = await service.CreateChallengeAsync();
    var answer = string.Join(" ", _module.LastText.ToLowerInvariant().ToCharArray());

    Assert.True((await service.ValidateAsync(challenge.Id, $"  {answer} ")).IsValid);
  }

  [Fact]
  public async Task ValidateAsync_WhenCaseSensitive_RejectsWrongCase()
  {
    var service = CreateService(o =>
    {
      o.Alphabet = ['A', 'B'];
      o.CaseSensitive = true;
    });
    var challenge = await service.CreateChallengeAsync();

    var result = await service.ValidateAsync(challenge.Id, _module.LastText.ToLowerInvariant());

    Assert.Equal(CaptchaValidationStatus.Invalid, result.Status);
  }

  [Fact]
  public async Task ValidateAsync_WrongAnswer_ConsumesSingleUseChallenge()
  {
    var service = CreateService();
    var challenge = await service.CreateChallengeAsync();
    var answer = _module.LastText;

    var wrong = await service.ValidateAsync(challenge.Id, "nope");
    var correctAfterwards = await service.ValidateAsync(challenge.Id, answer);

    Assert.Equal(CaptchaValidationStatus.Invalid, wrong.Status);
    Assert.True(wrong.RequiresNewChallenge);
    Assert.Equal(CaptchaValidationStatus.NotFoundOrExpired, correctAfterwards.Status);
  }

  [Fact]
  public async Task ValidateAsync_WithMultipleAttempts_AllowsRetriesUntilExhausted()
  {
    var service = CreateService(o => o.MaxAttempts = 3);
    var challenge = await service.CreateChallengeAsync();
    var answer = _module.LastText;

    var first = await service.ValidateAsync(challenge.Id, "nope");
    var second = await service.ValidateAsync(challenge.Id, "nope");
    var third = await service.ValidateAsync(challenge.Id, answer);

    Assert.Equal(2, first.RemainingAttempts);
    Assert.Equal(1, second.RemainingAttempts);
    Assert.True(third.IsValid);
  }

  [Fact]
  public async Task ValidateAsync_AfterExpiration_ReturnsNotFoundOrExpired()
  {
    var service = CreateService(o => o.Expiration = TimeSpan.FromMinutes(1));
    var challenge = await service.CreateChallengeAsync();

    _time.Now += TimeSpan.FromMinutes(1);

    Assert.Equal(CaptchaValidationStatus.NotFoundOrExpired, (await service.ValidateAsync(challenge.Id, _module.LastText)).Status);
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("unknown")]
  public async Task ValidateAsync_WithUnknownChallenge_ReturnsNotFoundOrExpired(string challengeId)
  {
    var service = CreateService();

    Assert.Equal(CaptchaValidationStatus.NotFoundOrExpired, (await service.ValidateAsync(challengeId, "ABC")).Status);
  }

  [Fact]
  public async Task ValidateAsync_WithNullAnswer_ReturnsInvalid()
  {
    var service = CreateService();
    var challenge = await service.CreateChallengeAsync();

    Assert.Equal(CaptchaValidationStatus.Invalid, (await service.ValidateAsync(challenge.Id, null)).Status);
  }

  [Fact]
  public async Task ValidateAsync_SharedStoreAndKey_WorksAcrossServiceInstances()
  {
    var store = new InMemoryCaptchaStore(_time);
    var key = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();
    var issuer = CreateService(o => o.HmacKey = key, store);
    var validator = CreateService(o => o.HmacKey = key, store);
    var otherKeyValidator = CreateService(o => o.HmacKey = new byte[32], store);

    var first = await issuer.CreateChallengeAsync();
    var firstAnswer = _module.LastText;
    var second = await issuer.CreateChallengeAsync();
    var secondAnswer = _module.LastText;

    Assert.True((await validator.ValidateAsync(first.Id, firstAnswer)).IsValid);
    Assert.False((await otherKeyValidator.ValidateAsync(second.Id, secondAnswer)).IsValid);
  }

  [Theory]
  [InlineData(1)]
  [InlineData(5)]
  public async Task ValidateAsync_ConcurrentCorrectAnswers_AcceptsExactlyOne(int maxAttempts)
  {
    var service = CreateService(o => o.MaxAttempts = maxAttempts);
    var challenge = await service.CreateChallengeAsync();
    var answer = _module.LastText;

    var results = await Task.WhenAll(Enumerable.Range(0, 64).Select(_ => Task.Run(() => service.ValidateAsync(challenge.Id, answer))));

    _ = Assert.Single(results, r => r.IsValid);
  }

  [Fact]
  public async Task InMemoryCaptchaStore_AtCapacity_EvictsChallengeClosestToExpiry()
  {
    var store = new InMemoryCaptchaStore(_time, capacity: 2);
    await store.SaveAsync(new CaptchaStoreEntry("soon", [1], _time.Now.AddSeconds(10), 0));
    await store.SaveAsync(new CaptchaStoreEntry("late", [2], _time.Now.AddSeconds(60), 0));
    await store.SaveAsync(new CaptchaStoreEntry("new", [3], _time.Now.AddSeconds(30), 0));

    Assert.Equal(2, store.Count);
    Assert.Null(await store.RegisterAttemptAsync("soon"));
    Assert.NotNull(await store.RegisterAttemptAsync("late"));
    Assert.NotNull(await store.RegisterAttemptAsync("new"));
  }

  [Fact]
  public async Task InMemoryCaptchaStore_WhenFlooded_StaysBoundedAndKeepsNewestChallenges()
  {
    var store = new InMemoryCaptchaStore(_time, capacity: 1_000);
    for (var i = 0; i < 20_000; i++)
      await store.SaveAsync(new CaptchaStoreEntry($"c{i}", [1], _time.Now.AddMinutes(2), 0));

    Assert.Equal(1_000, store.Count);
    Assert.Null(await store.RegisterAttemptAsync("c18999"));
    Assert.NotNull(await store.RegisterAttemptAsync("c19000"));
    Assert.NotNull(await store.RegisterAttemptAsync("c19999"));
  }

  [Fact]
  public void Constructor_WithInvalidOptions_Throws()
  {
    _ = Assert.Throws<ArgumentOutOfRangeException>(() => CreateService(o => o.MaxAttempts = 0));
    _ = Assert.Throws<ArgumentOutOfRangeException>(() => CreateService(o => o.Expiration = TimeSpan.Zero));
    _ = Assert.Throws<ArgumentOutOfRangeException>(() => CreateService(o => o.MaxLength = o.MinLength - 1));
    _ = Assert.Throws<ArgumentException>(() => CreateService(o => o.Alphabet = []));
  }

  private sealed class RecordingModule : ISixLaborsCaptchaModule
  {
    private static readonly byte[] Png = CreatePng();

    public string LastText { get; private set; }

    public byte[] Generate(string stringText)
    {
      LastText = stringText;
      return Png;
    }

    private static byte[] CreatePng()
    {
      using var image = new Image<Rgba32>(1, 1);
      using var stream = new System.IO.MemoryStream();
      image.SaveAsPng(stream);
      return stream.ToArray();
    }
  }

  private sealed class ManualTimeProvider : TimeProvider
  {
    public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
  }
}
