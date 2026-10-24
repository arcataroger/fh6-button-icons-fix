# Research notes

Living log of what we learned about how Forza Horizon 6 draws wheel button prompts, what
we changed, and what was validated in game. It exists so that no finding is lost; the
contributor guide (`CONTRIBUTING.md`) and the tool design are derived from it.

All findings refer to the Microsoft Store / Xbox app build **3.461.691.0** (from
`Content/appxmanifest.xml`), tested with a Logitech G29 on a pt-BR game install. The
Steam build is expected to use the same `media/...` layout but has not been tested.

## The problem

FH6 has no icon set for most racing wheels. A wheel it does not recognise is treated as
a generic `RawGameController`, so every prompt shows a dark circle with the **button
number** on top (for example "3"), and Settings → Controls → Wheel lists bindings as text
("Dispositivo 1: Botão 3" / "Device 1: Button 3"). The goal is to show the real button
symbol (✕, ○, L1, …) instead.

## Game files involved

Paths are relative to the game's `Content` folder.

| File | Contents | Changed by us |
|---|---|---|
| `media/UI.zip` | XAML for the whole UI (455 entries, ForzaUI engine) | 3 XAML entries |
| `media/UI/Textures/Data_Bound/WheelIcons.zip` | Raw-controller prompt textures, normal resolution | Yes |
| `media/UI/Textures/HiRes/Data_Bound/WheelIcons.zip` | Same textures, high resolution | Yes |
| `media/UI/Textures/Data_Bound/ControllerIcons.zip` | Gamepad textures (D-pad, sticks, …) | No, only referenced |
| `media/stripped/stringtables/<LANG>.zip` | Localised strings (`.str`) | No, only read |

Changed entries inside `media/UI.zip`:

| Entry | Purpose |
|---|---|
| `Resources/Anthem/Global_DefaultStyles.xaml` | Prompt style: swaps the number for an icon (gameplay and menus) |
| `Resources/Anthem/Global_Textures.xaml` | Declares the icon `ImageSource` resources |
| `Scenes/Anthem/A_InputOptions.xaml` | Settings → Controls → Wheel remap list |

The other 452 entries of `UI.zip` stay byte-identical. `forzahorizon6.exe` cannot be read
(permission denied), so all research was done on the data files.

## Install detection

Findings from 2026-10-24, used by the tool's game detection.

- **Xbox app:** each drive with an Xbox games folder has a hidden `<drive>\.GamingRoot`
  file: the ASCII magic `RGBX`, a `u32` count, then that many NUL-terminated UTF-16LE
  folder paths relative to the drive root. Here: `D:\.GamingRoot` holds one path,
  `JOGOS\MICROSOFT`. Each game is a subfolder (`Forza Horizon 6`) with a `Content`
  folder that holds `forzahorizon6.exe` and `media\`.
- **Version:** `Content\appxmanifest.xml`, `Identity` element: `Name="Microsoft.ForteBaseGame"`,
  `Version="3.461.691.0"`. `MicrosoftGame.Config` has the same version. The exe has no
  readable version information.
- **Steam** (untested, no Steam copy here): libraries are listed as `"path"` values in
  `<Steam>\steamapps\libraryfolders.vdf`; games are in `<library>\steamapps\common\<folder>`.
  The Steam folder name and whether it has `appxmanifest.xml` are unknown.

## How prompts are drawn

### Gameplay and menu prompts

The style `A_Style_ControllerButtonControl_ControllerInputIcon` in
`Global_DefaultStyles.xaml` renders a `ControllerButtonControl`. For raw controllers it
draws a background image plus an `FZTextBlock` bound to `RawControllerForegroundText`.
That text is the **1-based** button number (the game's input profile XML is 0-based).

Our patch adds to that style:

- One `MultiDataTrigger` per button and size: `InputDeviceType == RawGameController`
  **and** `RawControllerForegroundText == N` → `ImageSource = {StaticResource
  G29_All_Button{N}}` (and `_Large` for the large layout).
- The device condition compares `InputDeviceType` with
  `{x:Static local:XAMLInputDeviceType.RawGameController}`. The `_Large` trigger also
  requires `UseLargeIcon == True`.
- A nested style on the number text block that sets its colour to `#00000000`
  (transparent) for the same buttons, so only the icon is visible.

`Global_Textures.xaml` gets one resource per button and size:

```xml
<ImageSource x:Key="G29_All_ButtonN">/ForzaUI;component/Textures/Data_Bound/WheelIcons/Medium/Wheel_Controller_N.png</ImageSource>
```

The `.png` in the URI is virtual: the engine resolves it to `Wheel_Controller_N.swatchbin`
inside `WheelIcons.zip`. Revisions 2–5 point both sizes to the `Medium/` texture; this makes menu prompts alias (see Open issues), and size test 2 moves small prompts back to the root entry.

**Limitation:** triggers only see the button number, not the device's VID/PID, so the
game cannot tell two wheel models apart. Only one wheel profile can be active at a time.

### Settings → Controls → Wheel list

The rows come from the `DataTemplate DataType="{x:Type local:CPInputCommand}"` in
`Scenes/Anthem/A_InputOptions.xaml`. The bound text is in
`<local:FZTextBlock x:Name="RemapButtonValueText" Text="{Binding Value}">`. Useful
bindings on the row: `Name`, `Value`, `ValueScreenReader`, `IsRemapped`,
`IsRequiredForWheel`, and, via `ElementName=PART_GroupList`,
`SelectedItem.DataSource.IsWheelDataSource` (true on the Wheel tab).

`Value` is a localised string assembled from `InputUINames.str`:

| Key | EN | pt-BR |
|---|---|---|
| Device | `Device {0}: {1}` | `Dispositivo {0}: {1}` |
| Button | `Button {0}` | `Botão {0}` |
| Axis | `Axis {0}` | `Eixo {0}` |
| POV switch | `Switch {0} {1}` | `Trocar {0} {1}` |
| Directions | `Up`, `Down`, `Left`, `Right`, `Up Left`, … | `Para Cima`, `Para Baixo`, `Esquerda`, `Direita`, `Para Cima e Esquerda`, … |

Our patch adds:

1. An `FZMaterial` named `G29RemapIcon` (36×36, collapsed by default) just before
   `RemapButtonValueText`.
2. A `StringSubstitutionConverter` with key `G29_AsciiFold` that replaces `ã` with `a`.
   It is declared right before the `DataTemplate`, in the same resource dictionary.
3. One `MultiDataTrigger` per known string. The conditions are
   `IsWheelDataSource == True` and `{Binding Value, Converter={StaticResource
   G29_AsciiFold}}` equal to an ASCII string. The setters set the icon's `ImageSource`,
   show the icon, and collapse the text.
   - Buttons 1–25: `Dispositivo 1: Botao N` and `Device 1: Button N`.
   - D-pad (POV switch 1): `Dispositivo 1: Trocar 1 Para Cima|Para Baixo|Esquerda|Direita`
     and `Device 1: Switch 1 Up|Down|Left|Right`. These reuse the game's own
     `A_BitmapImage_ControllerButton_DPad{Up,Down,Left,Right}_Large` icons.

Only **Device 1** is matched on purpose. A button on another device, such as separate
pedals or a shifter, would otherwise show a G29 icon that does not belong to it.

## String tables

Findings from 2026-10-24, used to build the Settings list texts for every installed
language.

- Each language is `media/stripped/stringtables/<LANG>.zip` (24 codes: `BR`, `CHS`,
  `CHT`, `CZ`, `DE`, `DK`, `EL`, `EN`, `ES`, `FI`, `FR`, `GB`, `HU`, `IT`, `JP`, `KO`,
  `MX`, `NL`, `NO`, `PL`, `PT`, `RU`, `SV`, `TR`).
- Only installed languages have content. On the test install only `BR.zip` and `EN.zip`
  have data; the other 22 are 0-byte files.
- The texts of the Settings list are in `InputUINames.str`, a binary file with this
  layout (little-endian):

  | Offset | Content |
  |---|---|
  | 0 | `u16` name length, then the table name (`InputUINames`), NUL-padded |
  | 130 | `u16` version (`2`), `u32` 140, `u32` end of the values section, two `u32` sizes, `u32` count |
  | 152 | `count` × (`u32` hash, `u32` offset), then NUL-terminated UTF-8 strings; offsets are relative to the end of the pair table |
  | end of values | `u32`, `u32`, `u32` count, then a key-names table with the same hashes and the same layout |

- Matching hashes between the two tables gives key name → localised text. Keys used for
  the Settings list:

  | Key | EN | pt-BR |
  |---|---|---|
  | `IDS_Device` | `Device {0}: {1}` | `Dispositivo {0}: {1}` |
  | `IDS_InputTypeButton` | `Button {0}` | `Botão {0}` |
  | `IDS_InputTypeSwitch` | `Switch {0} {1}` | `Trocar {0} {1}` |
  | `IDS_Up` / `IDS_InputDirection_Forward` | `Up` | `Para Cima` |
  | `IDS_Down` / `IDS_InputDirection_Backward` | `Down` | `Para Baixo` |
  | `IDS_Left` / `IDS_InputDirection_Left` | `Left` | `Esquerda` |
  | `IDS_Right` / `IDS_InputDirection_Right` | `Right` | `Direita` |

  Which of the two direction keys the switch text uses is unknown. Their texts are the
  same in EN and pt-BR, so the tool generates both and removes duplicates.

## ForzaUI engine facts (verified)

- **The game's XAML is plain ASCII.** None of the 386 game XAML files contains a
  non-ASCII byte or a BOM. Patched XAML must also stay ASCII; use `&#x..;` character
  references where needed, as the game does.
- **Supported in templates:** `MultiDataTrigger`, `ElementName` bindings, string-valued
  `DataTrigger`s, `TargetName` setters, and the game's own converters.
  - The converters are `StringSubstitutionConverter`, `MappingConverter`,
    `CompareConverter`, `StringVisConverter`, `MultiConverter`,
    `StringFormatConverter` and `IsANumberConverter`.
  - The `{Loc File.IDS_...}` markup extension is also available.
- **A local value beats a trigger setter.** A `Text="{Binding ...}"` set on the element
  cannot be overridden by a template trigger. Add a new element or restyle the element
  itself instead.
- **Accented text never matches in a trigger value** (see the diagnostic rounds below).
  Fold the bound value to ASCII with `StringSubstitutionConverter` and compare against
  ASCII.

## Diagnostic rounds for the Settings list

Each round was a build of `A_InputOptions.xaml` with colour-only test triggers, installed
and checked on the pt-BR Wheel tab.

| Round | Test | Result |
|---|---|---|
| Rev 4 | Trigger `Value == "Dispositivo 1: Botão N"` written as raw UTF-8 | No icons anywhere |
| 1 | Icon element; `Value` compare on an axis row; `Name` compare; raw UTF-8 `Botão` compare | Icon element, `IsWheelDataSource` and ASCII compares work; `Botão` never matched |
| 2 | `Botão` as `&#227;` and as NFD `a&#771;` | Neither matched; ASCII "Eixo 3" control matched |
| 3 | `Botão` as the UTF-8 bytes read as Latin-1 (`&#xC3;&#xA3;`) | No match |
| 4 | `StringSubstitutionConverter` folding `ã`→`a`, then ASCII compare | **Works.** Button 3 turned red and button 6 showed the L1 icon. A `Name` compare with `&#xE7;&#xE3;` ("Direção") also matched |

Round 4 shows the converter path works. It also shows that accented compares work on
`Name`, so the failure is specific to how `Value` is built at runtime. The exact cause
is unknown; the fold sidesteps it.

## Textures

- Format: `.swatchbin`, a 140-byte `burG` header followed directly by the pixel data.
  The data is BC7 (format id 9 at offset 116), 16 bytes per 4×4 block, a single mip
  level. No UI texture in the game has mipmaps (survey of the `HiRes/Data_Bound`
  archives).
- Header fields (little-endian `u32`) that depend on the texture size; everything else
  is identical across the 25, 50 and 100 px originals:

  | Offset | Meaning |
  |---|---|
  | 12 | File size (`140 + payload`) |
  | 36, 40, 128 | Payload size |
  | 76, 80 | Width, height |
  | 84 | Mip count (`1`) |

- The game ships BC7 UI textures in many sizes (16×16 up to 512×512, and full-screen
  images up to 3840×2160), so the size is read from the header and is not fixed per
  slot.
- Encoding:
  - Source art is drawn at 400×400 RGBA with Pillow.
  - It is resized ("contain") to the template size and encoded with Microsoft
    `texconv.exe` (May 2026 release, SHA-256
    `dcfdec10244e02cf5037fba089c55fb7e1326b1c8181742d77d15fa5cb5eef06`).
  - The result is written into the header of `Wheel_Controller_1.swatchbin`, used as a
    template.
  - No colour conversion happens. Decoding `Medium/Wheel_Controller_2` from the
    validated build gives the same RGBA as the source PNG (disc `30,30,35,255`), with
    transparent corners `0,0,0,0`.
- The tool reads the texture sizes from each original archive. The normal-resolution
  `Data_Bound` archive uses 25 px (root) and 50 px (`Medium/`); the legacy builds used
  50/100 px in both archives. The HiRes archive is 50/100 px in both cases.
- Original slots: `Wheel_Controller_1`–`16` and `Raw_Controller_Button_Background`, each
  in a root and a `Medium/` variant (34 entries). We add slots 17–25 (52 entries).

| Archive | Root size | `Medium/` size |
|---|---|---|
| `Data_Bound/WheelIcons.zip` | 25×25 | 50×50 |
| `HiRes/Data_Bound/WheelIcons.zip` | 50×50 | 100×100 |

### ZIP rewriting rules

The archives are rewritten with `write_replaced_zip(..., zip_style='preserve')` from
[sfthiago/forza-horizon-icon-tools](https://github.com/sfthiago/forza-horizon-icon-tools)
(MIT, commit `291230b`). Every build checks the following:

- Original entry order is preserved; new entries are appended at the end.
- Every CRC is valid (`testzip()`).
- Every entry's data starts on a **4096-byte boundary**.
- Only the intended entries differ from the original.

## G29 button map

Numbers as shown by the game (1-based).

| # | Button | # | Button | # | Button |
|---|---|---|---|---|---|
| 1 | ✕ Cross | 10 | OPTIONS | 19 | Shifter reverse (R) |
| 2 | □ Square | 11 | R3 | 20 | + (plus) |
| 3 | ○ Circle | 12 | L3 | 21 | − (minus) |
| 4 | △ Triangle | 13 | Shifter 1st | 22 | Dial clockwise |
| 5 | R1 (right paddle) | 14 | Shifter 2nd | 23 | Dial counter-clockwise |
| 6 | L1 (left paddle) | 15 | Shifter 3rd | 24 | Dial press (Enter) |
| 7 | R2 | 16 | Shifter 4th | 25 | PS |
| 8 | L2 | 17 | Shifter 5th | | |
| 9 | SHARE | 18 | Shifter 6th | | |

Other inputs on the pt-BR install: steering = Axis 1, throttle = Axis 3, brake = Axis 4.
The clutch axis number has not been recorded yet. The D-pad is POV switch 1.

## Validation status

| Area | Status | Date |
|---|---|---|
| Gameplay and menu prompts, buttons 1–25 | Validated: all icons swapped | 2026-10-23 |
| Physical mapping of all 25 buttons | Validated by pressing each button | 2026-10-24 |
| Settings → Controls → Wheel, buttons 1–25 | Validated | 2026-10-24 |
| Settings → Controls → Wheel, D-pad | Installed (revision 5) | 2026-10-24 |
| English game language | Strings added, not tested in game | — |
| Other languages | Generated from the string tables by the tool (plan 002), not tested | — |
| Steam build | Not tested | — |
| Tool 0.1.0-test-002 on a copy of the original files | ZIP rules, 3 changed XAML entries, 58 Settings triggers (BR + EN), textures decoded within 1.5/255 of the profile PNGs; Apply/Restore round trip byte-identical | 2026-10-24 |
| Tool 0.1.0-test-002 in game | Validated by the user: Apply, icons in prompts and in the Settings list, Restore | 2026-10-24 |
| Tool 0.2.0-test-003 | New window only; patch unchanged. Smoke test on the fake install passes; Install and Restore validated by the user in game | 2026-10-24 |

## Prompt sharpness (accepted limitation)

**Decision (2026-10-24).** Small menu prompts keep a slightly rough edge, and the user
accepted this as a known limitation. Every option below was tested in game.

The final setup:

- Small prompts (menu bottom bar) use the root texture at **50 px**, the game's own
  size, pre-scaled with Lanczos.
- Large prompts and the Settings list use the `Medium/` texture at **100 px**.
- The art has **no outer ring**: a plain dark disc with the symbol.

Even a plain disc with no thin lines shows a slightly irregular edge at about 35–40 px on
screen. The remaining roughness therefore comes from how the engine draws small textures
(no mipmaps, simple sampling), not from the art or the texture size.

How we got there:

- **Starting point.** The circle edge, a thin light ring on a dark disc, looked aliased
  in the menu bottom bar. The Settings list looked sharp.
  - **Size test 1 (2026-10-24, `outputs/teste-tamanho-icones`).** `Medium/` entries 1–4
    were 256×256, 5–8 were 160×160, and the rest stayed at 100×100.
    - Result: the engine **loads textures of any size**; the header rewrite works.
    - The bottom-bar icons were still jagged, if anything worse at 256 px. The cause is
      minification without mipmaps: a 256 px texture drawn at about 40 px skips texels.
  - **Root cause.** The style `A_Style_ControllerButtonControl_ControllerInputIcon`
    picks the small resource by default and the `_Large` one only when
    `UseLargeIcon=True`.
    - `UseLargeIcon=True` is used by HUD prompts such as `HUDPressButtonControl`,
      `HUDActivationControl` and `HUDMajorNotificationControl`, by car select, and by the
      Settings list.
    - The game maps small prompts to the root texture (50 px HiRes) and large ones to
      `Medium/` (100 px).
    - Revision 2 pointed both at `Medium/`, so menu prompts are 100 px textures
      squeezed to about 40 px.
  - **Size test 2 (2026-10-24, `outputs/teste-tamanho-icones-2`).** Starts
    from revision 5. `G29_All_ButtonN` (small) now points to the root entries, which are
    pre-scaled with a Lanczos filter: 1–4 at 50 px (the game's own size), 5–8 at 64 px,
    9–25 at 40 px. Large prompts and the Settings list keep the 100 px `Medium/`
    textures.
  - Size test 2 result: the ✕ and □ icons (50 px) still showed a dotted outer ring.
    The other groups were not compared.
  - **Art cause.** The game's own `Raw_Controller_Button_Background` (50 px) is a light
    disc with a **thick dark ring**, about 10% of the diameter. Our art has a thin light
    ring of 12/400 (3%), about 1 px on screen, which cannot render cleanly.
  - **Ring test (2026-10-24, `outputs/teste-anel`).** All small prompts use
    50 px root textures; only the ring width changes: 1–4 at 28/400, 5–8 at 40/400,
    9–25 unchanged (12/400) as a control.
    - Result: the 28/400 ring (✕ □) looked better than the thin one but was still
      slightly jagged.
  - **No-ring test (installed 2026-10-24, `outputs/teste-sem-anel`).** The user asked
    to drop the border. The ring is painted in the disc colour, leaving a plain dark
    disc and the symbol. It covers every button and both sizes: small prompts on 50 px
    root textures, and large prompts plus the Settings list on 100 px `Medium/`
    textures.
    - Result: the edge is smoothest, but still slightly irregular. Accepted, and kept
      installed.
  - **Tool build (2026-10-24, `0.1.0-test-002`).** Same art and sizes as the no-ring
    test, but resized with premultiplied-alpha Lanczos-3 and encoded with BCnEncoder.NET
    instead of `texconv.exe`.
    - Result: the user reports the small prompts look smoother, and the rough edge
      seems to be gone. Which of the two changes caused it has not been isolated. The
      limitation stays documented until it is confirmed over more play.

## Open issues

- **White disc on the "Dirigir" (Drive) prompt** in the pause menu bottom bar, seen
  during size test 1. The decoded test textures are correct, so its source is unknown.
- **No pedal or steering icons.** Axis rows ("Eixo 1/3/4") stay as text and the game
  has no pedal art.
  - Plan: draw our own icons and add per-profile axis triggers in the new tool.
- **D-pad prompts in gameplay** have not been checked.
- **Diagonal D-pad directions** stay as text; there is no game icon for them.
- **Device number:** only Device 1 is matched. A setup where the wheel is not Device 1
  falls back to text.
- **One profile at a time:** the game exposes no VID/PID to the UI.

## Legacy builds

These are kept in `_legacy/` (not part of the new project).

| Revision | Output folder | Contents |
|---|---|---|
| 1 | `outputs/teste-g29` | First test (button X) |
| 2 | `outputs/teste-g29-nitido` | Sharper rendering test |
| 3 | `outputs/g29-completo` | All 25 buttons in gameplay/menus |
| 4 | `outputs/g29-completo-menu` | Settings list attempt (failed, UTF-8 compare) |
| Diagnostic | `outputs/diagnostico-config` | Rounds 1–4 above |
| 5 | `outputs/g29-completo-menu-v2` | Rev 3 + Settings list with fold converter + D-pad |
| Size test 1 | `outputs/teste-tamanho-icones` | Rev 5 + 256/160/100 px prompt textures |
| Size test 2 | `outputs/teste-tamanho-icones-2` | Rev 5 + small prompts on pre-scaled root textures (50/64/40 px) |
| Ring test | `outputs/teste-anel` | Size test 2 at 50 px with thicker outer rings (28/40/12 of 400) |
| No-ring test (installed) | `outputs/teste-sem-anel` | Plain dark disc, no outer ring; small 50 px, large 100 px |

Each output folder contains:

- `patch/`: the patched files.
- `backup/`: the originals.
- `manifest.json`: SHA-256 hashes of the original, patched and previously patched files.
- `Gerenciar-Teste.ps1`: the manager script, with actions `Verificar | Instalar |
  Restaurar`. It refuses to run while the game is open, checks every hash, and rolls
  back on failure.

Build scripts are in `_legacy/work/`: `build_full.py` (rev 3), `build_diagnostic.py`,
`build_menu_v2.py` (rev 5), `build_size_test.py`, `build_size_test2.py`, `build_ring_test.py` and `build_noring_test.py`.
