namespace AspNetCoreWebAppSample;

public static class SampleFonts
{
  private static readonly string[] Preferred =
    ["Arial", "ubuntu", "Times New Roman", "DejaVu Sans", "DejaVu Serif", "Liberation Sans", "Liberation Serif", "FreeSans"];

  /// <summary>Installed fonts from <see cref="Preferred"/>, so the sample runs on Windows, Linux and Docker alike.</summary>
  public static string[] Available { get; } = Preferred.Where(name => SystemFonts.TryGet(name, out _)).ToArray() is { Length: > 0 } fonts
    ? fonts
    : [SystemFonts.Families.First().Name];
}
