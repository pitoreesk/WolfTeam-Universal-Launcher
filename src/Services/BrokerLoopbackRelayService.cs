using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace WolfTeamUniversalLauncher.Services
{
    /// <summary>
    /// Redirects the September 2012 TR client's hardcoded retail broker endpoint (212.68.41.11:30706)
    /// to any custom private server IP/port by binding a temporary /32 alias exclusively on
    /// Windows Loopback Pseudo-Interface 1 (-SkipAsSource $true). Physical NICs are never modified.
    /// </summary>
    public sealed class BrokerLoopbackRelayService : IDisposable
    {
        public const string Legacy2012BrokerIp = "212.68.41.11";
        public const int Legacy2012BrokerPort = 30706;

        private TcpListener brokerListener;
        private TcpListener gameListener;
        private CancellationTokenSource cts;
        private readonly Func<Tuple<string, int>> targetProvider;

        public event Action<string, bool> StatusChanged;
        public bool IsRunning { get { return brokerListener != null; } }

        public BrokerLoopbackRelayService(Func<Tuple<string, int>> targetProvider)
        {
            this.targetProvider = targetProvider;
        }

        public async Task StartAsync()
        {
            var target = targetProvider();
            if (brokerListener != null)
            {
                RaiseStatus(string.Format("2012 Broker Relay: AKTIF ({0}:{1} -> {2}:{3})",
                    Legacy2012BrokerIp, Legacy2012BrokerPort, target.Item1, target.Item2), true);
                return;
            }

            RaiseStatus("2012 Broker Relay: Loopback arayuzune gecici yonlendirme ekleniyor...", true);

            bool added = await Task.Run(() => RunHiddenPowerShell(
                "if (-not (Get-NetIPAddress -InterfaceIndex 1 -IPAddress " + Legacy2012BrokerIp + " -ErrorAction SilentlyContinue)) { " +
                "New-NetIPAddress -InterfaceIndex 1 -IPAddress " + Legacy2012BrokerIp + " -PrefixLength 32 -SkipAsSource $true -ErrorAction Stop | Out-Null }"));

            if (!added)
            {
                RaiseStatus("2012 Broker Relay: Loopback IP eklenemedi (Yonetici olarak calistirin).", false);
                return;
            }

            await Task.Delay(300);

            try
            {
                IPAddress bindAddr = IPAddress.Parse(Legacy2012BrokerIp);
                cts = new CancellationTokenSource();
                CancellationToken token = cts.Token;

                brokerListener = new TcpListener(bindAddr, Legacy2012BrokerPort);
                brokerListener.Start();
                var _b = Task.Run(() => AcceptLoopAsync(brokerListener, false, token));

                try
                {
                    gameListener = new TcpListener(bindAddr, 40707);
                    gameListener.Start();
                    var _g = Task.Run(() => AcceptLoopAsync(gameListener, true, token));
                }
                catch
                {
                    gameListener = null;
                }

                RaiseStatus(string.Format("2012 Broker Relay: AKTIF ({0}:{1} -> {2}:{3})",
                    Legacy2012BrokerIp, Legacy2012BrokerPort, target.Item1, target.Item2), true);
            }
            catch (Exception ex)
            {
                Stop();
                RaiseStatus("2012 Broker Relay hatasi: " + ex.Message, false);
            }
        }

        public void Stop()
        {
            bool hadListener = brokerListener != null || gameListener != null;
            try
            {
                if (cts != null) cts.Cancel();
                if (brokerListener != null) brokerListener.Stop();
                if (gameListener != null) gameListener.Stop();
            }
            catch
            {
            }
            brokerListener = null;
            gameListener = null;

            if (hadListener)
            {
                RunHiddenPowerShell("Remove-NetIPAddress -InterfaceIndex 1 -IPAddress " + Legacy2012BrokerIp + " -Confirm:$false -ErrorAction SilentlyContinue");
            }
            RaiseStatus("2012 Broker Relay: Kapali", true);
        }

        private async Task AcceptLoopAsync(TcpListener listener, bool isGamePort, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                TcpClient client = null;
                try
                {
                    client = await listener.AcceptTcpClientAsync();
                    TcpClient captured = client;
                    var _ = Task.Run(() => HandleRelaySessionAsync(captured, isGamePort, ct));
                }
                catch
                {
                    if (client != null) client.Dispose();
                    if (ct.IsCancellationRequested) break;
                }
            }
        }

        private async Task HandleRelaySessionAsync(TcpClient localClient, bool isGamePort, CancellationToken ct)
        {
            var target = targetProvider();
            string remoteHost = target.Item1;
            int remotePort = isGamePort ? (target.Item2 + 1) : target.Item2;

            using (localClient)
            using (var remoteClient = new TcpClient())
            {
                try
                {
                    localClient.NoDelay = true;
                    remoteClient.NoDelay = true;
                    await remoteClient.ConnectAsync(remoteHost, remotePort);

                    using (NetworkStream localStream = localClient.GetStream())
                    using (NetworkStream remoteStream = remoteClient.GetStream())
                    {
                        Task c2s = PumpAsync(localStream, remoteStream, ct);
                        Task s2c = PumpAsync(remoteStream, localStream, ct);
                        await Task.WhenAny(c2s, s2c);
                    }
                }
                catch
                {
                }
            }
        }

        private static async Task PumpAsync(NetworkStream src, NetworkStream dst, CancellationToken ct)
        {
            byte[] buf = new byte[8192];
            while (!ct.IsCancellationRequested)
            {
                int n = await src.ReadAsync(buf, 0, buf.Length, ct);
                if (n <= 0) break;
                await dst.WriteAsync(buf, 0, n, ct);
                await dst.FlushAsync(ct);
            }
        }

        private static bool RunHiddenPowerShell(string script)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"" + script.Replace("\"", "\\\"") + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(10000);
                    return p.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private void RaiseStatus(string message, bool ok)
        {
            var handler = StatusChanged;
            if (handler != null) handler(message, ok);
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
