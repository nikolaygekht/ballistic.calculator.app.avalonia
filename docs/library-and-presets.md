---
title: Ammunition library and presets
nav_order: 24
---

# Ammunition library and presets

**Goal of this article:** stop re-typing. Loads and barrels can be saved and reused, and they work in
different ways; the sight now comes with the [reticle](rifle-tab.md#the-reticle).

| What | Where it lives | How it is edited |
|---|---|---|
| **Loads** | One `.ammox` file per load, anywhere (`data/ammo` by default) | `Load` / `Save` on the Ammunition tab |
| **Sight presets** | Entries in `user-dictionaries.xml`, beside the executable — no longer used | — |
| **Barrel presets** | The same file | `Tools → Edit Barrels…` |

## The ammunition library is a folder of files

There is no library window and no database: a saved load is a **file**, and the "library" is whichever
folder you keep them in. The application defaults to `data/ammo`, where the shipped sample
cartridges live.

**Saving.** Fill in the [Ammunition tab](ammunition-tab.md#entering-a-load-by-hand-and-keeping-it) and press
**Save**. You get a `.ammox` file named after the load, holding everything on the tab: the three required
numbers, the drag table, diameter and length, a reference to a `.drg` if you attached one, and the four
descriptive fields.

**Loading.** **Load** accepts two formats:

- **`.ammox`** — what this application writes.
- **`.ammo`** — the format of the original WinForms *Ballistic Calculator .NET*, whose sample library ships
  here. That is why there is something to try before you have saved anything yourself.

Loading replaces the whole tab and nothing else; the conditions, rifle and zero stay as you had them.

Three things worth knowing about a folder-of-files library:

- **Organise it yourself.** Subfolders work — by calibre, by rifle, by purpose. The dialog just opens where
  it last was.
- **Name files so you can find them.** The suggested file name is the load's name, which is one more reason
  to fill that field in.
- **Keep your own files out of `data`.** A new release brings its own `data` folder and an overwrite can
  take your saves with it, so a folder of your own beside it — or anywhere else — is safer. See
  [Updating the application](updating.md).

## Sight presets

**Sight presets are no longer used.** The Rifle tab picks the [reticle](rifle-tab.md#the-reticle) of the
scope instead, which fills the sight height and click values and offers its own zero; a reticle of your own,
with your scope's sight height and clicks, is made in the [Reticle Editor](reticle-editor.md). The presets
stay in the dictionary file, untouched, but there is no longer an editor for them and nothing selects them.

## Barrel presets

`Tools → Edit Barrels…` edits the named barrels: a list on the left, the selected entry's fields on the
right, **Add**, **Delete** and **Reset** beneath, and **OK** / **Cancel**. **Reset** replaces the list with
the barrels the application ships with; it only changes what is on screen — nothing is written until
**OK**, so **Cancel** undoes it. Two fields:

| Field | What it does |
|---|---|
| **Name** | What appears in the dropdown |
| **Twist Rate** | Distance for one full turn — 7 in, 200 mm |
| **Direction** | **Left** or **Right** |

Both matter: the rate scales spin drift, the direction decides which way it goes. See
[the twist](rifle-tab.md#the-barrel-what-the-twist-actually-buys).

## One file, and an update cannot touch it

The barrel editor reads and writes this file, and saving writes the whole thing — the old sight presets
along with the barrels, unchanged. That file is **`user-dictionaries.xml`, beside the executable**, not the
`data/dictionaries.xml` that ships with the application. Three consequences:

- **It is plain XML and easy to read.** `<sight name="…" sight-height="2.6in" default-zero="100m"
  horizontal-click="0.1mrad" vertical-click="0.1mrad" />` — you can hand-edit or version it if you prefer.
  Units are written out, and any angular unit is accepted for clicks: the shipped file mixes `0.1mrad`,
  `0.25moa` and `0.5in/100yd`.
- **An update cannot overwrite it.** No release archive contains a file of that name. `data/dictionaries.xml`
  *is* replaced by every update, but the application only ever reads it: on first run to create your copy,
  and afterwards to add presets your file does not have yet.
- **New shipped presets appear; your entries are never modified.** Matching is by name. The flip side is
  that a *corrected* shipped preset will not reach an entry you already carry, and a shipped preset you
  delete reappears on the next start. **Reset** in either editor replaces that one list with the shipped
  presets — nothing is saved until OK, so Cancel undoes it.

[Updating the application](updating.md) covers this and the rest of what a release replaces.

## Which dialog opens in which units

The two dictionary editors are **standalone** — they describe hardware, not a shot — so they open in the
units of the **last trajectory you created**, remembered between sessions and imperial until you have
created one. The Ammunition tab's Load and Save, by contrast, belong to whichever trajectory window you are
editing.

That is the same rule as everywhere else in the application, and it is described under
[imperial or metric](first-trajectory.md#first-imperial-or-metric).

## Next

The manual's remaining articles — hit probability and the reference part (units, file formats, what the
model includes, troubleshooting) — are listed in [all articles](index.md#all-articles) and still to be
written.

---

[← Contents](index.md)
