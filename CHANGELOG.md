# Changelog

All notable changes to this project are recorded in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the
project uses [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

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
