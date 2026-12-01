# One More Dawn

Defeat the Ultimate Boss on Day 29 to stop the horde. The enemies already on the field still have to be cleared. After the boss's native cutscene and loot, take the usual tavern route to Day 30. Human and Undead campaigns use the same rule. The native Glory requirement for the Ultimate Boss still applies.

**Version 0.1.6** for Super Fantasy Kingdom 0.8.071.

## Installation

1. In Thunderstore Mod Manager or r2modman, select a Super Fantasy Kingdom profile.
2. Install [OneMoreDawn by GKJ](https://thunderstore.io/c/super-fantasy-kingdom/p/GKJ/OneMoreDawn/), or choose **Import local mod** if you have the ZIP. Allow the manager to install [BepInExPack](https://thunderstore.io/c/super-fantasy-kingdom/p/BepInEx/BepInExPack/) and [HideManagerGameObject Config](https://thunderstore.io/c/super-fantasy-kingdom/p/BepInEx/HideManagerGameObject_Config/) if prompted.
3. Start the game modded.

## Features

### After Day 29

Ordinary waves start from the native Day 27 base quota of 430. The default increase starts at eight on Day 30 and rises by one on each ordinary night. Day 30 starts at 438, Day 34 at 480, and Day 36 at 493. The game still rounds after applying Bonfires and rounds up after applying Curse. Rush keeps its normal spacing. If a wave runs past sunset, its remaining spawns arrive during evening overtime. The enemy roster and difficulty use the Day 27 tier ceiling. The base quota has a technical cap of one million.

Every seventh day is a boss day. Days 35–56 have two bosses, Days 63–84 have three, and Day 91 starts the four-boss block. The count grows by one every 28 days. Weeklies rotate through the four regular boss tiers and use the native intro, death, and chest flow for each boss. Clear the current boss's enemies and collect its chest to bring on the next boss.

The clock shows the actual day. From Day 30, the calendar opens to the 28-day block containing today and highlights the date. Use **Previous** and **Next** to browse other blocks. Reopening the calendar returns to today. Weekly boss dates are red. Challenge endings and the normal finale for runs without a spawned Ultimate Boss use the game's own rules.

## How to Use

1. Defeat the Ultimate Boss on Day 29 and clear the enemies already on the field.
2. Take the normal tavern route to Day 30.
3. Use **Previous** and **Next** in the extended calendar to browse date ranges.

### Configuration

Edit `BepInEx/config/gkj.onemoredawn.cfg` in your mod profile while the game is closed. The settings load on launch and apply to extended campaign days. Values already saved in the file take priority over the defaults below.

| Setting | Default | Effect |
| --- | --- | --- |
| `WaveGrowthPerDay` | `8` | Sets the first increase in base wave size on Day 30. |
| `WaveGrowthIncreasePerDay` | `1` | Raises the increase by this amount at each interval. Use `0` for constant growth. |
| `WaveGrowthIncreaseInterval` | `1` | Counts ordinary nights between growth increases. Use `2` for +8, +8, +9, +9 with the other defaults. Boss nights are skipped. |
| `BossLevelAdjustment` | `0` | Adds or subtracts levels from each extended weekly boss. The minimum boss level is 1. |
| `MaximumBossesPerNight` | `0` | Caps the number of bosses on an extended boss night. `0` keeps the original uncapped schedule. |
| `EnableBossReinforcements` | `true` | Gives each extended weekly boss a separate wave that starts after its intro. |
| `BossReinforcementWavePercent` | `50` | Sets each boss's wave to 0–100% of the ordinary wave for that point in the run, after Curse and Bonfires, rounded up. |

With reinforcements enabled, a three-boss night at 50% gives each boss its own half-wave. If a boss dies quickly, the rest of its wave arrives after the death cutscene. Clear those enemies and collect the chest to start the next fight or finish the night.

### Save and Continue

Use the game's normal tavern and dawn checkpoints with the mod enabled. The checkpoint stores the day, run identity, and earned resources in the game's format. Reopening a completed tavern checkpoint advances into the next dawn. Native rules for quitting or retrying a battle still apply.

## Compatibility

This release was checked in the combined Human and Undead lineup on Super Fantasy Kingdom **0.8.071** (Steam build 27039786).

- Built for Super Fantasy Kingdom 0.8.070, Steam build 26958097. Calendar paging works with the built-in calendar.
- With [Visitor Calendar](https://thunderstore.io/c/super-fantasy-kingdom/p/GKJ/VisitorCalendar/) 0.1.5 or later, each page refreshes the visitor portraits and delivery markers for its dates. Version 0.1.4 can show appointments on the current page.
- [Nights of Terror](https://thunderstore.io/c/super-fantasy-kingdom/p/GKJ/NightsOfTerror/) can add its own midnight group on ordinary extended nights. Mini-Boss Waves retains its original campaign schedule.

## Screenshots

![Human kingdom on Day 30 after the Ultimate Boss and tavern](docs/screenshots/current/day30-dawn-game-071-1x.png)

![Upgraded Human capital, siege defenses, and level-10 army on Day 30](docs/screenshots/current/day30-dawn-1x.png)

The Human kingdom at dawn on Day 30.

![Day 30 highlighted on the extended calendar with Previous and Next available](docs/screenshots/current/day30-calendar-1p5x.png)

The Day 30 calendar opens to the current date at 1.5× UI scale.

![The Human army fighting Magister, the second boss on Day 35](docs/screenshots/current/day35-boss-2-reinforcements-1x.png)

Magister arrives as the second Day 35 boss with its own reinforcement wave.

## Development

Set the build inputs in the [contributor guide](CONTRIBUTING.md#build-and-test) before running the build or package commands.

Build the [mod project](OneMoreDawn.csproj) against the selected game and BepInEx profile. Run the progression checks and native binding check before packaging.

~~~powershell
dotnet build OneMoreDawn.csproj -c Release
dotnet run --project tests/ProgressionChecks.csproj -c Release
pwsh -File tests/VerifyNative.ps1
python package.py
~~~

The [Thunderstore player guide](thunderstore/README.md) supplies the packaged README. See the [changelog](CHANGELOG.md) and [release verification record](docs/verification/current-release.md) for release details.

## Contributing

See the [contributing guide](CONTRIBUTING.md) for build inputs, checks, and issue reports.

## License and Credits

The [MIT License](LICENSE) covers the One More Dawn mod code only. The package icon and game artwork, including in-game sprites and screenshots, remain with their respective rights holders.
