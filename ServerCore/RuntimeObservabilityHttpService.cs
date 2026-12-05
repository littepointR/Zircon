using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Server.Envir;
using Server.Runtime;
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Server
{
    internal sealed class RuntimeObservabilityHttpService(
        ServerWorldHost worldHost,
        ILogger<RuntimeObservabilityHttpService> logger) : BackgroundService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Delay briefly until ZirconServerHostedService loads Config from Server.ini
            for (int i = 0; i < 40 && !SEnvir.Started && !stoppingToken.IsCancellationRequested; i++)
            {
                await Task.Delay(50, stoppingToken).ConfigureAwait(false);
            }

            if (stoppingToken.IsCancellationRequested || !Config.EnableMetricsEndpoint)
                return;

            int port = Config.MetricsHttpPort > 0 ? Config.MetricsHttpPort : 9464;
            string envPort = Environment.GetEnvironmentVariable("ZIRCON_METRICS_PORT");
            if (!string.IsNullOrWhiteSpace(envPort) && int.TryParse(envPort, out int parsedPort) && parsedPort > 0)
                port = parsedPort;

            TcpListener listener = null;
            try
            {
                listener = new TcpListener(IPAddress.Loopback, port);
                listener.Start();
                logger.LogInformation("Runtime observability endpoint listening on http://127.0.0.1:{Port}/ (endpoints: /healthz, /telemetry.json, /metrics)", port);

                while (!stoppingToken.IsCancellationRequested)
                {
                    TcpClient client = await listener.AcceptTcpClientAsync(stoppingToken).ConfigureAwait(false);
                    _ = HandleClientAsync(client, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Observability HTTP listener stopped on port {Port}.", port);
            }
            finally
            {
                listener?.Stop();
            }
        }

        private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
        {
            try
            {
                using (client)
                await using (NetworkStream stream = client.GetStream())
                {
                    client.ReceiveTimeout = 2000;
                    client.SendTimeout = 2000;

                    using StreamReader reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
                    string requestLine = await reader.ReadLineAsync(ct).ConfigureAwait(false);
                    if (string.IsNullOrWhiteSpace(requestLine))
                        return;

                    // Drain headers up to empty line
                    while (true)
                    {
                        string hdr = await reader.ReadLineAsync(ct).ConfigureAwait(false);
                        if (string.IsNullOrEmpty(hdr))
                            break;
                    }

                    string[] parts = requestLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    string method = parts.Length > 0 ? parts[0] : "GET";
                    string rawPath = parts.Length > 1 ? parts[1] : "/";
                    int qIdx = rawPath.IndexOf('?');
                    string path = qIdx >= 0 ? rawPath[..qIdx] : rawPath;

                    if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
                    {
                        await WriteResponseAsync(stream, 405, "text/plain; charset=utf-8", "Method Not Allowed\n", ct).ConfigureAwait(false);
                        return;
                    }

                    switch (path.ToLowerInvariant())
                    {
                        case "/healthz":
                        {
                            TelemetrySnapshotDto snap = worldHost.Telemetry.CaptureSnapshot();
                            string body = JsonSerializer.Serialize(new
                            {
                                status = SEnvir.Started ? "ok" : "starting",
                                started = SEnvir.Started,
                                worldId = snap.WorldId,
                                uptimeSeconds = snap.UptimeSeconds,
                                playersOnline = snap.PlayersOnline,
                                connectionsActive = snap.ConnectionsActive,
                                mapsLoaded = snap.MapsLoaded,
                                mapShardsActive = snap.MapShardsActive
                            }, JsonOptions);
                            await WriteResponseAsync(stream, 200, "application/json; charset=utf-8", body, ct).ConfigureAwait(false);
                            break;
                        }
                        case "/telemetry.json":
                        {
                            string body = JsonSerializer.Serialize(worldHost.Telemetry.CaptureSnapshot(), JsonOptions);
                            await WriteResponseAsync(stream, 200, "application/json; charset=utf-8", body, ct).ConfigureAwait(false);
                            break;
                        }
                        case "/metrics":
                        {
                            string body = worldHost.Telemetry.FormatPrometheusText();
                            await WriteResponseAsync(stream, 200, "text/plain; version=0.0.4; charset=utf-8", body, ct).ConfigureAwait(false);
                            break;
                        }
                        default:
                        {
                            await WriteResponseAsync(stream, 404, "text/plain; charset=utf-8", "Available endpoints: /healthz, /telemetry.json, /metrics\n", ct).ConfigureAwait(false);
                            break;
                        }
                    }
                }
            }
            catch
            {
            }
        }

        private static async Task WriteResponseAsync(NetworkStream stream, int statusCode, string contentType, string body, CancellationToken ct)
        {
            byte[] payload = Encoding.UTF8.GetBytes(body ?? string.Empty);
            string reason = statusCode switch
            {
                200 => "OK",
                404 => "Not Found",
                405 => "Method Not Allowed",
                _ => "OK"
            };
            string header = $"HTTP/1.1 {statusCode} {reason}\r\nContent-Type: {contentType}\r\nContent-Length: {payload.Length}\r\nConnection: close\r\n\r\n";
            byte[] headerBytes = Encoding.ASCII.GetBytes(header);
            await stream.WriteAsync(headerBytes, ct).ConfigureAwait(false);
            if (payload.Length > 0)
                await stream.WriteAsync(payload, ct).ConfigureAwait(false);
            await stream.FlushAsync(ct).ConfigureAwait(false);
        }
    }
}
