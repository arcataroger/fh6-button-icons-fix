# Contributing to FH6 Button Icons Fix

Thanks for helping. The most useful contribution is **a mapping for another wheel**, and
it needs no programming: a mapping is a small JSON file that says which symbol each
button number shows. The app ships the icons itself.

- [Add your wheel](#add-your-wheel)
- [Report a problem](#report-a-problem)
- [Work on the code](#work-on-the-code)

## Add your wheel

### The easy way: the profile builder

1. Open FH6 Button Icons Fix with the wheel connected and click **Create profile**.
2. Press each button the app asks for, then save.
3. Click **Install icons** and check the prompts and **Settings → Controls → Wheel** in
   the game.
4. Click **Send to the developer**. It opens a
   [new mapping issue](https://github.com/marinsgabriel1997/fh6-button-icons-fix/issues/new?template=new-mapping.yml)
   with the mapping filled in. Sign in to GitHub and submit it.

The mapping is checked and added to the next version. A wheel can have several
mappings; players vote with 👍 or 👎 on each mapping's issue, and the one with the most
confirmations is shown first.

### By hand

Forza Horizon 6 shows the number of every button itself:

1. In the game, open **Settings → Controls → Wheel** and pick a custom layout.
2. Choose any action, press a physical button and note the number the row shows, for
   example `Button 3`. Numbers start at 1.
3. Repeat for every button: face buttons, paddles, shifter gears, dials, and so on.
   The D-pad shows up as `Switch 1 Up/Down/Left/Right`; set `"dpad": "game"` for it.

Then create `profiles/<your-wheel-id>/profile.json`, for example
`profiles/thrustmaster-t300-rs`:

```json
{
  "formatVersion": 2,
  "id": "thrustmaster-t300-rs",
  "model": "Thrustmaster T300 RS (PC, PS3, PS4)",
  "style": "playstation",
  "authors": ["your-github-name"],
  "gameVersion": "3.461.691.0",
  "buttons": {
    "1": "cross",
    "2": "square"
  },
  "dpad": "game"
}
```

The `id` must match the folder name, and `model` must match a name in `catalog.json`
(see below). The symbol ids and every field are in
[profile-format.md](docs/profile-format.md). The
[Logitech G29 profile](profiles/logitech-g29/profile.json) is a complete example. To
test it, copy the folder into the `profiles` folder of a release and install the icons
from the app. Open a pull request that adds only `profiles/<id>/`, and fill in the
template.

### Add a wheel model to the catalog

`catalog.json` lists every known wheel, mapped or not. Each entry has the `model`, the
`style` of its buttons, the `platforms` shown after the name, and the USB ids the app
uses to recognise the wheel:

```json
{ "model": "Logitech G29", "style": "playstation", "platforms": "PC, PS4, PS5", "usb": [{ "vid": "046d", "pid": "c24f" }] }
```

Take the USB ids (`vid` and `pid`, four hex digits each) from a public source and
mention it in the pull request, or leave `usb` empty. The name shown in the app is
`model (platforms)`, and a profile's `model` must equal it.

### New icons

The symbols live in `symbols/` and are drawn by code in `tools/make-symbols`. A
missing symbol is a code change: open an issue first. The art rules are in
[how-it-works.md](docs/how-it-works.md#e-draw-the-icons).

## Report a problem

Open a [bug report](https://github.com/marinsgabriel1997/fh6-button-icons-fix/issues/new?template=bug-report.yml).
Include the app version (at the bottom of the window), the game version (in the
**Game** card), where you got the game (Xbox app or Steam), and a screenshot.

## Work on the code

### Requirements

- Windows 10 or 11, 64-bit.
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

### Build, test and run

```powershell
dotnet build -c Release
dotnet test -c Release
dotnet run --project src/Fh6ButtonIconsFix.App -c Release
```

To publish the single-file executable:

```powershell
dotnet publish src/Fh6ButtonIconsFix.App -p:PublishProfile=win-x64 -o publish
```

By default the app keeps its state, backups and log (`logs\app.log`) in
`%LOCALAPPDATA%\fh6-button-icons-fix`. Set the environment variable `FH6BIF_DATA_DIR` to another
folder while developing.

### Structure

| Path | Contents |
| --- | --- |
| `src/Fh6ButtonIconsFix.Core` | Game-file logic: archives, textures, XAML patching, install and restore |
| `src/Fh6ButtonIconsFix.App` | The WPF window, a thin front end over Core |
| `tests/Fh6ButtonIconsFix.Core.Tests` | xUnit tests, using synthetic files only |
| `profiles/` | Wheel profiles (mappings) |
| `symbols/` | The built-in icon art, drawn by `tools/make-symbols` |
| `catalog.json` | Every known wheel model, with its style, platforms and USB ids |
| `docs/` | [Product](docs/product.md), [how it works](docs/how-it-works.md), [research notes](docs/research-notes.md), [profile format](docs/profile-format.md) |
| `plans/` | Work plans; completed ones move to `plans/done/` |

### Rules

- **Never commit game files.** That means no archives, XAML, textures or string tables
  from the game. The tool always builds the patch from the player's own install, and
  tests use synthetic files.
- Everything in the repository is written in English.
- Commits follow [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/),
  for example `feat(profiles): add Thrustmaster T300 RS mapping`.
- Notable changes go into the [CHANGELOG](CHANGELOG.md), in the
  [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) format. Versions follow
  [Semantic Versioning](https://semver.org/spec/v2.0.0.html). A new wheel profile is a
  minor version.
- The full project workflow (plans, validation, versioning and releases) is in
  [AGENTS.md](AGENTS.md).
