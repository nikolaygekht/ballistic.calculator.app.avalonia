# PSO-1 — SVD, and the one reticle here that needs the turret dialled

Drawn in **Soviet thousandths**, which is what the scope is graduated in: 1 ths = 1/6000 of a circle =
1.0472 mrad = 3.6 MOA. One windage mark and one drum click are both 0.5 ths, and the shipped `PSO-1 Optics`
sight preset uses exactly that: `0.5ths` (0.524 mrad). Until 2026-11 it said `5cm/100m`, which is
0.4775 ths — 4.5 % under half a thousandth; the real drum is the coarser one.

Field of view 79 × 79 ths. The circle is the **drawn field boundary, not an etched element** — it is
sized to enclose the etching, while the real 6° field is 50 ths in radius. Layout follows the
canonical PSO-1 drawing.

## Why the three chevrons are not ordinary hold-overs

The **main chevron** is the aiming mark for whatever range the elevation drum is dialled to
(100…1000 m). The three chevrons below it mean something only with the **drum set to 10** — dialled
for 1000 m. With that on the turret:

- the **main chevron** is the 1000 m hold;
- the three below are **1100, 1200 and 1300 m**.

**Dialling to 1000 m is 30 vertical clicks** — 30 × 0.5 ths = 15 ths up from the 100 m setting.

## Calibration

| | |
|---|---|
| Projectile | 57-N-323S LPS ball, 9.6 g |
| Ballistic coefficient | 0.400 G1 |
| Muzzle velocity | 830 m/s |
| Twist | 1:320 mm RH |
| Sight height | 65 mm |
| Atmosphere | ICAO sea level |
| Reference | hold(*R*) minus hold(1000 m) — **not** drop from a 100 m zero |
| Library entry | `7.62x54/57N323S` — the LPS ball the chevrons were computed from |

## The marks

| Below the main chevron | Range (drum at 10) |
|---|---|
| 3.162 ths | 1100 m |
| 6.714 ths | 1200 m |
| 10.647 ths | 1300 m |

Recomputing the load puts those three holds at **3.166 / 6.719 / 10.654 ths** against the etched
**3.162 / 6.714 / 10.647** — agreement to five thousandths of a thousandth, which is what identifies
the load and the drum setting together. Read at any other drum setting the spacing does not fit.

## The drum

The reticle file carries the scope's turrets: **0.5 ths** clicks on both turrets and the elevation drum as a
custom vertical scale, marks **1 … 10** for 100 … 1000 m, zero mark **1**. No drum table was found, so the
angles are this file's load (above) computed from the 100 m zero, rounded to whole 0.5 ths clicks, with
mark 10 set to the real drum's **15 ths** (30 clicks) instead of the computed 14.0:

| Mark | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---|---|---|---|---|---|---|---|---|---|
| Computed, ths | 0 | 0.51 | 1.35 | 2.39 | 3.63 | 5.09 | 6.82 | 8.86 | 11.26 | 14.03 |
| **In the file, ths** | 0 | 0.5 | 1.5 | 2.5 | 3.5 | 5 | 7 | 9 | 11.5 | **15** |
| Lands at, m | 100 | 199 | 316 | 410 | 491 | 595 | 710 | 807 | 910 | 1032 |

The rounding moves a mark by at most a quarter of a thousandth, up to ~16 m of range in the flat part of the
trajectory. The extra thousandth at 10 is about 1.05 m of height at 1000 m and, with this load, moves the
range the main chevron is zeroed for from 1000 m to about 1032 m.

## In the app

The *Far BDC* overlay labels marks from your *current* solution, so there are two ways to see this:

1. **Set the zero to 1000 m** — simplest, and the labels land on 1100 / 1200 / 1300.
2. **Keep the 100 m zero and dial it** — pick this reticle with *Select Reticle…* on the Rifle tab (it
   fills the 65 mm sight height and the `0.5 ths` clicks, and offers its 100 m zero for the Zero tab), then
   choose drum mark **10** in *Turret Mark* on the Parameters tab — that is **30** V-Clicks.

With an ordinary 100 m zero and *nothing* dialled, the overlay labels these three marks with whatever
ranges they happen to correspond to from the crosshair — correct arithmetic, but not what the etching
means.

## One honest discrepancy

The real drum was cut to the issue firing tables, and this model puts the 1000 m come-up at **14.0 ths
(28 clicks)** rather than 15. It moves where the main chevron lands by about 1 ths; it does not touch
the spacing of the three chevrons below it, which is what they are read by.

## The rangefinder

At lower left, and nothing to do with drop: put the target's feet on the horizontal base line and its
head on the curve, then read the range off the numbers — hundreds of metres, 2 nearest the centre out
to 10 at the far left. It assumes the true **1.7 m** target height.
