# 001 — Project foundation

- Status: Completed
- Priority: High
- Created on: 2026-10-24
- Completed on: 2026-10-24

## Goal

Turn the working folder into the `fh6-wheel-icons` project, following the workflow of
[CSTM](https://github.com/marinsgabriel1997/CSTM), so that any new agent session (Claude
Code or Codex) can continue the work from the repository alone. Everything that so far
lived only in chat or in the agent's private memory must be in the repository.

## Context

- The G29 icon patch was researched and validated by hand with Python scripts. They live
  in `_legacy/` (local, untracked). The final installed build is
  `_legacy/outputs/teste-sem-anel`.
- What was learned is in `docs/research-notes.md`, and the step-by-step process is in
  `docs/how-it-works.md`.
- The folder has no git history. The old repository and its GitHub remote were deleted
  by the user to start clean.
- The local folder is still called `forza6-g29-icons`; the project name is
  `fh6-wheel-icons`.

## Decisions taken with the user

- **Name:** `fh6-wheel-icons`. It is a generic Forza Horizon 6 tool that gives racing
  wheels real button icons, not a G29-only patch. Other wheels are added by contributors
  through pull requests; the G29 is the first profile.
- **Product:** a simple Windows launcher. The user picks a wheel profile and uses
  **Apply icons** and **Restore**.
- **Stack** (for plan 002, not part of this plan): C# / .NET 10 LTS, WPF, self-contained
  single-file exe. Projects: Core library, WPF app, CLI, and xUnit tests. The user
  prefers Windows-native technology over Python.
- **Language:** everything in the project is in English: code, docs, UI, commits,
  templates. The chat with the user is in Portuguese.
- **No game files in the repository.** The patch is always built from the user's own
  game install.
- **License:** MIT © Gabriel de Marins.
- **Workflow:** adopt the CSTM rules in English.
  - `AGENTS.md`, numbered plans with a final "Milestone — User validation", and the
    subagent delegation rules.
  - Conventional Commits, Keep a Changelog, SemVer.
  - Releases with `SHA256SUMS.txt`.
- **No `SECURITY.md` and no dependabot** in this project (user decision, 2026-10-24).
- **README:** same structure and style as the CSTM README.
- **Agent instruction files:** `CLAUDE.md` is a single `@AGENTS.md` line, so Claude Code
  and Codex read the same rules.
- **Scope of this plan:** foundation only. The .NET solution and CI come
  in plan 002.
- **Migration from the legacy patch:** restore the game with the legacy manager script
  before testing the new tool. The new tool has no legacy code.
- **Folder rename:** in the Milestone, the user closes the session, closes VS Code,
  renames the folder to `fh6-wheel-icons` and reopens it.

## Scope

1. Plans folder: `plans/`, with completed plans moved to `plans/done/`.
2. `AGENTS.md`, adapted from CSTM, plus the project's domain rules: game patching
   safety, in-game test rounds, research docs upkeep, language. Also `CLAUDE.md`.
3. `README.md` in the CSTM style. It shows the honest current state: the tool is not
   released yet, and the G29 patch was validated by hand.
4. `docs/product.md`: scope, planned architecture, wheel profiles, limitations, out of
   scope.
5. `LICENSE` (MIT), `CHANGELOG.md`.
6. `.gitignore` (.NET, `_legacy/`, `.venv/`, `releases/`) and `.gitattributes`.
7. `git init` with `main` as the default branch. The first commit is made only with the
   user's explicit authorization.

Out of scope: any code, the .NET solution, CI workflows, issue and PR templates, the
contributor guide for new wheels, and the wheel profile format. All of these are part
of plan 002 or later plans.

## Desired state

- A new session that opens the repository learns from `AGENTS.md`, the docs and the
  plans:
  - what the project is and its current state;
  - the decisions taken so far;
  - how the user wants to work;
  - what comes next.
- `_legacy/`, `.venv/` and local outputs never appear in `git status`.
- No file in the repository contains game data.

## Risks

- **README overselling.** The README must not describe planned features as available.
- **Lost context.** Anything left only in the agent memory is lost when the folder is
  renamed. Agent memory is also copied to the path of the new folder name, but the
  repository is the source of truth.

## Assumptions

- The GitHub repository will be `github.com/marinsgabriel1997/fh6-wheel-icons`, created
  by the user when the first release is published. Badges and links point there.
- No version is declared until the tool exists. The first release (0.1.0) comes from
  plan 002.

## Validation strategy

- `git status` with the new `.gitignore` lists only project files.
- A scan of the tracked files finds no game files (`*.zip`, `*.swatchbin`, `*.xaml`).
- Every relative link in the Markdown files resolves.
- The user reviews the README, the AGENTS.md and the docs in the Milestone.

## Phase 1 — Governance files

- [x] `AGENTS.md` and `CLAUDE.md`.
- [x] `LICENSE`, `CHANGELOG.md`.
- [x] `.gitignore`, `.gitattributes`.

Criterion: files present and consistent with the decisions above.

## Phase 2 — Product docs and README

- [x] `docs/product.md`.
- [x] `README.md`.
- [x] Research docs cross-linked from README and AGENTS.md.

Criterion: every relative link resolves (link check script), no planned feature
described as available.

## Phase 3 — Repository

- [x] `git init -b main`.
- [x] `git status` shows only project files; no game data tracked.
- [x] Agent memory copied to the memory path for the renamed folder.

Criterion: checks above pass.

Results:

- `git status` lists only project files.
- No `.zip`, `.swatchbin` or `.xaml` file exists outside the ignored folders.
- A link check of all Markdown files found 0 broken links or anchors.
- Agent memory was copied to the `c--WORKSPACE-fh6-wheel-icons` project memory folder.

## Milestone — User validation

- [x] README, AGENTS.md and docs reviewed and accepted.
- [x] First commit authorized (proposed message: `chore: set up project foundation`).
- [x] Session closed, VS Code closed, folder renamed from `forza6-g29-icons` to
  `fh6-wheel-icons`, and the project reopened. A new session confirms it reads
  `AGENTS.md` and this plan.

Results:

- Folder renamed to `fh6-wheel-icons`. A new session read `AGENTS.md` and this plan.
- `.venv` still works under the new path (Pillow and texture2ddecoder import).
- Accepted by the user on 2026-10-24.
