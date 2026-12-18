---
title: The Rifle tab
nav_order: 8
---

# The Rifle tab

**Goal of this article:** describe the sight and the barrel so that the geometry is right, the clicks in
the table are your clicks, and spin drift and aerodynamic jump can be computed at all.

Two groups, separated by a line: the **sight** above the bore — starting with the reticle of the scope —
and the **barrel** that spins the bullet.
Neither is about zeroing — the zero distance lives on its own tab.

<a href="screenshots/params_4_rifle.png"><img src="screenshots/params_4_rifle.png" width="560"
alt="The Rifle tab: sight height, horizontal and vertical click values, then barrel preset, rifling direction and twist rate"></a>

*The sight filled in, a preset chosen for the barrel. (Taken before the Reticle row replaced the sight
preset.)*

## The fields

| Field | Imperial | Metric | What it is |
|---|---|---|---|
| **Reticle** | — | — | The reticle of your scope, picked with *Select Reticle…*; fills the fields below that it knows. *Clear* drops it |
| Sight Height | inch | mm | Height of the line of sight above the bore. The one field this tab cannot do without |
| H Click | angular | angular | Windage per click of your turret. Optional |
| V Click | angular | angular | Elevation per click. Optional |
| **Barrel Preset** | — | — | A named barrel from the dictionary; fills the two fields below |
| Rifling | — | — | Twist direction: *Not Set*, *Left* or *Right* |
| Twist Rate | inch | mm | The distance the bullet travels in one full turn. Disabled until a direction is chosen |

Click values are **angular and not tied to the measurement system** — a metric shooter with an MOA scope
is perfectly normal. The boxes default to `mil`, and the unit dropdown beside each takes whatever your
turret is marked in: `0.1 mrad`, `0.25 moa`, `0.5 in/100yd`, `0.5 ths`. Note that `mil` in the
dropdown is the **military mil**, 1/6400 of a circle — about 1.9 % smaller than a milliradian. A scope
sold as "0.1 mil per click" is almost always milliradian: choose `mrad`.

## Sight height, and why it is not a detail

The sight sits above the bore, so the line of sight and the barrel are two different lines that cross.
Everything about the shape of a trajectory relative to your crosshair follows from that: the bullet
starts below the line of sight, rises through it at the **near zero**, arcs above it, and comes back down
through it at the zero distance you asked for. A taller sight makes the barrel point further up to reach
the same zero, which moves the near zero out and raises the mid-range arc.

Measure it from the **centre of the bore to the centre of the scope tube** — not to the top of the
turret, and not to the bottom of the objective. On an AR-pattern rifle it is around 2.6 in; on a bolt gun
with a normal mount, 1.5 to 1.8 in.

It is also the one field on this tab the calculation cannot do without — the sight has no geometry without
it. Leave it empty and OK asks *"Rifle not filled. Use default values?"*; accept, and it becomes **3 in**,
while the click values and the twist you did enter are kept.

## The reticle

*Select Reticle…* opens a `.reticle` file — the shipped ones are in `data/reticle`, and the
[Reticle Editor](reticle-editor.md) makes your own. A reticle can carry more than its drawing: the sight
height and the click values of the scope it belongs to, the zero it was designed for, and the marks of a
custom elevation turret. Picking one puts all of that to work:

- **The sight height and click values are filled in** — only those the reticle actually has; a field it
  says nothing about keeps what you typed. The twist is never touched: a reticle's rifling describes the
  barrel it was designed with, not yours.
- **Its zero is offered for the [Zero tab](zero-tab.md).** If the reticle names a zero distance, a vertical
  offset or the cartridge it was zeroed with, you are asked whether to apply them; *Yes* sets the zero
  distance, the vertical offset and the **zero ammunition** — the shot's own ammunition stays as it is.
- **A custom elevation turret appears on the [Parameters tab](parameters-tab.md#turret-marks)**, as a list
  of its marks.
- **The trajectory window opens with it** in the reticle view, so its BDC marks are checked against your
  load straight away.

The reticle is saved **inside the trajectory file**, whole — not as a path to the `.reticle` file — so a
shot opens with its reticle on another computer, and later edits to the file do not change a saved shot.
Opening a saved shot does not refill the fields: what was saved is what you get, even if it was edited
after the reticle was picked.

The sight presets of earlier versions are no longer offered here; the reticle replaced them.

## Barrel presets

The barrel dropdown reads `data/dictionaries.xml`, the file that ships beside the application, and fills
the direction and twist rate. The shipped list covers common service and sporting rifles — `M16A3/M4` at
1:7 in, `AK-74` at 200 mm, and so on.

- **Editing a field does not fight the dropdown.** The combo falls back to *(select)* only once a value
  no longer matches the preset it came from, so a preset stays named while it is still true and stops
  claiming credit as soon as you change something.
- **You can add your own.** `Tools → Edit Barrels…` edits the same dictionary and saves it to
  `user-dictionaries.xml`, beside the executable. Worth doing once for each rifle you actually shoot — and
  an update cannot overwrite it, though it will add any new presets a release brings
  (see [Updating the application](updating.md)).

## Click values buy you two things

They are optional, and the trajectory is identical without them — but:

- **The two *Clicks* columns in the table** convert the elevation and windage corrections into turret
  clicks. Without click values, both columns read **n/a**; the corrections themselves are still there in
  the adjustment columns, in whatever angular unit you chose under `View → Angular Units`.
- **Dialled clicks on the Parameters tab.** If you have already cranked 12 clicks of elevation onto the
  turret, that tab takes the count and needs the click size to turn it into an angle.

Enter them separately for H and V because some scopes genuinely differ, and because a windage turret and
an elevation turret can be marked in different steps.

Note that click size and **`View → Angular Units` are unrelated**. The angular unit decides how holds and
corrections are *displayed*; the click size describes your hardware. A metric shooter with 0.25 MOA
turrets reading holds in mils is a perfectly coherent setup.

## The barrel: what the twist actually buys

The rifling group is what makes two correction terms computable:

- **Spin drift** — a spin-stabilised bullet drifts sideways in the direction of its spin, growing with
  roughly the 1.8th power of time of flight. That exponent is the important part: it is nothing you could
  measure at 100, and inches at 1,000.
- **Crosswind aerodynamic jump** — a vertical shift imparted at the muzzle by a crosswind, whose size
  depends on the bullet's stability and length in calibres.

Both need **three** things, and it is the combination people miss: the **twist** (here), plus the
bullet's **diameter and length** (on the [Ammunition tab](ammunition-tab.md#when-diameter-and-length-are-needed)).
Leave any one of them out and **both terms are silently absent** — no warning, just a different
trajectory. The windage column then contains wind and nothing else.

**Direction is not cosmetic.** A right-hand twist drifts the bullet right, a left-hand twist drifts it
left, and the same sign flips the direction of aerodynamic jump. Since the windage column carries wind
and spin drift **together**, the two can partly cancel: a right-twist rifle in a wind coming from your
right is being pushed left by the air and right by the spin, and at some distance those are equal.

Twist rate is entered as the **distance for one full turn** — a 1:7 in barrel is `7 in`, an AK-74 is
`200 mm`. Smaller number, faster twist. The **Twist Rate** box stays greyed out until you pick a
direction, because a twist rate with no direction cannot say which way the bullet drifts; leaving
*Rifling* at *Not Set* is how you say "I do not know the twist", and it is the honest answer if you do
not.

## Things that catch people out

- **Clicks entered, sight height forgotten.** OK calls the tab "not filled" and offers the default 3 in —
  a sight height that is probably not yours. Fill it in rather than accepting.
- **Answering *Yes* to a reticle's zero after setting your own.** It overwrites the zero distance and the
  zero ammunition; answer *No* to keep yours.
- **Twist entered, bullet dimensions not.** Spin drift and aerodynamic jump still do not happen; the
  twist alone is not enough.
- **Sight height measured to the wrong place.** Centre of bore to centre of tube.
- **Expecting the *Clicks* columns to work without click values.** They read n/a; that is the field
  asking to be filled in.
- **A custom dictionary lost on upgrade.** `data/dictionaries.xml` is shipped, so a fresh archive
  replaces it.

## Next

[The Zero tab](zero-tab.md) — zero distance, impact offset, and zeroing with a different cartridge,
atmosphere or wind than the shot.

---

[← Contents](index.md)
