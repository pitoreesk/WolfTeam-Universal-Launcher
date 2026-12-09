using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace WolfTeamUniversalLauncher.Services
{
    public sealed class ServerStatusReport
    {
        public bool BrokerReachable { get; set; }
        public bool GameReachable { get; set; }
        public bool HealthzOk { get; set; }
        public long BrokerPingMs { get; set; }
        public bool HasTelemetry { get; set; }
        public int OnlinePlayers { get; set; }
        public int ActiveRooms { get; set; }
        public int ActiveBots { get; set; }
        public string PatchSummary { get; set; }
    }

    public static class ServerProbeAndPatchService
    {
        private static readonly Regex CsrfRegex = new Regex("name=\"csrf_token\"\\s+value=\"([^\"]+)\"", RegexOptions.IgnoreCase);

        public static async Task<ServerStatusReport> ProbeAsync(string host, int brokerPort, int httpPatchPort, string webPortalUrl)
        {
            var report = new ServerStatusReport
            {
                BrokerPingMs = -1,
                PatchSummary = "-"
            };

            var sw = Stopwatch.StartNew();
            report.BrokerReachable = await TestTcpAsync(host, brokerPort, 2500);
            sw.Stop();
            if (report.BrokerReachable)
            {
                report.BrokerPingMs = sw.ElapsedMilliseconds;
            }

            report.GameReachable = await TestTcpAsync(host, brokerPort + 1, 2500);

            string patchBase = string.Format("http://{0}:{1}", host, httpPatchPort);
            string healthBody = await HttpGetStringAsync(patchBase + "/healthz", 2500);
            report.HealthzOk = !string.IsNullOrEmpty(healthBody) && healthBody.Trim().Equals("ok", StringComparison.OrdinalIgnoreCase);

            // Check NyxLauncher fetch.dll patch status (AppId 201 = Game client)
            string fetchBody = await HttpGetStringAsync(patchBase + "/fetch.dll?201&0", 2500);
            if (!string.IsNullOrEmpty(fetchBody))
            {
                string firstLine = fetchBody.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0].Trim();
                if (firstLine.StartsWith("~"))
                {
                    string[] parts = firstLine.Substring(1).Split(';');
                    if (parts.Length >= 3)
                    {
                        report.PatchSummary = string.Format("Surum {0} ({1} yama paketi)", parts[2], parts[0]);
                    }
                }
            }

            // Probe 2016 live telemetry (/api/durum on wtsite or /api/canli/ozet on wtpanel)
            var telemetryCandidates = new List<string>();
            if (!string.IsNullOrWhiteSpace(webPortalUrl))
            {
                telemetryCandidates.Add(webPortalUrl.TrimEnd('/') + "/api/durum");
            }
            telemetryCandidates.Add(string.Format("http://{0}:8095/api/durum", host));
            telemetryCandidates.Add(string.Format("http://{0}:8090/api/canli/ozet", host));

            foreach (string url in telemetryCandidates)
            {
                string json = await HttpGetStringAsync(url, 2000);
                if (!string.IsNullOrEmpty(json) && json.Contains("\"online\""))
                {
                    try
                    {
                        var ser = new JavaScriptSerializer();
                        var dict = ser.Deserialize<Dictionary<string, object>>(json);
                        if (dict != null && dict.ContainsKey("online"))
                        {
                            report.HasTelemetry = true;
                            report.OnlinePlayers = Convert.ToInt32(dict["online"]);
                            if (dict.ContainsKey("rooms")) report.ActiveRooms = Convert.ToInt32(dict["rooms"]);
                            if (dict.ContainsKey("bots")) report.ActiveBots = Convert.ToInt32(dict["bots"]);
                            break;
                        }
                    }
                    catch
                    {
                    }
                }
            }

            return report;
        }

        /// <summary>
        /// Performs the two-step CSRF cookie + POST /register flow used by wtserver HTTP registration (2013/2012 stack).
        /// </summary>
        public static async Task<Tuple<bool, string>> RegisterViaPatcherAsync(string baseUrl, string username, string password, string confirmation)
        {
            return await Task.Run(() =>
            {
                try
                {
                    string cleanBase = baseUrl.TrimEnd('/');
                    var cookies = new CookieContainer();

                    var getReq = (HttpWebRequest)WebRequest.Create(cleanBase + "/register");
                    getReq.Method = "GET";
                    getReq.CookieContainer = cookies;
                    getReq.Timeout = 10000;

                    string html;
                    using (var getResp = (HttpWebResponse)getReq.GetResponse())
                    using (var reader = new StreamReader(getResp.GetResponseStream(), Encoding.UTF8))
                    {
                        html = reader.ReadToEnd();
                    }

                    Match m = CsrfRegex.Match(html);
                    if (!m.Success)
                    {
                        return Tuple.Create(false, "Sunucudan kayit formu (/register) alinamadi. 2016 sunucularinda Web Portal uzerinden kayit olunuz.");
                    }
                    string csrf = m.Groups[1].Value;

                    string formBody =
                        "username=" + Uri.EscapeDataString(username) +
                        "&password=" + Uri.EscapeDataString(password) +
                        "&password_confirmation=" + Uri.EscapeDataString(confirmation) +
                        "&account_notice=accepted" +
                        "&csrf_token=" + Uri.EscapeDataString(csrf);
                    byte[] payload = Encoding.UTF8.GetBytes(formBody);

                    var postReq = (HttpWebRequest)WebRequest.Create(cleanBase + "/register");
                    postReq.Method = "POST";
                    postReq.CookieContainer = cookies;
                    postReq.AllowAutoRedirect = false;
                    postReq.ContentType = "application/x-www-form-urlencoded";
                    postReq.ContentLength = payload.Length;
                    postReq.Timeout = 10000;

                    using (Stream reqStream = postReq.GetRequestStream())
                    {
                        reqStream.Write(payload, 0, payload.Length);
                    }

                    HttpStatusCode code;
                    try
                    {
                        using (var postResp = (HttpWebResponse)postReq.GetResponse())
                        {
                            code = postResp.StatusCode;
                        }
                    }
                    catch (WebException wex)
                    {
                        var httpResp = wex.Response as HttpWebResponse;
                        if (httpResp == null)
                        {
                            return Tuple.Create(false, "Sunucuya ulasilamadi: " + wex.Message);
                        }
                        code = httpResp.StatusCode;
                    }

                    int status = (int)code;
                    if (status == 303 || status == 302 || status == 200)
                        return Tuple.Create(true, "Hesabiniz basariyla olusturuldu! Simdi giris yapabilirsiniz.");
                    if (status == 409)
                        return Tuple.Create(false, "Bu kullanici adi zaten alinmis. Baska bir kullanici adi secin.");
                    if (status == 422)
                        return Tuple.Create(false, "Kullanici adi (3-20 harf/rakam/_) veya sifre (8-64 karakter) kurallara uymuyor.");
                    if (status == 429)
                        return Tuple.Create(false, "Cok fazla kayit denemesi yapildi. Lutfen birkac dakika bekleyin.");
                    if (status == 403)
                        return Tuple.Create(false, "CSRF oturumu dogrulanamadi. Tekrar deneyin.");

                    return Tuple.Create(false, "Kayit basarisiz (HTTP " + status + ").");
                }
                catch (Exception ex)
                {
                    return Tuple.Create(false, "Kayit sirasinda hata: " + ex.Message);
                }
            });
        }

        private static async Task<bool> TestTcpAsync(string host, int port, int timeoutMs)
        {
            try
            {
                using (var client = new TcpClient())
                {
                    Task connectTask = client.ConnectAsync(host, port);
                    Task completed = await Task.WhenAny(connectTask, Task.Delay(timeoutMs));
                    return completed == connectTask && client.Connected;
                }
            }
            catch
            {
                return false;
            }
        }

        private static async Task<string> HttpGetStringAsync(string url, int timeoutMs)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var req = (HttpWebRequest)WebRequest.Create(url);
                    req.Method = "GET";
                    req.Timeout = timeoutMs;
                    req.ReadWriteTimeout = timeoutMs;
                    req.UserAgent = "WolfTeamUniversalLauncher/1.0";
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        return reader.ReadToEnd();
                    }
                }
                catch
                {
                    return null;
                }
            });
        }
    }
}
