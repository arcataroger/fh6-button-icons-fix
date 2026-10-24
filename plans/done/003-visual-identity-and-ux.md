# 003 — Visual identity and user experience

- Status: Completed
- Priority: High
- Created on: 2026-10-24
- Completed on: 2026-10-24

## Goal

Give FH6 Wheel Icons a visual identity and redesign the launcher for a non-technical
player who only runs the exe, picks a wheel and installs the icons. Technical details stay
reachable but out of the way. Split the documentation into a short user README and a
`CONTRIBUTING.md` for people who add wheels or work on the code.

## Context

- Plan 002 delivered a working launcher (0.1.0, committed, not published). The user
  accepted it but finds the window ugly. It shows every control at the same level:
  - the FAQ banner;
  - the game folder, store and version;
  - the profile selector and the icon grid;
  - the status line and three buttons.
- Everything in the window lives in `src/Fh6WheelIcons.App/MainWindow.xaml(.cs)`.
  Core already exposes `InstallStatus` (kind, profile, message, allowed actions).
- The README mixes user and contributor content. The roadmap item "Contributor guide"
  is covered by this plan.

## Decisions taken with the user

- **Style:** dark theme with a fixed graphite background and one brand accent colour on
  the primary button and the status. The theme does not follow the system light/dark
  setting.
- **Accent colour:** orange `#FF6B1A`. It must not copy the Forza Horizon pink or
  magenta, nor use any Forza or manufacturer logo.
- **Display name:** "FH6 Wheel Icons" in the window title, header, icon and README. The
  repository, exe, zip and data folder keep `fh6-wheel-icons`.
- **Logo and app icon:** a steering wheel outline with a button disc in the accent
  colour, drawn by the project as a vector.
- **Layout:** a single simple screen, from top to bottom:
  - a header with the logo and name;
  - a large status card in plain language;
  - a "Game" card, always visible: the game install selector with **Browse…**, the store,
    the game version, and the backup folder with **Open** (changed from a collapsed
    **Details** section at the user's request);
  - a "Your wheel" card with the profile selector and a short icon strip, where
    **See all** shows every icon in a grid with themed scrollbars;
  - one primary action button, plus a secondary one when it applies;
  - a footer with Help (README), GitHub, the app version and the FAQ line.
- **Prototype:** an interactive HTML prototype in `design/` (`prototipo.html`, `.css`,
  `.js`, names chosen by the user) is the visual reference for the WPF window. It
  simulates every state and the first-run dialog, and can switch to the 0.1.0 window
  for comparison.
  The user approved the prototype on 2026-10-24.
- **FAQ warning:** the first time the player installs, a dialog explains that modifying
  game files is against the Forza Support FAQ and asks for confirmation ("I understand").
  The choice is remembered. A short line with the FAQ link stays in the footer at all
  times, so the tool never hides that it modifies game files.
- **Language:** English only. Translation goes to the roadmap.
- **Docs:**
  - The README is short and user-first: download, open, three steps with screenshots of
    the new window, limitations, disclaimer.
  - `CONTRIBUTING.md` covers:
    - adding a wheel: finding each button's number in the game, drawing icons by the art
      rules, the profile format, testing locally, opening the PR;
    - building and testing the code.
  - GitHub issue templates (new wheel, bug report) and a pull request template.

## Technical decisions (agent)

- **Version:** 0.2.0 (MINOR: new first-run confirmation and a redesigned window; no
  breaking change). The test build is `0.2.0-test-003`. 0.1.0 stays closed in the
  CHANGELOG, whether or not it is published.
- **Theme:** a WPF resource dictionary (`Theme.xaml`) with colours, brushes, text styles
  and control styles (Button primary/secondary/link, ComboBox, Expander, card Border,
  ScrollBar). Font: the system Segoe UI Variable, falling back to Segoe UI. The title bar
  is made dark with `DwmSetWindowAttribute(DWMWA_USE_IMMERSIVE_DARK_MODE)`.
- **Logo source:** XAML geometry in `Logo.xaml`, used in the header. A reproducible
  generator renders it to PNG sizes 16–256 and packs `app.ico` (PNG-compressed entries).
  The generator is a .NET file-based app in `tools/`, and the generated `app.ico` is
  committed and set as `ApplicationIcon`.
- **Status presentation:** a small App-side mapper from `InstallStatus` (plus the busy and
  error states) to a title, an explanation, a colour and the primary and secondary
  actions:
  - Original: "Install icons".
  - Patched with the selected profile: installed, with **Restore original game files**
    as a secondary action.
  - Patched with another profile: switch to the selected wheel.
  - UnknownWithoutMarks: the game was updated; offers **Use current files as originals**.
  - UnknownWithMarks: asks the player to verify the game files in the Xbox app or Steam.

  Core messages stay the source of truth for the reason; the App only words the title and
  the action.
- **First-run acknowledgement:** stored in `state.json` as an optional
  `faqAcknowledgedOn` date. The store format version stays 1, because old files simply
  lack the field. The setting lives in Core's `AppStore` and is tested there.
- **Screenshots:** taken from the app running against the fake install in `_legacy/`
  with `FH6WI_DATA_DIR`. The fake install and the data folder are mapped to a
  neutral drive with `subst` so no personal path shows. They are saved in `docs/images/`.
- **No change** to the profile format, the patch or the install logic.

## Scope

- In: theme and control styles, logo and app icon, redesigned main window and dialogs,
  first-run FAQ confirmation, dark title bar, status presentation, README rewrite,
  `CONTRIBUTING.md`, GitHub templates, screenshots, product and docs updates, test build.
- Out: translation, a profile builder (roadmap), new profiles, Core patch changes, code
  signing, publishing a release.

## Desired state

A player who has never seen the app opens it and immediately sees:
- whether the icons are installed;
- which wheel is selected;
- a single obvious button to install or restore.

Error and unknown states explain what to do in plain words. The window looks like a
product with its own identity. The README gets a player through installation in three
steps, and `CONTRIBUTING.md` lets a contributor add a wheel without asking.

## Risks

- **Custom WPF styles can break keyboard focus or accessibility.** Mitigation: keep the
  focus visuals, check tab order and sizes in the smoke test.
- **Low contrast on dark backgrounds.** Mitigation: text colours chosen for at least
  4.5:1 against their background, checked with a contrast calculation.
- **Screenshots may expose local paths.** Mitigation: `subst` drive for the fake install; check every image
  before committing.

## Assumptions

- Windows 10 1809+ or 11 (the dark title bar attribute is ignored on older builds).
- The fake install in `_legacy/` is still available for smoke tests and screenshots.

## Validation strategy

- Core tests for the acknowledgement setting (round trip, old files without the field).
- Build with zero warnings; all tests pass.
- UI smoke test with UI Automation on the fake install:
  - first-run dialog appears once;
  - Install → Restore round trip leaves the files byte-identical;
  - the Game card shows the install, store and version;
  - tab order reaches every control.
- Manual visual check of every status on screenshots (original, patched, other profile,
  unknown with and without marks, busy, error).
- Contrast ratios calculated for the theme colours.

## Phase 1 — Identity and theme

- [x] Record the identity (name, colours, logo) in `docs/product.md`.
- [x] `Theme.xaml` with colours, typography and control styles, merged in `App.xaml`.
- [x] `Logo.xaml` geometry; `tools/` icon generator; `app.ico` set as `ApplicationIcon`.
- [x] Dark title bar.

Criterion: build has zero warnings; the exe shows the new icon; contrast ratios computed
and at least 4.5:1 for body text.

Result: build 0 warnings. WCAG ratios: text 14.9/13.4, secondary 7.6/6.8, dark text on
orange 6.3, orange link on card 6.9, footer text 5.7 (all at least 4.5:1).

## Phase 2 — Acknowledgement in Core

- [x] `faqAcknowledgedOn` in `StoreState`, read and written by `AppStore`; tests.

Criterion: tests pass, including loading a 0.1.0 `state.json` without the field.

Result: two new tests; 181 tests pass.

## Phase 3 — Main window

- [x] New layout: header, status card, wheel card with icon strip and **See all**,
  Game card, primary action, footer with Help, GitHub, version and the FAQ line.
- [x] Status mapper for every state, including busy and error.
- [x] First-run FAQ dialog and restyled confirmation dialogs.
- [x] Profile errors and "no profiles found" shown inside the wheel card.

Criterion: smoke test passes on the fake install; screenshots of every status reviewed.

Result: smoke test (fake install on a `subst` drive) passes with 0 failures:
- first-run dialog once, `faqAcknowledgedOn` saved;
- Install → Restore twice, files byte-identical;
- updated-game and locked-file states;
- tab order reaches every control.

Screenshots reviewed; the busy state finishes too fast to capture on the fake install.

## Phase 4 — Docs and templates

- [x] Rewrite `README.md` user-first, with screenshots in `docs/images/`.
- [x] `CONTRIBUTING.md` (add a wheel; build and test).
- [x] `.github/ISSUE_TEMPLATE/` (new wheel, bug report) and
  `.github/pull_request_template.md`.
- [x] Update `docs/product.md` (layout, roadmap) and `AGENTS.md` (current state, the new
  docs in the references table); `CHANGELOG.md` under `[Unreleased]`.

Criterion: every link in the README and `CONTRIBUTING.md` resolves to an existing file or
section; no local path in images.

Result: every local link and anchor in the README and `CONTRIBUTING.md` resolves.
The README logo is the app logo on a graphite tile, so it shows on light and dark
GitHub themes.

## Phase 5 — Build

- [x] Version 0.2.0 in `Directory.Build.props`; publish `0.2.0-test-003` to
  `releases/test/` as a zip with the exe and `profiles/`; record its SHA-256.

Criterion: build has zero warnings, tests pass, the zip opens and the app starts from it.

Result: `releases/test/fh6-wheel-icons-0.2.0-test-003-win-x64.zip`, 27 entries (exe +
`profiles/`), SHA-256 `1E14A2017550D19C02CDDF74459F655989AF8E381B512BB2758820463FD10E14`.
The app starts from the extracted zip.

## Phase 6 — Corrections after the first Milestone round

- [x] One scroll bar only, inside the wheel card: the window no longer scrolls; the
  wheel card is capped to the space above the actions, and the "See all" grid scrolls
  inside it with the themed scroll bar. The actions stay visible right below the card.
  The window opens at 600×820 (minimum 520×700).
- [x] Focus rings drawn with `FocusVisualStyle`, so they show for keyboard navigation
  only and no longer stay around a button after a mouse click.

Criterion: build has zero warnings; smoke test passes; tab order reaches every control.

Result: smoke test 0 failures; the tab order reaches every control, now starting at the
wheel selector. The test build was rebuilt in place:
`fh6-wheel-icons-0.2.0-test-003-win-x64.zip`, SHA-256
`240047FB052B550A4FBFCF35B35ABB6A1A5E50FD4274F97E3E0636F7EFBEFDD3`.

## Phase 7 — Responsive layout and actions in the status card

- [x] The actions moved into the status card, right under the status text, so the
  primary action is always visible at the top. Two buttons sit side by side when there
  is room and one above the other otherwise.
- [x] Windows 900 px wide or more use two columns: status and Game on the left, the
  wheel card filling the right column with every icon and no "See all". Narrower
  windows keep one column, with the "See all" grid scrolling inside the wheel card.
  The icon rows stay packed at the top of the card on tall windows. The code-behind
  that capped the wheel card's height was removed.
- [x] The tab order follows the screen: actions, Game card, wheel selector, "See all",
  footer.
- [x] The prototype in `design/` was updated first and approved.
- [x] The README screenshots were refreshed.

Criterion: build has zero warnings; tests pass; smoke test passes, including a wide
window capture; tab order reaches every control.

Result: 181 tests pass; smoke test 0 failures; tab order PrimaryButton > InstallBox >
Browse > Open backups > ProfileBox > See all > Help > GitHub > FAQ. Captures at 600 and
1400 px wide match the prototype. Two buttons side by side (another wheel's icons
installed) could not be reached with the fake install and were checked in the prototype
only. The test build was rebuilt in place:
`fh6-wheel-icons-0.2.0-test-003-win-x64.zip`, SHA-256
`D7B4E10409D323A70E901A8F63CA9C1F0F574C76AE2649D62F8B1BDFF60273A9`.

## Milestone — User validation

- [x] The window looks good and the identity (name, orange, logo, icon) is accepted.
- [x] On first install, the FAQ dialog appears once; the footer line is visible.
- [x] Install, and then Restore, on the real game from the new window; the status reads
  clearly in each state.
- [x] The Game card shows the game folder, store, version and Browse.
- [x] README and `CONTRIBUTING.md` read well for a player and for a contributor.

Round 1 (2026-10-24): the expanded "See all" grid showed a second scroll bar inside the
window's. The user wants the scroll inside the icon area only (fixed in Phase 6).

Round 2 (2026-10-24): with the action below the wheel card, the install button was
pushed down. The user asked for it at the top, always visible, and for a layout that
works on narrow and wide windows (fixed in Phase 7).

Round 3 (2026-10-24): the user tested the 0.2.0-test-003 build, including Install and
Restore on the real game, and accepted every check. The logo with the orange disc at the
hub was chosen; the prototype was aligned to it. Milestone accepted.
