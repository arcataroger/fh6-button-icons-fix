# Contributing to FH6 Wheel Icons

Thanks for helping. The most useful contribution is **support for another wheel**, and
it needs no programming: a wheel is a folder with a small JSON file and some PNG images.

- [Add your wheel](#add-your-wheel)
- [Report a problem](#report-a-problem)
- [Work on the code](#work-on-the-code)

## Add your wheel

You need the wheel, Forza Horizon 6, and an image editor (or an AI assistant that can
draw simple icons).

### 1. Find each button's number

Forza Horizon 6 shows the number of every button itself, so no extra tool is needed.

1. In the game, open **Settings → Controls → Wheel** and pick a custom layout.
2. Choose any action, press a physical button and note the number the row shows, for
   example `Button 3`. Numbers start at 1.
3. Repeat for every button: face buttons, paddles, shifter gears, dials, and so on.
   The D-pad shows up as `Switch 1 Up/Down/Left/Right`, not as button numbers. You
   don't need to map it.

Write it down as a simple list, for example `Circle → Button 3`. An AI assistant such as
Claude or Codex can turn that list into the profile for you. The
[Logitech G29 map](docs/research-notes.md#g29-button-map) is a complete example.

### 2. Draw the icons

Draw one **400×400 PNG with a transparent background** per button.

- Draw a centred dark disc with the symbol or label on top, like ✕, `R1`, `+` or `3`
  for a gear. The [G29 icons](profiles/logitech-g29/icons) show the style.
- Use bold shapes and thick lines. In menus the game draws icons at only about 35–40
  px, so thin lines and outlines break up. Leave out the outer ring.
- Use your own art. Don't copy logos or images that belong to the wheel's manufacturer
  or to the game.

More details are in [how-it-works.md](docs/how-it-works.md#e-draw-the-icons).

### 3. Create the profile

Copy `profiles/logitech-g29` to `profiles/<your-wheel-id>`, for example
`profiles/thrustmaster-t300`, and edit `profile.json`:

```json
{
  "formatVersion": 1,
  "id": "thrustmaster-t300",
  "name": "Thrustmaster T300",
  "authors": ["Your Name"],
  "buttons": {
    "1": { "label": "Cross", "icon": "icons/01.png" },
    "2": { "label": "Square", "icon": "icons/02.png" }
  },
  "dpad": "game"
}
```

The `id` must match the folder name. Every field is described in
[profile-format.md](docs/profile-format.md).

### 4. Test it in the game

1. Download the latest release and extract it.
2. Copy your profile folder into its `profiles` folder.
3. Open FH6 Wheel Icons, pick your wheel and click **Install icons**. If the profile
   has a mistake, the app lists it under the wheel selector.
4. Start the game and check the prompts and **Settings → Controls → Wheel**.
5. Take a screenshot or two: they help the review.

### 5. Open a pull request

Add your profile folder in a pull request and fill in the template. Only your
`profiles/<id>/` folder should change. If you prefer not to use Git, open a
[new wheel issue](https://github.com/marinsgabriel1997/fh6-wheel-icons/issues/new?template=new-wheel.yml)
and attach the button list and the icons; someone can turn it into a pull request.

## Report a problem

Open a [bug report](https://github.com/marinsgabriel1997/fh6-wheel-icons/issues/new?template=bug-report.yml).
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
dotnet run --project src/Fh6WheelIcons.App -c Release
```

To publish the single-file executable:

```powershell
dotnet publish src/Fh6WheelIcons.App -p:PublishProfile=win-x64 -o publish
```

By default the app keeps its state and backups in `%LOCALAPPDATA%\fh6-wheel-icons`. Set
the environment variable `FH6WI_DATA_DIR` to another folder while developing.

### Structure

| Path | Contents |
| --- | --- |
| `src/Fh6WheelIcons.Core` | Game-file logic: archives, textures, XAML patching, install and restore |
| `src/Fh6WheelIcons.App` | The WPF window, a thin front end over Core |
| `tests/Fh6WheelIcons.Core.Tests` | xUnit tests, using synthetic files only |
| `profiles/` | Wheel profiles |
| `docs/` | [Product](docs/product.md), [how it works](docs/how-it-works.md), [research notes](docs/research-notes.md), [profile format](docs/profile-format.md) |
| `plans/` | Work plans; completed ones move to `plans/done/` |

### Rules

- **Never commit game files.** That means no archives, XAML, textures or string tables
  from the game. The tool always builds the patch from the player's own install, and
  tests use synthetic files.
- Everything in the repository is written in English.
- Commits follow [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/),
  for example `feat(profiles): add Thrustmaster T300 profile`.
- Notable changes go into the [CHANGELOG](CHANGELOG.md), in the
  [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) format. Versions follow
  [Semantic Versioning](https://semver.org/spec/v2.0.0.html). A new wheel profile is a
  minor version.
- The full project workflow (plans, validation, versioning and releases) is in
  [AGENTS.md](AGENTS.md).
