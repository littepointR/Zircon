using Library.Persistence;
using Microsoft.AspNetCore.Mvc;
using ServerAdmin.Services;
using System.Text;

namespace ServerAdmin.Endpoints;

public static class AdminApiEndpoints
{
    public static IEndpointRouteBuilder MapAdminApi(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder api = app.MapGroup("/api");

        api.MapGet("/health", async (AdminDatabaseService db, TelemetryBroadcasterService telemetry, CancellationToken ct) =>
        {
            ServerTelemetrySnapshot snap = telemetry.LatestSnapshot ?? await db.GetTelemetryAsync(ct);
            return Results.Ok(new
            {
                status = snap.PostgresConnected ? "ok" : "degraded",
                postgresConnected = snap.PostgresConnected,
                postgresVersion = snap.PostgresVersion,
                postgresLatencyMs = snap.PostgresLatencyMs,
                serverCoreReachable = snap.ServerCoreReachable,
                systemVersion = snap.SystemVersion,
                systemTables = snap.SystemTableCount,
                userTables = snap.UserTableCount,
                timestampUtc = snap.TimestampUtc
            });
        });

        api.MapGet("/metrics", async (AdminDatabaseService db, CancellationToken ct) =>
            Results.Ok(await db.GetTelemetryAsync(ct)));

        api.MapPost("/session/reload", async (AdminDatabaseService db, CancellationToken ct) =>
        {
            await db.ReloadSessionAsync(ct);
            return Results.Ok(new { reloaded = true });
        });

        api.MapGet("/system/tables", async (AdminDatabaseService db, [FromQuery] bool includeUsers = false, CancellationToken ct = default) =>
            Results.Ok(await db.GetTableDescriptorsAsync(includeUsers, ct)));

        api.MapGet("/system/{table}", async (
            AdminDatabaseService db,
            string table,
            [FromQuery] string search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50,
            CancellationToken ct = default) =>
        {
            TableDescriptor desc = await db.GetTableDescriptorAsync(table, ct);
            if (desc == null) return Results.NotFound(new { error = $"Unknown table '{table}'." });
            TablePageResult rows = await db.QueryTableRowsAsync(table, search, page, pageSize, ct);
            return Results.Ok(new { descriptor = desc, data = rows });
        });

        api.MapGet("/system/{table}/export", async (AdminDatabaseService db, string table, CancellationToken ct) =>
        {
            try
            {
                string json = await db.ExportTableJsonAsync(table, ct);
                return Results.File(Encoding.UTF8.GetBytes(json), "application/json", $"{table}.json");
            }
            catch (KeyNotFoundException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
        });

        api.MapGet("/system/fk-options/{targetType}", async (
            AdminDatabaseService db,
            string targetType,
            [FromQuery] string search = null,
            [FromQuery] int limit = 150,
            CancellationToken ct = default) =>
            Results.Ok(await db.GetForeignKeyOptionsAsync(targetType, search, limit, ct)));

        api.MapPost("/system/{table}", async (
            AdminDatabaseService db,
            string table,
            [FromBody] Dictionary<string, string> fields,
            CancellationToken ct) =>
        {
            try
            {
                RowViewDto row = await db.CreateSystemRowAsync(table, fields, ct);
                return Results.Ok(row);
            }
            catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
            catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
        });

        api.MapPut("/system/{table}/{index:int}", async (
            AdminDatabaseService db,
            string table,
            int index,
            [FromBody] Dictionary<string, string> fields,
            CancellationToken ct) =>
        {
            try
            {
                RowViewDto row = await db.UpdateSystemRowAsync(table, index, fields, ct);
                return Results.Ok(row);
            }
            catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
            catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
        });

        api.MapDelete("/system/{table}/{index:int}", async (
            AdminDatabaseService db,
            string table,
            int index,
            CancellationToken ct) =>
        {
            try
            {
                await db.DeleteSystemRowAsync(table, index, ct);
                return Results.Ok(new { deleted = index });
            }
            catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
            catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
        });

        api.MapPost("/system/publish", async (
            AdminDatabaseService db,
            [FromQuery] bool bumpVersion = true,
            CancellationToken ct = default) =>
        {
            PublishSnapshotResult result = await db.PublishSystemSnapshotAsync(bumpVersion: bumpVersion, ct: ct);
            return Results.Ok(result);
        });

        api.MapGet("/localizations", async (
            AdminDatabaseService db,
            [FromQuery] string locale = null,
            [FromQuery] string entityType = null,
            [FromQuery] string search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 100,
            CancellationToken ct = default) =>
            Results.Ok(await db.GetLocalizationsAsync(locale, entityType, search, page, pageSize, ct)));

        api.MapPut("/localizations", async (
            AdminDatabaseService db,
            [FromBody] LocalizationRecord record,
            CancellationToken ct) =>
        {
            try
            {
                await db.UpsertLocalizationAsync(record, ct);
                return Results.Ok(record);
            }
            catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
        });

        api.MapDelete("/localizations", async (
            AdminDatabaseService db,
            [FromQuery] string entityType,
            [FromQuery] int entityIndex,
            [FromQuery] string fieldName,
            [FromQuery] string locale,
            CancellationToken ct) =>
        {
            await db.DeleteLocalizationAsync(entityType, entityIndex, fieldName, locale, ct);
            return Results.Ok(new { deleted = true });
        });

        api.MapGet("/users/accounts", async (
            AdminDatabaseService db,
            [FromQuery] string search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50,
            CancellationToken ct = default) =>
            Results.Ok(await db.GetAccountsAsync(search, page, pageSize, ct)));

        api.MapPost("/users/accounts/{index:int}/moderation", async (
            AdminDatabaseService db,
            int index,
            [FromBody] AccountModerationRequest req,
            CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await db.UpdateAccountModerationAsync(index, req, ct));
            }
            catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
        });

        api.MapPost("/users/mail", async (
            AdminDatabaseService db,
            [FromBody] AdminMailRequest req,
            CancellationToken ct) =>
        {
            try
            {
                int mailId = await db.SendAdminMailAsync(req, ct);
                return Results.Ok(new { mailIndex = mailId });
            }
            catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
            catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
        });

        api.MapGet("/users/characters", async (
            AdminDatabaseService db,
            [FromQuery] string search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50,
            CancellationToken ct = default) =>
            Results.Ok(await db.GetCharactersAsync(search, page, pageSize, ct)));

        api.MapGet("/users/guilds", async (AdminDatabaseService db, [FromQuery] string search = null, CancellationToken ct = default) =>
            Results.Ok(await db.GetGuildsAsync(search, ct)));

        api.MapGet("/users/auctions", async (AdminDatabaseService db, [FromQuery] string search = null, CancellationToken ct = default) =>
            Results.Ok(await db.GetAuctionsAsync(search, ct)));

        api.MapGet("/config", (ServerConfigService cfg) => Results.Ok(cfg.LoadConfig()));

        api.MapPut("/config", (ServerConfigService cfg, [FromBody] List<ConfigSectionDto> sections) =>
        {
            cfg.SaveConfig(sections);
            return Results.Ok(new { saved = true });
        });

        api.MapGet("/diagnostics/orphans", async (AdminDatabaseService db, CancellationToken ct) =>
            Results.Ok(await db.RunOrphanDiagnosticsAsync(ct)));

        api.MapGet("/maps", async (MapGridService maps, [FromQuery] string search = null, CancellationToken ct = default) =>
            Results.Ok(await maps.GetMapsAsync(search, ct)));

        api.MapGet("/maps/{index:int}", async (MapGridService maps, int index, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await maps.GetMapOverlayAsync(index, ct));
            }
            catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
        });

        api.MapPut("/maps/{mapIndex:int}/regions/{regionIndex:int}", async (
            MapGridService maps,
            int mapIndex,
            int regionIndex,
            [FromBody] List<MapPointDto> points,
            CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await maps.SaveRegionPointsAsync(mapIndex, regionIndex, points, ct));
            }
            catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
        });

        return app;
    }
}
