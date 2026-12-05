# Networking

## Start here

`LibraryCore/Network/Packet.cs`, `PacketOpcode.cs`, and `PacketCodec.cs` define the explicit opcode registry and `MemoryPack` wire codec; `BaseConnection.cs` owns `System.IO.Pipelines` TCP transport (with optional TLS 1.3 helpers) and typed packet dispatch. Definitions are `ClientPackets.cs`, `ServerPackets.cs`, `GeneralPackets.cs` in that directory, plus `PacketOpcodes.Generated.cs`. Endpoints are `Client/Envir/CConnection.cs` (`CConnection.Dispatch.cs`) and `ServerLibrary/Envir/SConnection.cs` (`SConnection.Dispatch.cs`).

C and S name the sending side; G packets handle connection management. Verify direction at the concrete send site and Process handler.

## Canonical examples

Follow the [four crafting packet steps](CANONICAL_EXAMPLES.md#packet-flow) for client send, server Process handler, server response and client Process handler. Start at those named methods before inspecting other packet implementations.

## Transport and dispatch

```text
client UI/UserObject → CEnvir.Enqueue → CConnection/BaseConnection.SendList
→ BaseConnection.Process → PacketCodec.WriteFrame → Stream.WriteAsync
→ peer PipeReader (RunReceivePipelineAsync) → PacketCodec.TryReadFrame → ReceiveList
→ peer BaseConnection.Process → ProcessPacket
→ DispatchPacket switch (PacketOpcode) → public Process(T packet)
```

`RunReceivePipelineAsync` reads via `System.IO.Pipelines.PipeReader` over the transport stream (`NetworkStream` or `SslStream`) and parses length-prefixed frames without per-packet receive array reallocations. `ReceiveList`/`SendList` are concurrent queues. Pipeline tasks enqueue packets; handlers run when the owning environment calls `Connection.Process`. Both `SConnection.DispatchPacket` and `CConnection.DispatchPacket` route via compile-time `switch (packet.Opcode)` (zero reflection). Missing handlers go to `ProcessUnhandledPacket`; the base implementation throws `NotImplementedException`.

Server: `SEnvir` drains `NewConnections`, calls each connection's `Process`, then processes game objects. Client: `CEnvir.UpdateRealtime` calls `Connection?.Process` before scene simulation/rendering. Keep game-state changes in those established execution paths.

## Representative complete flows

Use the [canonical crafting packet flow](CANONICAL_EXAMPLES.md#packet-flow) for request/response structure. Feature-specific flows live with their owners:

* [Movement](gameplay/WORLD_AND_MOVEMENT.md#movement-maps-and-teleportation): C.Move, S.ObjectMove/UserLocation; [client reconciliation](CLIENT_RUNTIME.md#object-and-animation-lifecycle).
* [Item transfer](gameplay/ITEMS_AND_ECONOMY.md#inventory-equipment-and-storage): C/S.ItemMove, ownership/slot changes and grid locks.
* [Group loot](gameplay/SOCIAL_AND_GROUPS.md#groups-and-looking-for-group): ClientUser carries the server-wide availability flag; C.GroupLootSettings/Share/Take/Vote, S.GroupLootUpdate/VotePrompt/Result and the runtime owner in PlayerObject.GroupLoot.cs handle active settings, bag state, manual claims and distribution.
* [Visibility](SERVER_RUNTIME.md#maps-and-broadcasts) and [client object lifecycle](CLIENT_RUNTIME.md#object-and-animation-lifecycle): object creation/removal is server-driven.

Spawns, damage, buffs and visibility updates can be unsolicited broadcasts; not every feature is request/reply.

## Wire compatibility

Authority: `PacketOpcode.cs`, `PacketCodec.cs`, `Packet.cs`, `MemoryPackFormatters.cs`, and `BaseConnection.cs`.

* Packet opcodes are explicitly assigned in `PacketOpcode` (`1..99` GeneralPackets, `1000..1999` ClientPackets, `2000..2999` ServerPackets). Each concrete `Packet` is a `[MemoryPackable]` sealed partial class overriding `Opcode` (with zero reflection assembly scanning or alphabetical position numbering).
* Frame: 4-byte little-endian `int32` frame length (`HeaderSize + payloadLength`, `HeaderSize = 6`), 2-byte little-endian `uint16` `PacketOpcode`, followed by the `MemoryPack` payload. `TryReadFrame` validates both length (`6 <= frameLength <= MaxPacketSize`, default 4 MiB) and opcode (`IsValidOpcode`) and throws `InvalidDataException` on malformed/unknown frames.
* `[MemoryPackIgnore]` skips runtime-only fields/properties (such as `ObserverPacket`, lookup metadata pointers, and computed accessors); `[MemoryPackOnDeserialized]` invokes post-deserialization binding/completion methods safely. For item completion/definition lookup, see [DATA_MODEL](DATA_MODEL.md#definition--instance--representation).
* `BaseConnection.CreateTransportStreamAsync` allows derived endpoints to wrap `NetworkStream` in TLS 1.3 via `AuthenticateAsServerTlsAsync` / `AuthenticateAsClientTlsAsync`. Database encryption and patch gzip remain separate boundaries.

## Lifecycle and observation

`SConnection(TcpClient)` starts receive and sends `G.Connected`; CConnection answers the handshake. Server `Process(G.Connected/G.Version)` handles optional `Config.CheckVersion`; `G.GoodVersion` includes the system database version. Client `Process(G.GoodVersion)` records it. See `Client/Scenes/LoginScene.cs` for use of database readiness/version state.

`SConnection.Stage` gates login, character selection and gameplay handlers. `SEnvir` handles account/character operations and `StartGame`; client `S.Login` / `S.StartGame` handlers transition scenes. `SConnection.CleanUp` detaches account/player/observation state and calls `Player.StopGame`. Disconnect during recent combat can be delayed; preserve `TryDisconnect`/`TrySendDisconnect` behavior.

Observers are explicit (`Observed`, `Observers`, `ObserverPacket`, client `GameScene.Observer`), not a second player session. Check SConnection's enqueue/observer handling and feature gates when adding state updates.

`SConnection.Process` also checks ReceiveList.Count against Config.MaxPacket and can block an IP; this is a queue-count guard, separate from packet byte framing. `SConnection.Enqueue` forwards packets to Observers when ObserverPacket permits it.

## Separate HTTP paths

`ServerLibrary/Envir/WebServer.cs` implements HttpListener paths for account operations, payment notifications and an optional SystemDBSync upload. Account commands are queued to `WebCommandQueue` and consumed by `WebServer.Process` from SEnvir; inspect the specific callback because some account reads occur there too. These paths are separate from Packet/BaseConnection.

SystemDBSync's caller is **`Server/Views/SyncForm.cs`**, which posts the editor System.db to another server with its configured sync key. The endpoint validates enablement, method/body, declared size (10 MiB limit) and key, backs up/replaces the file. It does not reload the already-created simulation collections in that handler. This is not a game-client database-download endpoint. Client definition copying/version display is documented in [CONTENT_AND_EDITORS](CONTENT_AND_EDITORS.md).

## Adding a client action

### Usually required

* For a **packet change**, inspect its definition in `LibraryCore/Network`, concrete sender, receiving public `Process(T)` handler in SConnection or CConnection, and the feature state they read/write. If the feature has a response/update, trace that direction too.
* `MemoryPack` payload compatibility, explicit opcode assignment, and strong-typed dispatch completeness in `LibraryCore/Network` (`PacketOpcode.cs`, `PacketCodec.cs`, `PacketOpcodes.Generated.cs`) and `SConnection.Dispatch.cs` / `CConnection.Dispatch.cs` — verified by `Tests/Zircon.UnitTests`.

### Usually NOT required

* Unrelated Views dialogs or DBModels: open only the UI consuming/triggering the changed feature and persistence actually storing its state.
* `BaseConnection` transport, WebServer HTTP paths or an invented opcode registry for an ordinary supported packet property. Inspect transport/serialization implementation changes only if the requested wire behavior or property type requires them.

1. Add a `[MemoryPackable]` direct `sealed partial class` Packet subclass with an explicit value in `PacketOpcode` (plus codec/dispatch entries).
2. Follow the closest client send site through `CEnvir.Enqueue`.
3. Add `public void Process(C.NewAction p)` to SConnection; follow stage, observer and player validation from the adjacent feature.
4. Delegate player behavior to PlayerObject/the appropriate partial; preserve synchronous state ownership.
5. If needed, add an S packet and `public void Process(S.NewUpdate p)` in CConnection; update the correct model and dialog.
6. Audit wire IDs/properties, enum values, observer visibility, rejection/lock release, lifecycle cancellation and matched builds.
