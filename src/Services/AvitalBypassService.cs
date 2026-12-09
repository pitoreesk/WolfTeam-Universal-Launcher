using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace WolfTeamUniversalLauncher.Services
{
    /// <summary>
    /// Local HTTP/1.1 127.0.0.1:80 mini-server supporting RFC 7233 Byte-Range (206 Partial Content)
    /// responses for legacy 2012/2013 Avital (Apex) update.u requests.
    /// </summary>
    public sealed class AvitalBypassService : IDisposable
    {
        private TcpListener listener;
        private CancellationTokenSource cts;
        private int hitCount;
        private Func<string> gameDirProvider;
        public event Action<string, bool> StatusChanged;

        public bool IsRunning { get { return listener != null; } }

        public AvitalBypassService(Func<string> gameDirProvider)
        {
            this.gameDirProvider = gameDirProvider;
        }

        public void Start(bool updateHostsFile)
        {
            if (updateHostsFile)
            {
                try
                {
                    EnsureHostsRedirect();
                }
                catch (UnauthorizedAccessException)
                {
                    RaiseStatus("Avital HTTP: Hosts yazilamadi (Yonetici izni gerekli).", false);
                    return;
                }
                catch (Exception ex)
                {
                    RaiseStatus("Avital HTTP Hosts hatasi: " + ex.Message, false);
                    return;
                }
            }

            if (listener != null)
            {
                RaiseStatus("Avital HTTP: AKTIF (127.0.0.1:80 -> HTTP 206 Range hazir)", true);
                return;
            }

            try
            {
                cts = new CancellationTokenSource();
                listener = new TcpListener(IPAddress.Loopback, 80);
                listener.Start();
                CancellationToken token = cts.Token;
                Task.Run(() => AcceptLoopAsync(token));
                RaiseStatus("Avital HTTP: AKTIF (127.0.0.1:80 -> update.u hazir)", true);
            }
            catch (Exception ex)
            {
                listener = null;
                RaiseStatus("Avital Port 80 dinlenemedi: " + ex.Message, false);
            }
        }

        public void Stop()
        {
            try
            {
                if (cts != null) cts.Cancel();
                if (listener != null) listener.Stop();
            }
            catch
            {
            }
            listener = null;
            RaiseStatus("Avital HTTP: Kapali", true);
        }

        private static void EnsureHostsRedirect()
        {
            string hostsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts");
            string[] domains = new[]
            {
                "cdn.joygamedl.com",
                "fetch.joygame.com",
                "www.joygame.com",
                "joygame.com"
            };

            string content = File.Exists(hostsPath) ? File.ReadAllText(hostsPath) : "";
            var toAdd = new List<string>();
            foreach (string d in domains)
            {
                if (content.IndexOf(d, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    toAdd.Add("127.0.0.1 " + d);
                }
            }

            if (toAdd.Count > 0)
            {
                string prefix = (content.Length > 0 && !content.EndsWith("\n")) ? Environment.NewLine : "";
                File.AppendAllText(hostsPath,
                    prefix + "# WolfTeam Universal Launcher Avital Bypass" + Environment.NewLine +
                    string.Join(Environment.NewLine, toAdd) + Environment.NewLine);
            }
        }

        private async Task AcceptLoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                TcpClient client = null;
                try
                {
                    client = await listener.AcceptTcpClientAsync();
                    TcpClient captured = client;
                    var _ = Task.Run(() => HandleClient(captured));
                }
                catch
                {
                    if (client != null) client.Dispose();
                    if (ct.IsCancellationRequested) break;
                }
            }
        }

        private void HandleClient(TcpClient client)
        {
            using (client)
            {
                try
                {
                    client.ReceiveTimeout = 5000;
                    client.SendTimeout = 5000;
                    using (NetworkStream stream = client.GetStream())
                    {
                        byte[] buf = new byte[8192];
                        int read = stream.Read(buf, 0, buf.Length);
                        if (read <= 0) return;

                        string reqText = Encoding.ASCII.GetString(buf, 0, read);
                        string[] lines = reqText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
                        string[] parts = (lines.Length > 0 ? lines[0] : "").Split(' ');
                        string method = parts.Length > 0 ? parts[0].ToUpperInvariant() : "GET";
                        string urlPath = parts.Length > 1 ? parts[1] : "/";

                        string rangeHeader = null;
                        foreach (string line in lines)
                        {
                            if (line.StartsWith("Range:", StringComparison.OrdinalIgnoreCase))
                            {
                                rangeHeader = line.Substring(6).Trim();
                                break;
                            }
                        }

                        byte[] body = ResolveLocalApexFile(urlPath);
                        string dateStr = DateTime.UtcNow.ToString("R");

                        if (body != null)
                        {
                            int total = body.Length;
                            int start = 0;
                            int end = total - 1;
                            bool isPartial = false;

                            if (!string.IsNullOrEmpty(rangeHeader) && rangeHeader.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase))
                            {
                                string spec = rangeHeader.Substring(6).Trim();
                                int commaIdx = spec.IndexOf(',');
                                if (commaIdx > 0) spec = spec.Substring(0, commaIdx);
                                string[] rangeParts = spec.Split('-');
                                if (rangeParts.Length == 2)
                                {
                                    int parsedStart;
                                    int parsedEnd;
                                    if (int.TryParse(rangeParts[0], out parsedStart))
                                    {
                                        start = Math.Max(0, parsedStart);
                                        if (!string.IsNullOrEmpty(rangeParts[1]) && int.TryParse(rangeParts[1], out parsedEnd))
                                        {
                                            end = Math.Min(total - 1, parsedEnd);
                                        }
                                        if (start <= end && start < total)
                                        {
                                            isPartial = true;
                                        }
                                    }
                                }
                            }

                            int contentLen = isPartial ? (end - start + 1) : total;
                            string statusLine = isPartial ? "HTTP/1.1 206 Partial Content\r\n" : "HTTP/1.1 200 OK\r\n";
                            string extraRange = isPartial ? string.Format("Content-Range: bytes {0}-{1}/{2}\r\n", start, end, total) : "";

                            string header =
                                statusLine +
                                "Date: " + dateStr + "\r\n" +
                                "Server: WolfTeamUniversal/1.0\r\n" +
                                "Accept-Ranges: bytes\r\n" +
                                extraRange +
                                "Cache-Control: no-cache\r\n" +
                                "Content-Type: application/octet-stream\r\n" +
                                "Content-Length: " + contentLen + "\r\n" +
                                "Connection: close\r\n\r\n";

                            byte[] hdrBytes = Encoding.ASCII.GetBytes(header);
                            stream.Write(hdrBytes, 0, hdrBytes.Length);
                            if (method != "HEAD")
                            {
                                stream.Write(body, isPartial ? start : 0, contentLen);
                            }
                            stream.Flush();

                            int hits = Interlocked.Increment(ref hitCount);
                            RaiseStatus(string.Format("Avital HTTP (#{0}): {1} {2} -> {3} ({4} B)",
                                hits, method, Path.GetFileName(urlPath.Split('?')[0]), isPartial ? "206" : "200", contentLen), true);
                        }
                        else
                        {
                            byte[] respBytes = Encoding.ASCII.GetBytes(
                                "HTTP/1.1 404 Not Found\r\nDate: " + dateStr + "\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
                            stream.Write(respBytes, 0, respBytes.Length);
                            stream.Flush();
                        }
                    }
                }
                catch
                {
                }
            }
        }

        private byte[] ResolveLocalApexFile(string urlPath)
        {
            try
            {
                string cleanPath = urlPath.Split('?')[0].TrimStart('/');
                string fileName = Path.GetFileName(cleanPath);
                if (string.IsNullOrEmpty(fileName)) return null;

                string gameDir = gameDirProvider != null ? gameDirProvider() : "";
                if (string.IsNullOrEmpty(gameDir)) return null;

                string[] searchPaths = new[]
                {
                    Path.Combine(gameDir, "avital", fileName),
                    Path.Combine(gameDir, "avital", "AXUP", fileName),
                    Path.Combine(gameDir, fileName)
                };

                foreach (string p in searchPaths)
                {
                    if (File.Exists(p))
                    {
                        return File.ReadAllBytes(p);
                    }
                }
            }
            catch
            {
            }
            return null;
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
