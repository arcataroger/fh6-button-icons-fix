# Wheel profile format

A wheel profile tells `fh6-button-icons-fix` which symbol to show for each button number
of one wheel model. Profiles are plain data: adding a wheel needs no code changes, and
no art. The app ships the symbol art itself.

This is format version **2**. Format 1 (one PNG per button) is no longer read. A change
that breaks existing profiles needs a new `formatVersion`.

## Layout

Profiles are folders with a `profile.json`. The app loads them from two places:

- the `profiles/` folder next to `fh6-button-icons-fix.exe` (the profiles shipped in the
  zip);
- `%LOCALAPPDATA%\fh6-button-icons-fix\profiles\` (the profiles made with the builder,
  which survive a new zip).

```text
fh6-button-icons-fix.exe
profiles/
  logitech-g29/
    profile.json
symbols/
  playstation/  xbox/  common/
```

The app reads both folders when it starts. To try a new profile, add its folder and
restart the app. A local profile with the same `id` as a shipped one is reported as an
error, and the shipped one is used.

## `profile.json`

```json
{
  "formatVersion": 2,
  "id": "logitech-g29",
  "model": "Logitech G29 (PC, PS4, PS5)",
  "style": "playstation",
  "authors": ["marinsgabriel1997"],
  "gameVersion": "3.461.691.0",
  "confirmations": 0,
  "issue": "https://github.com/marinsgabriel1997/fh6-button-icons-fix/issues/1",
  "buttons": {
    "1": "cross",
    "2": "square",
    "13": "gear-1",
    "25": "home"
  },
  "dpad": "game"
}
```

| Field | Required | Rules |
|---|---|---|
| `formatVersion` | Yes | `2` |
| `id` | Yes | Lowercase letters, digits and `-`; must equal the folder name |
| `model` | Yes | The wheel model with its platforms, shown in the profile selector |
| `style` | Yes | `"playstation"` or `"xbox"`: which art the face symbols use |
| `authors` | No | Who made the mapping, usually GitHub user names; every entry is a non-blank string |
| `gameVersion` | No | The game version the mapping was made on |
| `confirmations` | No | How many players confirmed the mapping; an integer, `0` by default |
| `issue` | No | The `https` link to the mapping's GitHub issue, where players vote |
| `buttons` | Yes | At least one entry; keys are button numbers `1`–`128`, values are symbol ids |
| `dpad` | No | `"game"` (the default) shows the game's own D-pad icons for POV switch 1 in the Settings list; `"none"` leaves it as text |

Button numbers are the ones the game shows in Settings → Controls → Wheel
("Button N"). They are **1-based**. See
[how-it-works.md](how-it-works.md#d-map-each-physical-button-to-its-number) for how to
find them. Two buttons may show the same symbol.

When a wheel's D-pad is a POV switch, set `dpad` to `"game"`. When it reports its
directions as buttons, map those numbers to the `dpad-*` symbols.

## Symbols

Face symbols are roles: the profile's `style` picks their art. All other symbols look
the same in both styles.

| Id | PlayStation style | Xbox style |
|---|---|---|
| `cross` | Cross | A |
| `circle` | Circle | B |
| `square` | Square | X |
| `triangle` | Triangle | Y |
| `l1` / `r1` | L1 / R1 | LB / RB |
| `l2` / `r2` | L2 / R2 | LT / RT |
| `l3` / `r3` | L3 / R3 | LS / RS |
| `share` | SHARE | View |
| `options` | OPTIONS | Menu |
| `home` | PS | a neutral disc |

| Group | Ids |
|---|---|
| Common | `plus`, `minus`, `dial-cw`, `dial-ccw`, `dial-press`, `dpad-up`, `dpad-down`, `dpad-left`, `dpad-right` |
| Shifter | `gear-1` – `gear-7`, `gear-r` |
| Extra | `enter`, `back`, `horn`, `star`, `num-1` – `num-6` |

The art is in `symbols/playstation/`, `symbols/xbox/` and `symbols/common/` as
400×400 PNGs, drawn by `tools/make-symbols`. Custom per-profile icons are not supported.

## Validation

The app checks every profile when it starts and lists the problems under the profile
selector. A profile with errors cannot be applied. Typical errors:

- invalid JSON, a format 1 profile, or an unknown `formatVersion`;
- `id` different from the folder name, or already used by another profile;
- an unknown `style`;
- a button number outside `1`–`128`;
- an unknown symbol id.

Unknown fields are ignored, so newer optional fields do not break older profiles.
