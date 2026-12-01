param(
    [string]$GameDir = $env:GameDir,
    [string]$ProfileDir = $env:ProfileDir
)
$ErrorActionPreference = 'Stop'
if (!$GameDir) { throw 'Set GameDir or pass -GameDir to select the Super Fantasy Kingdom installation.' }
if (!$ProfileDir) { throw 'Set ProfileDir or pass -ProfileDir to select the BepInEx profile root.' }
$assembly = Join-Path $GameDir 'Super Fantasy Kingdom_Data/Managed/Assembly-CSharp.dll'
$auditedAssemblyHashes = @(
    'B17E8A5530632393B24F582350366ED55475F34FFB197B0B394EA179480354C5' # 0.8.070
    'C650C3AEF9D69B6D8836F6CFFC32EFF3ACDD42F9E681D0135CE415F88C94E3C2' # 0.8.071
)
if ((Get-FileHash -LiteralPath $assembly).Hash -notin $auditedAssemblyHashes) {
    throw 'The installed game assembly differs from the audited 0.8.070 and 0.8.071 builds.'
}

Add-Type -Path (Join-Path $ProfileDir 'BepInEx/core/Mono.Cecil.dll')
$game = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($assembly)

function Method([string]$Owner, [string]$Name, [string]$Returns, [string[]]$Parameters = @()) {
    $type = $game.MainModule.GetType($Owner)
    $matches = @($type.Methods | Where-Object {
        $_.Name -eq $Name -and $_.ReturnType.FullName -eq $Returns -and
        ($_.Parameters.ParameterType.FullName -join ',') -eq ($Parameters -join ',')
    })
    if ($matches.Count -ne 1 -or !$matches[0].HasBody) {
        throw "Unexpected native method $Owner.$Name"
    }
    $matches[0]
}

function Site($Method, [scriptblock]$Match) {
    $sites = @($Method.Body.Instructions | Where-Object $Match)
    if ($sites.Count -ne 1) {
        throw "Unexpected IL site count $($sites.Count) in $($Method.FullName)"
    }
    $sites[0]
}

try {
    $clock = 'SuperFantasyKingdom.DaytimeManager'
    $gameManager = 'SuperFantasyKingdom.GameManager'
    $boss = 'SuperFantasyKingdom.Spawner.BossSpawner'
    $wave = 'SuperFantasyKingdom.Spawner.MonsterSpawner'
    $combat = 'SuperFantasyKingdom.CombatManager'
    $oracle = 'SuperFantasyKingdom.Clickable.Oracle'
    $void = 'System.Void'
    $boolean = 'System.Boolean'
    $integer = 'System.Int32'

    $maxDay = Method $clock GetDayLimit $integer
    foreach ($calendar in 'IsBossDay', 'IsNormalBossDay', 'IsSpecialDay', 'CanMonstersSpawn') {
        $null = Method $clock $calendar $boolean
    }
    foreach ($name in 'SetDay', 'StartNewDay') {
        $parameters = if ($name -eq 'SetDay') { @($integer) } else { @() }
        $method = Method $clock $name $void $parameters
        $null = Site $method { $_.Operand.FullName -eq $maxDay.FullName }
    }

    $switch = Method $clock SwitchState $void
    $update = Method $clock Update $void
    foreach ($method in $switch, $update) {
        $null = Site $method { $_.Operand.FullName -eq 'System.Int32 SuperFantasyKingdom.CombatManager::CurrentMonstersAmount()' }
    }
    $dayCheck = Site $switch { $_.Operand.FullName -eq 'System.Int32 SuperFantasyKingdom.DaytimeManager::CurrentDay()' }
    if ($dayCheck.Next.OpCode.Name -ne 'ldc.i4.s' -or $dayCheck.Next.Operand -ne 29) {
        throw 'The Day 29 clock comparison changed.'
    }

    $fixed = Method $wave FixedUpdate $void
    $array = Site $fixed { $_.OpCode.Name -eq 'ldelem.ref' }
    if ($array.Next.Operand.Name -ne 'monster') { throw 'The ordinary monster prefab lookup changed.' }
    $quota = Method $wave SetMonstersToSpawn $void
    $null = Site $quota { $_.Operand.FullName -eq 'System.Int32 SuperFantasyKingdom.Spawner.MonsterSpawner/Wave::minimum' }
    $null = Method 'SuperFantasyKingdom.Spawner.VillainSpawner' Update $void

    $null = Method $boss GetBoss 'SuperFantasyKingdom.Boss' @($integer)
    $null = Method $boss OnDayStart $void @($integer)
    $bossSpawn = Method $boss SpawnBoss $void @($integer)
    $null = Site $bossSpawn { $_.Operand.FullName -eq 'System.Void SuperFantasyKingdom.Entity::Init(System.Int32,System.Boolean)' }
    $bossEnd = Method $boss End $void
    $null = Site $bossEnd {
        $_.Operand -is [Mono.Cecil.GenericInstanceMethod] -and
        $_.Operand.DeclaringType.FullName -eq 'UnityEngine.Object' -and
        $_.Operand.Name -eq 'Instantiate' -and
        $_.Operand.GenericArguments[0].FullName -eq 'SuperFantasyKingdom.Clickable.DropBossChest'
    }
    $bossChest = 'SuperFantasyKingdom.Clickable.DropBossChest'
    $null = Method $bossChest PreparePool $void
    $null = Method $bossChest GetAmountOfUnits $integer
    $null = Method $bossChest AfterDialogue $void @($boolean)
    foreach ($name in 'BossSpawned', 'BossDeath', 'BossDeathAfter') {
        $null = Method $combat $name $void @('SuperFantasyKingdom.Boss')
    }
    $null = Method $combat CombatEnd $void
    $null = Method $gameManager EndDay $void @($boolean)
    $null = Method $gameManager ChangeState $void @('SuperFantasyKingdom.GameState')
    foreach ($name in 'TriggerEnd', 'SaveAndUnload') {
        $method = Method $gameManager $name $void
        $null = Site $method { $_.Operand.FullName -eq 'System.Boolean SuperFantasyKingdom.Spawner.BossSpawner::IsBossDead()' }
    }
    $summary = Method $gameManager MaybeOpenCongratsOverlay $void
    $null = Site $summary { $_.Operand.Name -eq 'OpenGameOver' }
    $oracleLoad = Method $oracle OnLoad $void @($integer)
    $null = Site $oracleLoad { $_.Operand.Name -eq 'CurrentWeek' }
    $null = Method $oracle OnSetData $void @('System.Collections.Generic.List`1<System.Int32>', $boolean)
    $null = Method 'SuperFantasyKingdom.UI.UICalendar' OnEnable $void
    $null = Method 'SuperFantasyKingdom.UI.UICalendar' OnEnterDay $void @($integer)
    $null = Method 'SuperFantasyKingdom.UI.UIDaytimeClock' OnSunsetStart $void @($integer)
    $null = Method 'SuperFantasyKingdom.UI.UIDaytimeClockDayX' OnDayStart $void @($integer)
    $null = Method 'SuperFantasyKingdom.UI.UIDaytimeClockDayX' Update $void
    $null = Method 'SuperFantasyKingdom.UI.UIDeathCaption' OnGameOver $void
    $null = Method 'SuperFantasyKingdom.SaveManager' Save $void @('System.String', 'System.String', $boolean)
    $null = Method 'SuperFantasyKingdom.Tavern.TavernSaveManager' Save $void
    'Passed installed assembly identity, exact hook signatures, native IL sites, and native save signatures.'
}
finally {
    $game.Dispose()
}

# Exercise the shipping patch callbacks against managed instances of the native types.
# Unity's engine lifecycle is exercised separately in an isolated player.
$managed = Split-Path -Parent $assembly
$core = Join-Path $ProfileDir 'BepInEx/core'
foreach ($name in 'UnityEngine.CoreModule', 'UnityEngine', 'Assembly-CSharp') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $managed "$name.dll"))
}
foreach ($name in 'MonoMod.Utils', 'MonoMod.RuntimeDetour', '0Harmony', 'BepInEx') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $core "$name.dll"))
}
$modPath = Join-Path $PSScriptRoot '../bin/Release/netstandard2.1/OneMoreDawn.dll'
$mod = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $modPath).Path)
$flags = [Reflection.BindingFlags]'Public,NonPublic,Instance,Static'

function Invoke-Patch([string]$Type, [string]$Name, [object[]]$Arguments = @()) {
    $mod.GetType("OneMoreDawn.$Type").GetMethod($Name, $flags).Invoke($null, $Arguments)
}

function Fixture([type]$Type) {
    $instance = [Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($Type)
    [UnityEngine.Object].GetField('m_CachedPtr', $flags).SetValue($instance, [IntPtr]1)
    return ,$instance
}

function Require([bool]$Pass, [string]$Description) {
    if (!$Pass) { throw $Description }
}

function NativeField($Instance, [string]$Name, $Value) {
    $Instance.GetType().GetField($Name, $flags).SetValue($Instance, $Value)
}

[void](Invoke-Patch Native Bind)
$logger = [BepInEx.Logging.ManualLogSource]::new('One More Dawn managed fixture')
$mod.GetType('OneMoreDawn.Plugin').GetProperty('Log', $flags).SetValue($null, $logger)
$main = Fixture ([MainManager])
[MainManager]::Instance = $main
$race = Fixture ([SuperFantasyKingdom.RaceManager])
[SuperFantasyKingdom.RaceManager]::Instance = $race
$world = Fixture ([SuperFantasyKingdom.WorldManager])
[SuperFantasyKingdom.WorldManager]::Instance = $world
$gameManager = Fixture ([SuperFantasyKingdom.GameManager])
[SuperFantasyKingdom.GameManager]::Instance = $gameManager
NativeField $gameManager m_IsGameRunning $true
$city = Fixture ([SuperFantasyKingdom.CityManager])
[SuperFantasyKingdom.CityManager]::Instance = $city
NativeField $city m_Tavern (Fixture ([SuperFantasyKingdom.Buildings.BuildingTavern]))
[SuperFantasyKingdom.Spawner.ProvokedSpawner]::Instance = Fixture ([SuperFantasyKingdom.Spawner.ProvokedSpawner])
$clock = Fixture ([SuperFantasyKingdom.DaytimeManager])
[SuperFantasyKingdom.DaytimeManager]::Instance = $clock
$spawner = Fixture ([SuperFantasyKingdom.Spawner.MonsterSpawner])
[SuperFantasyKingdom.Spawner.MonsterSpawner]::Instance = $spawner
$combat = Fixture ([SuperFantasyKingdom.CombatManager])
[SuperFantasyKingdom.CombatManager]::Instance = $combat
NativeField $combat m_Monsters ([Collections.Generic.List[SuperFantasyKingdom.MonsterBase]]::new())

foreach ($kingdom in [SuperFantasyKingdom.Races]::Human, [SuperFantasyKingdom.Races]::Undead) {
    NativeField $race race $kingdom
    NativeField $combat m_IsCombatOver $false
    $clock = Fixture ([SuperFantasyKingdom.DaytimeManager])
    [SuperFantasyKingdom.DaytimeManager]::Instance = $clock
    NativeField $clock m_CurrentDay 28
    Require ($clock.IsBossDay() -and $clock.IsNormalBossDay() -and $clock.IsSpecialDay()) 'Day 28 native eligibility changed.'
    $limit = @($clock, 29)
    Invoke-Patch Settlement AllowCheckpointDay $limit
    Require ($limit[1] -eq 29) 'Day 28 must keep the native day limit.'

    NativeField $clock m_CurrentDay 29
    $world.SetGlory(1299)
    Require (!$clock.IsBossDay()) 'The native Glory threshold was changed.'
    $limit = @($clock, 29)
    Invoke-Patch Settlement AllowCheckpointDay $limit
    Require ($limit[1] -eq 29) 'A finale without the actual Ultimate Boss must keep the native limit.'

    $world.SetGlory(1300)
    Require ($clock.IsBossDay()) 'The unlocked Ultimate Boss no longer qualifies.'
    NativeField $spawner m_MonstersToSpawn 999
    $ultimate = Fixture ([SuperFantasyKingdom.Boss])
    NativeField $ultimate wave 5
    $enemy = Fixture ([SuperFantasyKingdom.Monster])
    $combat.RegisterMonster($enemy)
    Invoke-Patch Bosses TrackActualBoss @($ultimate)
    Require ((Invoke-Patch Waves StopOrdinarySpawner @($spawner))) 'The living boss must allow the final horde.'
    Require ((Invoke-Patch Bosses StopFinaleOrReserveChest @($ultimate))) 'The first final boss death must reach native processing.'
    Require ($spawner.GetMonstersToSpawn() -eq 0 -and $combat.CurrentMonstersAmount() -eq 1) 'The stop hook must zero the quota and preserve the living registry.'
    Require ((Invoke-Patch Settlement ClaimSettlement @([SuperFantasyKingdom.GameState]::Lose))) 'The extended finale must preserve a genuine defeat.'
    Require (!(Invoke-Patch Settlement ClaimSettlement @([SuperFantasyKingdom.GameState]::Win))) 'Native victory cannot terminate the active extension.'
    $bossSpawner = Fixture ([SuperFantasyKingdom.Spawner.BossSpawner])
    NativeField $bossSpawner m_BossDead $true
    Require (!(Invoke-Patch Settlement CountsAsFinaleWin @($bossSpawner))) 'A defeat after the Ultimate Boss died must not count as a native win.'
    Require (!(Invoke-Patch Waves StopOrdinarySpawner @($spawner))) 'The fixed tick must stay stopped.'
    Require (!(Invoke-Patch Bosses StopFinaleOrReserveChest @($ultimate))) 'Duplicate death entered native processing.'
    Require ((Invoke-Patch Settlement DayThatHoldsTheClock) -eq 29) 'Day 29 was released before rewards.'
    Require ((Invoke-Patch Settlement BeforeCombatEnd @(0)) -eq 1) 'Pending boss rewards must block combat clearance.'
    Require (!(Invoke-Patch Settlement AllowTavernRequest)) 'A direct End Day request ignored the pending boss rewards.'
    Invoke-Patch Bosses FinishRewardPath @($ultimate)
    Require ((Invoke-Patch Settlement DayThatHoldsTheClock) -eq -1) 'The native Day 29 overtime check was not released.'
    Require (!(Invoke-Patch Bosses StopFinaleOrReserveChest @($ultimate))) 'Completed boss accepted another death notification.'
    $limit = @($clock, 29)
    Invoke-Patch Settlement AllowCheckpointDay $limit
    Require ($limit[1] -eq [int]::MaxValue) 'The Day 29 tavern handoff still hits the native limit.'
    Require (!(Invoke-Patch Settlement AllowTavernRequest)) 'A surviving enemy must block a direct End Day request.'
    $combat.UnregisterMonster($enemy)
    Require ((Invoke-Patch Settlement BeforeNight @(0)) -eq 1) 'The clock may enter Night only after native CombatEnd.'
    Require ((Invoke-Patch Settlement ClaimCombatEnd)) 'The completed final horde must allow native CombatEnd.'
    Require (!(Invoke-Patch Settlement ClaimCombatEnd)) 'A duplicate CombatEnd passed the reward gate.'
    NativeField $combat m_IsCombatOver $true
    Require ((Invoke-Patch Settlement BeforeNight @(0)) -eq 0) 'CombatEnd did not release the Night phase.'
    Require ((Invoke-Patch Settlement ClaimSettlement @([SuperFantasyKingdom.GameState]::Survived))) 'The completed final horde must settle normally.'
    Require (!(Invoke-Patch Settlement ClaimSettlement @([SuperFantasyKingdom.GameState]::Survived))) 'A repeated Survived request could save twice.'

    $clock = Fixture ([SuperFantasyKingdom.DaytimeManager])
    [SuperFantasyKingdom.DaytimeManager]::Instance = $clock
    NativeField $clock m_CurrentDay 30
    $limit = @($clock, 29)
    Invoke-Patch Settlement AllowCheckpointDay $limit
    Require ($limit[1] -eq [int]::MaxValue) 'A restored post-finale dawn must fit the patched limit.'
    Require ((Invoke-Patch Waves BaseQuota @(430)) -eq 438) 'Day 30 base quota is incorrect.'
    NativeField $clock m_CurrentDay 35
    $bossDay = @($clock, $false)
    Invoke-Patch Bosses ExtendBossDays $bossDay
    Require $bossDay[1] 'Day 35 must be recognized as a boss day.'
    Require ((Invoke-Patch Waves BaseQuota @(430)) -eq 0) 'A weekly day must reserve zero regular spawns.'
    $spawnAllowed = @($clock, $false)
    Invoke-Patch Waves FinishQuotaAfterSunset $spawnAllowed
    Require (!$spawnAllowed[1]) 'A weekly day without a reinforcement wave must not open the spawner.'
    foreach ($tier in 0, 1) {
        Require ((Invoke-Patch Bosses ReserveWeeklySlot @(35))) 'A scheduled boss slot was not reserved.'
        Require (!(Invoke-Patch Bosses ReserveWeeklySlot @(35))) 'A boss slot can be reserved twice.'
        $index = @(4)
        Invoke-Patch Bosses SelectScheduledTier $index
        Require ($index[0] -eq $tier) 'The weekly boss lookup selected the wrong native tier.'
        $weekly = Fixture ([SuperFantasyKingdom.Boss])
        Invoke-Patch Bosses TrackActualBoss @($weekly)
        Require ((Invoke-Patch Bosses StopFinaleOrReserveChest @($weekly))) 'The first weekly death must run native rewards.'
        Require ($world.HasChestToCollect()) 'A post-29 boss must reserve its native chest.'
        Require (!(Invoke-Patch Bosses StopFinaleOrReserveChest @($weekly))) 'A duplicate weekly death reserved another chest.'
        Invoke-Patch Bosses FinishRewardPath @($weekly)
        $world.OpenedChestToCollect()
        Require (!$world.HasChestToCollect()) 'Exactly one native chest must release the reservation.'
    }
    Require (!(Invoke-Patch Bosses ReserveWeeklySlot @(35))) 'A completed weekly day scheduled an extra boss.'

    $settings = $mod.GetType('OneMoreDawn.Settings')
    $settings.GetProperty('BossCountCap', $flags).SetValue($null, 1)
    $settings.GetProperty('WaveGrowth', $flags).SetValue($null, 4)
    $settings.GetProperty('WaveGrowthIncrease', $flags).SetValue($null, 2)
    $settings.GetProperty('WaveGrowthIncreaseInterval', $flags).SetValue($null, 2)
    $settings.GetProperty('ReinforcementsPercent', $flags).SetValue($null, 50)
    try {
        $clock = Fixture ([SuperFantasyKingdom.DaytimeManager])
        [SuperFantasyKingdom.DaytimeManager]::Instance = $clock
        NativeField $clock m_CurrentDay 62
        Require ((Invoke-Patch Waves BaseQuota @(430)) -eq 938) 'The configured growth interval did not reach the ordinary wave.'
        NativeField $clock m_CurrentDay 63
        Require ((Invoke-Patch Bosses ReserveWeeklySlot @(63))) 'Configured weekly sequence did not start.'
        $bossSpawner = Fixture ([SuperFantasyKingdom.Spawner.BossSpawner])
        [SuperFantasyKingdom.Spawner.BossSpawner]::Instance = $bossSpawner
        $weekly = Fixture ([SuperFantasyKingdom.Boss])
        Invoke-Patch Bosses TrackActualBoss @($weekly)
        $state = Invoke-Patch ExtendedDay Get @($clock)
        $sequence = $state.GetType().GetField('Bosses', $flags).GetValue($state)
        $state.GetType().GetField('PreparingBossWave', $flags).SetValue($state, $true)
        Require ((Invoke-Patch Waves BaseQuota @(430)) -eq 938) 'Reinforcements did not use the projected ordinary wave.'
        $quota = @([int]938, [int]845, [int]845, [single]40, [single]99)
        Invoke-Patch Waves SetReinforcementQuota $quota
        Require (($quota -join ',') -eq '469,423,423,20,0') 'The native reinforcement counters or timer did not scale together.'
        $state.GetType().GetField('PreparingBossWave', $flags).SetValue($state, $false)
        Require ((Invoke-Patch Waves BaseQuota @(430)) -eq 0) 'Reinforcements leaked into ordinary weekly quota initialization.'

        Require ($sequence.GetType().GetMethod('TryStartReinforcements', $flags).Invoke($sequence, @($weekly))) 'The active boss could not arm its own wave.'
        $phase = $clock.GetType().GetField('m_DaytimePhase', $flags).FieldType
        NativeField $clock m_DaytimePhase ([Enum]::Parse($phase, 'Evening'))
        NativeField $spawner m_MonstersToSpawn 423
        $spawnAllowed = @($clock, $false)
        Invoke-Patch Waves FinishQuotaAfterSunset $spawnAllowed
        Require $spawnAllowed[1] 'A boss reinforcement wave cannot finish during evening overtime.'
        NativeField $bossSpawner m_WaitTimer ([single]3)
        $spawnAllowed = @($clock, $false)
        Invoke-Patch Waves FinishQuotaAfterSunset $spawnAllowed
        Require (!$spawnAllowed[1]) 'A native cutscene allowed reinforcement spawns.'
        NativeField $bossSpawner m_WaitTimer ([single]0)
        Require ((Invoke-Patch Bosses StopFinaleOrReserveChest @($weekly))) 'Configured boss death did not allow native rewards.'
        Invoke-Patch Bosses FinishRewardPath @($weekly)
        $world.OpenedChestToCollect()
        Require ((Invoke-Patch ExtendedDay Pending @($clock))) 'Unspawned reinforcements must hold the day after the last boss dies.'
        Require (!(Invoke-Patch Bosses ReserveWeeklySlot @(63))) 'The configured one-boss cap was ignored.'
        NativeField $spawner m_MonstersToSpawn 0
        Require (!(Invoke-Patch ExtendedDay Pending @($clock))) 'An exhausted reinforcement wave still holds the day.'
    }
    finally {
        $settings.GetProperty('BossCountCap', $flags).SetValue($null, 0)
        $settings.GetProperty('WaveGrowth', $flags).SetValue($null, 8)
        $settings.GetProperty('WaveGrowthIncrease', $flags).SetValue($null, 1)
        $settings.GetProperty('WaveGrowthIncreaseInterval', $flags).SetValue($null, 1)
        $settings.GetProperty('ReinforcementsPercent', $flags).SetValue($null, 50)
    }
}

NativeField $main m_IsChallenge $true
$limit = @($clock, 7)
Invoke-Patch Settlement AllowCheckpointDay $limit
Require ($limit[1] -eq 7) 'The authored Challenge day limit must pass through unchanged.'
$bossDay = @($clock, $false)
Invoke-Patch Bosses ExtendBossDays $bossDay
Require (!$bossDay[1]) 'The extended weekly calendar must leave a Challenge unchanged.'
'Passed Human and Undead managed callbacks, native registry preservation, configured weekly waves and caps, and Challenge scoping.'
