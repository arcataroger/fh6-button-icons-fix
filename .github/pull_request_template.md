## What does this change?

<!-- For a new wheel: the model and what you tested. For code: what and why. -->

## New wheel checklist

<!-- Delete this section if the pull request is not a new wheel. -->

- [ ] Only `profiles/<id>/` is added; `id` matches the folder name.
- [ ] One 400×400 PNG with a transparent background per button, drawn by me (no
      manufacturer or game art).
- [ ] Button numbers checked in Settings → Controls → Wheel.
- [ ] Tested in game with the app: prompts and the Settings list show the icons.
- [ ] Screenshots attached.

## Code checklist

<!-- Delete this section if the pull request only adds a wheel. -->

- [ ] `dotnet build -c Release` and `dotnet test -c Release` pass.
- [ ] No game files (archives, XAML, textures, string tables) are committed.
- [ ] `CHANGELOG.md` updated under `[Unreleased]` for notable changes.
