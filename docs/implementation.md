# Native integration

The production DLL binds to the 0.8.070 Managed assembly with SHA-256 `b17e8a5530632393b24f582350366ed55475f34ffb197b0b394ea179480354c5`. Build properties `GameDir` and `ProfileDir` can select equivalent installation and BepInEx paths. The package carries the mod DLL alone under `plugins/`.

## Day 29 and weekly settlement

The native Day 29 predicates and Glory threshold decide whether the Ultimate Boss spawns. The mod observes the actual boss registration. On its death it closes the ordinary and recurring villain spawn paths and zeroes the 999 remaining-spawns sentinel. Living enemies stay registered. The Day X display and timed horde bonuses end with the horde. Later ordinary days and weekly encounters keep the regular game clock. The boss's death cutscene, drops, and observers run before the day clock exits the native Day 29 overtime branch. Clearance waits on the real monster count, native chest and provocation checks, and the combat-end event. The normal Day 29 combat reward is collected by the native save callback.

Weekly bosses use the four regular prefabs chosen by the installed game's seeded boss table. Day 35 starts with tier 1, Day 42 with tier 2, Day 49 with tier 3, and Day 56 with tier 4. Later weeks repeat the rotation, and each day steps through tiers from its starting point. The mod reserves one slot at a time and waits for native death teardown and chest handling before reusing the native intro. A scoped chest reservation pairs with the game's own chest spawn. If its native relic pool is exhausted, opening that chest resolves the reservation and shows a message. The other native boss drops still go through the game. Duplicate boss-death notifications and successful settlement requests are guarded within the scene.

The ordinary quota reads Day 27's native wave minimum. The mod adds eight per later ordinary wave before the native Bonfire multiplier, Curse multiplier and rounding steps. The native wave table and enemy level use Day 27's roster ceiling. The native random prefab lookup is clamped to that ceiling. Existing evolved-enemy week modifiers remain active. Native per-enemy timing and the Rush flag still control arrivals, with pending quota keeping the evening open.

## Checkpoint ownership

The mod stores no extra persistent fields. Native `GameManager.DayEnd` invokes `BeforeSave` and writes the kingdom checkpoint with `isNight=true` and `day=currentDay-1`. Native title Continue routes that checkpoint to the correct tavern. `TavernSaveManager.Save` advances the stored day, sets `isNight=false`, recomputes the payload hash and uses native backup rotation. Dawn reads the appropriate race and profile slot, reads the existing run ID, and restores `day+1`. The mod extends the native day limit only for restored post-finale campaign days and the completed Day 29 handoff. Mid-battle exit and retry keep the game's usual checkpoint rules. Native win and run-finalization logic still owns non-extended runs and Challenges.

## Optional mods

Nights of Terror reads the native ordinary quota at dusk and reserves its own midnight group. The two mods' clearance checks can both run in the evening. Weekly boss days and Day 29 are outside its midnight schedule. Mini-Boss Waves keeps Day 29 and the original pre-boss days eligible and has no hook on the weekly boss spawner.

From Day 30, the native calendar's 28 regular cells use the block containing the current day. The base calendar renders that block with the current date selected. Native hover events receive a cell number and the mod maps it to the displayed date. When Visitor Calendar 0.1.4 is present, the same mapping applies as it binds each cell, so it uses absolute dates for appointments, details, and focus. Day 29 still uses the native Day X cell when played.

## Local checks

Run `dotnet run --project tests/ProgressionChecks.csproj -c Release` for quota growth, weekly and 28-day boundaries, and idempotent boss sequencing. Run `pwsh -File tests/VerifyNative.ps1` for the installed assembly signatures and inspected IL sites. Run `python package.py` to build the Release DLL and the Thunderstore import ZIP.
