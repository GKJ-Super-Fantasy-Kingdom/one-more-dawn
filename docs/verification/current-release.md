# Current release

- Status — Local package verified.
- Package — OneMoreDawn 0.1.6
- Game — Super Fantasy Kingdom 0.8.071
- ZIP filename — OneMoreDawn-0.1.6.zip
- ZIP SHA-256 — a7d1bd2d2dc59c1d38480b4925eba10da0e3a68973d73522407a64ae8be07f94
- DLL SHA-256 — 5ac201f1296cabcec308eaef459059bcfc7261ea2b8f427cbbb2de5479b6f93d
- Verified on — 2026-12-01
- Evidence scope — Installed game checks, package verification and managed-code equivalence with the live-tested candidate.

## Build and package inputs

- [Build project](../../OneMoreDawn.csproj), [package recipe](../../package.py), [manifest](../../thunderstore/manifest.json), [player guide](../../thunderstore/README.md), and [icon](../../thunderstore/icon.png).
- Source revision 31f8a64dbd37f7249550b73752280f3b58922fea. The package was built from an isolated clean revision against Steam build 27039786 and the BepInEx 5 loader.

## Verification

- Checked manifest, plugin name and version, archive member inventory, icon, README and license bytes.
- Compared the release DLL with the candidate. Managed signatures, method bodies, exception handlers, dependency references, and embedded resources matched after allowing for version metadata.
- The prior-version DLL passed the native Ultimate Boss, tavern and Day 30 morning checkpoint on a copied Human campaign.

- In-game screenshots [day30-dawn-game-071-1x](../../docs/screenshots/current/day30-dawn-game-071-1x.png).
