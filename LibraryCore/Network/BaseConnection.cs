using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipelines;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using G = Library.Network.GeneralPackets;

namespace Library.Network
{
    public abstract class BaseConnection
    {
        public static Dictionary<string, DiagnosticValue> Diagnostics = new Dictionary<string, DiagnosticValue>();
        public static bool Monitor;

        public bool Connected { get; set; }
        protected volatile bool Sending;

        public int TotalBytesSent { get; set; }
        public int TotalBytesReceived { get; set; }
        public int TotalPacketsProcessed { get; set; }
        public int MaxPacketSize { get; set; } = PacketCodec.DefaultMaxPacketSize;

        public bool AdditionalLogging;

        protected TcpClient Client;

        public DateTime TimeConnected { get; set; }
        public TimeSpan Duration => Time.Now - TimeConnected;

        protected abstract TimeSpan TimeOutDelay { get; }
        public DateTime TimeOutTime { get; set; }

        private volatile bool _disconnecting;
        public bool Disconnecting
        {
            get { return _disconnecting; }
            set
            {
                if (_disconnecting == value) return;
                _disconnecting = value;
                TimeOutTime = Time.Now.AddSeconds(2);
            }
        }

        public ConcurrentQueue<Packet> ReceiveList = new ConcurrentQueue<Packet>();
        public ConcurrentQueue<Packet> SendList = new ConcurrentQueue<Packet>();

        public EventHandler<Exception> OnException;
        public Action OnNetworkActivity;

        public bool HasPendingReceive
        {
            get
            {
                ConcurrentQueue<Packet> receiveList = ReceiveList;
                return receiveList != null && !receiveList.IsEmpty;
            }
        }

        public bool HasPendingSend
        {
            get
            {
                ConcurrentQueue<Packet> sendList = SendList;
                return Connected && !Disconnecting && !Sending && sendList != null && !sendList.IsEmpty;
            }
        }

        private CancellationTokenSource _cts;
        private TaskCompletionSource<Stream> _transportReady;
        private Stream _transportStream;
        private SemaphoreSlim _writeGate;
        private ArrayBufferWriter<byte> _sendBuffer;

        protected BaseConnection(TcpClient client)
        {
            Client = client;
            Client.NoDelay = true;

            Connected = true;
            TimeConnected = Time.Now;
            TotalPacketsProcessed = 0;

            _writeGate = new SemaphoreSlim(1, 1);
            _sendBuffer = new ArrayBufferWriter<byte>(4096);
        }

        protected virtual Task<Stream> CreateTransportStreamAsync(NetworkStream networkStream, CancellationToken cancellationToken)
        {
            return Task.FromResult<Stream>(networkStream);
        }

        public static async Task<SslStream> AuthenticateAsServerTlsAsync(
            NetworkStream networkStream,
            X509Certificate2 certificate,
            CancellationToken cancellationToken,
            SslProtocols protocols = SslProtocols.Tls13)
        {
            SslStream sslStream = new SslStream(networkStream, leaveInnerStreamOpen: false);
            try
            {
                await sslStream.AuthenticateAsServerAsync(new SslServerAuthenticationOptions
                {
                    ServerCertificate = certificate,
                    ClientCertificateRequired = false,
                    EnabledSslProtocols = protocols,
                    CertificateRevocationCheckMode = X509RevocationMode.NoCheck
                }, cancellationToken).ConfigureAwait(false);
                return sslStream;
            }
            catch
            {
                sslStream.Dispose();
                throw;
            }
        }

        public static async Task<SslStream> AuthenticateAsClientTlsAsync(
            NetworkStream networkStream,
            string targetHost,
            CancellationToken cancellationToken,
            RemoteCertificateValidationCallback remoteCertificateValidationCallback = null,
            SslProtocols protocols = SslProtocols.Tls13)
        {
            SslStream sslStream = new SslStream(networkStream, leaveInnerStreamOpen: false, userCertificateValidationCallback: remoteCertificateValidationCallback);
            try
            {
                await sslStream.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
                {
                    TargetHost = targetHost,
                    EnabledSslProtocols = protocols,
                    CertificateRevocationCheckMode = X509RevocationMode.NoCheck
                }, cancellationToken).ConfigureAwait(false);
                return sslStream;
            }
            catch
            {
                sslStream.Dispose();
                throw;
            }
        }

        protected void BeginReceive()
        {
            try
            {
                if (Client == null || !Client.Connected) return;

                _cts ??= new CancellationTokenSource();
                _writeGate ??= new SemaphoreSlim(1, 1);
                _sendBuffer ??= new ArrayBufferWriter<byte>(4096);
                _transportReady ??= new TaskCompletionSource<Stream>(TaskCreationOptions.RunContinuationsAsynchronously);

                _ = Task.Run(() => RunReceivePipelineAsync(_cts.Token));
            }
            catch (Exception ex)
            {
                if (AdditionalLogging)
                    OnException?.Invoke(this, ex);
                Disconnecting = true;
            }
        }

        private async Task RunReceivePipelineAsync(CancellationToken cancellationToken)
        {
            PipeReader reader = null;
            try
            {
                if (!Connected || Client == null) return;

                NetworkStream networkStream = Client.GetStream();
                Stream stream = await CreateTransportStreamAsync(networkStream, cancellationToken).ConfigureAwait(false);
                _transportStream = stream;
                _transportReady.TrySetResult(stream);

                reader = PipeReader.Create(stream, new StreamPipeReaderOptions(
                    bufferSize: 8 * 1024,
                    minimumReadSize: 4 * 1024,
                    leaveOpen: true));

                long previousUnconsumedLength = 0;

                while (Connected && !cancellationToken.IsCancellationRequested)
                {
                    ReadResult result = await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
                    ReadOnlySequence<byte> buffer = result.Buffer;

                    long deltaBytes = buffer.Length - previousUnconsumedLength;
                    if (deltaBytes > 0)
                    {
                        TotalBytesReceived += (int)Math.Min(int.MaxValue - TotalBytesReceived, deltaBytes);
                        UpdateTimeOut();
                    }

                    bool parsedAny = false;
                    while (PacketCodec.TryReadFrame(ref buffer, MaxPacketSize, out Packet packet, out _))
                    {
                        ReceiveList?.Enqueue(packet);
                        TotalPacketsProcessed++;
                        parsedAny = true;
                    }

                    if (parsedAny)
                    {
                        UpdateTimeOut();
                        OnNetworkActivity?.Invoke();
                    }

                    previousUnconsumedLength = buffer.Length;
                    reader.AdvanceTo(buffer.Start, buffer.End);

                    if (result.IsCompleted)
                    {
                        if (buffer.Length > 0)
                            throw new InvalidDataException("Connection closed with incomplete packet frame.");

                        Disconnecting = true;
                        break;
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested || !Connected)
            {
            }
            catch (Exception ex)
            {
                _transportReady?.TrySetException(ex);

                if (Connected && (AdditionalLogging || ex is InvalidDataException))
                    OnException?.Invoke(this, ex);

                Disconnecting = true;
            }
            finally
            {
                if (reader != null)
                {
                    try { await reader.CompleteAsync().ConfigureAwait(false); } catch { }
                }
            }
        }

        private async Task SendBatchAsync(ReadOnlyMemory<byte> payload, CancellationToken cancellationToken)
        {
            bool gateAcquired = false;
            try
            {
                Stream stream = _transportStream;
                if (stream == null && _transportReady != null)
                    stream = await _transportReady.Task.ConfigureAwait(false);

                if (stream == null || !Connected) return;

                await _writeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
                gateAcquired = true;

                if (!Connected) return;

                await stream.WriteAsync(payload, cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                UpdateTimeOut();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested || !Connected)
            {
            }
            catch (Exception ex)
            {
                if (AdditionalLogging && Connected)
                    OnException?.Invoke(this, ex);
                Disconnecting = true;
            }
            finally
            {
                if (gateAcquired)
                    _writeGate?.Release();
                Sending = false;
                if (Connected && SendList != null && !SendList.IsEmpty)
                    OnNetworkActivity?.Invoke();
            }
        }

        public virtual void Enqueue(Packet p)
        {
            if (!Connected || p == null) return;

            SendList?.Enqueue(p);
        }

        public abstract void TryDisconnect();

        public virtual void Disconnect()
        {
            if (!Connected) return;

            Connected = false;

            try { _cts?.Cancel(); } catch { }
            _transportReady?.TrySetCanceled();

            SendList = null;
            ReceiveList = null;

            try
            {
                if (_transportStream != null && !ReferenceEquals(_transportStream, Client?.Client))
                    _transportStream.Dispose();
            }
            catch { }
            _transportStream = null;

            try { Client?.Client?.Dispose(); } catch { }
            Client = null;
        }

        public abstract void TrySendDisconnect(Packet p);

        public virtual void SendDisconnect(Packet p)
        {
            if (!Connected || Disconnecting)
            {
                Disconnecting = true;
                return;
            }

            if (p == null)
            {
                Disconnecting = true;
                return;
            }

            byte[] data = PacketCodec.SerializeFrameToArray(p);
            BeginSendDisconnect(data);
        }

        private void BeginSendDisconnect(byte[] data)
        {
            if (!Connected || data == null || data.Length == 0) return;
            if (Disconnecting) return;

            Disconnecting = true;
            TotalBytesSent += data.Length;

            CancellationToken token = _cts?.Token ?? CancellationToken.None;
            _ = SendDisconnectAsync(data, token);
        }

        private async Task SendDisconnectAsync(byte[] data, CancellationToken cancellationToken)
        {
            bool gateAcquired = false;
            try
            {
                Stream stream = _transportStream;
                if (stream == null && _transportReady != null)
                    stream = await _transportReady.Task.ConfigureAwait(false);

                if (stream == null || !Connected) return;

                await _writeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
                gateAcquired = true;

                if (!Connected) return;

                await stream.WriteAsync(data, cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (AdditionalLogging && Connected)
                    OnException?.Invoke(this, ex);
            }
            finally
            {
                if (gateAcquired)
                    _writeGate?.Release();
            }
        }

        public virtual void Process()
        {
            if (Client == null || !Client.Connected)
            {
                TryDisconnect();
                return;
            }

            ConcurrentQueue<Packet> receiveList = ReceiveList;
            while (receiveList != null && !receiveList.IsEmpty && !Disconnecting)
            {
                try
                {
                    if (!receiveList.TryDequeue(out Packet p)) continue;

                    ProcessPacket(p);
                }
                catch (NotImplementedException ex)
                {
                    OnException?.Invoke(this, ex);
                    Disconnecting = true;
                }
                catch (Exception ex)
                {
                    OnException?.Invoke(this, ex);
                    throw;
                }
            }

            if (Time.Now >= TimeOutTime)
            {
                if (!Disconnecting)
                    TrySendDisconnect(new G.Disconnect { Reason = DisconnectReason.TimedOut });
                else
                    TryDisconnect();

                return;
            }

            if (!Disconnecting && Sending)
                UpdateTimeOut();

            FlushSendQueue();
        }

        public void FlushSendQueue()
        {
            if (!Connected || Disconnecting || Client == null || !Client.Connected) return;

            ConcurrentQueue<Packet> sendList = SendList;
            if (sendList == null || sendList.IsEmpty || Sending) return;

            _sendBuffer ??= new ArrayBufferWriter<byte>(4096);
            _sendBuffer.Clear();

            while (!sendList.IsEmpty)
            {
                if (!sendList.TryDequeue(out Packet p) || p == null) continue;

                try
                {
                    PacketCodec.WriteFrame(_sendBuffer, p);
                }
                catch (Exception ex)
                {
                    OnException?.Invoke(this, ex);
                    Disconnecting = true;
                    return;
                }

                if (!Monitor) continue;

                Type type = p.GetType();
                if (!Diagnostics.TryGetValue(type.FullName, out DiagnosticValue value))
                    Diagnostics[type.FullName] = value = new DiagnosticValue { Name = type.FullName };

                value.Count++;
                value.TotalSize += p.Length;

                if (p.Length > value.LargestSize)
                    value.LargestSize = p.Length;
            }

            if (_sendBuffer.WrittenCount == 0) return;

            Sending = true;
            TotalBytesSent += _sendBuffer.WrittenCount;
            ReadOnlyMemory<byte> payload = _sendBuffer.WrittenMemory;
            CancellationToken token = _cts?.Token ?? CancellationToken.None;
            _ = SendBatchAsync(payload, token);
        }

        private void ProcessPacket(Packet p)
        {
            if (p == null) return;

            DateTime start = Time.Now;

            if (!DispatchPacket(p))
            {
                ProcessUnhandledPacket(p);
                return;
            }

            if (!Monitor) return;

            TimeSpan execution = Time.Now - start;
            if (!Diagnostics.TryGetValue(p.PacketType.FullName, out DiagnosticValue value))
                Diagnostics[p.PacketType.FullName] = value = new DiagnosticValue { Name = p.PacketType.FullName };

            value.Count++;
            value.TotalTime += execution;
            value.TotalSize += p.Length;

            if (execution > value.LargestTime)
                value.LargestTime = execution;

            if (p.Length > value.LargestSize)
                value.LargestSize = p.Length;
        }

        protected virtual bool DispatchPacket(Packet packet) => false;

        protected virtual void ProcessUnhandledPacket(Packet p)
        {
            throw new NotImplementedException($"Not Implemented Exception: Method Process({p.PacketType}).");
        }

        public void UpdateTimeOut()
        {
            if (Disconnecting) return;

            TimeOutTime = Time.Now + TimeOutDelay;
        }
    }

    public class DiagnosticValue
    {
        public string Name { get; set; }
        public TimeSpan TotalTime { get; set; }
        public TimeSpan LargestTime { get; set; }
        public int Count { get; set; }
        public long TotalSize { get; set; }
        public long LargestSize { get; set; }

        public long TotalTicks => TotalTime.Ticks;
        public long TotalMilliseconds => TotalTicks / TimeSpan.TicksPerMillisecond;

        public long LargestTicks => LargestTime.Ticks;
        public long LargestMilliseconds => LargestTicks / TimeSpan.TicksPerMillisecond;
    }
}
