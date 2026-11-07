// FH6 Button Icons Fix — wheel catalog prototype (Next version).
// The list shows every known wheel model, mapped or not. A model can have several mappings
// from different players; the one with the most confirmations is the official one.
// Uses $, PROFILES, state, render and toast from prototipo.js.
"use strict";

const PS_PLATFORMS = "PC, PS4, PS5";
const XBOX_PLATFORMS = "PC, Xbox One, Xbox Series X|S";

// Model names carry the platforms, so the PlayStation and Xbox versions of a wheel never mix.
// The real list needs research; these entries only show the shape.
const CATALOG = [
  ["Logitech G29", "playstation", PS_PLATFORMS],
  ["Logitech G920", "xbox", XBOX_PLATFORMS],
  ["Logitech G923", "playstation", PS_PLATFORMS],
  ["Logitech G923", "xbox", XBOX_PLATFORMS],
  ["Thrustmaster T300 RS", "playstation", "PC, PS3, PS4, PS5"],
  ["Thrustmaster T248", "playstation", PS_PLATFORMS],
  ["Thrustmaster T248X", "xbox", XBOX_PLATFORMS],
  ["Thrustmaster TMX", "xbox", XBOX_PLATFORMS],
].map(([model, style, platforms]) => ({ name: `${model} (${platforms})`, model, style }));

// USB names Windows reports for the wheels the prototype can "connect".
const USB_NAMES = {
  "Logitech G29 (PC, PS4, PS5)": "Logitech G29 Driving Force Racing Wheel",
  "Logitech G923 (PC, Xbox One, Xbox Series X|S)": "Logitech G923 Racing Wheel for Xbox One and PC",
};

// A second G29 mapping from another player, made on an older game version.
PROFILES.push({
  ...PROFILES[0],
  id: "logitech-g29-2",
  author: "ana-sim",
  confirmations: 3,
  gameVersion: "3.402.118.0",
  name: "Logitech G29 (PC, PS4, PS5)",
  alternative: true,
});

const connectedModel = () => $("proto-connected").value;
const catalogEntry = (name) => CATALOG.find((c) => c.name === name);
const mappingsFor = (name) => PROFILES
  .filter((p) => p.model === name)
  .sort((x, y) => y.confirmations - x.confirmations);
const unmapped = (name) => ({ name, model: name, buttons: [], errors: [], unmapped: true });

function fillCatalog() {
  const group = (label, entries) => {
    const g = document.createElement("optgroup");
    g.label = label;
    g.append(...entries.map((c) => new Option(c.name, c.name)));
    return g;
  };
  // Wheels made in the builder that are not in the catalog yet still show up.
  const extra = PROFILES.filter((p) => p.model && !catalogEntry(p.model))
    .map((p) => ({ name: p.model }));
  const all = [...CATALOG, ...extra.filter((x, i, a) => a.findIndex((y) => y.name === x.name) === i)];
  const mapped = all.filter((c) => mappingsFor(c.name).length);
  const notYet = all.filter((c) => !mappingsFor(c.name).length);
  $("profile").replaceChildren(group("Mapped", mapped), group("Not mapped yet", notYet));
  $("profile").value = state.selected.model;
}

function selectModel(name, mapping) {
  const list = mappingsFor(name);
  state.selected = mapping || list[0] || unmapped(name);
  state.seeAll = false;
  fillCatalog();
  render();
}

function renderMapping() {
  const row = $("mapping-row");
  const p = state.selected;
  row.replaceChildren();
  if (!isNext()) return;
  if (p.model === connectedModel()) row.append(Object.assign(document.createElement("span"),
    { className: "tag", textContent: "Connected to this PC" }));
  if (p.unmapped) {
    row.append(document.createTextNode("No mapping yet."));
    return;
  }
  const list = mappingsFor(p.model);
  const credit = document.createElement("span");
  credit.innerHTML = `Mapped by <b>${p.author === "you" ? "you" : "@" + p.author}</b>`
    + ` · ${p.confirmations ? `✓ ${p.confirmations} players confirmed` : "not confirmed yet"}`
    + ` · game ${p.gameVersion}`;
  row.append(credit);
  if (list.length > 1) {
    const wrap = document.createElement("div");
    wrap.className = "select mapping-select";
    const sel = document.createElement("select");
    sel.title = "Other mappings of this wheel";
    sel.append(...list.map((m, i) => new Option(
      `${i === 0 ? "Official: " : ""}@${m.author} · ${m.confirmations} ✓ · game ${m.gameVersion}`,
      PROFILES.indexOf(m))));
    sel.value = String(PROFILES.indexOf(p));
    sel.onchange = (e) => selectModel(p.model, PROFILES[Number(e.target.value)]);
    wrap.append(sel);
    row.append(wrap);
  }
}

// After install, "Did it work?" opens the mapping's GitHub issue, where the vote is a reaction.
$("vote-yes").onclick = () => toast("Opens this mapping's GitHub issue: react with 👍 to confirm it works.");
$("vote-no").onclick = () => toast("Opens the issue to report it, and offers to create your own mapping.");

// Plugging in a wheel selects its model, as a suggestion the player can change.
$("proto-connected").onchange = () => {
  if (isNext() && connectedModel()) selectModel(connectedModel());
  else render();
  if (!$("builder").hidden) renderBuilder();
};

applyVersion($("proto-version").value);
