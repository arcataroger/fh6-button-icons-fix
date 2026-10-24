// FH6 Wheel Icons — interactive prototype. No real actions: every operation is simulated.
"use strict";

const $ = (id) => document.getElementById(id);

const G29_LABELS = [
  "Cross", "Square", "Circle", "Triangle", "R1", "L1", "R2", "L2", "SHARE", "OPTIONS",
  "R3", "L3", "Shifter 1st", "Shifter 2nd", "Shifter 3rd", "Shifter 4th", "Shifter 5th",
  "Shifter 6th", "Shifter reverse", "Plus", "Minus", "Dial clockwise",
  "Dial counter-clockwise", "Dial press", "PS",
];

const PROFILES = [
  {
    id: "logitech-g29",
    name: "Logitech G29",
    buttons: G29_LABELS.map((label, i) => ({
      number: i + 1,
      label,
      icon: `../profiles/logitech-g29/icons/${String(i + 1).padStart(2, "0")}.png`,
    })),
    errors: [],
  },
  {
    id: "example-broken",
    name: "Example wheel (profile with errors)",
    buttons: [],
    errors: [
      "icons/03.png: the file does not exist.",
      "Button 140: button numbers go from 1 to 128.",
    ],
  },
];

const OTHER_INSTALLED = "Thrustmaster T300 RS";

// Core messages, copied from Installer.cs so the prototype speaks like the app.
const CORE = {
  updated: "The game files have changed, probably after a game update. Use the current files as originals to continue.",
  oldPatch: "The game files have changed and still contain an old patch. Verify the game files in the Xbox app or Steam, then try again.",
  running: "Forza Horizon 6 is running. Close the game and try again.",
  failed: "Could not install the patched files: access to media\\UI.zip was denied. The original files were put back.",
};

const state = {
  game: "found",          // found | none
  kind: "original",       // original | patched | unknownNoMarks | unknownMarks
  installed: null,        // installed profile name when kind = patched
  selected: PROFILES[0],
  faqAcknowledged: false,
  busy: null,             // progress text while an operation runs
  error: null,
  seeAll: false,
};

// ---------- status mapper (mirrors the planned App-side mapper) ----------
function presentStatus() {
  const p = state.selected;
  const valid = p.errors.length === 0;
  if (state.busy) return { tone: "busy", title: "Working…", body: state.busy };
  if (state.error) {
    return { tone: "error", title: "Something went wrong", body: state.error,
      primary: { label: "Try again", run: recheck } };
  }
  if (state.game === "none") {
    return { tone: "warning", title: "Forza Horizon 6 not found",
      body: "Click Browse… under Game and pick the game's Content folder.",
      primary: { label: "Find game folder", run: browse } };
  }
  switch (state.kind) {
    case "original":
      return { tone: "ready", title: "Ready to install",
        body: "Your game shows button numbers for your wheel. Install the icons to see the real buttons.",
        primary: { label: "Install icons", run: install, enabled: valid } };
    case "patched":
      if (state.installed === p.name) {
        return { tone: "installed", title: "Icons installed",
          body: `Forza Horizon 6 shows the ${p.name} icons.`,
          secondary: { label: "Restore original game files", run: restore } };
      }
      return { tone: "installed", title: `${state.installed} icons installed`,
        body: `Install the ${p.name} icons instead, or restore the original files.`,
        primary: { label: `Install ${p.name} icons`, run: install, enabled: valid },
        secondary: { label: "Restore original game files", run: restore } };
    case "unknownNoMarks":
      return { tone: "warning", title: "The game was updated", body: CORE.updated,
        primary: { label: "Use current files as originals", run: adopt } };
    case "unknownMarks":
      return { tone: "warning", title: "Game files need a repair", body: CORE.oldPatch };
  }
}

// ---------- rendering ----------
function render() {
  const s = presentStatus();
  $("status").dataset.tone = s.tone;
  $("status-title").textContent = s.title;
  $("status-body").textContent = s.body;
  $("progress").hidden = s.tone !== "busy";

  setButton($("primary"), s.primary);
  setButton($("secondary"), s.secondary);

  const busy = Boolean(state.busy);
  $("profile").disabled = busy;
  $("browse").disabled = busy;

  renderGame();
  renderWheel();
}

function renderGame() {
  const found = state.game === "found";
  $("install").replaceChildren(new Option(found
    ? String.raw`D:\JOGOS\MICROSOFT\Forza Horizon 6\Content` : "Forza Horizon 6 was not found"));
  $("install").disabled = !found || Boolean(state.busy);
  $("d-store").textContent = found ? "Xbox app" : "—";
  $("d-version").textContent = found ? "3.461.691.0" : "—";
  $("d-store").classList.toggle("missing", !found);
  $("d-version").classList.toggle("missing", !found);
}

function setButton(el, action) {
  el.hidden = !action;
  if (!action) return;
  el.textContent = action.label;
  el.disabled = action.enabled === false;
  el.onclick = action.run;
}

function renderWheel() {
  const p = state.selected;
  const strip = $("strip"), grid = $("grid"), errors = $("profile-errors");
  strip.replaceChildren(...p.buttons.slice(0, 8).map((b) => icon(b.icon, b.label)));
  grid.replaceChildren(...p.buttons.map((b) => {
    const fig = document.createElement("figure");
    const cap = document.createElement("figcaption");
    cap.innerHTML = `<b>${b.number}</b> · ${b.label}`;
    fig.append(icon(b.icon, b.label), cap);
    return fig;
  }));
  const hasButtons = p.buttons.length > 0;
  $("see-all").hidden = !hasButtons;
  $("see-all").textContent = state.seeAll ? "Show fewer" : `See all ${p.buttons.length}`;
  // Which of strip/grid shows is decided in CSS: the wide layout always shows the grid.
  $("wheel").dataset.all = String(state.seeAll);
  grid.hidden = strip.hidden = !hasButtons;
  errors.hidden = p.errors.length === 0;
  errors.textContent = "This profile can't be used:\n• " + p.errors.join("\n• ");
}

function icon(src, alt) {
  const img = document.createElement("img");
  img.src = src;
  img.alt = alt;
  img.title = alt;
  return img;
}

// ---------- simulated operations ----------
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

async function run(steps, onSuccess) {
  state.error = null;
  if ($("proto-running").checked) {
    state.error = CORE.running;
    return render();
  }
  for (const step of steps) {
    state.busy = step;
    render();
    await sleep(700);
  }
  state.busy = null;
  if ($("proto-fail").checked) {
    $("proto-fail").checked = false;
    state.error = CORE.failed;
  } else {
    onSuccess();
  }
  render();
}

async function install() {
  if (!state.faqAcknowledged) {
    const ok = await dialog({
      title: "Before you install",
      body: "FH6 Wheel Icons changes Forza Horizon 6 UI files on your computer. The Forza Support FAQ says modifying game files is not allowed, so use it at your own risk. You can restore the original game files at any time from this window.",
      ok: "I understand",
    });
    if (!ok) return;
    state.faqAcknowledged = true;
  }
  await run(
    ["Backing up the original game files", "Reading the game's languages", "Building the icon textures",
     "Patching the game's UI", "Verifying the patched files", "Installing the patched files"],
    () => {
      state.kind = "patched";
      state.installed = state.selected.name;
      toast(`${state.selected.name} icons installed. Start the game to see them.`);
    });
}

async function restore() {
  await run(["Restoring the original files", "Verifying the original files"], () => {
    state.kind = "original";
    state.installed = null;
    toast("The original game files are back.");
  });
}

async function adopt() {
  const ok = await dialog({
    title: "Use current files as originals?",
    body: "Do this only after a game update or a file verification in the Xbox app or Steam. The current files will be backed up first.",
    ok: "Use as originals",
  });
  if (!ok) return;
  await run(["Backing up the current game files"], () => { state.kind = "original"; });
}

function recheck() {
  state.error = null;
  render();
}

function browse() {
  toast("A folder picker opens here.");
  state.game = "found";
  state.kind = "original";
  syncProtoState();
  render();
}

// ---------- dialog and toast ----------
function dialog({ title, body, ok }) {
  $("modal-title").textContent = title;
  $("modal-body").textContent = body;
  $("modal-ok").textContent = ok;
  $("modal").hidden = false;
  $("modal-ok").focus();
  return new Promise((resolve) => {
    const close = (value) => {
      $("modal").hidden = true;
      $("modal-ok").onclick = $("modal-cancel").onclick = null;
      resolve(value);
    };
    $("modal-ok").onclick = () => close(true);
    $("modal-cancel").onclick = () => close(false);
  });
}

let toastTimer;
function toast(text) {
  const t = $("toast");
  t.textContent = text;
  t.hidden = false;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => (t.hidden = true), 2600);
}

// ---------- prototype controls ----------
function applyProtoState(value) {
  state.error = null;
  state.busy = null;
  state.game = value === "nogame" ? "none" : "found";
  state.kind = { original: "original", patched: "patched", "patched-other": "patched",
    "unknown-nomarks": "unknownNoMarks", "unknown-marks": "unknownMarks", nogame: "original" }[value];
  state.installed = value === "patched" ? state.selected.name
    : value === "patched-other" ? OTHER_INSTALLED : null;
  render();
}

function syncProtoState() {
  $("proto-state").value = state.game === "none" ? "nogame"
    : state.kind === "patched" ? (state.installed === state.selected.name ? "patched" : "patched-other")
    : { original: "original", unknownNoMarks: "unknown-nomarks", unknownMarks: "unknown-marks" }[state.kind];
}

function init() {
  $("profile").replaceChildren(...PROFILES.map((p, i) => new Option(p.name, i)));
  $("profile").onchange = (e) => {
    state.selected = PROFILES[Number(e.target.value)];
    state.seeAll = false;
    render();
  };
  $("see-all").onclick = () => { state.seeAll = !state.seeAll; renderWheel(); };
  $("browse").onclick = browse;
  document.querySelectorAll("[data-fake]").forEach((a) =>
    a.addEventListener("click", (e) => { e.preventDefault(); toast(a.dataset.fake); }));

  $("proto-state").onchange = (e) => applyProtoState(e.target.value);
  $("proto-reset").onclick = () => { state.faqAcknowledged = false; toast("First-run confirmation will show again."); };
  document.querySelectorAll("[data-design]").forEach((b) => (b.onclick = () => {
    document.querySelectorAll("[data-design]").forEach((x) => x.classList.toggle("on", x === b));
    $("win-new").hidden = b.dataset.design !== "new";
    $("win-old").hidden = b.dataset.design !== "old";
  }));
  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape" && !$("modal").hidden) $("modal-cancel").click();
  });

  $("old-grid").replaceChildren(...PROFILES[0].buttons.map((b) => {
    const fig = document.createElement("figure");
    fig.append(icon(b.icon, b.label), document.createTextNode(`${b.number} – ${b.label}`));
    return fig;
  }));

  render();
}

init();
