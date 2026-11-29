# Contributing to One More Dawn

## Report a Bug

Include the mod version, game build, kingdom, input method, related mods and steps to reproduce the issue. Share a sanitized log excerpt when useful.

## Build and Test

Use the .NET SDK, Python 3, a reviewed Super Fantasy Kingdom build, and a BepInEx 5 profile. Set both paths in the PowerShell session that runs the build and packaging recipe.

~~~powershell
$env:GameDir = 'C:/path/to/Super Fantasy Kingdom'
$env:ProfileDir = 'C:/path/to/BepInEx profile'
dotnet build OneMoreDawn.csproj -c Release
dotnet run --project tests/ProgressionChecks.csproj -c Release
pwsh -File tests/VerifyNative.ps1
python package.py
~~~

Use the game directory containing `Super Fantasy Kingdom_Data/Managed` and the profile directory containing `BepInEx/core`. Individual builds accept `-p:GameDir=…` and `-p:ProfileDir=…`. Install Pillow for the package recipe. The progression checks run without game or profile inputs. Live playtests use a reviewed private player and copied saves.

For an art or documentation update, use `python package.py --dll <tested-dll> --output-dir <candidate-directory>` to retain the tested binary. Verify the candidate against its recorded DLL hash before using it for a release.

## Submit a Change

Keep the changes focused, record the checks you ran, and update both README guides for affected behavior. Keep private notes, saves, logs, and generated packages outside Git.

## Commit Messages

Use Conventional Commits, for example `fix(ui): restore selection after closing the panel`.
