# Web Admin Console (`ServerAdmin`)

`ServerAdmin` (`ServerAdmin\ServerAdmin.csproj`, `.NET 11` / ASP.NET Core Blazor Interactive Server) replaces the retired DevExpress WinForms `Server` GUI as Zircon's cross-platform operator dashboard and content editor.

## Architecture & Hosting

* **Entry point**: [Program.cs](../ServerAdmin/Program.cs) (`Microsoft.NET.Sdk.Web`, `net11.0`)
* **Core services**:
  * [AdminDatabaseService.cs](../ServerAdmin/Services/AdminDatabaseService.cs) — thread-gated `Session(SessionMode.Both, PostgresSessionBackend)` over `system.*` (80 tables), `users.*` (35 tables), and `system.localization_entries`, plus PostgreSQL telemetry & `115`-table `LEFT JOIN` foreign-key orphan scanning.
  * [ServerConfigService.cs](../ServerAdmin/Services/ServerConfigService.cs) — grouped `[ConfigSection]` INI editor for `Server.ini`.
  * [MapGridService.cs](../ServerAdmin/Services/MapGridService.cs) — binary `.map` walkability grid parser (packed bitset base64) and overlay aggregator (`MapRegion`, `SafeZoneInfo`, `NPCInfo`, `RespawnInfo`, `MovementInfo`) with interactive region coordinate saving.
  * [TelemetryBroadcasterService.cs](../ServerAdmin/Services/TelemetryBroadcasterService.cs) & [AdminHub.cs](../ServerAdmin/Hubs/AdminHub.cs) — background poll loop broadcasting `TelemetryUpdated` events over SignalR (`/hubs/admin`).
  * [MirValueCodec.cs](../ServerAdmin/Services/MirValueCodec.cs) — bidirectional string/JSON formatter & parser using CLR `PropertyInfo.PropertyType` for MirDB primitives, enums, foreign keys, `Color`, `Point`, `Size`, `Point[]`, and `Stats`.

## Configuration & Environment Overrides

Configured in [appsettings.json](../ServerAdmin/appsettings.json) (`"Admin"` section via [AdminOptions.cs](../ServerAdmin/Services/AdminOptions.cs)):

* `Admin:PostgresConnectionString` (or `ZIRCON_POSTGRES_CONNECTION` env var)
* `Admin:ServerIniPath` (or `ZIRCON_SERVER_INI` env var; resolves to `..\Debug\ServerCore\Server.ini`)
* `Admin:MapDirectory` (resolves to `..\Debug\Client\Map`)
* `Admin:SnapshotOutputPath` (or `ZIRCON_SNAPSHOT_OUTPUT` env var; resolves to `..\Debug\Client\Data\System.snapshot`)
* `Admin:ServerCoreHost` (`127.0.0.1`) and `Admin:ServerCorePort` (`7000`)

## Blazor Interactive Pages

| Route | Component | Capabilities |
| --- | --- | --- |
| `/` | [Dashboard.razor](../ServerAdmin/Components/Pages/Dashboard.razor) | Live PostgreSQL latency/size, `ServerCore` TCP health, system version, player counts, top collections, `Publish System.snapshot`. |
| `/system` (`/system/{TableName}`) | [SystemTables.razor](../ServerAdmin/Components/Pages/SystemTables.razor) | Browse all `80` system tables, paginated search, drawer editor (enum/bool/FK pickers & `Stats` JSON), Create/Delete, JSON export, snapshot publish. |
| `/localization` | [Localization.razor](../ServerAdmin/Components/Pages/Localization.razor) | Filter `system.localization_entries` by locale (`zh-CN`, etc.) and entity type; add/edit/delete translations. |
| `/users` | [Users.razor](../ServerAdmin/Components/Pages/Users.razor) | Search accounts/characters/guilds/auctions; Ban/Unban and Admin toggle; Send GM Mail with Gold/GameGold/Item attachment. |
| `/maps` (`/maps/{MapIndex}`) | [MapViewer.razor](../ServerAdmin/Components/Pages/MapViewer.razor) + [mapViewer.js](../ServerAdmin/wwwroot/js/mapViewer.js) | HTML5 Canvas 2D pan/zoom viewer, toggleable Regions/SafeZones/Spawns/NPCs/Portals overlays, interactive paint/erase editing on `MapRegion` saved to PostgreSQL. |
| `/config` | [ConfigEditor.razor](../ServerAdmin/Components/Pages/ConfigEditor.razor) | Grouped `[Network]`, `[System]`, `[Control]`, `[Players]`, `[Monsters]`, `[Items]`, `[Rates]`, `[Fishing]`, `[Database]` editor for `Server.ini`. |
| `/diagnostics` | [Diagnostics.razor](../ServerAdmin/Components/Pages/Diagnostics.razor) | Scans all `115` system + user tables (`232` foreign-key columns) via PostgreSQL `LEFT JOIN` to report dangling foreign keys and row counts. |

## REST & SignalR Endpoints

Implemented in [AdminApiEndpoints.cs](../ServerAdmin/Endpoints/AdminApiEndpoints.cs):

* `GET /api/health`, `GET /api/metrics`, `POST /api/session/reload`
* `GET /api/system/tables`, `GET /api/system/{table}`, `GET /api/system/{table}/export`, `GET /api/system/fk-options/{targetType}`
* `POST /api/system/{table}`, `PUT /api/system/{table}/{index}`, `DELETE /api/system/{table}/{index}`
* `POST /api/system/publish?bumpVersion=true|false`
* `GET/PUT/DELETE /api/localizations`
* `GET /api/users/accounts|characters|guilds|auctions`, `POST /api/users/accounts/{index}/moderation`, `POST /api/users/mail`
* `GET/PUT /api/config`
* `GET /api/diagnostics/orphans`
* `GET /api/maps`, `GET /api/maps/{index}`, `PUT /api/maps/{mapIndex}/regions/{regionIndex}`
* SignalR Hub: `/hubs/admin` (`TelemetryUpdated` broadcast + `RequestSnapshot`)

## Retirement of DevExpress & WinForms Server

Legacy `Server/Server.csproj` (WinForms + DevExpress 26.1) was removed in Phase 4 (`Zircon` repo contains zero DevExpress dependencies). `Launcher`, `Patcher`, `PatchManager`, `ImageManager`, and `PluginCore` now use standard .NET 11 WinForms controls (`Form`, `Button`, `TextBox`, `ProgressBar`, `ToolStripMenuItem`).
