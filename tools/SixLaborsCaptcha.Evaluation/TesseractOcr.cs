namespace SixLaborsCaptcha.Evaluation;

public sealed class TesseractOcr
{
  private readonly string _executable;

  private TesseractOcr(string executable, string version)
  {
    _executable = executable;
    Version = version;
  }

  public string Version { get; }

  public static async Task<TesseractOcr> TryCreateAsync(string executable)
  {
    try
    {
      var (exitCode, output) = await RunAsync(executable, ["--version"], default);
      return exitCode == 0 ? new TesseractOcr(executable, output.Split('\n')[0].Trim()) : null;
    }
    catch (System.ComponentModel.Win32Exception)
    {
      return null;
    }
  }

  public async Task<string> RecognizeAsync(byte[] image, string whitelist, System.Threading.CancellationToken cancellationToken)
  {
    var path = Path.Combine(Path.GetTempPath(), $"sixlabors-captcha-eval-{Guid.NewGuid():N}.png");
    await File.WriteAllBytesAsync(path, image, cancellationToken);
    try
    {
      // --psm 7: treat the image as a single text line, which is the most favourable mode for captchas.
      var (_, output) = await RunAsync(_executable, [path, "stdout", "--psm", "7", "-c", $"tessedit_char_whitelist={whitelist}"], cancellationToken);
      return output.Trim();
    }
    finally
    {
      File.Delete(path);
    }
  }

  private static async Task<(int ExitCode, string Output)> RunAsync(string executable, string[] arguments, System.Threading.CancellationToken cancellationToken)
  {
    var startInfo = new ProcessStartInfo(executable)
    {
      RedirectStandardOutput = true,
      RedirectStandardError = true,
      UseShellExecute = false,
    };
    foreach (var argument in arguments)
      startInfo.ArgumentList.Add(argument);

    using var process = Process.Start(startInfo) ?? throw new InvalidOperationException($"Could not start {executable}.");
    var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
    _ = process.StandardError.ReadToEndAsync(cancellationToken);
    await process.WaitForExitAsync(cancellationToken);
    return (process.ExitCode, await stdout);
  }
}
