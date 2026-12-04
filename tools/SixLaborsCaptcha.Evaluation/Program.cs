namespace SixLaborsCaptcha.Evaluation;

/// <summary>
/// Measures how well an off-the-shelf OCR engine (Tesseract) solves captchas for each difficulty preset.
/// Optionally writes the images plus a labels.csv so you can test other solvers (e.g. your own vision-model
/// pipeline) against the same dataset.
/// </summary>
public static class Program
{
  private const string Usage = """
    Usage: dotnet run --project tools/SixLaborsCaptcha.Evaluation -- [options]

      --count <n>          Captchas per preset (default 50)
      --length <n>         Answer length (default 6)
      --presets <list>     Comma-separated presets (default Legacy,Easy,Medium,Hard)
      --fonts <list>       Comma-separated font families (default: installed common fonts)
      --tesseract <path>   Tesseract executable (default "tesseract"); use "none" to skip OCR
      --out <dir>          Save images and labels.csv to this directory
      --motion             Render ApplyMotionPreset GIFs instead of presets (OCR sees the first frame, like a screenshot)
    """;

  public static async Task<int> Main(string[] args)
  {
    EvaluationSettings settings;
    try
    {
      settings = EvaluationSettings.Parse(args);
    }
    catch (ArgumentException ex)
    {
      Console.Error.WriteLine(ex.Message);
      Console.Error.WriteLine(Usage);
      return 1;
    }

    if (settings.ShowHelp)
    {
      Console.WriteLine(Usage);
      return 0;
    }

    var ocr = settings.TesseractPath is "none" ? null : await TesseractOcr.TryCreateAsync(settings.TesseractPath);
    if (ocr is null && settings.OutputDirectory is null)
    {
      Console.Error.WriteLine("Tesseract was not found and --out was not given: nothing to do.");
      Console.Error.WriteLine("Install Tesseract (e.g. 'apt-get install tesseract-ocr') or pass --tesseract <path>.");
      return 1;
    }

    Console.WriteLine($"Fonts: {string.Join(", ", settings.Fonts)}");
    Console.WriteLine(ocr is null ? "OCR: skipped" : $"OCR: {ocr.Version}");
    Console.WriteLine();

    var reports = new List<PresetReport>();
    foreach (var preset in settings.Presets)
    {
      var samples = GenerateSamples(settings, preset);
      if (settings.OutputDirectory is not null)
        SaveSamples(settings.OutputDirectory, preset, samples);

      if (ocr is not null)
        reports.Add(await EvaluateAsync(ocr, preset, samples));
    }

    if (settings.OutputDirectory is not null)
      Console.WriteLine($"Images and labels.csv written to {Path.GetFullPath(settings.OutputDirectory)}");

    if (reports.Count > 0)
      PrintReport(reports);

    return 0;
  }

  private static List<Sample> GenerateSamples(EvaluationSettings settings, CaptchaDifficulty preset)
  {
    var alphabet = CaptchaAlphabets.ConfusableFree;
    var samples = new List<Sample>(settings.Count);
    for (var i = 0; i < settings.Count; i++)
    {
      // Seeded so every run evaluates the exact same dataset.
      var random = new Random(i);
      var answer = new string([.. Enumerable.Range(0, settings.Length).Select(_ => alphabet[random.Next(alphabet.Length)])]);
      var options = new SixLaborsCaptchaOptions { FontFamilies = settings.Fonts, Seed = i };
      _ = settings.Motion ? options.ApplyMotionPreset() : options.ApplyPreset(preset);
      samples.Add(new Sample(i, answer, new SixLaborsCaptchaModule(options).Generate(answer)));
    }

    return samples;
  }

  private static void SaveSamples(string directory, CaptchaDifficulty preset, List<Sample> samples)
  {
    var presetDirectory = Path.Combine(directory, preset.ToString().ToLowerInvariant());
    _ = Directory.CreateDirectory(presetDirectory);

    var labelsPath = Path.Combine(directory, "labels.csv");
    var writeHeader = !File.Exists(labelsPath);
    using var labels = new StreamWriter(labelsPath, append: true);
    if (writeHeader)
      labels.WriteLine("file,preset,answer");

    foreach (var sample in samples)
    {
      var fileName = $"{sample.Index:D4}.{Image.DetectFormat(sample.Image).FileExtensions.First()}";
      File.WriteAllBytes(Path.Combine(presetDirectory, fileName), sample.Image);
      labels.WriteLine($"{preset.ToString().ToLowerInvariant()}/{fileName},{preset},{sample.Answer}");
    }
  }

  private static async Task<PresetReport> EvaluateAsync(TesseractOcr ocr, CaptchaDifficulty preset, List<Sample> samples)
  {
    var raw = new double[samples.Count];
    var preprocessed = new double[samples.Count];
    var whitelist = new string(CaptchaAlphabets.ConfusableFree);

    await Parallel.ForEachAsync(Enumerable.Range(0, samples.Count), async (i, cancellationToken) =>
    {
      var sample = samples[i];
      raw[i] = Score(sample.Answer, await ocr.RecognizeAsync(FirstFrameAsPng(sample.Image), whitelist, cancellationToken));
      preprocessed[i] = Score(sample.Answer, await ocr.RecognizeAsync(Preprocess(FirstFrameAsPng(sample.Image)), whitelist, cancellationToken));
    });

    Console.WriteLine($"{preset}: done");
    return new PresetReport(preset, samples.Count, raw, preprocessed);
  }

  private static byte[] FirstFrameAsPng(byte[] image)
  {
    using var img = Image.Load<Rgba32>(image);
    using var firstFrame = img.Frames.CloneFrame(0);
    using var stream = new MemoryStream();
    firstFrame.SaveAsPng(stream);
    return stream.ToArray();
  }

  /// <summary>Simulates a slightly smarter attacker: grayscale, denoise, upscale and binarize before OCR.</summary>
  private static byte[] Preprocess(byte[] image)
  {
    using var img = Image.Load<Rgba32>(image);
    img.Mutate(ctx => ctx
      .Grayscale()
      .MedianBlur(1, true)
      .Resize(img.Width * 4, img.Height * 4, KnownResamplers.Bicubic)
      .BinaryThreshold(0.6f)
      .MedianBlur(2, true));
    using var stream = new MemoryStream();
    img.SaveAsPng(stream);
    return stream.ToArray();
  }

  /// <summary>1 for an exact match, otherwise the fraction of correct characters (1 - normalized edit distance).</summary>
  private static double Score(string expected, string actual)
  {
    var normalized = new string([.. actual.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant)]);
    if (normalized == expected)
      return 1;

    var distance = Levenshtein(expected, normalized);
    return Math.Max(0, 1 - ((double)distance / expected.Length));
  }

  private static int Levenshtein(string a, string b)
  {
    var previous = Enumerable.Range(0, b.Length + 1).ToArray();
    var current = new int[b.Length + 1];
    for (var i = 1; i <= a.Length; i++)
    {
      current[0] = i;
      for (var j = 1; j <= b.Length; j++)
      {
        var cost = a[i - 1] == b[j - 1] ? 0 : 1;
        current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
      }

      (previous, current) = (current, previous);
    }

    return previous[b.Length];
  }

  private static void PrintReport(List<PresetReport> reports)
  {
    Console.WriteLine();
    Console.WriteLine("| Preset | Samples | Solved (raw OCR) | Char accuracy (raw) | Solved (preprocessed) | Char accuracy (preprocessed) |");
    Console.WriteLine("| :--- | ---: | ---: | ---: | ---: | ---: |");
    foreach (var report in reports)
    {
      Console.WriteLine(
        $"| {report.Preset} | {report.Samples} | {SolvedRate(report.Raw):P0} | {report.Raw.Average():P0} | " +
        $"{SolvedRate(report.Preprocessed):P0} | {report.Preprocessed.Average():P0} |");
    }
  }

  private sealed record Sample(int Index, string Answer, byte[] Image);

  private static double SolvedRate(double[] scores) => scores.Count(s => s >= 1) / (double)scores.Length;

  private sealed record PresetReport(CaptchaDifficulty Preset, int Samples, double[] Raw, double[] Preprocessed);
}
