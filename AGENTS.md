# AGENTS.md — Sonic Chest Filters

Guidance for Cursor agents (and humans) working in this repo.

## What this is

Valheim **BepInEx** mod: chest filter controls for nearby containers.

| | |
| --- | --- |
| GUID | `com.sonicdm.valheim.sonicchestfilters` |
| Assembly | `SonicChestFilters.dll` |
| Source | `src/` (`SonicChestFilters.cs`, `NearbyContainers.cs`, `ItemLocate.cs`, `ChestPanelUi.cs`, `ChestFilter.cs`, `ChestSort.cs`) |
| GitHub | https://github.com/sonicdm/SonicChestFilters |

## Valheim references (local only)

Build needs Valheim/BepInEx managed DLLs. Default path:

```text
E:\Scripts\Valheim Mods\Reqs
```

Refresh that folder from:

- Valheim Managed: `\\allan-pc\h\Games\Valheim Server\Docker\data\server\valheim_server_Data\Managed`
- BepInEx/Harmony: `%AppData%\r2modmanPlus-local\Valheim\profiles\Default\BepInEx\core`
- Jötunn: `%AppData%\r2modmanPlus-local\Valheim\profiles\Default\BepInEx\plugins\ValheimModding-Jotunn\Jotunn.dll`

Override with `-LibDir` on `build.ps1` / `package.ps1` / `release.ps1`.

- **Never** commit those DLLs or the Reqs folder.
- CI compiles against pinned public Valheim/Jötunn refs (`ci.yml`). Tag `publish.yml` uploads Hexium/Thunderstore after verify + all-pass `docs/test-matrix.md`.

## Build / package (session habits)

```powershell
.\build.ps1                          # DLL → bin\Release\ (+ copy to dist\SonicChestFilters.dll)
.\package.ps1                        # Thunderstore zip → dist\SonicChestFilters-<ver>.zip
.\package.ps1 -SkipBuild             # zip from existing Release DLL
.\build.ps1 -Package                 # build then package
```

During an active coding session:

- After code changes, always verify with **`.\build.ps1`** (expect 0 errors) before considering the change done.
- Prefer **build only** when iterating — do **not** run `package.ps1` / create a new versioned zip unless the user asks, or right before a release.

`package.ps1` asserts `manifest.json` `version_number` == `PluginVersion` in source == csproj `<Version>`.

## Version bumps

When shipping a new version, update **all** of these to the same `MAJOR.MINOR.PATCH`:

1. `src/SonicChestFilters.cs` → `PluginVersion`
2. `SonicChestFilters.csproj` → `<Version>`, `<AssemblyVersion>`, `<FileVersion>`
3. `manifest.json` → `version_number`
4. `README.md` → Version row in the Identity table
5. `CHANGELOG.md` → new `## X.Y.Z` section at the top (this becomes the GitHub release body)
6. `docs/test-matrix.md` → new version section with procedures copied and results reset to `pending`, then mark `pass` after the manual pass

Working tree must be **clean** before `release.ps1` (commit first).

## Release flow (reproduce this)

```text
1. Bump versions + write CHANGELOG ## X.Y.Z
2. Run docs/test-matrix.md (ScriptEngine + ValheimMCP); mark all pass
3. Commit and push to main (if needed)
4. .\release.ps1                   # validates matrix, packages, tags, pushes
5. Actions publish.yml verifies, uploads Hexium/Thunderstore, writes GitHub Release
```

What `release.ps1` does:

1. Validates version alignment (manifest / PluginVersion / csproj)
2. Requires `docs/test-matrix.md` all-pass for that version
3. Ensures `dist\SonicChestFilters-<ver>.zip` exists
4. Creates annotated tag `v<ver>`, pushes branch + tag
5. Leaves Hexium/Thunderstore upload and GitHub Release notes to Actions `publish.yml`

Useful flags:

```powershell
.\release.ps1 -DryRun          # validate + print only
.\release.ps1 -SkipPackage     # use existing dist zip
.\release.ps1 -SkipPush        # local tag only; print push commands
```

Docs-only changes (README wording, etc.): **commit + push `main`**, do **not** cut a new release unless the user asks.

## Install path (local testing)

r2modman profile plugin folder (typical):

```text
%AppData%\r2modmanPlus-local\Valheim\profiles\Default\BepInEx\plugins\SonicDM-SonicChestFilters\
```

**Do not copy the DLL (or anything else) into an r2modman profile.** The user installs mods themselves. After `.\build.ps1`, the DLL is at `bin\Release\SonicChestFilters.dll` and `dist\SonicChestFilters.dll`.

## Code / product notes

- Filter focus uses a `Player.TakeInput` prefix (not `GUIManager.BlockInput`, which spoofs `TextInput.IsVisible` and hides item tooltips).
- UI strings are Jötunn localization tokens (`$sonic_chestfilters_*`).
- Item locate (`locate`) is registered with Jötunn `CommandManager` unless `com.sonicdm.valheim.nearbycraftingforked` is in `Chainloader.PluginInfos`.

## Scripts map

| Script | Role |
| --- | --- |
| `build.ps1` | `dotnet build` against local Reqs |
| `package.ps1` | Thunderstore zip + validation |
| `release.ps1` | Tag + GitHub Release + attach zip |
| `.github/workflows/release.yml` | On `v*` tag: changelog notes only |

## Git

- Default branch: `main`
- Release tags: `vMAJOR.MINOR.PATCH` (must match `manifest.json`)
- Do not commit: `bin/`, `obj/`, `dist/`, `.package/`, Valheim refs, `.cursor/` (except `!.cursor/rules/**` per `.gitignore`)
