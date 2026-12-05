# Project map

Authority: `Zircon Server.sln`, each named project's `.csproj`, and its `Program.cs` where executable. All projects target `.NET 11` (C# 15): core runtime libraries, servers, web admin, `RenderingCore`, `Client`, and check tools target pure cross-platform `net11.0`, while legacy desktop tools (`LibraryEditor`, `ImageManager`, `Launcher`, `Patcher`, `PatchManager`, `PluginCore`, `PluginStandalone`) use `net11.0-windows8.0` native WinForms.

## Direct project dependencies

Arrow means **references**, not data flow. These are the actual `ProjectReference` edges:

```text
Client ----------> LibraryCore, RenderingCore
ServerAdmin -----> LibraryCore, ServerLibrary, Zircon.Persistence.Postgres
ServerCore ------> LibraryCore, ServerLibrary
ServerLibrary ---> LibraryCore, Zircon.Persistence.Postgres
Zircon.Persistence.Postgres -> LibraryCore
MirDbToPostgres -> LibraryCore, ServerLibrary, Zircon.Persistence.Postgres
Zircon.UnitTests -> Client, LibraryCore, RenderingCore, ServerLibrary, Zircon.Persistence.Postgres, ServerAdmin
PluginCore ------> LibraryCore
PluginStandalone -> PluginCore
LibraryEditor ---> RenderingCore
PatchManager ----> LibraryCore
RenderingCacheChecks -> RenderingCore
LabelRenderingChecks -> Client
ItemPacketChecks -> ServerLibrary
LibraryCore, RenderingCore, ImageManager, Launcher, Patcher: no ProjectReference
```

Launcher compiles linked `LibraryCore/ConfigReader.cs` and `LibraryCore/Time.cs`; this is a source dependency despite having no project reference. GroundLootChecks similarly links selected client source files. Package/binary references remain separate from this graph.

## Projects and entry points

| Project / output | Responsibilities and first files | Direct consumers |
| --- | --- | --- |
| LibraryCore / library | `LibraryCore/Globals.cs` transfer structures and registries; `SystemModels` definitions; `Network`; `MirDB`; `Enum.cs`, `Stat.cs`, `FrameSet.cs`, `ConfigReader.cs` | Client, ServerAdmin, ServerCore, ServerLibrary, PluginCore, PatchManager |
| ServerLibrary / library | `Envir/SEnvir.cs`, `SConnection.cs`; `Runtime/*` (`ServerWorldHost`, `MapShardScheduler`, `MapSpatialIndex`, `EconomyService`, `ServerTelemetry`); `Models` simulation, `Models/Magics`, `Models/Monsters`; `DBModels`; configuration/commands/events ([RUNTIME_ARCHITECTURE.md](RUNTIME_ARCHITECTURE.md)) | ServerAdmin, ServerCore |
| ServerAdmin / Web (`.NET 11` Blazor) | `Program.cs`, `AdminDatabaseService`, `MapGridService`, `ServerConfigService`, Blazor UI (`/system`, `/localization`, `/users`, `/maps`, `/config`, `/diagnostics`), REST + `/hubs/admin` SignalR | Operator web console ([ADMIN_WEB.md](ADMIN_WEB.md)) |
| Zircon.Persistence.Postgres / library | `PostgresSessionBackend`, `PostgresSchemaManager`, `PostgresTypeMapper`, `PostgresNaming` (`Npgsql 11.0.0` schema/write-behind provider) | ServerLibrary, ServerAdmin, MirDbToPostgres, Zircon.UnitTests |
| ServerCore / Exe | `Program.Main` + `ZirconServerHostedService` + `RuntimeObservabilityHttpService` (`AddZirconWorldHost` + `OpenTelemetry.Extensions.Hosting`, `/healthz`, `/telemetry.json`, `/metrics`) | Console host |
| Client / App (`Zircon`, `net11.0`) | `Program.Main → TargetForm` (`SilkWindowHost`), graphics initialization/message loop, `SkiaTextRenderer`, managed `MirTextBox`; `Envir`, `Models`, `Scenes`, `Controls`, `UserModels` | Player application |
| RenderingCore / library (`net11.0`) | `Platform/*` (`IRenderSurfaceHost`, `SilkWindowHost`, `UiPrimitives`, `PlatformDpi`), `Rendering/*` (`IRenderingPipeline`, `RenderingPipelineManager`, `SkiaTextRenderer`, `SilkD3D11`, `SilkVulkan`), `Library/MirLibrary.cs`, `LibraryFormat` | Client, LibraryEditor, RenderingCacheChecks, Zircon.UnitTests |
| LibraryEditor / WinExe | `Program.Main → LMain`; `Mir3Library.cs`, legacy readers, conversion/save option dialogs | Asset editor |
| ImageManager / WinExe | `Program.Main → IMain`; batch WTL conversion and image-folder packing | Independent conversion application |
| PluginCore / library | `PluginLoader`, `IPluginStart`, `AbstractStart`, `AbstractPlugin`, `Types`, `Events`, `GridActions`, `Helpers/RibbonHelper` (WinForms `ToolStripMenuItem` helpers) | PluginStandalone |
| PluginStandalone / Exe | `Program.Main`; configured plugin must expose an eligible standalone form | Plugin host |
| Launcher / WinExe | `Program.Main → LMain`; `PatchInformation.cs`, `Config.cs`; download/check patch files and launch Zircon (native WinForms) | Distribution application |
| Patcher / WinExe | `Program.Main → PMain`; takes replacement source/destination arguments, waits, moves file and restarts launcher (native WinForms) | Launcher invokes `Patcher.exe` |
| PatchManager / WinExe | `Program.Main → PMain`; patch manifest/checksum generation and upload (native WinForms + WinSCP) | Creates files consumed by Launcher |

`ServerLibrary` source uses `Server.*` namespaces, not `ServerLibrary.*`. RenderingCore's public source uses `Shared.Rendering` / `Shared.Envir`. Legacy WinForms `Server/Server.csproj` and all DevExpress references have been retired.

## Supporting folders and checks

* `Components`: ManagedSquish and native Squish binaries; no project file. Inspect actual assembly references before changing an asset codec dependency.
* `Tools/RenderingCacheChecks/RenderingCacheChecks.csproj`: standalone `net11.0` graphics/cache check executable (`SilkWindowHost`), outside the main solution's project list.
* `Tools/LabelRenderingChecks/LabelRenderingChecks.csproj`: standalone `net11.0` executable referencing Client; `Program.Main` initializes `TargetForm` (`SilkWindowHost`) and a rendering session for Skia label checks. It is outside the main solution.
* `Tests/GroundLootChecks/GroundLootChecks.csproj`: standalone linked-source checks for ground loot/render helpers; its README describes execution/scope.
* `Tests/ItemPacketChecks/ItemPacketChecks.csproj`: standalone item transaction checks using ServerLibrary and disposable MirDB data; its README describes execution/scope.
* `Tests/Zircon.UnitTests/Zircon.UnitTests.csproj`: xUnit suite covering all 389 explicit `PacketOpcode` mappings, `MemoryPack` round-trips, `System.IO.Pipelines` framing/security/TLS 1.3 loopback transport, `SConnection` strong-typed dispatch completeness, PostgreSQL 115-table schema/write-behind persistence, `SystemSnapshotCodec` SHA-256 verification, `ServerAdmin` services, zero-DevExpress/`BinaryFormatter`/WinForms/GDI+ removal checks, multi-world `ServerWorldHost` DI isolation, `MapSpatialIndex` AOI equivalence/speedup, 16-map / 1,024-player shard concurrency stress, `EconomyService` atomic swap conservation, `OpenTelemetry` metrics/traces, `SkiaTextRenderer` Chinese/outline/gradient rasterization, and pure managed `MirTextBox` editing.
* `Tools/MirDbToPostgres/MirDbToPostgres.csproj`: CLI tool migrating legacy `System.db` and `Users.db` into PostgreSQL with 100% field-level parity verification and `System.snapshot` export. See [DATABASE.md](DATABASE.md).
* `Tools/convert_audio_to_ogg.cmd`: audio conversion utility.
* `SharedRendering` is not a project in the current solution/reference graph. Start graphics work in RenderingCore; do not select a similarly named output directory as authority.
* `ServerLibrary.Tests`, `BuildChecks`, `.build`, `tmp`, `artifacts` are not additional projects in the main solution. Temporary/generated content is not a canonical runtime extension point.

Note: all solution projects build cleanly in `Debug` and `Release` (`-m:1`, `0` errors) without DevExpress dependencies. Inspect project-specific output paths before building: several configurations write binaries to sibling `Debug/` directories outside the source tree.
