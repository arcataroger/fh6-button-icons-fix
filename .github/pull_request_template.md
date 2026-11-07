## What does this change?

<!-- For a new wheel: the model and what you tested. For code: what and why. -->

## New wheel checklist

<!-- Delete this section if the pull request is not a new wheel. -->

- [ ] Only `profiles/<id>/profile.json` is added (format 2); `id` matches the folder name.
- [ ] Its `model` is in `catalog.json`, or the pull request adds the model there.
- [ ] Button numbers checked in Settings → Controls → Wheel, or recorded with the
      app's profile builder.
- [ ] Tested in game with the app: prompts and the Settings list show the icons.
- [ ] Screenshots attached.

## Code checklist

<!-- Delete this section if the pull request only adds a wheel. -->

- [ ] `dotnet build -c Release` and `dotnet test -c Release` pass.
- [ ] No game files (archives, XAML, textures, string tables) are committed.
- [ ] `CHANGELOG.md` updated under `[Unreleased]` for notable changes.
