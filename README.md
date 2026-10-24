<div align="center">

<img src="docs/images/logo.png" width="96" alt="FH6 Wheel Icons logo">

# FH6 Wheel Icons

**See your wheel's real buttons in Forza Horizon 6, not "Button 3".**

[![Release](https://img.shields.io/github/v/release/marinsgabriel1997/fh6-wheel-icons?label=release)](https://github.com/marinsgabriel1997/fh6-wheel-icons/releases/latest)
[![License](https://img.shields.io/github/license/marinsgabriel1997/fh6-wheel-icons?label=license)](LICENSE)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D4)](#install)

[**Download**](https://github.com/marinsgabriel1997/fh6-wheel-icons/releases/latest) · [Supported wheels](#supported-wheels) · [Add your wheel](CONTRIBUTING.md)

<img src="docs/images/main-window.png" width="460" alt="The FH6 Wheel Icons window">

</div>

Forza Horizon 6 only has button art for gamepads and a few wheels. On any other wheel,
every prompt shows a dark circle with a number, and the controls menu lists
"Device 1: Button 3". You are left guessing which button that is.

FH6 Wheel Icons replaces those numbers with your wheel's real buttons: ✕, ○, L1, the
shifter gears, and so on. The icons show up in races, in menus and in
**Settings → Controls → Wheel**.

> **Status:** the first release is being prepared. Until it is out, the Download link
> has nothing to download.

## Supported wheels

| Wheel | Status |
| --- | --- |
| Logitech G29 | All 25 buttons and the D-pad, tested in game |

Your wheel is not here? Anyone can add it, and it takes no programming. See
[how to add your wheel](CONTRIBUTING.md#add-your-wheel), or
[ask for it](https://github.com/marinsgabriel1997/fh6-wheel-icons/issues/new?template=new-wheel.yml).

## Install

1. [Download](https://github.com/marinsgabriel1997/fh6-wheel-icons/releases/latest) the
   `fh6-wheel-icons-…-win-x64.zip` file.
2. Extract the whole zip to a folder of your choice. Keep `fh6-wheel-icons.exe` and the
   `profiles` folder together.
3. Open `fh6-wheel-icons.exe`.

There is no installer, and you don't need to install anything else. It works on
Windows 10 or 11 (64-bit) with Forza Horizon 6 from the Xbox app / Microsoft Store or
from Steam (Steam is untested).

**Windows may warn you the first time** ("Windows protected your PC"), because the app is
not digitally signed. Click **More info** and then **Run anyway**.

## Use

1. **Close Forza Horizon 6.**
2. Open FH6 Wheel Icons. It finds the game by itself.
3. Pick your wheel and click **Install icons**.

Start the game: the prompts now show your wheel's buttons.

<img src="docs/images/installed.png" width="460" alt="The window after installing the icons">

- **To undo:** close the game and click **Restore original game files**.
- **After a game update** the numbers come back. Open the app and follow what it says.
  Usually that is **Use current files as originals** and then **Install icons** again.
- **If the app can't find the game:** click **Browse…** in the **Game** card and pick
  the game's `Content` folder.

The app keeps a backup of the original files and checks every file before and after a
change. It doesn't run while the game is open, and it undoes everything if something
fails.

## Good to know

- **Only one wheel at a time.** The game tells its menus the button number, not which
  wheel is connected.
- **The controls menu only shows icons for Device 1**, the first controller the game
  lists.
- **Throttle, brake, clutch and steering stay as text.** The game has no art for them.
- **Small menu icons may have slightly rough edges**, because of how the game draws
  small images.
- **Game languages you install later** only get the icons in the controls menu after you
  install the icons again.

## Disclaimer

FH6 Wheel Icons modifies Forza Horizon 6 UI files on your computer. The
[Forza Support FAQ](https://support.forzamotorsport.net/) states that modifying game
files is not allowed. Use it at your own risk. You can restore the original files at any
time.

This project is not affiliated with or endorsed by Microsoft, Turn 10 Studios,
Playground Games or any wheel manufacturer. All trademarks belong to their owners.

## For contributors and developers

- [CONTRIBUTING.md](CONTRIBUTING.md): add a wheel, report a problem, build and test the
  code.
- [docs/how-it-works.md](docs/how-it-works.md): how the patch works, step by step.
- [docs/product.md](docs/product.md): scope, roadmap and limitations.
- [CHANGELOG.md](CHANGELOG.md): what changed in each version.

To check a download, compare `Get-FileHash .\<file>.zip` (PowerShell) with the
release's `SHA256SUMS.txt`.

## License

[MIT](LICENSE) © Gabriel de Marins
