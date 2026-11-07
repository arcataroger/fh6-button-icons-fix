// FH6 Button Icons Fix — profile builder prototype (Next version). Wheel presses are simulated.
// Uses $, PROFILES, state, render, fillProfiles and toast from prototipo.js.
"use strict";

const G29_ICON = (n) => `../profiles/logitech-g29/icons/${String(n).padStart(2, "0")}.png`;

// The symbols printed on the wheel. Only the face buttons, bumpers, triggers and the menu
// buttons change between the two styles; the rest is the same on every wheel.
const STYLES = {
  playstation: {
    name: "PlayStation style",
    platforms: "PC, PS4, PS5",
    note: "Cross, Circle, Square, Triangle and the PS button.",
    face: [
      ["cross", "Cross", { img: G29_ICON(1) }],
      ["circle", "Circle", { img: G29_ICON(3) }],
      ["square", "Square", { img: G29_ICON(2) }],
      ["triangle", "Triangle", { img: G29_ICON(4) }],
      ["l1", "L1", { img: G29_ICON(6) }],
      ["r1", "R1", { img: G29_ICON(5) }],
      ["l2", "L2", { img: G29_ICON(8) }],
      ["r2", "R2", { img: G29_ICON(7) }],
      ["share", "SHARE", { img: G29_ICON(9) }],
      ["options", "OPTIONS", { img: G29_ICON(10) }],
      ["l3", "L3", { img: G29_ICON(12) }],
      ["r3", "R3", { img: G29_ICON(11) }],
      ["home", "PS", { img: G29_ICON(25) }],
    ],
  },
  xbox: {
    name: "Xbox style",
    platforms: "PC, Xbox One, Xbox Series X|S",
    note: "A, B, X, Y and the Xbox button.",
    face: [
      ["cross", "A", { text: "A", tone: "xa" }],
      ["circle", "B", { text: "B", tone: "xb" }],
      ["square", "X", { text: "X", tone: "xx" }],
      ["triangle", "Y", { text: "Y", tone: "xy" }],
      ["l1", "LB", { text: "LB", tone: "pill" }],
      ["r1", "RB", { text: "RB", tone: "pill" }],
      ["l2", "LT", { text: "LT", tone: "pill" }],
      ["r2", "RT", { text: "RT", tone: "pill" }],
      ["share", "View", { text: "⧉", tone: "plain" }],
      ["options", "Menu", { text: "≡", tone: "plain" }],
      ["l3", "LS", { text: "LS", tone: "plain" }],
      ["r3", "RS", { text: "RS", tone: "plain" }],
      ["home", "Xbox", { text: "✕", tone: "xhome" }],
    ],
  },
};

const COMMON = [
  ["plus", "Plus", { img: G29_ICON(20) }],
  ["minus", "Minus", { img: G29_ICON(21) }],
  ["dial-cw", "Dial clockwise", { img: G29_ICON(22) }],
  ["dial-ccw", "Dial counter-clockwise", { img: G29_ICON(23) }],
  ["dial-press", "Dial press", { img: G29_ICON(24) }],
  ["dpad-up", "D-pad up", { text: "▲", tone: "plain" }],
  ["dpad-down", "D-pad down", { text: "▼", tone: "plain" }],
  ["dpad-left", "D-pad left", { text: "◀", tone: "plain" }],
  ["dpad-right", "D-pad right", { text: "▶", tone: "plain" }],
];

const SHIFTER = [
  ["gear-1", "1st gear", { img: G29_ICON(13) }],
  ["gear-2", "2nd gear", { img: G29_ICON(14) }],
  ["gear-3", "3rd gear", { img: G29_ICON(15) }],
  ["gear-4", "4th gear", { img: G29_ICON(16) }],
  ["gear-5", "5th gear", { img: G29_ICON(17) }],
  ["gear-6", "6th gear", { img: G29_ICON(18) }],
  ["gear-7", "7th gear", { text: "7", tone: "plain" }],
  ["gear-r", "Reverse", { img: G29_ICON(19) }],
];

// Generic symbols for buttons that are not in the standard list.
const EXTRA_SYMBOLS = [
  ["enter", "Enter", { text: "↵", tone: "plain" }],
  ["back", "Back", { text: "↩", tone: "plain" }],
  ["horn", "Horn", { text: "♪", tone: "plain" }],
  ["star", "Star", { text: "★", tone: "plain" }],
  ...[1, 2, 3, 4, 5, 6].map((n) => [`num-${n}`, `Button ${n}`, { text: String(n), tone: "pill" }]),
];

// What a G29 reports for each standard button, so the simulated presses look real.
// D-pad directions come from the POV hat on the G29, as on most wheels.
const SIMULATED = {
  cross: 1, square: 2, circle: 3, triangle: 4, r1: 5, l1: 6, r2: 7, l2: 8, share: 9, options: 10,
  r3: 11, l3: 12, "gear-1": 13, "gear-2": 14, "gear-3": 15, "gear-4": 16, "gear-5": 17,
  "gear-6": 18, "gear-r": 19, plus: 20, minus: 21, "dial-cw": 22, "dial-ccw": 23,
  "dial-press": 24, home: 25,
  "dpad-up": "pov-up", "dpad-down": "pov-down", "dpad-left": "pov-left", "dpad-right": "pov-right",
};
const MISSING_ON_G29 = new Set(["gear-7"]);

// The connected wheel (prototype bar) and a gamepad, as Windows lists them.
const devices = () => [USB_NAMES[connectedModel()], "Xbox Wireless Controller"].filter(Boolean);
const NEW_MODEL = "";

const STEPS = ["Wheel", "Buttons", "Shifter", "Extra buttons", "Save"];

const b = {
  step: 0,
  style: "playstation",
  model: NEW_MODEL,     // catalog name, or NEW_MODEL for a wheel that is not in the catalog
  credit: "",
  saved: null,          // the saved profile, while the share screen shows
  hasShifter: null,     // null = not answered yet
  results: {},          // item key -> number | "pov-…" | "skip"
  current: null,        // item key being captured
  flash: null,          // { key, text } shown right after a press
  error: null,
  extras: [],           // { number, symbol }
  pendingExtra: null,   // number waiting for a symbol
  name: "",
};

const buttonItems = () => [...STYLES[b.style].face, ...COMMON];
const stepItems = () => (b.step === 1 ? buttonItems() : b.step === 2 ? SHIFTER : []);
const allSymbols = () => [...STYLES[b.style].face, ...COMMON, ...SHIFTER, ...EXTRA_SYMBOLS];
const symbolOf = (key) => allSymbols().find(([k]) => k === key);

function badge([, label, art], size = "") {
  if (art.img) {
    const img = document.createElement("img");
    img.src = art.img;
    img.alt = img.title = label;
    img.className = `b-icon ${size}`;
    return img;
  }
  const span = document.createElement("span");
  span.className = `b-icon badge ${art.tone} ${size}`;
  span.textContent = art.text;
  span.title = label;
  return span;
}

const resultText = (r) =>
  r === undefined ? "—" : r === "skip" ? "Skipped" : String(r).startsWith("pov-")
    ? `D-pad ${r.slice(4)}` : `Button ${r}`;

function el(tag, cls, text) {
  const e = document.createElement(tag);
  if (cls) e.className = cls;
  if (text !== undefined) e.textContent = text;
  return e;
}

// ---------- open / close ----------
// Opens with the given catalog model, or the selected/connected one.
function openBuilder(model) {
  const pick = typeof model === "string" ? model : state.selected.model || connectedModel();
  Object.assign(b, { step: 0, hasShifter: null, results: {}, current: null, flash: null,
    error: null, extras: [], pendingExtra: null, name: "", saved: null,
    model: catalogEntry(pick) ? pick : NEW_MODEL });
  if (b.model) b.style = catalogEntry(b.model).style;
  $("builder").hidden = false;
  document.querySelector("#win-new .app").hidden = true;
  renderBuilder();
}

function closeBuilder() {
  $("builder").hidden = true;
  document.querySelector("#win-new .app").hidden = false;
}

// ---------- rendering ----------
function renderBuilder() {
  $("b-steps").replaceChildren(...STEPS.map((name, i) => {
    const li = el("li", b.saved || i < b.step ? "done" : i === b.step ? "on" : "", name);
    li.dataset.n = i + 1;
    return li;
  }));
  const body = $("b-body");
  body.replaceChildren();
  if (b.saved) return renderShare(body);
  [renderStyle, renderCapture, renderShifter, renderExtras, renderSave][b.step](body);

  $("b-back").hidden = b.step === 0;
  $("b-back").onclick = () => { b.step--; b.current = null; b.error = null; renderBuilder(); };
  const last = b.step === STEPS.length - 1;
  $("b-next").textContent = last ? "Save profile" : "Next";
  $("b-next").disabled = !canContinue();
  $("b-next").onclick = last ? save : () => { b.step++; b.current = null; b.error = null; renderBuilder(); };
}

function canContinue() {
  const noWheel = !connectedModel();
  switch (b.step) {
    case 0: return !noWheel;
    case 1: return buttonItems().every(([k]) => b.results[k] !== undefined);
    case 2: return b.hasShifter === false || (b.hasShifter && SHIFTER.every(([k]) => b.results[k] !== undefined));
    case 3: return b.pendingExtra === null;
    case 4: return Boolean(b.model) || b.name.trim().length > 0;
  }
}

function renderStyle(body) {
  const noWheel = !connectedModel();
  body.append(el("p", "b-lead",
    "The game only shows button numbers, like “Button 3”. This builder finds out which button "
    + "of your wheel has each number. You do it once; other players with the same wheel can use your profile."));

  const dev = el("div", "card b-card");
  dev.append(el("span", "card-label", "Wheel"));
  if (noWheel) {
    dev.append(el("p", "b-warn", "No wheel found. Connect your wheel, wait a few seconds and it shows up here."));
  } else {
    const wrap = el("div", "select");
    const sel = document.createElement("select");
    sel.replaceChildren(...devices().map((d) => new Option(d, d)));
    wrap.append(sel);
    dev.append(wrap, el("p", "b-hint", "Pick the wheel, not a gamepad or separate pedals. "
      + "In the game it must be Device 1."));
  }
  body.append(dev);

  // Which catalog model this is. A wheel that is not in the list gets a name in the last step.
  const model = el("div", "card b-card");
  model.append(el("span", "card-label", "Wheel model"));
  const mwrap = el("div", "select");
  const msel = document.createElement("select");
  msel.append(...CATALOG.map((c) => new Option(c.name, c.name)), new Option("My wheel isn't in the list", NEW_MODEL));
  msel.value = b.model;
  msel.onchange = (e) => {
    b.model = e.target.value;
    if (b.model) b.style = catalogEntry(b.model).style;
    b.results = {};
    renderBuilder();
  };
  mwrap.append(msel);
  const known = b.model && mappingsFor(b.model).length;
  model.append(mwrap, el("p", "b-hint", !b.model
    ? "Pick the button symbols below; you name the wheel at the end."
    : known ? "This wheel already has a mapping. Yours is added next to it, and players vote for the one that works."
    : "Nobody has mapped this wheel yet."));
  body.append(model);

  const card = el("div", "card b-card");
  card.append(el("span", "card-label", "Button symbols on your wheel"));
  const opts = el("div", "b-styles");
  for (const [id, style] of Object.entries(STYLES)) {
    const opt = el("button", "b-style" + (b.style === id ? " on" : ""));
    opt.type = "button";
    opt.setAttribute("aria-pressed", String(b.style === id));
    const icons = el("span", "b-style-icons");
    icons.append(...style.face.slice(0, 4).map((s) => badge(s, "sm")), badge(style.face[12], "sm"));
    opt.append(icons, el("b", "", style.name), el("span", "b-hint", style.note));
    opt.disabled = Boolean(b.model) && b.style !== id;
    opt.onclick = () => { b.style = id; b.results = {}; renderBuilder(); };
    opts.append(opt);
  }
  card.append(opts, el("p", "b-hint", (b.model ? "Set by the wheel model. " : "")
    + "Plus, Minus, the dial, the D-pad and the shifter look the same on both."));
  body.append(card);
}

function renderShifter(body) {
  body.append(el("p", "b-lead", "Do you have a gear shifter connected to the wheel?"));
  const seg = el("div", "b-choice");
  for (const [value, text] of [[true, "Yes, map the shifter"], [false, "No shifter"]]) {
    const btn = el("button", "btn secondary" + (b.hasShifter === value ? " on" : ""), text);
    btn.type = "button";
    btn.onclick = () => { b.hasShifter = value; b.current = null; renderBuilder(); };
    seg.append(btn);
  }
  body.append(seg);
  if (b.hasShifter) renderCapture(body);
}

function renderCapture(body) {
  const items = stepItems();
  if (b.current === null) b.current = (items.find(([k]) => b.results[k] === undefined) || [null])[0];
  const item = items.find(([k]) => k === b.current);
  const done = items.filter(([k]) => b.results[k] !== undefined).length;

  const panel = el("div", "card b-capture");
  if (item) {
    const big = badge(item, "lg");
    const text = el("div", "b-capture-text");
    const ask = el("h3", "");
    ask.append("Press ", el("b", "", item[1]), " on your wheel");
    text.append(ask);
    if (b.flash) text.append(el("p", "b-ok", `✓ ${b.flash}`));
    else if (b.error) text.append(el("p", "b-err", b.error));
    else text.append(el("p", "b-listen", "Listening…"));
    const actions = el("div", "b-capture-actions");
    const skip = el("button", "btn secondary small", "My wheel doesn't have it");
    skip.type = "button";
    skip.onclick = () => record("skip");
    const sim = el("button", "btn small proto", "Simulate press");
    sim.type = "button";
    sim.onclick = simulatePress;
    actions.append(skip, sim);
    text.append(actions);
    panel.append(big, text);
  } else {
    const text = el("div", "b-capture-text");
    text.append(el("h3", "", "All set"), el("p", "b-hint", "Click any button below to map it again."));
    panel.append(text);
  }
  const bar = el("div", "b-bar");
  bar.append(el("span", "", `${done} of ${items.length}`));
  const track = el("div", "progress static");
  const fill = el("span");
  fill.style.width = `${(100 * done) / items.length}%`;
  track.append(fill);
  bar.append(track);
  panel.append(bar);
  body.append(panel);

  const list = el("div", "b-list");
  list.append(...items.map((it) => {
    const r = b.results[it[0]];
    const cell = el("button", "b-item" + (it[0] === b.current ? " current" : "")
      + (r === "skip" ? " skipped" : "") + (r !== undefined && r !== "skip" ? " mapped" : ""));
    cell.type = "button";
    cell.title = `Map ${it[1]} again`;
    cell.append(badge(it, "sm"), el("span", "b-item-label", it[1]), el("span", "b-item-result", resultText(r)));
    cell.onclick = () => { b.current = it[0]; b.flash = b.error = null; renderBuilder(); };
    return cell;
  }));
  body.append(list);
}

function simulatePress() {
  if ($("proto-dup").checked) {
    $("proto-dup").checked = false;
    const used = Object.entries(b.results).find(([, r]) => r !== "skip");
    const usedName = used ? symbolOf(used[0])[1] : "Cross";
    b.error = `That button is already ${usedName}. Press ${symbolOf(b.current)[1]}, or click ${usedName} below to map it again.`;
    return renderBuilder();
  }
  if (MISSING_ON_G29.has(b.current)) {
    toast("A G29 shifter has no 7th gear: use “My wheel doesn't have it”.");
    return;
  }
  record(SIMULATED[b.current]);
}

function record(result) {
  const key = b.current;
  b.results[key] = result;
  b.error = null;
  b.flash = result === "skip" ? null : resultText(result);
  renderBuilder();
  setTimeout(() => {
    b.flash = null;
    if (b.current === key) b.current = null; // move on to the next unmapped item
    if (!$("builder").hidden) renderBuilder();
  }, result === "skip" ? 0 : 650);
}

function renderExtras(body) {
  body.append(el("p", "b-lead", "Does your wheel have buttons that were not on the list? "
    + "Press each one and pick a symbol for it. Skip this if there are none."));
  const panel = el("div", "card b-capture");
  const text = el("div", "b-capture-text");
  if (b.pendingExtra === null) {
    text.append(el("h3", "", "Press a button that is not mapped yet"), el("p", "b-listen", "Listening…"));
    const sim = el("button", "btn small proto", "Simulate press");
    sim.type = "button";
    sim.onclick = () => { b.pendingExtra = 26 + b.extras.length; renderBuilder(); };
    const actions = el("div", "b-capture-actions");
    actions.append(sim);
    text.append(actions);
  } else {
    text.append(el("h3", "", `Button ${b.pendingExtra}: pick a symbol`));
    const used = new Set([...Object.keys(b.results), ...b.extras.map((x) => x.symbol)]);
    const palette = el("div", "b-palette");
    palette.append(...allSymbols().filter(([k]) => !used.has(k)).map((s) => {
      const btn = el("button", "b-pick");
      btn.type = "button";
      btn.title = s[1];
      btn.append(badge(s, "sm"));
      btn.onclick = () => {
        b.extras.push({ number: b.pendingExtra, symbol: s[0] });
        b.pendingExtra = null;
        renderBuilder();
      };
      return btn;
    }));
    const cancel = el("button", "link", "Cancel");
    cancel.type = "button";
    cancel.onclick = () => { b.pendingExtra = null; renderBuilder(); };
    text.append(palette, cancel);
  }
  panel.append(text);
  body.append(panel);

  if (b.extras.length) {
    const list = el("div", "b-list");
    list.append(...b.extras.map((x, i) => {
      const cell = el("div", "b-item mapped");
      const remove = el("button", "link", "Remove");
      remove.type = "button";
      remove.onclick = () => { b.extras.splice(i, 1); renderBuilder(); };
      cell.append(badge(symbolOf(x.symbol), "sm"), el("span", "b-item-label", symbolOf(x.symbol)[1]),
        el("span", "b-item-result", `Button ${x.number}`), remove);
      return cell;
    }));
    body.append(list);
  }
}

function mappedButtons() {
  const rows = Object.entries(b.results)
    .filter(([, r]) => r !== "skip")
    .map(([k, r]) => ({ key: k, result: r }));
  rows.push(...b.extras.map((x) => ({ key: x.symbol, result: x.number })));
  return rows.sort((x, y) => sortValue(x.result) - sortValue(y.result));
}
const sortValue = (r) => (typeof r === "number" ? r : 1000);

function renderSave(body) {
  const card = el("div", "card b-card");
  if (b.model) {
    card.append(el("span", "card-label", "Wheel model"), el("p", "b-name", b.model));
  } else {
    card.append(el("label", "card-label", "Wheel model"));
    const input = document.createElement("input");
    input.className = "b-input";
    input.placeholder = "For example: Fanatec CSL Steering Wheel P1";
    input.value = b.name;
    const shown = el("p", "b-hint", "Shown in the list as ");
    const shownAs = el("b", "b-shown", fullName());
    shown.append(shownAs, ". The platforms come from the button symbols you picked.");
    input.oninput = (e) => {
      b.name = e.target.value;
      shownAs.textContent = fullName();
      $("b-next").disabled = !canContinue();
    };
    card.append(input, shown);
  }
  card.append(el("label", "card-label b-gap", "Credit as (optional)"));
  const credit = document.createElement("input");
  credit.className = "b-input";
  credit.placeholder = "Your GitHub user name or a nickname";
  credit.value = b.credit;
  credit.oninput = (e) => { b.credit = e.target.value.trim(); };
  card.append(credit, el("p", "b-hint", "Shown as “Mapped by” next to the wheel. "
    + "Your game version (3.461.691.0) is saved with the mapping."));
  body.append(card);

  const rows = mappedButtons();
  const skipped = Object.values(b.results).filter((r) => r === "skip").length;
  const sum = el("div", "card b-card b-summary");
  sum.append(el("span", "card-label", `${rows.length} buttons mapped` + (skipped ? ` · ${skipped} skipped` : "")));
  const grid = el("div", "grid b-grid");
  grid.append(...rows.map(({ key, result }) => {
    const fig = document.createElement("figure");
    const cap = document.createElement("figcaption");
    const sym = symbolOf(key);
    if (typeof result === "number") cap.append(el("b", "", String(result)), ` · ${sym[1]}`);
    else cap.append(el("b", "", sym[1]));
    fig.append(badge(sym, "md"), cap);
    return fig;
  }));
  sum.append(grid);
  body.append(sum);
}

// After saving: the profile works here already; sending it is optional.
function renderShare(body) {
  const done = el("div", "card b-capture");
  const text = el("div", "b-capture-text");
  text.append(el("h3", "", "✓ Profile saved"), el("p", "b-hint",
    `${b.saved.model} now works on this PC. Install the icons from the launcher to see it in the game.`));
  done.append(text);
  body.append(done);

  const share = el("div", "card b-card");
  share.append(el("span", "card-label", "Share it with other players"));
  share.append(el("p", "b-lead", "Send the mapping to the developer. It is checked and added to the next "
    + "version, so everyone with this wheel gets it."));
  const actions = el("div", "b-capture-actions");
  const send = el("button", "btn primary", "Send to the developer");
  send.type = "button";
  send.onclick = () => toast("Opens a GitHub issue with the mapping filled in. Sign in and click Submit.");
  const copy = el("button", "btn secondary", "Copy mapping");
  copy.type = "button";
  copy.onclick = () => toast("Mapping copied. Paste it on Discord or in an e-mail if you don't use GitHub.");
  actions.append(send, copy);
  share.append(actions);
  const sent = {
    model: b.saved.model, style: b.style, author: b.saved.author, gameVersion: b.saved.gameVersion,
    buttons: Object.fromEntries(b.saved.buttons.map((x) => [x.number === "D-pad" ? x.symbol[0] : x.number, x.symbol[0]])),
  };
  share.append(el("p", "b-hint", "What is sent (nothing personal besides the credit name):"),
    el("pre", "b-json", JSON.stringify(sent)));
  body.append(share);

  $("b-back").hidden = true;
  $("b-next").textContent = "Back to the launcher";
  $("b-next").disabled = false;
  $("b-next").onclick = closeBuilder;
}

const fullName = () => b.model || `${b.name.trim()} (${STYLES[b.style].platforms})`;

function save() {
  const profile = {
    id: `custom-${PROFILES.length}`,
    name: fullName(),
    model: fullName(),
    author: b.credit || "you",
    confirmations: 0,
    gameVersion: "3.461.691.0",
    buttons: mappedButtons().map(({ key, result }) => ({
      number: typeof result === "number" ? result : "D-pad",
      label: symbolOf(key)[1],
      icon: symbolOf(key)[2].img || "",
      symbol: symbolOf(key),
    })),
    errors: [],
    custom: true,
  };
  PROFILES.push(profile);
  b.saved = profile;
  selectModel(profile.model, profile);
  renderBuilder();
}

$("open-builder").onclick = openBuilder;
$("b-close").onclick = closeBuilder;
