# Editor plugins

## Supported surface

Authority: `PluginCore/PluginLoader.cs`, `IPluginStart.cs`, `IPluginType.cs`, `AbstractStart.cs`, `AbstractPlugin.cs`, `Types`, `Events`, `GridActions.cs`; active standalone consumer `PluginStandalone/Program.cs` (the legacy WinForms `Server/SMain.cs` host was retired alongside DevExpress in Phase 4).

This is a legacy plugin extension mechanism. The inspected contracts expose menus (`ToolStripMenuItem` in `Helpers/RibbonHelper.cs`), forms, logs, map viewing and framework-neutral row action descriptors (`PluginGridActionRegistry` in `GridActions.cs`). They do not establish general hooks for every combat event or a client mod loader. Server gameplay's `Envir/Events` is a separate mechanism.

## Discovery and lifecycle

```text
PluginStandalone (or external WinForms host) constructs/initializes plugin host
→ PluginLoader.LoadPlugins(menu/strip host, Session)
→ current directory Plugin.*.dll files
→ Assembly.LoadFrom(file)
→ type named <filename without extension>.Start implementing IPluginStart
→ Activator.CreateInstance; attach forwarded events; add to Plugins
→ assign Session; Type.SetupMenu(host menu component)
```

`LoadPlugin` catches and logs errors and returns null on failure. Its lookup is a naming contract, not a scan for arbitrary interface implementations. `PluginLoader.Instance` owns the loaded start objects. The shown loader provides no unload/hot-reload lifecycle; do not promise one from these contracts.

## Contracts and examples

| Source | Use |
| --- | --- |
| `AbstractStart<T>` | Instantiates T, assigns `Type.Start = this`, exposes Session/name/namespace/assembly information and Log/View/MapViewer helpers; `GetPluginFolder` delegates to Globals.PluginPath |
| `AbstractPlugin` / `IPluginType` | Start reference and `SetupMenu(IComponent)` |
| `IPluginStart` | Entry contract with Type, Session, names, log/view/map events |
| `Types/IPluginForm.cs` | `SupportsStandaloneLoading`, `CreateStandaloneForm` |
| `Types/IPluginMessage.cs` | Optional `ReceiveMessage(object value)` contract; inspect actual callers before assuming gameplay delivery |
| `Helpers/RibbonHelper.cs` | Native WinForms `ToolStripMenuItem` menu/item construction helper (DevExpress Ribbon/BarItem dependencies removed in Phase 4) |
| `GridActions.cs` | Optional `IPluginGridActionProvider.GetGridActions(Type)` + framework-neutral `PluginGridActionRegistry` |

`PluginStandalone/Program.cs` is the active canonical host: reads App.config's `Plugin` key, loads that file, requires `IPluginForm` with standalone support, and runs its returned `Form`. It calls `LoadPlugin` directly without the legacy integrated `SMain` editor session. For content & operator extensions in `.NET 11`, prefer extending [ServerAdmin](../ServerAdmin/Program.cs) services and Razor pages ([ADMIN_WEB.md](ADMIN_WEB.md)).

Needs verification: no concrete `Plugin.*` extension implementation is included in the main solution. Validate a third-party plugin's naming, runtime/dependency compatibility, standalone initialization and cleanup from its own source before using it as a canonical implementation.
