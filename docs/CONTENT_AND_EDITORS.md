# Content, editors and distribution

## Game data editing is in ServerAdmin

`ServerAdmin` (`ServerAdmin/Program.cs`, ASP.NET Core 11 + Blazor Interactive Server) hosts all operator content editors and creates a `Session(SessionMode.Both, PostgresSessionBackend)` in [AdminDatabaseService.cs](../ServerAdmin/Services/AdminDatabaseService.cs) backed by PostgreSQL 17. `ServerLibrary/Envir/SEnvir.cs` runs the separate runtime simulation session for `ServerCore`. Do not confuse those independently loaded instances (legacy WinForms DevExpress `Server` was retired in Phase 4; see [ADMIN_WEB.md](ADMIN_WEB.md)).

| Area | ServerAdmin Surface | Shared roots |
| --- | --- | --- |
| All 80 System Tables (Items, Magics, Monsters, Drops, Quests, Crafting, NPCs, Events, Castles, Companions) | `/system` ([SystemTables.razor](../ServerAdmin/Components/Pages/SystemTables.razor)) + `/api/system/{table}` | `LibraryCore/SystemModels/*` |
| Map Grids, Regions, SafeZones, Spawns, Portals | `/maps` ([MapViewer.razor](../ServerAdmin/Components/Pages/MapViewer.razor)) + [MapGridService.cs](../ServerAdmin/Services/MapGridService.cs) | `MapInfo`, `MapRegion`, `SafeZoneInfo`, `RespawnInfo`, `NPCInfo`, `MovementInfo` |
| Localization (`zh-CN`, etc.) | `/localization` ([Localization.razor](../ServerAdmin/Components/Pages/Localization.razor)) | `system.localization_entries` |
| Accounts, Characters, Guilds, Auctions, GM Mail | `/users` ([Users.razor](../ServerAdmin/Components/Pages/Users.razor)) | `ServerLibrary/DBModels/*` |
| `Server.ini` settings | `/config` ([ConfigEditor.razor](../ServerAdmin/Components/Pages/ConfigEditor.razor)) + [ServerConfigService.cs](../ServerAdmin/Services/ServerConfigService.cs) | `ServerLibrary/Envir/Config.cs` |
| Foreign-key orphan diagnostics | `/diagnostics` ([Diagnostics.razor](../ServerAdmin/Components/Pages/Diagnostics.razor)) | All `115` PG tables (`system` + `users`) |

`GET /api/system/{table}/export` exports table contents as JSON. [MirValueCodec.cs](../ServerAdmin/Services/MirValueCodec.cs) inspects `PropertyInfo.PropertyType` so enum dropdowns, foreign-key pickers, `Stats` JSON, `Color`, `Point`, and `Size` round-trip consistently.

## How definitions reach runtime

Admin edits save directly to PostgreSQL (`Session.Save(true)` + `FlushAndWait()`). Clicking **Publish System.snapshot** (or `POST /api/system/publish`) bumps `SystemDatabaseVersion` and calls `PostgresSessionBackend.ExportSystemSnapshot`, writing `System.snapshot` (default `Debug/Client/Data/System.snapshot`). `Client/Envir/CEnvir.LoadDatabase` populates `Globals` from `Data/System.snapshot` and applies PostgreSQL localization records (`LocalizationRecord`). Distribution can also use the patching path below.

## Image tools and supporting binaries

* `LibraryEditor/Program.cs → LMain.cs`: opens a file argument, displays/edits libraries, converts legacy formats and writes through Mir3Library/save options. References RenderingCore, not LibraryCore's SystemModels.
* `ImageManager/Program.cs → IMain.cs`: batch converts WTL files and packs image folders into ZL, with independent format code. No project reference to RenderingCore; verify writer compatibility for modern containers.
* `Components`: bundled binary dependencies used by asset tooling; no source-level gameplay ownership.
* `Tools/convert_audio_to_ogg.cmd`: audio conversion. `Tools/RenderingCacheChecks` and `Tests/GroundLootChecks`: narrow verification programs, not content editors.

Use [RENDERING_AND_ASSETS](RENDERING_AND_ASSETS.md) for format and cache authority.

## Patching boundary

`PatchManager/PMain.cs` produces `PList.Bin`, gzipped payloads and uploads. `PatchManager/PatchInformation.cs` computes MD5 checksums and writes file metadata. `Launcher/LMain.cs` consumes the list, compares/downloads payloads, maintains Version.bin and launches Zircon.exe. Both use path flattening (`\\` replaced by `-`) for compressed web filenames.

`Launcher/PatchInformation.cs` reads the binary metadata in the writer's order; change these paired definitions together. Check gzip, filename handling and hash/length semantics at both ends before altering the manifest. Project/source references are listed in [PROJECT_MAP](PROJECT_MAP.md).

`Patcher/Program.cs` stores two command-line arguments. `Patcher/PMain.cs` waits for the launcher to exit, replaces the destination with the supplied temporary file, then starts it. It is a launcher-update helper, not the game-data patch generator.

Needs verification: deployment endpoints, external content/database files and operational publication procedures depend on installation configuration; no live publication was performed.
