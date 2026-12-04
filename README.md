# SixLaborsCaptcha

[![NuGet Core](https://img.shields.io/nuget/v/SixLaborsCaptcha.Core.svg?label=SixLaborsCaptcha.Core)](https://www.nuget.org/packages/SixLaborsCaptcha.Core/)
[![NuGet MVC](https://img.shields.io/nuget/v/SixLaborsCaptcha.Mvc.Core.svg?label=SixLaborsCaptcha.Mvc.Core)](https://www.nuget.org/packages/SixLaborsCaptcha.Mvc.Core/)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)

**SixLaborsCaptcha** is a lightweight, cross-platform .NET library for generating image captchas using [SixLabors.ImageSharp](https://github.com/SixLabors/ImageSharp) and [SixLabors.ImageSharp.Drawing](https://github.com/SixLabors/ImageSharp.Drawing).

## Features

- Simple & cross-platform (Windows, Linux, and macOS)
- Compatible with Linux-based Docker containers
- Multi-targeted for **.NET 8** (`net8.0`) and **.NET 10** (`net10.0`)
- Supports both **PNG** and **JPEG** output formats with customizable fonts, colors, noise, lines, and rotation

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
dotnet add package SixLaborsCaptcha.Core --version 2.0.0
```

### SixLaborsCaptcha.Mvc.Core (ASP.NET Core)

```bash
dotnet add package SixLaborsCaptcha.Mvc.Core --version 2.0.0
```

---

## Usage

### Console App / Standalone (`SixLaborsCaptcha.Core`)

```csharp
using System.IO;
using SixLabors.ImageSharp;
using SixLaborsCaptcha.Core;

var captcha = new SixLaborsCaptchaModule(new SixLaborsCaptchaOptions
{
    DrawLines = 7,
    TextColor = [Color.Blue, Color.Black],
});

var key = Extensions.GetUniqueKey(6);
var result = captcha.Generate(key);
File.WriteAllBytes("six-labors-captcha.png", result);
```

![result](https://raw.githubusercontent.com/aliasadidev/SixLaborsCaptcha/master/samples/images/six-labors-captcha-3.png?raw=true "six-labors-captcha")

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
| `EncoderType` | `EncoderTypes` | `EncoderTypes.Png` | Output image format (`Png`, `Jpeg`) |
| `DrawLines` | `byte` | `5` | Number of random distraction lines |
| `MinLineThickness` | `float` | `0.7f` | Minimum line thickness |
| `MaxLineThickness` | `float` | `2.0f` | Maximum line thickness |
| `MaxRotationDegrees` | `byte` | `5` | Maximum text rotation angle in degrees |
| `NoiseRate` | `ushort` | `800` | Number of random noise dots |
| `NoiseRateColor` | `Color[]` | `Gray` | Candidate colors for noise dots |

> **Linux & Docker Notice (`FontFamilies`):** The default fonts (`Arial`, `Verdana`, `Times New Roman`) are installed by default on Windows. On Linux or Docker containers, configure `FontFamilies` to use an installed system font (for example, `DejaVu Sans`) or install a custom `.ttf` font.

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
