using Library;
using Library.Network;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using C = Library.Network.ClientPackets;
using G = Library.Network.GeneralPackets;
using S = Library.Network.ServerPackets;

namespace Zircon.UnitTests
{
    public class PipelineTransportAndTlsTests
    {
        private sealed class LoopbackEndpoint : BaseConnection
        {
            private readonly Func<NetworkStream, CancellationToken, Task<Stream>> _streamFactory;

            public ConcurrentQueue<Packet> Dispatched { get; } = new();
            public ConcurrentQueue<Exception> Exceptions { get; } = new();
            public SslProtocols? NegotiatedSslProtocol { get; private set; }

            public LoopbackEndpoint(
                TcpClient client,
                Func<NetworkStream, CancellationToken, Task<Stream>> streamFactory = null)
                : base(client)
            {
                _streamFactory = streamFactory;
                AdditionalLogging = true;
                OnException += (_, ex) => Exceptions.Enqueue(ex);
                UpdateTimeOut();
                BeginReceive();
            }

            protected override TimeSpan TimeOutDelay => TimeSpan.FromSeconds(15);

            protected override async Task<Stream> CreateTransportStreamAsync(NetworkStream networkStream, CancellationToken cancellationToken)
            {
                if (_streamFactory == null)
                    return networkStream;

                Stream stream = await _streamFactory(networkStream, cancellationToken).ConfigureAwait(false);
                if (stream is SslStream ssl)
                    NegotiatedSslProtocol = ssl.SslProtocol;
                return stream;
            }

            protected override bool DispatchPacket(Packet packet)
            {
                Dispatched.Enqueue(packet);
                return true;
            }

            public override void TryDisconnect() => Disconnect();
            public override void TrySendDisconnect(Packet p) => SendDisconnect(p);
        }

        [Fact]
        public async Task LoopbackTcp_Exchanges500PacketsIncludingLargeStartInformation()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try
            {
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                Task<TcpClient> acceptTask = listener.AcceptTcpClientAsync();

                var clientTcp = new TcpClient();
                await clientTcp.ConnectAsync(IPAddress.Loopback, port);
                TcpClient serverTcp = await acceptTask;

                var serverConn = new LoopbackEndpoint(serverTcp);
                var clientConn = new LoopbackEndpoint(clientTcp);

                try
                {
                    const int burstCount = 500;
                    for (int i = 0; i < burstCount; i++)
                    {
                        clientConn.Enqueue(new C.Chat { Text = $"msg-{i}" });
                    }

                    serverConn.Enqueue(new S.StartGame
                    {
                        Result = StartGameResult.Success,
                        StartInformation = new StartInformation
                        {
                            Index = 7,
                            ObjectID = 9999,
                            Name = "Hero",
                            Caption = "Test",
                            NameColour = System.Drawing.Color.Gold,
                            Items = new List<ClientUserItem>
                            {
                                new ClientUserItem { Index = 1, InfoIndex = 2, Count = 5, AddedStats = new Stats { [Stat.MaxDC] = 10 } }
                            }
                        }
                    });

                    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
                    while (DateTime.UtcNow < deadline && (serverConn.Dispatched.Count < burstCount || clientConn.Dispatched.Count < 1))
                    {
                        serverConn.Process();
                        clientConn.Process();
                        await Task.Delay(5);
                    }

                    Assert.Equal(burstCount, serverConn.Dispatched.Count);
                    Assert.Single(clientConn.Dispatched);
                    Assert.Empty(serverConn.Exceptions);
                    Assert.Empty(clientConn.Exceptions);

                    var sg = Assert.IsType<S.StartGame>(clientConn.Dispatched.TryDequeue(out Packet first) ? first : null);
                    Assert.Equal(StartGameResult.Success, sg.Result);
                    Assert.Equal("Hero", sg.StartInformation.Name);
                    Assert.Equal(System.Drawing.Color.Gold.ToArgb(), sg.StartInformation.NameColour.ToArgb());
                    Assert.Equal(10, sg.StartInformation.Items[0].AddedStats[Stat.MaxDC]);
                }
                finally
                {
                    clientConn.Disconnect();
                    serverConn.Disconnect();
                }
            }
            finally
            {
                listener.Stop();
            }
        }

        [Fact]
        public async Task LoopbackTls13_ExchangesPacketsSecurely()
        {
            using X509Certificate2 serverCert = CreateEphemeralServerCertificate();
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try
            {
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                Task<TcpClient> acceptTask = listener.AcceptTcpClientAsync();

                var clientTcp = new TcpClient();
                await clientTcp.ConnectAsync(IPAddress.Loopback, port);
                TcpClient serverTcp = await acceptTask;

                var serverConn = new LoopbackEndpoint(serverTcp, async (ns, ct) =>
                    await BaseConnection.AuthenticateAsServerTlsAsync(ns, serverCert, ct, SslProtocols.Tls13).ConfigureAwait(false));

                var clientConn = new LoopbackEndpoint(clientTcp, async (ns, ct) =>
                    await BaseConnection.AuthenticateAsClientTlsAsync(
                        ns,
                        "localhost",
                        ct,
                        (_, cert, _, _) => cert != null && cert.GetCertHashString() == serverCert.Thumbprint,
                        SslProtocols.Tls13).ConfigureAwait(false));

                try
                {
                    serverConn.Enqueue(new G.GoodVersion { SystemDatabaseVersion = "2026.12.06.1" });
                    clientConn.Enqueue(new C.Login { EMailAddress = "tls@test.local", Password = "secret" });

                    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
                    while (DateTime.UtcNow < deadline && (serverConn.Dispatched.Count < 1 || clientConn.Dispatched.Count < 1))
                    {
                        serverConn.Process();
                        clientConn.Process();
                        await Task.Delay(10);
                    }

                    Assert.Equal(SslProtocols.Tls13, serverConn.NegotiatedSslProtocol);
                    Assert.Equal(SslProtocols.Tls13, clientConn.NegotiatedSslProtocol);
                    Assert.Single(serverConn.Dispatched);
                    Assert.Single(clientConn.Dispatched);
                    Assert.Empty(serverConn.Exceptions);
                    Assert.Empty(clientConn.Exceptions);

                    var gv = Assert.IsType<G.GoodVersion>(clientConn.Dispatched.TryDequeue(out Packet gp) ? gp : null);
                    Assert.Equal("2026.12.06.1", gv.SystemDatabaseVersion);

                    var login = Assert.IsType<C.Login>(serverConn.Dispatched.TryDequeue(out Packet lp) ? lp : null);
                    Assert.Equal("tls@test.local", login.EMailAddress);
                }
                finally
                {
                    clientConn.Disconnect();
                    serverConn.Disconnect();
                }
            }
            finally
            {
                listener.Stop();
            }
        }

        private static X509Certificate2 CreateEphemeralServerCertificate()
        {
            using ECDsa ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var req = new CertificateRequest("CN=localhost", ecdsa, HashAlgorithmName.SHA256);
            req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, false));
            var san = new SubjectAlternativeNameBuilder();
            san.AddDnsName("localhost");
            req.CertificateExtensions.Add(san.Build());
            using X509Certificate2 temp = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
            return X509CertificateLoader.LoadPkcs12(temp.Export(X509ContentType.Pfx), null, X509KeyStorageFlags.Exportable);
        }
    }
}
