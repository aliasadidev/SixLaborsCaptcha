var slc = new SixLaborsCaptchaModule(new SixLaborsCaptchaOptions
{
  FontFamilies = ["Ubuntu", "DejaVu Sans", "FreeSans"],
  TextColor = [Color.DarkBlue, Color.DarkRed, Color.DarkGreen, Color.Black],
}.ApplyPreset(CaptchaDifficulty.Easy));

// Optional overrides after the preset (make your deployment differ from the public defaults):
// e.g. CharacterOverlap = 0.18f, InterferenceCurves = 3, DecoyCharacters = 4, WarpAmplitude = 2.3f

// Strongest against AI: motion-only animated GIF. Every single frame is pure noise; the text is only visible while it plays.
// ApplyMotionPreset: big bold letters, slow coherent motion, seamless loop. Keep answers short (4-5 characters).
// Open the .gif files in a browser (a screenshot or paused frame is supposed to look like pure noise).
var motionOptions = new SixLaborsCaptchaOptions
{
  FontFamilies = ["Ubuntu", "DejaVu Sans", "FreeSans"],
}.ApplyMotionPreset();

// Direction of the letters' motion, picked at random per captcha from the allowed flags (set AFTER the preset):
//   MotionDirection.Any (preset default), .Vertical (up/down), .Horizontal (left/right),
//   or a single one: .Down, .Up, .Left (right to left), .Right (left to right). Combine with |, e.g. .Down | .Right.
motionOptions.MotionDirection = MotionDirection.Any;
var motion = new SixLaborsCaptchaModule(motionOptions);

// Opposite scroll: the background noise moves in the opposite direction to the letters' noise.
// Harder for frame-comparison attacks (see the security report), but the whole image flickers, so it is harder to read.
// Set MotionStyle AFTER ApplyMotionPreset(), because the preset resets it to StaticBackground.
var oppositeOptions = new SixLaborsCaptchaOptions
{
  FontFamilies = ["Ubuntu", "DejaVu Sans", "FreeSans"],
}.ApplyMotionPreset();
oppositeOptions.MotionStyle = MotionStyle.OppositeScroll;
oppositeOptions.MotionDirection = MotionDirection.Up; // letters move left or right, background the other way
var oppositeMotion = new SixLaborsCaptchaModule(oppositeOptions);

for (var i = 0; i < 10; i++)
{
  var key = Extensions.GetUniqueKey(5, 7, CaptchaAlphabets.ConfusableFree); // variable length, no look-alike characters
  File.WriteAllBytes($"six-labors-captcha-{i}.png", slc.Generate(key));

  var motionKey = Extensions.GetUniqueKey(4, 5, CaptchaAlphabets.ConfusableFree);
  File.WriteAllBytes($"six-labors-captcha-{i}.gif", motion.Generate(motionKey));

  var oppositeKey = Extensions.GetUniqueKey(4, 5, CaptchaAlphabets.ConfusableFree);
  File.WriteAllBytes($"six-labors-captcha-{i}-opposite.gif", oppositeMotion.Generate(oppositeKey));
  // Console.WriteLine($"six-labors-captcha-{i}.png = {key}, six-labors-captcha-{i}.gif = {motionKey}");
}
