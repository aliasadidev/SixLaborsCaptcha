namespace SixLaborsCaptcha.Evaluation;

public sealed class EvaluationSettings
{
  private static readonly string[] PreferredFonts =
    ["Arial", "ubuntu", "Times New Roman", "DejaVu Sans", "DejaVu Serif", "Liberation Sans", "Liberation Serif", "FreeSans"];

  public int Count { get; private set; } = 50;
  public int Length { get; private set; } = 6;
  public CaptchaDifficulty[] Presets { get; private set; } = Enum.GetValues<CaptchaDifficulty>();
  public string[] Fonts { get; private set; }
  public string TesseractPath { get; private set; } = "tesseract";
  public string OutputDirectory { get; private set; }
  public bool ShowHelp { get; private set; }
  public bool Motion { get; private set; }

  public static EvaluationSettings Parse(string[] args)
  {
    var settings = new EvaluationSettings();
    for (var i = 0; i < args.Length; i++)
    {
      var name = args[i];
      if (name is "-h" or "--help")
      {
        settings.ShowHelp = true;
        continue;
      }

      if (name is "--motion")
      {
        settings.Motion = true;
        continue;
      }

      if (i + 1 >= args.Length)
        throw new ArgumentException($"Missing value for {name}.");

      var value = args[++i];
      switch (name)
      {
        case "--count":
          settings.Count = ParsePositive(name, value);
          break;
        case "--length":
          settings.Length = ParsePositive(name, value);
          break;
        case "--presets":
          settings.Presets = [.. SplitList(value).Select(p => Enum.Parse<CaptchaDifficulty>(p, ignoreCase: true))];
          break;
        case "--fonts":
          settings.Fonts = SplitList(value);
          break;
        case "--tesseract":
          settings.TesseractPath = value;
          break;
        case "--out":
          settings.OutputDirectory = value;
          break;
        default:
          throw new ArgumentException($"Unknown option {name}.");
      }
    }

    settings.Fonts ??= PreferredFonts.Where(f => SystemFonts.TryGet(f, out _)).ToArray() is { Length: > 0 } fonts
      ? fonts
      : [SystemFonts.Families.First().Name];
    return settings;
  }

  private static int ParsePositive(string name, string value)
    => int.TryParse(value, out var result) && result > 0 ? result : throw new ArgumentException($"{name} must be a positive integer.");

  private static string[] SplitList(string value)
    => value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
