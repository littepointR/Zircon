using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Client;
using Client.Controls;
using Client.Envir;
using Library;
using Library.Network;
using Shared.Rendering;
using Silk.NET.Input;
using Xunit;
using C = Library.Network.ClientPackets;
using S = Library.Network.ServerPackets;
using UiMouseButtons = Shared.Rendering.UI.MouseButtons;
using UiMouseEventArgs = Shared.Rendering.UI.MouseEventArgs;

namespace Zircon.UnitTests
{
    [Collection("UiHost")]
    public sealed class InputStartupAndLatencyRegressionTests
    {
        private static void EnsureClientTranslationsRegistered()
        {
            if (!ConfigReader.ConfigObjects.ContainsKey(typeof(Client.Envir.Translations.EnglishMessages)))
                ConfigReader.ConfigObjects[typeof(Client.Envir.Translations.EnglishMessages)] = new Client.Envir.Translations.EnglishMessages();
            if (!ConfigReader.ConfigObjects.ContainsKey(typeof(Client.Envir.Translations.ChineseMessages)))
                ConfigReader.ConfigObjects[typeof(Client.Envir.Translations.ChineseMessages)] = new Client.Envir.Translations.ChineseMessages();
        }
        private sealed class TestScene : DXScene
        {
            public TestScene(Size size) : base(size, updateGameSize: false)
            {
            }
        }

        private sealed class ProbeConnection : BaseConnection
        {
            private readonly Action<ProbeConnection, Packet> _onPacket;

            public ConcurrentQueue<Packet> Dispatched { get; } = new();
            public ConcurrentQueue<Exception> Exceptions { get; } = new();

            public ProbeConnection(TcpClient client, Action<ProbeConnection, Packet> onPacket = null)
                : base(client)
            {
                _onPacket = onPacket;
                OnException += (_, ex) => Exceptions.Enqueue(ex);
                UpdateTimeOut();
                BeginReceive();
            }

            protected override TimeSpan TimeOutDelay => TimeSpan.FromSeconds(15);

            protected override bool DispatchPacket(Packet packet)
            {
                Dispatched.Enqueue(packet);
                _onPacket?.Invoke(this, packet);
                return true;
            }

            public override void TryDisconnect() => Disconnect();
            public override void TrySendDisconnect(Packet p) => SendDisconnect(p);
        }

        [Fact]
        public void SilkWindowHost_FiresClickAndDoubleClickBeforeMouseUp()
        {
            using SilkWindowHost host = new();
            host.ClientSize = new Size(800, 600);

            List<string> events = new();
            host.MouseDown += (_, e) => events.Add($"MouseDown:{e.Button}:{e.Clicks}");
            host.MouseClick += (_, e) => events.Add($"MouseClick:{e.Button}:{e.Clicks}");
            host.MouseDoubleClick += (_, e) => events.Add($"MouseDoubleClick:{e.Button}:{e.Clicks}");
            host.MouseUp += (_, e) => events.Add($"MouseUp:{e.Button}:{e.Clicks}");

            host.DispatchMouseDown(UiMouseButtons.Left, 120, 80);
            host.DispatchMouseUp(UiMouseButtons.Left, MouseButton.Left, 120, 80, new Vector2(120, 80));

            Assert.Equal(
                new[] { "MouseDown:Left:1", "MouseClick:Left:1", "MouseUp:Left:1" },
                events);

            events.Clear();
            host.DispatchMouseDown(UiMouseButtons.Left, 121, 80);
            host.DispatchMouseUp(UiMouseButtons.Left, MouseButton.Left, 121, 80, new Vector2(121, 80));

            Assert.Equal(
                new[] { "MouseDown:Left:1", "MouseDoubleClick:Left:2", "MouseUp:Left:1" },
                events);
        }

        [Fact]
        public void DXScene_SingleClickFiresControlClickOnFirstClickAndDragOffCancels()
        {
            EnsureClientTranslationsRegistered();
            DateTime prevNow = CEnvir.Now;
            CEnvir.Now = Time.Now;
            bool prevFullScreen = Config.FullScreen;
            Config.FullScreen = false;
            TargetForm prevTarget = CEnvir.Target;
            DXScene prevScene = DXControl.ActiveScene;
            DXControl prevFocus = DXControl.FocusControl;
            DXControl prevMouse = DXControl.MouseControl;
            DXTextBox prevTextBox = DXTextBox.ActiveTextBox;

            TargetForm target = null;
            TestScene scene = null;
            try
            {
                target = new TargetForm();
                CEnvir.Target = target;
                scene = new TestScene(new Size(1024, 768));
                DXControl.ActiveScene = scene;

                DXControl buttonA = new()
                {
                    Parent = scene,
                    Location = new Point(20, 20),
                    Size = new Size(100, 30),
                };
                DXControl buttonB = new()
                {
                    Parent = scene,
                    Location = new Point(200, 20),
                    Size = new Size(100, 30),
                };

                int clickCountA = 0;
                int doubleClickCountA = 0;
                int clickCountB = 0;
                buttonA.MouseClick += (_, _) => clickCountA++;
                buttonA.MouseDoubleClick += (_, _) => doubleClickCountA++;
                buttonB.MouseClick += (_, _) => clickCountB++;

                using SilkWindowHost host = new();
                host.ClientSize = new Size(1024, 768);
                host.MouseMove += (_, e) => scene.OnMouseMove(e);
                host.MouseDown += (_, e) => scene.OnMouseDown(e);
                host.MouseClick += (_, e) => scene.OnMouseClick(e);
                host.MouseDoubleClick += (_, e) => scene.OnMouseClick(e);
                host.MouseUp += (_, e) => scene.OnMouseUp(e);

                // First single click on buttonA must invoke MouseClick immediately (clickCountA == 1).
                scene.OnMouseMove(new UiMouseEventArgs(UiMouseButtons.None, 0, 50, 35, 0));
                host.DispatchMouseDown(UiMouseButtons.Left, 50, 35);
                host.DispatchMouseUp(UiMouseButtons.Left, MouseButton.Left, 50, 35, new Vector2(50, 35));
                Assert.Equal(1, clickCountA);
                Assert.Equal(0, doubleClickCountA);

                // Second rapid click triggers MouseDoubleClick on buttonA.
                host.DispatchMouseDown(UiMouseButtons.Left, 50, 35);
                host.DispatchMouseUp(UiMouseButtons.Left, MouseButton.Left, 50, 35, new Vector2(50, 35));
                Assert.Equal(1, doubleClickCountA);

                // Press on buttonA, drag onto buttonB, release: neither buttonA nor buttonB should click.
                host.DispatchMouseDown(UiMouseButtons.Left, 50, 35);
                scene.OnMouseMove(new UiMouseEventArgs(UiMouseButtons.Left, 0, 220, 35, 0));
                host.DispatchMouseUp(UiMouseButtons.Left, MouseButton.Left, 220, 35, new Vector2(220, 35));
                Assert.Equal(1, clickCountA);
                Assert.Equal(0, clickCountB);
            }
            finally
            {
                DXControl.FocusControl = null;
                DXControl.MouseControl = null;
                DXTextBox.ActiveTextBox = null;
                DXControl.ActiveScene = prevScene;
                scene?.Dispose();
                target?.Dispose();
                Config.FullScreen = prevFullScreen;
                CEnvir.Now = prevNow;
                CEnvir.Target = prevTarget;
                DXControl.FocusControl = prevFocus;
                DXControl.MouseControl = prevMouse;
                DXTextBox.ActiveTextBox = prevTextBox;
            }
        }

        [Fact]
        public void DXTextBox_RetainsActiveTextBoxAcrossMouseUpAndLosesOnOtherControlMouseDown()
        {
            EnsureClientTranslationsRegistered();
            DateTime prevNow = CEnvir.Now;
            CEnvir.Now = Time.Now;
            bool prevFullScreen = Config.FullScreen;
            Config.FullScreen = false;
            TargetForm prevTarget = CEnvir.Target;
            DXScene prevScene = DXControl.ActiveScene;
            DXControl prevFocus = DXControl.FocusControl;
            DXControl prevMouse = DXControl.MouseControl;
            DXTextBox prevTextBox = DXTextBox.ActiveTextBox;

            TargetForm target = null;
            TestScene scene = null;
            try
            {
                target = new TargetForm();
                CEnvir.Target = target;
                scene = new TestScene(new Size(1024, 768));
                DXControl.ActiveScene = scene;

                DXTextBox textBox = new()
                {
                    Parent = scene,
                    Location = new Point(40, 40),
                    Size = new Size(160, 24),
                    KeepFocus = false,
                };
                DXControl otherControl = new()
                {
                    Parent = scene,
                    Location = new Point(300, 40),
                    Size = new Size(100, 30),
                };

                scene.OnMouseMove(new UiMouseEventArgs(UiMouseButtons.None, 0, 60, 50, 0));
                scene.OnMouseDown(new UiMouseEventArgs(UiMouseButtons.Left, 1, 60, 50, 0));
                Assert.Same(textBox, DXTextBox.ActiveTextBox);

                // MouseUp resets FocusControl to null, which must not clear active typing focus.
                scene.OnMouseClick(new UiMouseEventArgs(UiMouseButtons.Left, 1, 60, 50, 0));
                scene.OnMouseUp(new UiMouseEventArgs(UiMouseButtons.Left, 1, 60, 50, 0));
                Assert.Same(textBox, DXTextBox.ActiveTextBox);

                // Clicking another non-textbox control moves FocusControl away and deactivates the textbox.
                scene.OnMouseMove(new UiMouseEventArgs(UiMouseButtons.None, 0, 320, 50, 0));
                scene.OnMouseDown(new UiMouseEventArgs(UiMouseButtons.Left, 1, 320, 50, 0));
                Assert.Null(DXTextBox.ActiveTextBox);
            }
            finally
            {
                DXControl.FocusControl = null;
                DXControl.MouseControl = null;
                DXTextBox.ActiveTextBox = null;
                DXControl.ActiveScene = prevScene;
                scene?.Dispose();
                target?.Dispose();
                Config.FullScreen = prevFullScreen;
                CEnvir.Now = prevNow;
                CEnvir.Target = prevTarget;
                DXControl.FocusControl = prevFocus;
                DXControl.MouseControl = prevMouse;
                DXTextBox.ActiveTextBox = prevTextBox;
            }
        }

        [Fact]
        public void SilkWindowHost_RemainsHiddenWithBlackClassBrushUntilRunLoopPreRendersFirstFrame()
        {
            if (!OperatingSystem.IsWindows())
                return;

            using SilkWindowHost host = new();
            host.ClientSize = new Size(1024, 768);
            host.EnsureCreated();

            IntPtr hwnd = host.NativeWin32Handle;
            Assert.NotEqual(IntPtr.Zero, hwnd);
            Assert.False(host.IsVisible);
            Assert.False(IsWindowVisible(hwnd));
            Assert.NotEqual(IntPtr.Zero, GetClassLongPtr(hwnd, -10)); // GCLP_HBRBACKGROUND

            // Style/bounds mutations prior to reveal must keep HWND hidden.
            host.IsBorderless = true;
            host.IsBorderless = false;
            host.ClientSize = new Size(1120, 840);
            host.Position = new Point(120, 90);
            Assert.False(host.IsVisible);
            Assert.False(IsWindowVisible(hwnd));

            bool onShownSawHidden = false;
            bool firstTickSawHidden = false;
            bool secondTickSawVisible = false;
            int ticks = 0;

            host.RunLoop(
                onShown: () =>
                {
                    onShownSawHidden = !host.IsVisible && !IsWindowVisible(hwnd);
                },
                onTick: () =>
                {
                    ticks++;
                    if (ticks == 1)
                    {
                        firstTickSawHidden = !host.IsVisible && !IsWindowVisible(hwnd);
                    }
                    else
                    {
                        secondTickSawVisible = host.IsVisible && IsWindowVisible(hwnd);
                        host.Close();
                    }
                });

            Assert.True(onShownSawHidden, "Window became visible before startup placement completed.");
            Assert.True(firstTickSawHidden, "Window became visible before first frame rendered.");
            Assert.True(secondTickSawVisible, "Window did not become visible for main loop ticks.");
            Assert.Equal(2, ticks);
        }

        [Fact]
        public async Task BaseConnection_EventDrivenWakeupDeliversSub5MsRoundTripWithoutBusySpin()
        {
            TcpListener listener = new(IPAddress.Loopback, 0);
            listener.Start();
            try
            {
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                Task<TcpClient> acceptTask = listener.AcceptTcpClientAsync();

                using TcpClient clientTcp = new();
                await clientTcp.ConnectAsync(IPAddress.Loopback, port);
                using TcpClient serverTcp = await acceptTask;

                using AutoResetEvent serverWake = new(false);
                using AutoResetEvent clientWake = new(false);
                using CancellationTokenSource cts = new();

                ProbeConnection serverConn = new(serverTcp, (conn, p) =>
                {
                    if (p is C.Chat chat)
                    {
                        conn.Enqueue(new S.Chat { Text = chat.Text });
                        conn.FlushSendQueue();
                    }
                });
                serverConn.OnNetworkActivity = () => serverWake.Set();

                ProbeConnection clientConn = new(clientTcp);
                clientConn.OnNetworkActivity = () => clientWake.Set();

                Task serverLoop = Task.Run(() =>
                {
                    while (!cts.IsCancellationRequested)
                    {
                        serverConn.Process();
                        if (!serverConn.HasPendingReceive && !serverConn.HasPendingSend)
                            serverWake.WaitOne(25);
                    }
                });

                try
                {
                    // Warm up pipeline streams.
                    clientConn.Enqueue(new C.Chat { Text = "warmup" });
                    clientConn.FlushSendQueue();
                    DateTime warmupDeadline = DateTime.UtcNow.AddSeconds(2);
                    while (clientConn.Dispatched.IsEmpty && DateTime.UtcNow < warmupDeadline)
                    {
                        clientWake.WaitOne(100);
                        clientConn.Process();
                    }
                    while (clientConn.Dispatched.TryDequeue(out _)) { }

                    const int iterations = 25;
                    Stopwatch sw = Stopwatch.StartNew();
                    for (int i = 1; i <= iterations; i++)
                    {
                        string expected = $"ping-{i}";
                        clientConn.Enqueue(new C.Chat { Text = expected });
                        clientConn.FlushSendQueue();

                        DateTime deadline = DateTime.UtcNow.AddSeconds(2);
                        while (clientConn.Dispatched.IsEmpty && DateTime.UtcNow < deadline)
                        {
                            clientWake.WaitOne(200);
                            clientConn.Process();
                        }

                        Assert.True(clientConn.Dispatched.TryDequeue(out Packet reply), $"Timed out waiting for reply #{i}.");
                        S.Chat pong = Assert.IsType<S.Chat>(reply);
                        Assert.Equal(expected, pong.Text);
                    }
                    sw.Stop();

                    double avgMs = sw.Elapsed.TotalMilliseconds / iterations;
                    Assert.True(avgMs < 5.0, $"Expected sub-5ms loopback RTT with event-driven wakeup, measured {avgMs:F2} ms.");
                    Assert.Empty(serverConn.Exceptions);
                    Assert.Empty(clientConn.Exceptions);
                }
                finally
                {
                    cts.Cancel();
                    serverWake.Set();
                    await serverLoop;
                    serverConn.Disconnect();
                    clientConn.Disconnect();
                }
            }
            finally
            {
                listener.Stop();
            }
        }

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")]
        private static extern IntPtr GetClassLongPtr(IntPtr hWnd, int nIndex);
    }
}
