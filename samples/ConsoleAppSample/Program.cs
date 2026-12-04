using System.IO;
using SixLabors.ImageSharp;
using SixLaborsCaptcha.Core;

var slc = new SixLaborsCaptchaModule(new SixLaborsCaptchaOptions
{
  DrawLines = 5,
  TextColor = [Color.Gray],
  DrawLinesColor = [Color.Gray, Color.Black, Color.DarkGrey, Color.SlateGray],
});

for (var i = 0; i < 10; i++)
{
  var key = Extensions.GetUniqueKey(6);
  var result = slc.Generate(key);
  File.WriteAllBytes($"six-labors-captcha-{i}.png", result);
}
