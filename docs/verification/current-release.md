# Current Release

Package `OneMoreDawn` version `0.1.5` for Super Fantasy Kingdom `0.8.070` (Steam build `26958097`).

## Build and Package Inputs

- C# project and checks. [OneMoreDawn.csproj](../../OneMoreDawn.csproj) · [tests](../../tests)
- Package manifest, icon, and recipe. [thunderstore/manifest.json](../../thunderstore/manifest.json) · [thunderstore/icon.png](../../thunderstore/icon.png) · [package.py](../../package.py)
- Packaged player guide and release notes. [thunderstore/README.md](../../thunderstore/README.md) · [CHANGELOG.md](../../CHANGELOG.md)
- Code license. [LICENSE](../../LICENSE)
- Selected in-game screenshots. [docs/screenshots/current](../screenshots/current)

## Release Record

- Release destinations are the public GitHub repository `GKJ-Super-Fantasy-Kingdom/one-more-dawn`, source tag `v0.1.5`, and the Thunderstore listing `GKJ/OneMoreDawn` in Super Fantasy Kingdom → Mods.
- MIT covers the mod code. The package icon and game artwork retain their respective ownership.
- The local candidate contains the copper-framed icon, the code license, and the exact gameplay DLL used in the 0.1.5 playtest. Candidate ZIP SHA-256 `8f531f30e1f77693ef347192ec94a7ebcf1d0a71b09b5bf72869c2ffefc09cd7`. Packaged DLL SHA-256 `fbc37b09bbb6d8163c3786aece3f7cfb0763ba873559c13d4b4efa1631e96083`.
- The isolated source build, progression fixtures, native binding checks, missing-input diagnostic, README check, and exact ZIP member verification passed. The rebuilt DLL's IL matches the tested DLL after removing disassembler header comments.
- The 0.1.5 Human playtest confirmed two separate 231-enemy reinforcement waves on Day 35 at Curse 3 with no Bonfires, followed by a fresh Continue and a 474-enemy Day 36 wave.
- Nine raw 0.1.5 Human screenshots from an upgraded kingdom cover Day 29, Day 30, both Day 35 bosses, and the Day 36 wave. The three approved public images show Day 30 dawn, the Day 30 calendar at 1.5×, and Magister on Day 35. Capture receipts identify the exact DLL carried by the ZIP.
