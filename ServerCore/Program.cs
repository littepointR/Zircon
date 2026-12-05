using Library;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Server.Envir;
using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace Server
{
    class Program
    {
        static async Task Main(string[] args)
        {
            HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

            builder.Logging.ClearProviders();
            builder.Logging.AddSimpleConsole(options =>
            {
                options.SingleLine = true;
                options.TimestampFormat = "[yyyy-MM-dd HH:mm:ss] ";
            });

            builder.Services.Configure<HostOptions>(options =>
            {
                options.ShutdownTimeout = TimeSpan.FromSeconds(30);
            });

            builder.Services.AddHostedService<ZirconServerHostedService>();

            using IHost host = builder.Build();
            await host.RunAsync();
        }
    }

    internal sealed class ZirconServerHostedService(
        ILogger<ZirconServerHostedService> logger,
        IHostApplicationLifetime lifetime) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                Assembly assembly = Assembly.GetAssembly(typeof(Config));
                ConfigReader.Load(assembly);
                Config.LoadVersion();

                string envDbProvider = Environment.GetEnvironmentVariable("ZIRCON_DB_PROVIDER");
                if (!string.IsNullOrWhiteSpace(envDbProvider))
                    Config.DatabaseProvider = envDbProvider.Trim();

                string envPgConn = Environment.GetEnvironmentVariable("ZIRCON_PG_CONNECTION");
                if (!string.IsNullOrWhiteSpace(envPgConn))
                    Config.PostgresConnectionString = envPgConn.Trim();

                string envFlushMs = Environment.GetEnvironmentVariable("ZIRCON_PG_FLUSH_MS");
                if (!string.IsNullOrWhiteSpace(envFlushMs) && int.TryParse(envFlushMs, out int parsedFlushMs) && parsedFlushMs > 0)
                    Config.PostgresFlushIntervalMs = parsedFlushMs;

                logger.LogInformation("Database provider configured: {DatabaseProvider}", Config.DatabaseProvider);

                try
                {
                    if (!string.IsNullOrEmpty(Config.EncryptionKey))
                        SEnvir.CryptoKey = Convert.FromBase64String(Config.EncryptionKey);
                }
                catch (Exception ex)
                {
                    throw new ApplicationException("Invalid format encryption key, expected a base64 with 32 bytes", ex);
                }

                if (Config.EncryptionEnabled && SEnvir.CryptoKey == null)
                    throw new ApplicationException("Encryption is enabled but not specified key [System] => DatabaseKey");

                if (Config.EncryptionEnabled)
                    Encryption.SetKey(SEnvir.CryptoKey);

                SEnvir.LogSink = message => logger.LogInformation("{Message}", message);
                SEnvir.StartServer();

                for (int i = 0; i < 20 && SEnvir.EnvirThread == null && !stoppingToken.IsCancellationRequested; i++)
                {
                    await Task.Delay(50, stoppingToken);
                }

                while (!stoppingToken.IsCancellationRequested && SEnvir.EnvirThread != null)
                {
                    await Task.Delay(250, stoppingToken);
                }

                if (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogWarning("Server loop exited unexpectedly; stopping host.");
                    lifetime.StopApplication();
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                logger.LogCritical(ex, "Fatal error in Zircon server host.");
                lifetime.StopApplication();
                throw;
            }
            finally
            {
                logger.LogInformation("Stopping Zircon server...");
                bool stopped = SEnvir.StopServer(TimeSpan.FromSeconds(25));
                if (!stopped)
                    logger.LogWarning("Timed out waiting for Zircon server thread to stop.");
                else
                    logger.LogInformation("Zircon server stopped cleanly.");

                ConfigReader.Save(typeof(Config).Assembly);
                SEnvir.LogSink = null;
            }
        }
    }
}
