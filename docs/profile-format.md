# Wheel profile format

A wheel profile tells `fh6-wheel-icons` which icon to show for each button number of
one wheel model. Profiles are plain data: adding a wheel needs no code changes.

This is format version **1**. A change that breaks existing profiles needs a new
`formatVersion`.

## Layout

Profiles live in the `profiles/` folder next to `fh6-wheel-icons.exe`, one folder per
wheel:

```text
fh6-wheel-icons.exe
profiles/
  logitech-g29/
    profile.json
    icons/
      01.png
      02.png
      ...
```

The app reads the folder when it starts. To try a new profile, add its folder and
restart the app.

## `profile.json`

```json
{
  "formatVersion": 1,
  "id": "logitech-g29",
  "name": "Logitech G29",
  "authors": ["Gabriel de Marins"],
  "buttons": {
    "1": { "label": "Cross", "icon": "icons/01.png" },
    "2": { "label": "Square", "icon": "icons/02.png" },
    "25": { "label": "PS", "icon": "icons/25.png" }
  },
  "dpad": "game"
}
```

| Field | Required | Rules |
|---|---|---|
| `formatVersion` | Yes | `1` |
| `id` | Yes | Lowercase letters, digits and `-`; must equal the folder name |
| `name` | Yes | Shown in the profile selector |
| `authors` | Yes | At least one name; every entry is a non-blank string |
| `buttons` | Yes | At least one entry; keys are button numbers `1`–`128` |
| `buttons.<n>.label` | Yes | The button's name, for example `Cross` or `Shifter 1st` |
| `buttons.<n>.icon` | Yes | Relative path to a PNG inside the profile folder |
| `dpad` | Yes | `"game"` shows the game's own D-pad icons for POV switch 1 in the Settings list; `"none"` leaves it as text |

Button numbers are the ones the game shows in Settings → Controls → Wheel
("Button N"). They are **1-based**. See
[how-it-works.md](how-it-works.md#d-map-each-physical-button-to-its-number) for how to
find them.

## Icons

- Square PNG with transparency (RGBA), at least 100×100 px. 400×400 is recommended.
- Centred art on a transparent background.
- Bold shapes and thick lines. Small prompts are only about 35–40 px on screen, so
  thin outlines break up. See
  [how-it-works.md](how-it-works.md#e-draw-the-icons).

The app resizes each icon to the game's texture sizes and encodes it; contributors only
provide the PNGs.

## Validation

The app checks every profile when it starts and lists the problems under the profile
selector. A profile with errors cannot be applied. Typical errors:

- invalid JSON or an unknown `formatVersion`;
- `id` different from the folder name;
- a button number outside `1`–`128`;
- a missing icon file, or an icon outside the profile folder;
- an icon that is not a square PNG of at least 100 px.

Only the PNG header is checked when the app starts; the full image is decoded when the
patch is built. Unknown fields are ignored, so newer optional fields do not break older
profiles.
