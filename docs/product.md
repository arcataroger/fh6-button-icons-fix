# Product

This document guides the scope of `fh6-wheel-icons`. It describes the intended product.
The first version is implemented in plan 002 and has not been released yet. The patch it
applies is described in [research-notes.md](research-notes.md) and
[how-it-works.md](how-it-works.md).

## Problem

Forza Horizon 6 only has button art for gamepads and a few wheels. Any other racing
wheel is treated as a generic controller:

- In-game prompts show a dark circle with a **button number** ("press 3 to…").
- Settings → Controls → Wheel lists bindings as text ("Device 1: Button 3").

The player has to remember which physical button is number 3. The game offers no way
to change this.

## Product

A small Windows tool that patches the game's UI so prompts show the real buttons of the
player's wheel.

- **Launcher:** one window with a wheel profile selector and two actions:
  - **Apply icons** builds the patch from the player's own game files and installs it.
  - **Restore** puts back the original files.
- **Status:** the window shows whether the game folder is original, patched (and with
  which profile), or in an unknown state, such as after a game update.
- **Safety:**
  - The originals are backed up before the first change.
  - Every file is verified by SHA-256.
  - Nothing runs while the game is open.
  - Any failure rolls back.
- **Wheel profiles:** each supported wheel is a profile contributed by the community
  through pull requests. The Logitech G29 is the first one.
- **Unknown state:** if the game files match no known hash (usually after a game
  update) and carry no trace of the patch, the window offers
  **Use current files as originals**, with confirmation. If they still carry the patch,
  it asks the player to verify the game files in the Xbox app or Steam.
- **Game detection:** the Xbox app and Steam installs are found automatically; the
  player can also browse to the folder. Steam is untested.
- **Backups and state** are kept in `%LOCALAPPDATA%\fh6-wheel-icons\`, grouped by game
  version.
- **Languages:** the Settings list is patched for every game language installed when the
  patch is applied, using the game's own string tables.
- **Distribution:** a zip on GitHub Releases (`fh6-wheel-icons-X.Y.Z-win-x64.zip`) with
  a self-contained single-file `.exe` and the `profiles/` folder, plus
  `SHA256SUMS.txt`. No installer and no runtime to install. The exe is not code-signed,
  so Windows SmartScreen warns on first run.

## Wheel profiles

A profile describes one wheel model:

- its name and id;
- the map from the game's button numbers (1-based) to icons;
- the icon art: one 400×400 PNG per button, following the art rules in
  [how-it-works.md](how-it-works.md#e-draw-the-icons);
- optionally, D-pad directions and, in the future, axis icons.

The format is defined in [profile-format.md](profile-format.md). Profiles are folders
inside `profiles/` next to the exe, so contributors need no code changes, and a new
profile can be tried without a new release. The contributor guide will explain how to find each
button's number in the game and how to draw the icons. An AI assistant such as Claude or
Codex can help with both.

## Planned architecture

| Part | Responsibility |
|---|---|
| Core library | Locate the game install, back up and verify files, read and rewrite the game ZIP archives (order, CRC, 4096-byte alignment), patch the UI XAML, encode icons to `.swatchbin` (BC7), install, restore |
| WPF app | The launcher window over Core |
| Tests | xUnit tests for Core, using synthetic archives and textures, never game files |
| Profiles | Data folders, one per wheel, with the button map and icons |

Stack: C# / .NET 10 LTS, WPF, published as a self-contained single-file exe for
`win-x64`. Core uses BCnEncoder.NET for BC7 encoding and StbImageSharp for PNG
decoding, both managed libraries inside the exe. There is no CLI.

## Known limitations

These come from how the game's UI works and are documented in
[research-notes.md](research-notes.md):

- **One profile at a time.** The UI only sees button numbers, not the wheel model.
- **Device 1 only** in the Settings list.
- **No pedal or steering icons yet.** The game has no art for axes.
- **Slightly rough icon edges** on small menu prompts.
- **Languages installed later** are not covered until the patch is applied again.
- **Game updates remove the patch.** A file verification in the Xbox app or Steam does
  too, and so does a reinstall. The player applies it again.
- **Modifying game files is against the Forza FAQ.** The tool must say so clearly.

## Out of scope

- Shipping any game file, or downloading game data.
- Changing anything other than the button prompt icons: no gameplay, controls or
  force-feedback changes.
- Detecting the wheel model automatically from USB.
- Platforms other than Windows; consoles are not supported.

## Roadmap

1. **Plan 002 — the tool.** The .NET solution, the Core patch pipeline, the launcher,
   the profile format, the G29 profile, CI, and the first release (0.1.0).
2. **Contributor guide.** How to map a wheel and draw its icons, plus issue and PR
   templates for new wheels.
3. **Axis icons** for throttle, brake, clutch and steering, defined per profile.
4. **Profile builder in the app (idea, not planned).** The player presses each wheel
   button, the app shows its number (read through the Windows game controller API, no
   driver), and the player picks an icon from a built-in set, such as PlayStation- and
   Xbox-style symbols drawn for the project or the game's own gamepad prompts read
   from the install. The result is saved as a normal profile that can also become a
   pull request. To check first: that the Windows button numbers match the game's,
   using the known G29 map.
