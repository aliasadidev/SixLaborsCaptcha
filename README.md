# SixLaborsCaptcha

[![NuGet Core](https://img.shields.io/nuget/v/SixLaborsCaptcha.Core.svg?label=SixLaborsCaptcha.Core)](https://www.nuget.org/packages/SixLaborsCaptcha.Core/)
[![NuGet MVC](https://img.shields.io/nuget/v/SixLaborsCaptcha.Mvc.Core.svg?label=SixLaborsCaptcha.Mvc.Core)](https://www.nuget.org/packages/SixLaborsCaptcha.Mvc.Core/)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)

![Motion captcha sample 1](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-1-opposite.gif)
![Motion captcha sample 2](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-2-opposite.gif)
![Motion captcha sample 3](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-3-opposite.gif)
![Motion captcha sample 4](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-4-opposite.gif)

*Motion captchas (`ApplyMotionPreset()` + `MotionStyle.OppositeScroll`): every single frame is pure noise, the text is only visible while the animation plays.*

**SixLaborsCaptcha** is a lightweight, cross-platform .NET library for generating image captchas using [SixLabors.ImageSharp](https://github.com/SixLabors/ImageSharp) and [SixLabors.ImageSharp.Drawing](https://github.com/SixLabors/ImageSharp.Drawing).

## Features

- Simple & cross-platform (Windows, Linux, and macOS)
- Compatible with Linux-based Docker containers
- Multi-targeted for **.NET 8** (`net8.0`) and **.NET 10** (`net10.0`)
- Supports both **PNG** and **JPEG** output formats with customizable fonts, colors, noise, lines, and rotation
- **Anti-AI / anti-OCR hardening**: difficulty presets (`Legacy`, `Easy`, `Medium`, `Hard`) built from composable techniques you can mix freely
- **Server-side challenge protocol**: single-use, expiring, attempt-limited challenges with HMAC-hashed answers (`ICaptchaService`)

---

## Packages

| Package | NuGet | Target Frameworks | Description |
| :--- | :--- | :--- | :--- |
| `SixLaborsCaptcha.Core` | [![NuGet](https://img.shields.io/nuget/v/SixLaborsCaptcha.Core.svg)](https://www.nuget.org/packages/SixLaborsCaptcha.Core/) | `net8.0`, `net10.0` | Core captcha generator for Console apps, Web APIs, Worker services, WinForms, etc. |
| `SixLaborsCaptcha.Mvc.Core` | [![NuGet](https://img.shields.io/nuget/v/SixLaborsCaptcha.Mvc.Core.svg)](https://www.nuget.org/packages/SixLaborsCaptcha.Mvc.Core/) | `net8.0`, `net10.0` | Dependency injection extensions (`AddSixLabCaptcha`) for ASP.NET Core MVC and Web API |

---

## Installation

### SixLaborsCaptcha.Core

```bash
dotnet add package SixLaborsCaptcha.Core --version 2.1.1
```

### SixLaborsCaptcha.Mvc.Core (ASP.NET Core)

```bash
dotnet add package SixLaborsCaptcha.Mvc.Core --version 2.1.1
```

---

## Usage

### Console App / Standalone (`SixLaborsCaptcha.Core`)

```csharp
using System.IO;
using SixLaborsCaptcha.Core;

// Motion captcha: an animated GIF where every single frame is pure noise,
// so screenshot-based AI/OCR solvers see no text. Humans read it while it plays.
var options = new SixLaborsCaptchaOptions
{
    FontFamilies = ["DejaVu Sans", "Liberation Sans", "FreeSans"], // fonts installed on your machine
}.ApplyMotionPreset();
options.MotionDirection = MotionDirection.Any; // random direction per captcha

var captcha = new SixLaborsCaptchaModule(options);

var key = Extensions.GetUniqueKey(4, 5, CaptchaAlphabets.ConfusableFree); // short, no look-alike characters
var result = captcha.Generate(key);
File.WriteAllBytes("six-labors-captcha.gif", result);
```

![result](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-motion.gif?raw=true "six-labors-captcha")

> Open the GIF in a browser: a paused frame or screenshot is supposed to look like noise.
> For a classic static PNG instead, drop `ApplyMotionPreset()` (optionally use `ApplyPreset(CaptchaDifficulty.Medium)`).

### ASP.NET Core (`SixLaborsCaptcha.Mvc.Core`)

1. Register `AddSixLabCaptcha` in `Program.cs`:

```csharp
using SixLaborsCaptcha.Mvc.Core;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddSixLabCaptcha(options =>
{
    options.DrawLines = 4;
});

var app = builder.Build();
app.MapDefaultControllerRoute();
app.Run();
```

2. Create a controller action to serve the captcha image:

```csharp
using Microsoft.AspNetCore.Mvc;
using SixLaborsCaptcha.Core;

[HttpGet]
[Route("[action]")]
public FileResult GetCaptchaImage([FromServices] ISixLaborsCaptchaModule sixLaborsCaptcha)
{
    var key = Extensions.GetUniqueKey(6);
    var imgBytes = sixLaborsCaptcha.Generate(key);
    return File(imgBytes, "image/png");
}
```

3. Render the captcha in a Razor view:

```html
<div class="text-center">
    <h1 class="display-4">Welcome to SixLaborsCaptcha</h1>
    <img src='@Url.Action("GetCaptchaImage", "Home")?v1' alt="Captcha" />
    <br />
    <img src='@Url.Action("GetCaptchaImage", "Home")?v2' alt="Captcha" />
    <br />
    <img src='@Url.Action("GetCaptchaImage", "Home")?v3' alt="Captcha" />
    <br />
    <img src='@Url.Action("GetCaptchaImage", "Home")?v4' alt="Captcha" />
</div>
```

![result](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-1.png?raw=true "six-labors-captcha")
![result](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-2.png?raw=true "six-labors-captcha")
![result](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-4.png?raw=true "six-labors-captcha")
![result](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-5.png?raw=true "six-labors-captcha")

> **Production tip:** the snippet above only renders images. To actually verify users and resist bots/AI, use
> `ICaptchaService` (registered by `AddSixLabCaptcha`), which ties every image to a single-use, expiring challenge.
> See [Protecting Against AI & OCR Solvers](#protecting-against-ai--ocr-solvers).

---

## Configuration (`SixLaborsCaptchaOptions`)

| Property | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `FontFamilies` | `string[]` | `"Arial"`, `"Verdana"`, `"Times New Roman"` | Font families used for captcha characters |
| `TextColor` | `Color[]` | `Blue`, `Black`, `Black`, `Brown`, `Gray`, `Green` | Candidate colors for characters |
| `DrawLinesColor` | `Color[]` | `Blue`, `Black`, `Black`, `Brown`, `Gray`, `Green` | Candidate colors for random lines |
| `BackgroundColor` | `Color[]` | `White` | Candidate background colors |
| `Width` | `ushort` | `180` | Output image width in pixels |
| `Height` | `ushort` | `50` | Output image height in pixels |
| `FontSize` | `byte` | `29` | Character font size |
| `FontStyle` | `FontStyle` | `FontStyle.Regular` | Font style (`Regular`, `Bold`, `Italic`, `BoldItalic`) |
| `EncoderType` | `EncoderTypes` | `EncoderTypes.Png` | Output image format (`Png`, `Jpeg`, `Gif`) |
| `DrawLines` | `byte` | `5` | Number of random distraction lines |
| `MinLineThickness` | `float` | `0.7f` | Minimum line thickness |
| `MaxLineThickness` | `float` | `2.0f` | Maximum line thickness |
| `MaxRotationDegrees` | `byte` | `5` | Maximum text rotation angle in degrees |
| `NoiseRate` | `ushort` | `800` | Number of random noise dots |
| `NoiseRateColor` | `Color[]` | `Gray` | Candidate colors for noise dots |

Anti-AI options (all disabled by default, i.e. `CaptchaDifficulty.Legacy`; see [Protecting Against AI & OCR Solvers](#protecting-against-ai--ocr-solvers)):

| Property | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `RandomFontPerCharacter` | `bool` | `false` | Pick a random font from `FontFamilies` for every character |
| `MaxCharacterRotationDegrees` | `float` | `0` | Max independent rotation (±°) per character |
| `MinCharacterScale` / `MaxCharacterScale` | `float` | `1` / `1` | Random scale range per character |
| `MaxCharacterSkewDegrees` | `float` | `0` | Max horizontal shear (±°) per character |
| `MaxBaselineJitter` | `float` | `0` | Max vertical offset (±px) per character |
| `CharacterOverlap` | `float` | `0` | Fraction (0–0.6) of each glyph overlapped by the next one |
| `CharacterSpacing` | `float` | `0` | Extra pixels after every character (keeps characters separated) |
| `WarpAmplitude` / `WarpWavelength` | `float` | `0` / `40` | Vertical sine-wave displacement (px) of the final image |
| `RippleAmplitude` | `float` | `0` | Horizontal ripple displacement (px) of the final image |
| `InterferenceCurves` | `byte` | `0` | Bézier curves drawn through the text |
| `InterferenceCurveMinThickness` / `InterferenceCurveMaxThickness` | `float` | `1.5` / `2.5` | Curve thickness range |
| `InterferenceCurvesUseTextColor` | `bool` | `true` | Use `TextColor` for curves so they can't be removed by color |
| `BackgroundGradient` / `BackgroundGradientColors` | `bool` / `Color[]` | `false` / light colors | Random linear-gradient background |
| `BackgroundTextureIntensity` | `float` | `0` | Translucent blotches and strokes on the background (0–1) |
| `DecoyCharacters` / `DecoyOpacity` / `DecoyAlphabet` | `byte` / `float` / `char[]` | `0` / `0.25` / default alphabet | Faint fake characters behind the text |
| `GaussianNoiseSigma` | `float` | `0` | Per-pixel Gaussian noise (0–255) |
| `SaltPepperRate` | `float` | `0` | Fraction of pixels replaced by black/white noise |
| `ColorJitter` | `float` | `0` | Random per-character color shift (0–1) |
| `HollowCharacterProbability` / `HollowOutlineThickness` | `float` | `0` / `2` | Chance a character is drawn as an outline only |
| `OcclusionShapes` | `byte` | `0` | Strokes/dots that cut through the characters |
| `AnimationFrames` | `byte` | `0` | Motion-only animated GIF frame count (0 = static image) |
| `AnimationFrameDelayMilliseconds` | `ushort` | `40` | Delay between frames |
| `MotionStyle` | `MotionStyle` | `StaticBackground` | Only the characters' noise moves, or `OppositeScroll` |
| `MotionDirection` | `MotionDirection` (flags) | `Any` | Allowed directions (`Down`, `Up`, `Left`, `Right`, `Vertical`, `Horizontal`, `Any`); one is picked at random per captcha |
| `MotionDotSize` / `MotionSpeed` | `byte` | `2` / `2` | Noise dot size and pixels moved per frame |
| `MotionNoiseDensity` / `MotionNoiseRefreshRate` | `float` | `0.5` / `0` | Dark-dot fraction and dots re-randomized per frame |
| `Seed` | `int?` | `null` | Reproducible output for tests. Never set in production |
| `CustomEffects` | `IList<ICaptchaEffect>` | empty | Your own post-processing stages |

Challenge options (`CaptchaServiceOptions`):

| Property | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Expiration` | `TimeSpan` | 2 minutes | Lifetime of a challenge |
| `MaxAttempts` | `int` | `1` | Answers accepted per challenge (1 = single-use) |
| `CaseSensitive` | `bool` | `false` | Case-sensitive comparison (whitespace is always ignored) |
| `MinLength` / `MaxLength` | `int` | `5` / `7` | Answer length range |
| `Alphabet` | `char[]` | `CaptchaAlphabets.ConfusableFree` | Answer characters |
| `HmacKey` | `byte[]` | random per process | Secret used to hash answers. Set it explicitly for multi-server setups |
| `InMemoryStoreCapacity` | `int` | `100000` | Max pending challenges in `InMemoryCaptchaStore` |

> **Linux & Docker Notice (`FontFamilies`):** The default fonts (`Arial`, `Verdana`, `Times New Roman`) are installed by default on Windows. On Linux or Docker containers, configure `FontFamilies` to use an installed system font (for example, `DejaVu Sans`) or install a custom `.ttf` font.

---

## Protecting Against AI & OCR Solvers

> **Be realistic:** no image captcha can *completely* stop modern vision models, and because this package is open
> source an attacker can generate unlimited labeled training images with it. The goal is **defense in depth**:
> make automated solving **unreliable and expensive** (image hardening), make every successful solve **worth very
> little** (single-use, short-lived, rate-limited challenges), and make your deployment **different from the public
> defaults** so models trained on them transfer poorly.

### 1. Difficulty presets

`Legacy` is the default and renders exactly like previous versions. Apply a preset, then override anything you want:

```csharp
var options = new SixLaborsCaptchaOptions
{
    FontFamilies = ["DejaVu Sans", "Liberation Serif", "FreeSans"], // several fonts = more variety
}.ApplyPreset(CaptchaDifficulty.Hard);

// Mix & match: tweak any individual technique after the preset.
options.DecoyCharacters = 2;
options.HollowCharacterProbability = 0.1f;

var captcha = new SixLaborsCaptchaModule(options);
```

| Preset | Sample | Notes |
| :--- | :--- | :--- |
| `Legacy` | ![legacy](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-legacy.png?raw=true) | Original look. No anti-AI techniques. |
| `Easy` | ![easy](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-easy.png?raw=true) | Per-character transforms, mild warp, one interference curve, light noise. |
| `Medium` | ![medium](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-medium.png?raw=true) | All techniques at moderate strength. Good default for most sites. |
| `Hard` | ![hard](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-hard.png?raw=true) | Aggressive. Strongest against solvers, noticeably harder for humans. |

`ApplyPreset` only changes the anti-AI settings plus `DrawLines` / `NoiseRate`; fonts, colors, size, and encoder are kept.

### 2. Motion captcha: strongest against AI screenshot solvers

Static distorted text is ultimately readable by multimodal AI models: if a human can read it, so can they.
Setting `AnimationFrames` switches to a **motion-only animated GIF**. Every single frame is uniform random noise; only
the noise inside the characters moves, so the letters "shimmer" against a still background and are visible **only
while the animation plays**. A screenshot or a single frame (what most "send the image to a vision model" bots and
browser agents capture) contains no text.

> A paused, screenshotted, or first-frame-only view (some image viewers and previews) is *supposed* to look like pure
> noise. View it animated in a browser, ideally scaled up 2× with CSS `image-rendering: pixelated`.

Motion-defined text needs **big, bold, upright letters, perfectly coherent motion, a seamless loop and short
answers** to be easy for humans. `ApplyMotionPreset()` sets all of that up (240×80, bold 52 px, separated characters, black-on-white,
slow 1 px-per-frame motion, 80 frames × 40 ms, ~60 KB):

```csharp
var options = new SixLaborsCaptchaOptions
{
    FontFamilies = ["DejaVu Sans", "Liberation Sans", "FreeSans"],
}.ApplyMotionPreset();                    // or ApplyMotionPreset(CaptchaDifficulty.Easy) for more glyph distortion

// With ICaptchaService, keep answers short:
builder.Services.AddSixLabCaptcha(
    captcha => captcha.ApplyMotionPreset(),
    challenge => { challenge.MinLength = 4; challenge.MaxLength = 5; });
```

Readability tips: show the image scaled 2× (`style="width:480px;image-rendering:pixelated"`), avoid strong distortion
presets, and keep `MotionNoiseRefreshRate` at 0. The loop is seamless in every direction when
`AnimationFrames × MotionSpeed` is at least 64 px (the preset uses 80).

Motion speed = `MotionSpeed` px per `AnimationFrameDelayMilliseconds`. To make it **slower**, lower `MotionSpeed`
(smooth; raise `AnimationFrames` to keep `AnimationFrames × MotionSpeed` ≥ 64) or raise the delay (choppier, e.g.
`AnimationFrameDelayMilliseconds = 60` for ~17 px/s). To make it faster, do the opposite.

In motion mode, glyphs are always filled (hollow glyphs and occlusion are skipped); per-character transforms, overlap,
interference curves and warp still apply. Background clutter, decoys and pixel noise are not used. Always check the
result by opening the GIF in a browser.

| Single frame (what an AI screenshot sees) | Animated (what a human sees) |
| :--- | :--- |
| pure noise | ![motion](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-motion.gif?raw=true) |

`MotionDirection` (flags): which way the letters' noise moves: `Down`, `Up`, `Left` (right to left), `Right`
(left to right), or a combination such as `Vertical`, `Horizontal`, `Down | Right`, or `Any` (default). Each captcha
picks one allowed direction at random, so attackers can't assume a fixed direction:

```csharp
var options = new SixLaborsCaptchaOptions { FontFamilies = ["DejaVu Sans"] }.ApplyMotionPreset();
options.MotionDirection = MotionDirection.Horizontal; // set after the preset
```

`MotionStyle`: `StaticBackground` (default, easiest for humans) or `OppositeScroll` (background noise scrolls the
other way: leaks less to frame differencing, but the whole image flickers and is much harder for humans to read).

Options: `AnimationFrames`, `MotionStyle`, `AnimationFrameDelayMilliseconds` (40), `MotionDotSize` (2 px), `MotionSpeed` (2 px/frame),
`MotionNoiseDensity` (0.5), `MotionNoiseRefreshRate` (0; limited dot lifetime, makes text harder to read). Output is always GIF, and
`CaptchaChallenge.ContentType` becomes `image/gif` automatically.

> **Limits:** an attacker who *targets this library* can write multi-frame analysis (frame differencing, motion tracking) that recovers the text.
> Motion mode defeats generic, off-the-shelf AI solvers. Against targeted attacks you still need the server-side
> protocol, rate limiting, and per-deployment customization below. It is also not accessible to users with
> some visual or vestibular conditions, so offer an alternative verification path.

### 3. Anti-AI techniques (all composable)

| Technique | Options | What it defeats |
| :--- | :--- | :--- |
| Per-character transforms | `RandomFontPerCharacter`, `MaxCharacterRotationDegrees`, `MinCharacterScale`, `MaxCharacterScale`, `MaxCharacterSkewDegrees`, `MaxBaselineJitter` | Template matching and models trained on uniform glyphs |
| Overlapping characters | `CharacterOverlap` | Character segmentation (the first step of most OCR pipelines) |
| Wave / ripple warp | `WarpAmplitude`, `WarpWavelength`, `RippleAmplitude` | Straight-baseline assumptions, deskewing |
| Interference curves | `InterferenceCurves`, `InterferenceCurveMinThickness`, `InterferenceCurveMaxThickness`, `InterferenceCurvesUseTextColor` | Line-removal filters and color-based separation (curves use the text colors and cross every glyph) |
| Background clutter | `BackgroundGradient`, `BackgroundGradientColors`, `BackgroundTextureIntensity` | Simple thresholding / background subtraction |
| Decoy characters | `DecoyCharacters`, `DecoyOpacity`, `DecoyAlphabet` | Vision models that "read everything" (they tend to include faint decoys in the answer) |
| Pixel noise & color jitter | `GaussianNoiseSigma`, `SaltPepperRate`, `ColorJitter` | Clean-input assumptions of OCR; per-glyph color clustering |
| Hollow glyphs & occlusion | `HollowCharacterProbability`, `HollowOutlineThickness`, `OcclusionShapes` | Filled-stroke features; parts of glyphs are cut away so the background shows through |
| Custom stages | `CustomEffects` (`ICaptchaEffect`) | Anything you invent: plug in your own post-processing on the final image |
| Reproducibility | `Seed` | Tests / evaluation only. **Never set it in production.** |

### 4. Server-side challenges (most important)

Image hardening alone is not enough. `ICaptchaService` makes each image worth one guess:

- the answer **never leaves the server** (only an HMAC-SHA256 of it is stored, compared in constant time)
- challenges are **single-use** and **expire** (default 2 minutes)
- **attempt limited** (default 1): after a wrong answer the client must fetch a **new image**
- **variable answer length** (default 5–7) from a **confusable-free alphabet** (`CaptchaAlphabets.ConfusableFree`), case-insensitive

```csharp
// Program.cs
builder.Services.AddSixLabCaptcha(
    captcha => captcha.ApplyPreset(CaptchaDifficulty.Medium),
    challenge =>
    {
        challenge.Expiration = TimeSpan.FromMinutes(2);
        challenge.MaxAttempts = 1;
        challenge.MinLength = 5;
        challenge.MaxLength = 7;
    });
```

```csharp
public class CaptchaController(ICaptchaService captcha) : Controller
{
    [HttpGet("api/captcha")]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var challenge = await captcha.CreateChallengeAsync(ct);
        return Ok(new { challenge.Id, Image = challenge.ToDataUrl(), challenge.ExpiresAt });
    }

    [HttpPost("api/captcha/validate")]
    public async Task<IActionResult> Validate(string id, string answer, CancellationToken ct)
    {
        var result = await captcha.ValidateAsync(id, answer, ct);
        return Ok(new { result.IsValid, result.RequiresNewChallenge });
    }
}
```

Without ASP.NET Core, create it directly: `new CaptchaService(module, new InMemoryCaptchaStore(), new CaptchaServiceOptions())`.

**Multiple servers:** register an `IDistributedCache` (Redis, SQL Server, ...), call `services.AddSixLabCaptchaDistributedStore()`,
and set the same secret `CaptchaServiceOptions.HmacKey` (32+ random bytes from your secret store) on every node.
`IDistributedCache` has no atomic get-and-delete, so under concurrent requests for the same challenge its single-use
guarantee is best-effort. For strict guarantees, implement `ICaptchaStore` with atomic operations (e.g. Redis `GETDEL` / a Lua script).

### 5. Rate limiting

Throttle captcha endpoints per client with the built-in ASP.NET Core rate limiter (see [the sample](samples/AspNetCoreWebAppSample/Startup.cs)):

```csharp
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("captcha", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ClientPartitionKey(ctx), // IPv4 address, or the IPv6 /64 prefix (see the sample)
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
});
app.UseForwardedHeaders(); // behind a proxy: configure KnownProxies/KnownNetworks
app.UseRateLimiter();
// [EnableRateLimiting("captcha")] on the captcha actions
```

> Don't key the limit on the raw IP string: an IPv6 client controls a whole /64 (billions of addresses), so
> per-address limits are trivial to bypass. Behind a reverse proxy, configure forwarded headers or every user
> shares the proxy's single limit. Also cap overall concurrency (`GlobalLimiter`) so rendering can't exhaust the CPU.

### 6. Hardening checklist

- **Be different from the defaults.** Use your own fonts (several, including unusual `.ttf` files), colors, and tweaked
  option values. Public models and datasets are built from the defaults.
- **Never** put the answer (or anything derived from it) in cookies, hidden fields, URLs, or client-side code.
- Never serve images that are not tied to a stored challenge (an endless image endpoint is free training data).
- Combine with cheap invisible signals: a **honeypot** form field, a **minimum time-to-submit**, and, for high-value
  forms, **proof-of-work** or a risk-based check.
- Monitor the success rate: a sudden rise usually means a solver has adapted; change fonts or settings.
- Keep humans in mind: `Hard` costs usability. Image captchas are not accessible to blind users, so offer an alternative
  verification path (e.g. email) where required.

### 7. Measuring solver resistance

`tools/SixLaborsCaptcha.Evaluation` generates a reproducible dataset per preset, runs **Tesseract OCR** on it (raw and
after an "attacker" preprocessing step: grayscale, median denoise, upscale, binarize), and can export the images with a
`labels.csv` so you can benchmark any other solver, such as your own vision-model or CNN pipeline:

```bash
# Requires tesseract (apt-get install tesseract-ocr / brew install tesseract)
dotnet run --project tools/SixLaborsCaptcha.Evaluation -- --count 200 --out ./captcha-eval
# Motion GIFs (OCR sees the first frame, like a screenshot)
dotnet run --project tools/SixLaborsCaptcha.Evaluation -- --count 200 --motion --presets Legacy --out ./captcha-eval-motion
```

Sample result (200 images per preset, Tesseract 5.5):

| Preset | Solved (raw OCR) | Char accuracy (raw) | Solved (preprocessed) | Char accuracy (preprocessed) |
| ---: | ---: | ---: | ---: | ---: |
| Legacy | 0% | 1% | 1% | 4% |
| Easy | 0% | 0% | 0% | 4% |
| Medium | 0% | 0% | 0% | 3% |
| Hard | 0% | 0% | 0% | 2% |

Classic OCR already fails on every preset. The real threats are **multimodal LLMs** and **CNNs trained on images
generated by this library**, which is why the stronger presets, per-deployment customization, and the server-side
protocol matter. Use the exported dataset to measure your own configuration against those solvers.

---

## Running on Linux / Docker

### Option 1: Use an installed system font (e.g., `DejaVu Sans`)

Install a standard Linux font package (in your Dockerfile or host):

```bash
apt-get update && apt-get install -y fonts-dejavu-core
```

Then configure `FontFamilies`:

```csharp
builder.Services.AddSixLabCaptcha(options =>
{
    options.FontFamilies = ["DejaVu Sans"];
});
```

### Option 2: Install a custom `.ttf` font

1. Download and copy a `.ttf` font into one of Linux's font directories (`~/.fonts/`, `/usr/local/share/fonts/`, or `/usr/share/fonts/`):

```bash
wget -O ~/Downloads/marlboro.zip https://www.1001freefonts.com/d/3761/marlboro.zip
unzip -p ~/Downloads/marlboro.zip Marlboro.ttf > ~/Downloads/Marlboro.ttf
rm ~/Downloads/marlboro.zip
mkdir -p ~/.fonts
cp ~/Downloads/Marlboro.ttf ~/.fonts/
```

2. Configure the service to use that font family:

```csharp
builder.Services.AddSixLabCaptcha(options =>
{
    options.FontFamilies = ["Marlboro"];
});
```

![linux-result](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-6.png?raw=true "six-labors-captcha-linux")

---

## Development & Running Tests

```bash
dotnet restore SixLaborsCaptcha.sln
dotnet format SixLaborsCaptcha.sln --verify-no-changes --no-restore
dotnet build SixLaborsCaptcha.sln --configuration Release --no-restore
dotnet test SixLaborsCaptcha.sln --configuration Release --no-build
```

To auto-format code and apply `.editorconfig` style fixes locally:

```bash
dotnet format SixLaborsCaptcha.sln
```

---

## What's New

### Version 2.1.1 - Dec 4, 2026
#### Security
* `InMemoryCaptchaStore`: O(1) oldest-first eviction at capacity (previously a full scan + sort on every save, which a flood of requests could exploit)
* Sample & docs: rate limiting keyed on the IPv4 address / IPv6 /64 prefix (per-address IPv6 limits were trivially bypassable), forwarded-headers support behind proxies, and a global concurrency cap on rendering
* CI: build/test job is read-only; only a master-push-only publish job can request the NuGet trusted-publishing token

### Version 2.1.0 - Dec 4, 2026
#### Add
* Anti-AI / anti-OCR hardening with composable options and `CaptchaDifficulty` presets (`Legacy`, `Easy`, `Medium`, `Hard`) via `SixLaborsCaptchaOptions.ApplyPreset`
* Per-character rotation/scale/skew/jitter and random font, overlapping characters, wave/ripple warp, Bézier interference curves, gradient/texture backgrounds, decoy characters, Gaussian & salt-and-pepper noise, color jitter, hollow glyphs, occlusion
* Motion-only animated GIF captchas (`AnimationFrames`, `MotionStyle`, `MotionDirection`, `ApplyMotionPreset()`): every single frame is pure noise, text is visible only in motion
* `EncoderTypes.Gif` and `CharacterSpacing` (keeps characters separated)
* XML documentation for the whole public API
* `ICaptchaEffect` extension point (`CustomEffects`) and `Seed` for reproducible output
* `ICaptchaService` / `CaptchaService`: single-use, expiring, attempt-limited challenges with HMAC-hashed answers
* `ICaptchaStore` with `InMemoryCaptchaStore` and `DistributedCacheCaptchaStore` (`AddSixLabCaptchaDistributedStore`)
* `Extensions.GetUniqueKey(minSize, maxSize[, chars])` and `CaptchaAlphabets.ConfusableFree`
* `tools/SixLaborsCaptcha.Evaluation` OCR benchmark / dataset exporter
#### Fix
* `Generate` is now thread-safe (removed shared `Random` / parallel drawing on one image)
* Whole-text rotation no longer clips characters at the image edges
* `GetUniqueKey` no longer has modulo bias

### Version 2.0.0
#### Breaking Changes
* Multi-target **.NET 8 (`net8.0`)** and **.NET 10 (`net10.0`)**
* Drop end-of-life `.NET 6` support

#### Update
* Upgrade `SixLabors.ImageSharp` to `3.2.1` and `SixLabors.ImageSharp.Drawing` to `2.2.0` (resolving all known NuGet security advisories)
* Update `Microsoft.Extensions.DependencyInjection` and `Microsoft.Extensions.Options` dependencies to `8.0.0` (`net8.0`) and `10.0.0` (`net10.0`)
* Add unit test projects for `SixLaborsCaptcha.Core` and `SixLaborsCaptcha.Mvc.Core`
* Configure `dotnet format` and enforce `.editorconfig` code style rules in build and CI
* Modernize GitHub Actions CI/CD workflow with automated formatting and testing across `.NET 8` and `.NET 10`

### Version 1.0.0 - March 13, 2024
#### Update
* Upgrade `SixLabors.ImageSharp.*` packages
* Drop support for .NET Standard
* Support .NET 8

### Version 0.2.2 - Sep 26, 2022
#### Fix
* Fixed a bug in draw lines feature

### Version 0.2.1 - Jul 22, 2022
#### Add
* Add `BackgroundColor` option
#### Fix
* Fixed a typo (`Extentions` renamed to `Extensions`)

### Version 0.2.0 - Apr 22, 2022
#### Change
* Upgrade `SixLabors.ImageSharp` to `2.1.1`
* **⚠ WARNING: This version is incompatible with the previous version of `SixLabors.ImageSharp` 1.0.0+**

### Version 0.1.5 - Mar 30, 2022
#### Fix
* Update README file

### Version 0.1.4 - Mar 30, 2022
#### Fix
* Use `DrawLinesColor` instead of `TextColor` in creating random lines (#2 by @NK201)

### Version 0.1.3 - Oct 8, 2021
#### Add
* Add `NoiseRateColor` / `NoiseRate` options
* Add `MinLineThickness` / `MaxLineThickness` options
#### Change
* Improve rendering speed
* Improve captcha image security

---

## License

Licensed under the [Apache License 2.0](LICENSE).
