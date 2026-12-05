# Database & Persistence Architecture (Phase 3)

Authority: [PersistenceModels.cs](../LibraryCore/Persistence/PersistenceModels.cs), [SystemSnapshotCodec.cs](../LibraryCore/Persistence/SystemSnapshotCodec.cs), [PostgresSessionBackend.cs](../Zircon.Persistence.Postgres/PostgresSessionBackend.cs), [ClientUserSettingsStore.cs](../Client/Envir/ClientUserSettingsStore.cs), and [Program.cs](../Tools/MirDbToPostgres/Program.cs).

## Overview

Phase 3 replaces Zircon's monolithic legacy `MirDB` binary save cycle (`Users.db` / `System.db`) with:

1. **Pluggable storage boundaries** in `LibraryCore` (`ISessionStorageBackend`, `IGameStateStore`, `ISystemDefinitionStore`, `PersistenceBatch`, `TableDelta`).
2. **PostgreSQL primary storage** in `Zircon.Persistence.Postgres` (`Npgsql 11.0.0`) with O(dirty) tracking and asynchronous single-transaction write-behind batches.
3. **Versioned, SHA-256 verified read-only system snapshots** (`System.snapshot` using `SystemSnapshotCodec`) supporting localization overlays.
4. **Pure JSON client user preferences** (`ClientSettings.json` via `System.Text.Json`), completely removing `BinaryFormatter` and `System.Runtime.Serialization.Formatters`.
5. **Lossless migration & parity CLI** in [Tools/MirDbToPostgres](../Tools/MirDbToPostgres/Program.cs).

## Pluggable `MirDB.Session` Storage & Dirty Tracking

`MirDB.Session` retains its API compatibility for legacy desktop tools (`Server`, `Tests/ItemPacketChecks`) while supporting custom backends via `new Session(SessionMode, ISessionStorageBackend)`:

- **`DBObject.IsPersisted`** and **`DBCollection<T>.DirtyObjects` / `PendingDeletes`**: Property writes via `OnChanged` and new objects via `OnCreated` add instances to `DirtyObjects` (excluding deleted and `IsTemporary` objects). `Delete` and `FastDelete` remove instances from `DirtyObjects` and record `ob.Index` in `PendingDeletes` only if `IsPersisted == true`.
- **Immutable batch capture**: `DBCollection<T>.CaptureDelta(...)` clones mutable reference properties (`Stats`, `byte[]`, `int[]`, `Point[]`, `BitArray`) so background writers never race against live game-loop mutations.
- **No resurrection after deletion**: `DBObject.OnChanged` ignores navigation property resets (`Session.Delete` clearing FK properties after deletion) when `IsDeleted` is `true`.

## PostgreSQL Schema & Type Mapping

`Zircon.Persistence.Postgres` maps all **80** `SystemModels` to schema `"system"` and all **35** server `DBModels` to schema `"users"`:

- **Metadata & sequences**:
  - `"system"."_collection_sequences"` and `"users"."_collection_sequences"` preserve monotonic `next_index` high-water marks across deletes and restarts.
  - `"system"."localization_entries"` (`entity_type`, `entity_index`, `field_name`, `locale`, `value`) stores localized overrides exported into client snapshots.
  - `"public"."_zircon_schema_metadata"` records every mapped table and CLR type.
- **Type fidelity (`PostgresTypeMapper`)**:
  - Primary key `"index"` (`INTEGER PRIMARY KEY`) and nullable `*_index` foreign key columns with automated B-Tree indexes (allowing circular graphs such as `AccountInfo.LastCharacter` <-> `CharacterInfo.Account` inside one transaction).
  - Exact integer/decimal/numeric mappings including `ulong` -> `NUMERIC(20,0)` and `decimal` -> `NUMERIC`.
  - `DateTime` -> `BIGINT` (`ToBinary()`) and `TimeSpan` -> `BIGINT` (`Ticks`) to preserve `Kind`, `MinValue`, and `MaxValue`.
  - `Stats` & `Point[]` -> `JSONB`; `Point`, `Size`, `int[]` -> `INTEGER[]`; `byte[]` & `BitArray` -> `BYTEA`.

## Write-Behind Durability in `ServerCore` / `SEnvir`

When `[Database]` `DatabaseProvider=PostgreSQL` (or `ZIRCON_DB_PROVIDER=PostgreSQL`):

- `PostgresSessionBackend` drains an unbounded single-reader `Channel<WriteJob>`, applying all `Delete`s, `INSERT ... ON CONFLICT ("index") DO UPDATE` chunks, and sequence updates per `PersistenceBatch` inside one atomic PostgreSQL transaction (`BEGIN ... COMMIT`).
- `SEnvir` flushes dirty user deltas asynchronously every `PostgresFlushIntervalMs` (default `1000 ms`) and requests immediate out-of-band capture (`SEnvir.RequestImmediateSave()`) after critical asset mutations:
  - Account creation, character creation/deletion, game logout (`StopGame`)
  - Trade confirmation (`TradeConfirm`), mail send/claim/delete, auction consign/cancel/buy, and `ProcessGameGold`.
- On host shutdown, `Session.FlushAndWait()` blocks until the writer queue drains cleanly before closing the `NpgsqlDataSource`.

## Client Snapshot & `ClientSettings.json`

`ClientSessionBackend` replaces legacy client `MirDB` binary saves:

- **System data**: Loads `@".\Data\System.snapshot"` (`ZSNP` magic + GZip payload + 32-byte SHA-256 verification + `LocalizationRecord` locale application), falling back to legacy read-only `System.db` only if `System.snapshot` is absent.
- **User settings**: Persists `KeyBindInfo`, `WindowSetting`, `ChatTabControlSetting`, and `ChatTabPageSetting` into `@".\Data\ClientSettings.json"` atomically via `System.Text.Json`. On first launch without `ClientSettings.json`, legacy `.\Data\Users.db` settings are imported read-only automatically.
- **Zero `BinaryFormatter`**: `Client.TargetForm` loads `Zircon.ico` directly instead of `Resources.resx` binary-serialized icon data, and `EnableUnsafeBinaryFormatterSerialization` / `System.Runtime.Serialization.Formatters` are removed from `Client.csproj`.

## Migration CLI (`Tools/MirDbToPostgres`)

```powershell
dotnet run --project Tools\MirDbToPostgres\MirDbToPostgres.csproj -- migrate `
  --source-dir ..\Debug\ServerCore\Database `
  --pg "Host=127.0.0.1;Port=5432;Database=zircon;Username=zircon;Password=zircon_dev_pass" `
  --export-snapshot ..\Debug\Client\Data\System.snapshot `
  --verify
```

`MirDbToPostgres` reads legacy `.db` files via an isolated temporary copy (never modifying source `Users.db` or `System.db`), imports all 115 tables inside a transaction, optionally exports `System.snapshot`, and verifies 100% row-count, sequence, and property-level parity.
