<div align="center">

# fh6-wheel-icons

*Forza Horizon 6 wheel button icons*

**See your wheel's real buttons in Forza Horizon 6, not "Button 3".**

[![Release](https://img.shields.io/github/v/release/marinsgabriel1997/fh6-wheel-icons?label=release)](https://github.com/marinsgabriel1997/fh6-wheel-icons/releases/latest)
[![License](https://img.shields.io/github/license/marinsgabriel1997/fh6-wheel-icons?label=license)](LICENSE)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D4)](#installation)

[Download](https://github.com/marinsgabriel1997/fh6-wheel-icons/releases/latest) · [Changelog](CHANGELOG.md) · [Documentation](docs/product.md)

</div>

Forza Horizon 6 only knows the button art of gamepads and a few wheels. On any other
racing wheel, every prompt shows a dark circle with a number, and the controls menu
lists "Device 1: Button 3". You are left guessing which button is number 3.

fh6-wheel-icons patches the game's UI so prompts show the actual buttons of your wheel:
✕, ○, L1, the shifter gears, and so on. Each wheel is a profile contributed by the
community, starting with the Logitech G29.

> **Status: in development.** There is no release yet. The G29 patch has been validated
> in game by hand, and the first test build of the tool is being checked. See the
> [roadmap](#roadmap).

## Features

The first release is planned to include:

- **Pick your wheel and apply:** a small launcher with your wheel profile, **Apply icons**
  and **Restore**.
- **Icons everywhere the game shows a button:** gameplay prompts, menu bars and the
  Settings → Controls → Wheel list, including the D-pad.
- **Built from your own game files:** nothing from the game is shipped or downloaded.
- **Safe to undo:**
  - backups of the originals;
  - SHA-256 checks on every file;
  - nothing runs while the game is open;
  - automatic rollback on failure.
- **Community wheel profiles:** add your wheel with a pull request, no code required.

## Supported wheels

| Wheel | Status |
| --- | --- |
| Logitech G29 | All 25 buttons validated in game (manual patch) |

Your wheel is not here? See [Add your wheel](#add-your-wheel).

## Installation

There is no release yet. When there is, it will be a zip with `fh6-wheel-icons.exe` and
the `profiles` folder. Extract both to the same folder: no installer and no runtime to
install.

Requires Windows 10 or 11, 64-bit, and Forza Horizon 6 from the Microsoft Store / Xbox
app or Steam.

The executable will not be digitally signed, so Windows SmartScreen will warn when you
run it: use **More info** › **Run anyway**. To check the download, compare the output of
`Get-FileHash .\<file>.zip` (PowerShell) with the release's `SHA256SUMS.txt`.

## How to use

1. Close Forza Horizon 6.
2. Open fh6-wheel-icons, pick your wheel and click **Apply icons**.
3. Start the game.

To go back to the original game files, close the game and click **Restore**. After a
game update, apply the icons again.

### Known limitations

- **Only one wheel profile at a time.** The game tells its UI the button number, not
  which wheel is connected.
- **The controls menu only shows icons for Device 1**, the first controller the game
  lists.
- **Throttle, brake, clutch and steering stay as text.** The game has no art for axes.
- **Small menu icons have slightly rough edges**, because of how the game draws small
  images.
- **Game updates remove the patch.** A file verification in the Xbox app or Steam does
  too. Apply it again.

## Disclaimer

fh6-wheel-icons modifies Forza Horizon 6 UI files on your computer. The
[Forza Support FAQ](https://support.forzamotorsport.net/) states that modifying game
files is not allowed. Use it at your own risk.

This project is not affiliated with or endorsed by Microsoft, Turn 10 Studios,
Playground Games or Logitech. All trademarks belong to their owners.

## Add your wheel

Profiles are data: a map from the game's button numbers to icons, plus the icon images.
Finding which physical button is which number only takes the game's own controls menu,
and an AI assistant (Claude, Codex) can help you draw the icons. The contributor guide
arrives with the profile format. Until then:

- [docs/how-it-works.md](docs/how-it-works.md) explains the whole process, from finding
  the game files to restoring them.
- [docs/research-notes.md](docs/research-notes.md) records everything learned so far.

## Roadmap

- **First release (0.1.0):** the launcher, the profile format and the G29
  profile.
- **Contributor guide** and issue and PR templates for new wheels.
- **Axis icons** for throttle, brake, clutch and steering.

Out of scope, for now: gameplay or force-feedback changes, automatic wheel detection,
and consoles. Details in [docs/product.md](docs/product.md#out-of-scope).

## Development

Planned stack: C# and .NET 10 with WPF, published as a self-contained single-file
executable. The solution is created in plan 002; until then the repository holds the
research and the project rules.

### Structure

| Path | Contents |
| --- | --- |
| `docs/product.md` | Scope, planned architecture, wheel profiles and limitations |
| `docs/how-it-works.md` | The patch process, end to end |
| `docs/research-notes.md` | Findings, test results and open issues about the game's UI |
| `plans/` | Active work plans; completed ones move to `plans/done/` |

## Contributing

- Commits follow [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/),
  for example `feat(profiles): add Thrustmaster T300 profile`.
- Notable changes go into the [CHANGELOG](CHANGELOG.md), in the
  [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) format. Versions follow
  [Semantic Versioning](https://semver.org/spec/v2.0.0.html).
- The workflow (plans, validation, versioning and releases) is in [AGENTS.md](AGENTS.md).

## License

[MIT](LICENSE) © Gabriel de Marins
