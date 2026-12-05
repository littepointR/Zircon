# Server Runtime Architecture (`ServerWorldHost`, Shards, AOI, OpenTelemetry)

Phase 5 introduces modular, DI-injectable runtime orchestration (`ServerLibrary\Runtime\*`) on top of the existing `SEnvir` simulation surface so multiple isolated worlds can run side by side in tests, map processing scales across worker cores via `Channel<MapCommand>` actors, visibility scans run in bounded 9-cell spatial chunks, and real-time runtime telemetry exports over OpenTelemetry and HTTP.

## DI Services & Multi-World Isolation

Authority: [ServerWorldHost.cs](../ServerLibrary/Runtime/ServerWorldHost.cs), [RuntimeServices.cs](../ServerLibrary/Runtime/RuntimeServices.cs), [ServiceCollectionExtensions.cs](../ServerLibrary/Runtime/ServiceCollectionExtensions.cs), and [ISystemClock.cs](../ServerLibrary/Runtime/ISystemClock.cs).

* `AddZirconWorldHost(this IServiceCollection, Action<WorldHostOptions> = null)` registers:
  * `ISystemClock` (`SystemClock` / deterministic `ManualTestClock`)
  * `IServerTelemetry` (`ServerTelemetry` with per-world `WorldId`)
  * `MapShardScheduler` & `CrossMapTransferCoordinator`
  * `IMapRegistry` (`MapRegistry` owning normal and instance map dictionaries)
  * `IAccountSessionService` (`AccountSessionService` owning active connections, login/admission queue, IP accounting, online player tracking)
  * `IEconomyService` (`EconomyService` providing serialized gold/currency transfers, atomic `UserItem` ownership swaps, and duplicate-ownership verification)
  * `IEventScheduler` (`EventScheduler` for recurring clock-driven jobs)
* `SEnvir` binds to the DI-provided `ServerWorldHost` via `SEnvir.AttachHost(...)` (or `AsyncLocal` scoping `SEnvir.UseHostScope(...)` for multi-world parallel workers) while keeping existing static `DBCollection<T>` fields intact for backward compatibility.

## Per-Map `Channel<MapCommand>` Shards & Cross-Map Transfers

Authority: [MapCommands.cs](../ServerLibrary/Runtime/MapCommands.cs), [MapShard.cs](../ServerLibrary/Runtime/MapShard.cs), and [MapShardScheduler.cs](../ServerLibrary/Runtime/MapShardScheduler.cs).

* Each `Map` (including dungeon/instance maps) owns a `MapShard` backed by an unbounded `Channel<MapCommand>` (`SingleReader = true, SingleWriter = false`).
* `MapShardScheduler.TickAllShardsAsync(...)` drains pending commands and executes `Map.Process()` per map in parallel across `MapShardWorkerCount` workers (propagating `SEnvir.UseHostScope(...)` to each worker thread) when `Config.EnableMapShardParallelism` is enabled.
* `CrossMapTransferCoordinator` orchestrates safe two-phase map transitions (`RemoveAllObjects` + detach inside source shard, attach + `AddAllObjects` inside target shard) guarded by `_inFlightActorIds` to eliminate cross-shard race conditions.

## 9-Cell Spatial AOI Indexing (`MapSpatialIndex`)

Authority: [MapSpatialIndex.cs](../ServerLibrary/Runtime/MapSpatialIndex.cs), [Map.cs](../ServerLibrary/Models/Map.cs), [MapObject.cs](../ServerLibrary/Models/MapObject.cs), and [PlayerObject.cs](../ServerLibrary/Models/PlayerObject.cs).

* `Map` maintains `SpatialIndex` (default `Config.AoiChunkSize = 20`, matching `Config.MaxViewRange = 18` so any view query spans at most a 2×2 or 3×3 chunk neighborhood) updated automatically in `Cell.AddObject` and `Cell.RemoveObject`.
* `Map.Broadcast(Point, Packet)`, `MapObject.AddAllObjects()`, and `PlayerObject.AddAllObjects()` query nearby objects/players via `[ThreadStatic]` scratch buffers with exact `Functions.InRange` verification while explicitly preserving out-of-AOI data visibility for Boss trackers (`Stat.BossTracker`), Player trackers (`Stat.PlayerTracker`), Group members, Guild members, and Partners.

## OpenTelemetry & HTTP Observability (`ServerCore` + `ServerAdmin`)

Authority: [ServerTelemetry.cs](../ServerLibrary/Runtime/ServerTelemetry.cs), [Program.cs](../ServerCore/Program.cs), and [RuntimeObservabilityHttpService.cs](../ServerCore/RuntimeObservabilityHttpService.cs).

* `ServerTelemetry` exposes `.NET` `Meter("Zircon.Server")` and `ActivitySource("Zircon.Server")`:
  * Counters: `zircon.server.ticks_total`, `zircon.server.packets_received_total`, `zircon.server.packets_sent_total`, `zircon.server.bytes_received_total`, `zircon.server.bytes_sent_total`, `zircon.server.map_commands_processed_total`, `zircon.server.cross_map_transfers_total`, `zircon.server.aoi_queries_total`, `zircon.server.aoi_candidates_scanned_total`, `zircon.server.economy_transactions_total`.
  * Histograms & rolling percentiles: `zircon.server.tick_duration_ms` (`TickP50Ms`, `TickP95Ms`, `TickP99Ms`), `zircon.server.map_shard_tick_ms` (`map.file_name` tag).
  * Observable gauges: `connections_active`, `players_online`, `maps_loaded`, `map_shards_active`, `active_objects`, `gc_heap_mb`, `working_set_mb`.
* `ServerCore` configures `OpenTelemetry.Extensions.Hosting` (`AddOtlpExporter()` enabled automatically when `OTEL_EXPORTER_OTLP_ENDPOINT` is configured) and exposes `http://127.0.0.1:9464/` (`Config.MetricsHttpPort`, override via `ZIRCON_METRICS_PORT`):
  * `GET /healthz`
  * `GET /telemetry.json`
  * `GET /metrics` (Prometheus exposition format)
* `ServerAdmin` (`AdminDatabaseService` & `Dashboard.razor`) polls `Admin:ServerCoreMetricsUrl` (`http://127.0.0.1:9464/telemetry.json`) to embed live tick TPS, P50/P95/P99 latency, active map shards, and AOI query metrics in the operator web dashboard.
