# Changelog

All notable changes to this project are recorded in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the
project uses [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.2.0] - 2026-10-24

### Added

- A first-time confirmation that explains the Forza FAQ warning before the first
  install. A short reminder stays at the bottom of the window.
- A contributor guide (`CONTRIBUTING.md`) that shows how to add a wheel without
  programming, plus issue templates for new wheels and bug reports.

### Changed

- The window has a new look: a dark theme, the FH6 Wheel Icons logo and app icon, a large
  status in plain words, and one main button that changes with the situation. The game
  folder, store, version and backups are shown in a compact **Game** card.
- The main button sits in the status at the top, so it is always visible. On a wide
  window the wheel's icons fill a second column.
- The README now walks players through installing and using the app in three steps.

## [0.1.0] - 2026-10-24

### Added

- The fh6-wheel-icons launcher: pick a wheel profile, then **Apply icons** or
  **Restore**. It finds the game in the Xbox app or Steam (or a folder you pick), shows
  whether the game files are original or patched, backs up the originals, checks every
  file by SHA-256, refuses to run while the game is open and rolls back on failure.
- The patch is built from your own game files: wheel icons in gameplay and menu
  prompts, and in the Settings → Controls → Wheel list for every installed game
  language, including the D-pad.
- After a game update, **Use current files as originals** lets you apply the icons
  again.
- Wheel profile format (`profiles/<id>/profile.json` plus PNG icons), and the Logitech
  G29 profile with all 25 buttons.
- Research notes on how Forza Horizon 6 draws wheel button prompts, and a step-by-step
  guide to the patch process, from finding the game files to restoring them.
- Project foundation: README, license, agent instructions and the
  planning workflow.
