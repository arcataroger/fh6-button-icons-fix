# 002 — The .NET tool

- Status: Completed
- Priority: High
- Created on: 2026-10-24
- Completed on: 2026-10-24

## Goal

Build `fh6-wheel-icons` 0.1.0: a Windows launcher that builds the wheel icon patch from
the player's own Forza Horizon 6 install and applies or restores it safely, with the
Logitech G29 as the first wheel profile. The tool replaces the hand-made Python process
in `_legacy/` and contains no legacy code.

## Context

- The process is in [how-it-works.md](../docs/how-it-works.md) and the findings in
  [research-notes.md](../docs/research-notes.md). The last validated build is
  `_legacy/outputs/teste-sem-anel`:
  - plain dark disc art;
  - small prompts on 50 px root textures, large prompts on 100 px `Medium/` textures;
  - Settings list with the ASCII fold converter.
- Plan 001 decided the stack: C# / .NET 10 LTS, WPF, self-contained single-file exe.
- .NET SDK 10.0.402 and `gh` 2.102.0 are installed.

## Decisions taken with the user

- **No CLI.** The product is the WPF launcher only. This replaces the CLI planned in
  plan 001; `AGENTS.md` and `docs/product.md` are updated.
- **BC7 encoding:** BCnEncoder.NET (MIT), a managed library inside the exe. No
  `texconv.exe`, no download. Its quality has to be checked in game in the Milestone.
- **Profiles:** a `profiles/` folder next to the exe, one subfolder per wheel. The release
  is a zip with the exe and `profiles/`. A new profile can be used without a new
  release: a contributor drops a folder into `profiles/` and restarts the app.
- **Profile format** (public contract, documented in `docs/profile-format.md`):
  - `profiles/<id>/profile.json` with:
    - `formatVersion` (1);
    - `id`: lowercase letters, digits and `-`, equal to the folder name;
    - `name` and `authors`;
    - `buttons`: a map from the game's 1-based button number (1–128) to `label` and
      `icon`;
    - `dpad`: `"game"` (the game's own D-pad icons) or `"none"`.
  - Icons are square RGBA PNGs of at least 100 px (400 px recommended), inside the
    profile folder.
  - The G29 profile uses the no-ring art already validated in game.
- **Settings list languages:** generated for every language installed in the game, read
  from the game's string tables when the patch is applied. Only pt-BR can be tested in
  game here; English is installed too.
- **Unknown state** (for example after a game update):
  - If the files carry no patch marks, the window offers
    **Use current files as originals**, with confirmation. It stores a new backup and
    then allows Apply.
  - If the files carry patch marks, the window asks the user to verify the game files
    in the Xbox app or Steam.
- **Backups and state:** `%LOCALAPPDATA%\fh6-wheel-icons\`, with backups grouped by game
  version.
- **Game detection:** Xbox app (`.GamingRoot` files on each drive) and Steam
  (`libraryfolders.vdf`), plus **Browse** and the last used folder. Steam is shown as
  untested.
- **No code signing** in 0.1.0. The README explains the SmartScreen warning and how to
  check `SHA256SUMS.txt`.
- **Window:** game folder with **Browse**, store and game version, profile selector, a
  grid previewing the profile's icons, status, **Apply icons** and **Restore**, and the
  Forza FAQ warning. The **Use current files as originals** button appears only in the
  unknown state. Profile errors are listed under the selector, and an invalid profile
  cannot be applied.
- **Release asset:** `fh6-wheel-icons-X.Y.Z-win-x64.zip` plus `SHA256SUMS.txt`.

## Technical decisions (agent)

- **Solution:** `fh6-wheel-icons.slnx` with these projects:
  - `src/Fh6WheelIcons.Core` (`net10.0`, no WPF);
  - `src/Fh6WheelIcons.App` (`net10.0-windows`, WPF);
  - `tests/Fh6WheelIcons.Core.Tests` (xUnit).

  The version is declared once in `Directory.Build.props`.
- **Dependencies:** BCnEncoder.Net (BC7) and StbImageSharp (PNG decoding, public domain)
  in Core. Resizing is a premultiplied-alpha Lanczos-3 written in Core, like the legacy
  `premultiply_resize` with Pillow `LANCZOS`.
- **Colour:** pixels are encoded as-is, with straight alpha and no colour-space
  conversion. A decoded legacy texture matches the source PNG exactly.
- **ZIP:** a writer in Core that copies the original archive record by record.
  - Order, local header fields, time/date and the original compression method of each
    entry are preserved.
  - Unchanged entries keep their compressed bytes. Changed and new entries are
    deflated.
  - The data of every entry starts on a 4096-byte boundary. The local header gets a
    `0x1123` padding extra field; the central record gets the same id with the 4-byte
    data offset, as in the original archives.
  - New entries go at the end, in the order root then `Medium/` for each button.
- **Textures:**
  - Sizes are read from the original archive: the root and `Medium/` entries of
    `Wheel_Controller_1`.
  - Headers come from a copy of the matching original entry, with the size fields
    rewritten.
  - Slots above 16 are appended.
- **XAML:**
  - Resource keys use the prefix `FH6WI_`: `FH6WI_Button{N}`, `FH6WI_Button{N}_Large`,
    `FH6WIRemapIcon` and `FH6WI_AsciiFold`. The prefix is the patch mark in `UI.zip`.
  - Conditions use `{x:Static local:XAMLInputDeviceType.RawGameController}`, as in the
    validated build.
  - Every edited entry must stay pure ASCII with no BOM, parse as XML, and contain the
    expected number of triggers.
- **String tables:**
  - `media/stripped/stringtables/<LANG>.zip`; files of 0 bytes are languages that are not
    installed.
  - `InputUINames.str` holds a values table and a key-names table. Both are
    `(hash, offset)` pairs followed by NUL-terminated UTF-8 strings.
  - The strings are looked up by key name: `IDS_Device`, `IDS_InputTypeButton`,
    `IDS_InputTypeSwitch`, `IDS_Up`/`Down`/`Left`/`Right` and
    `IDS_InputDirection_Forward`/`Backward`/`Left`/`Right`. Duplicate texts are removed.
  - A language without these keys is skipped and reported.
- **ASCII fold:** one `StringSubstitution` per distinct non-ASCII character in the
  generated texts, in two forms: the character itself and its UTF-8 bytes read as
  Latin-1. These are the two forms of the validated pt-BR fold.
  - The replacement is the character's base letter when Unicode decomposition gives an
    ASCII letter, and `_x{HEX}_` otherwise.
- **State and safety:**
  - `state.json` records, per install, the game version, the original hashes and every
    patched hash the tool wrote.
  - Apply and Restore refuse to run while `forzahorizon6` is running.
  - The patch is always built from the backed-up originals into a work folder and
    verified (ZIP rules, hashes) before anything is copied.
  - The copied files are re-hashed. On any failure, every file already touched is
    restored from the backup.
  - Status is computed from hashes:
    - Original;
    - Patched (profile);
    - Unknown with patch marks: the `FH6WI_` or legacy `G29_All_` keys in `UI.zip`, or a
      hash the tool wrote earlier;
    - Unknown without marks.
  - Write errors such as access denied are shown with a hint to run the app as
    administrator. The app does not ask for elevation itself.
- **CI:** a GitHub Actions workflow that builds and tests on `windows-latest` for pushes
  and pull requests.

## Scope

1. Docs and contracts: `docs/profile-format.md`; update `product.md`, `AGENTS.md`,
   `research-notes.md` and `how-it-works.md`.
2. The .NET solution, CI and tests.
3. Core:
   - archives;
   - textures;
   - profiles;
   - string tables;
   - XAML patching;
   - game detection;
   - backup and state;
   - status, apply, restore and adopt.
4. The WPF launcher.
5. The G29 profile.
6. The test build `0.1.0-test-002` in `releases/test/`, with README and CHANGELOG
   updates.

Out of scope:

- axis icons;
- diagonal D-pad icons;
- devices other than Device 1;
- the contributor guide and the issue and PR templates;
- code signing;
- automatic updates.

## Desired state

- Opening the exe next to `profiles/` shows the detected install and its status, and
  lets the user apply the G29 profile and restore the originals.
- The applied patch is equivalent in game to the validated legacy build. The textures
  come from a different BC7 encoder, so they are not byte-identical.
- Core has automated tests for every rule in the game patching contracts, using
  synthetic data only.

## Risks

- **BCnEncoder quality** may differ from texconv. Mitigation: a decoded comparison
  against the PNG in tests, and an in-game check in the Milestone.
- **Generic fold for other languages** is unproven outside pt-BR. Accepted; an English
  check is optional in the Milestone.
- **Languages installed later** are not covered until Apply runs again. Documented as a
  limitation.
- **Steam layout** is untested. It is detected and labelled as untested.
- **Permissions:** the game folder may need administrator rights on some installs.
  Clear error message.
- **SmartScreen warning** on an unsigned exe. Accepted.

## Assumptions

- The game build is 3.461.691.0. A different build still works if the archive layouts
  match. Otherwise the XAML anchors are not found and Apply stops before touching the
  install.
- Before the Milestone, the legacy patch is removed with
  `_legacy/outputs/teste-sem-anel/Gerenciar-Teste.ps1 -Acao Restaurar`.

## Validation strategy

- Automated: `dotnet build` and `dotnet test` with synthetic archives, textures, XAML,
  string tables and a fake install in a temp folder.
- Real data, outside the game: run the pipeline on the legacy backup of the originals
  (`_legacy/outputs/teste-sem-anel/backup`) into a scratch folder. Check:
  - ZIP rules;
  - only the intended entries changed;
  - ASCII XAML;
  - the number of triggers;
  - decoded textures against the profile PNGs;
  - the generated pt-BR and EN Settings strings.
- In game: the Milestone.

## Phase 1 — Docs and contracts

- [x] `docs/profile-format.md` with the format above.
- [x] `docs/product.md`: no CLI, profiles folder, zip distribution, encoder, languages,
  state.
- [x] `AGENTS.md`: remove the CLI, point to the profile format.
- [x] `research-notes.md` and `how-it-works.md`: string table format, installed languages,
  `x:Static` condition, straight-alpha colour.

Criterion: docs consistent with the decisions; link check passes.

## Phase 2 — Solution, CI and test infrastructure

- [x] `fh6-wheel-icons.slnx`, the three projects, `Directory.Build.props` (version
  0.1.0, nullable, warnings as errors), package references.
- [x] `.github/workflows/ci.yml`.
- [x] `AGENTS.md` commands section.

Criterion: `dotnet build` with no warnings and `dotnet test` green.

## Phase 3 — Archives

- [x] Aligned ZIP reader and writer, with replace and append.
- [x] Tests: order, CRC, 4096 alignment, unchanged entries byte-identical, appended
  entries, rejected compression methods.

Criterion: tests green.

## Phase 4 — Textures

- [x] Swatchbin header read and rewrite, PNG decode, premultiplied Lanczos "contain"
  resize, BC7 encode (BCnEncoder.NET, `BestQuality`, under 1 s per 100 px icon).
- [x] Tests: header fields, payload size, round trip decoded close to the source.

Criterion: tests green.

## Phase 5 — Profiles

- [x] Profile loader and validation, with error messages that name the field.
- [x] `profiles/logitech-g29/` with the 25 validated PNGs and `profile.json`.
- [x] Tests: valid profile, each invalid case, and the shipped G29 profile is valid.

Criterion: tests green.

## Phase 6 — String tables and XAML patching

- [x] `.str` reader, installed language discovery, Settings text generation, ASCII fold.
- [x] Patcher for the three XAML entries. On the real originals with the BR and EN
  string tables, the output equals the validated legacy XAML apart from key names,
  whitespace and the order of the two `StringSubstitution` forms (58 Settings triggers).
- [x] Tests on synthetic XAML and `.str` files: anchors, trigger counts, ASCII-only
  output, missing anchors refused, fold output.

Criterion: tests green.

## Phase 7 — Install, state and operations

- [x] Game detection (Xbox, Steam, manual) and version reading.
- [x] Backup and state store, status, apply, restore, adopt, process check, rollback.
- [x] Tests on a fake install: every status, apply and restore round trip, profile
  switch, rollback on an injected failure, unknown files refused, adopt rules.

Criterion: tests green.

## Phase 8 — Launcher

- [x] WPF window as decided, async operations, clear messages.
- [x] Manual smoke run of the app against a fake install: the published exe, driven by
  UI Automation on a copy of the real original files with `FH6WI_DATA_DIR`, showed
  **Original**, then **Patched (Logitech G29)** after Apply, and **Original** after
  Restore (twice); the files ended byte-identical to the originals. A damaged
  `state.json` is reported in the status line without a crash.

Criterion: the app starts, lists profiles, shows status, and Apply and Restore work on
the fake install.

## Phase 9 — Real-data check, build and docs

- [x] Run the real-data check described in the validation strategy: ZIP rules pass,
  only the 3 XAML entries change in `UI.zip` (ASCII, no BOM, well-formed, +75 style and
  +58 Settings triggers, equivalent to the validated legacy XAML), 32 textures replaced
  and 18 appended per archive, decoded textures within 1.5/255 mean error of the
  profile PNGs.
- [x] Publish the test build `0.1.0-test-002` to `releases/test/`
  (`fh6-wheel-icons-0.1.0-test-002-win-x64.zip`: the exe, about 65 MB with single-file
  compression, and `profiles/`).
- [x] README, CHANGELOG `[Unreleased]`, research notes updated.

Criterion: the real-data checks pass and the zip contains the exe and `profiles/`.

## Milestone — User validation

- [x] Legacy patch restored (`Gerenciar-Teste.ps1 -Acao Restaurar`); the app shows
  **Original**.
- [x] Apply the G29 profile from the app; the status shows **Patched (Logitech G29)**.
- [x] In game (pt-BR):
  - gameplay and menu prompts show icons with no number on top;
  - the sharpness is comparable to the legacy build;
  - the Settings → Controls → Wheel list shows icons for buttons and the D-pad.
- [x] Optional: the same list with the game in English.
- [x] **Restore** from the app; the game shows numbers again and the status shows
  **Original**.
- [x] Window, texts and warning accepted.

Result (2026-10-24, build `0.1.0-test-002`): the user reported that every check passed.
The small menu prompts look smoother than with the legacy build; the slightly rough
edge seems to be gone. **Accepted.**
