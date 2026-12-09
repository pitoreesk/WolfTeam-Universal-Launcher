using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace WolfTeamUniversalLauncher.Models
{
    public enum ClientEra
    {
        Era2012 = 0,
        Era2013 = 1,
        Era2016 = 2
    }

    public enum LaunchMethod
    {
        DirectWolfTeamBin = 0,
        NyxLauncherDebug = 1,
        NativeLoader2016 = 2
    }

    public sealed class ServerProfile
    {
        public string Name { get; set; }
        public ClientEra Era { get; set; }
        public LaunchMethod Method { get; set; }
        public string GameDirectory { get; set; }
        public string ServerHost { get; set; }
        public int BrokerPort { get; set; }
        public int HttpPatchPort { get; set; }
        public string WebPortalUrl { get; set; }
        public bool EnableAvitalBypass { get; set; }
        public bool Enable2012BrokerRelay { get; set; }
        public string LastUsername { get; set; }

        public ServerProfile()
        {
            Name = "Yerel 2016 TR Sunucusu";
            Era = ClientEra.Era2016;
            Method = LaunchMethod.DirectWolfTeamBin;
            GameDirectory = DetectDefaultGameDir();
            ServerHost = "127.0.0.1";
            BrokerPort = 40706;
            HttpPatchPort = 8080;
            WebPortalUrl = "";
            EnableAvitalBypass = false;
            Enable2012BrokerRelay = false;
            LastUsername = "";
        }

        public static string DetectDefaultGameDir()
        {
            string[] candidates = new[]
            {
                AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'),
                @"C:\Program Files (x86)\Joygame\WolfTeamTS",
                @"C:\Joygame\WolfTeamTS",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "WolfTeamTS")
            };

            foreach (string dir in candidates)
            {
                if (!string.IsNullOrEmpty(dir) &&
                    (File.Exists(Path.Combine(dir, "Wolfteam.bin")) || File.Exists(Path.Combine(dir, "NyxLauncher.exe"))))
                {
                    return dir;
                }
            }
            return @"C:\Program Files (x86)\Joygame\WolfTeamTS";
        }
    }

    public sealed class LauncherConfig
    {
        public int SelectedProfileIndex { get; set; }
        public List<ServerProfile> Profiles { get; set; }

        public LauncherConfig()
        {
            SelectedProfileIndex = 0;
            Profiles = new List<ServerProfile>();
        }

        public static LauncherConfig LoadOrCreate(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    var ser = new JavaScriptSerializer();
                    var cfg = ser.Deserialize<LauncherConfig>(json);
                    if (cfg != null && cfg.Profiles != null && cfg.Profiles.Count > 0)
                    {
                        if (cfg.SelectedProfileIndex < 0 || cfg.SelectedProfileIndex >= cfg.Profiles.Count)
                        {
                            cfg.SelectedProfileIndex = 0;
                        }
                        return cfg;
                    }
                }
            }
            catch
            {
            }

            var defaults = new LauncherConfig();
            string defaultDir = ServerProfile.DetectDefaultGameDir();

            defaults.Profiles.Add(new ServerProfile
            {
                Name = "WolfTeam 2016 TR (Varsayilan)",
                Era = ClientEra.Era2016,
                Method = LaunchMethod.DirectWolfTeamBin,
                GameDirectory = defaultDir,
                ServerHost = "127.0.0.1",
                BrokerPort = 40706,
                HttpPatchPort = 8080,
                WebPortalUrl = "http://127.0.0.1:8095",
                EnableAvitalBypass = false,
                Enable2012BrokerRelay = false
            });

            defaults.Profiles.Add(new ServerProfile
            {
                Name = "WolfTeam 2013 TR",
                Era = ClientEra.Era2013,
                Method = LaunchMethod.DirectWolfTeamBin,
                GameDirectory = defaultDir,
                ServerHost = "127.0.0.1",
                BrokerPort = 40706,
                HttpPatchPort = 8080,
                WebPortalUrl = "",
                EnableAvitalBypass = true,
                Enable2012BrokerRelay = false
            });

            defaults.Profiles.Add(new ServerProfile
            {
                Name = "WolfTeam Eylul 2012 TR",
                Era = ClientEra.Era2012,
                Method = LaunchMethod.DirectWolfTeamBin,
                GameDirectory = defaultDir,
                ServerHost = "127.0.0.1",
                BrokerPort = 40706,
                HttpPatchPort = 8080,
                WebPortalUrl = "",
                EnableAvitalBypass = true,
                Enable2012BrokerRelay = true
            });

            return defaults;
        }

        public void Save(string path)
        {
            var ser = new JavaScriptSerializer();
            string json = FormatJson(ser.Serialize(this));
            File.WriteAllText(path, json);
        }

        private static string FormatJson(string json)
        {
            var sb = new System.Text.StringBuilder();
            int indent = 0;
            bool inQuotes = false;
            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];
                if (ch == '"' && (i == 0 || json[i - 1] != '\\'))
                {
                    inQuotes = !inQuotes;
                    sb.Append(ch);
                    continue;
                }
                if (!inQuotes)
                {
                    if (ch == '{' || ch == '[')
                    {
                        sb.Append(ch);
                        sb.AppendLine();
                        indent++;
                        sb.Append(new string(' ', indent * 2));
                        continue;
                    }
                    if (ch == '}' || ch == ']')
                    {
                        sb.AppendLine();
                        indent = Math.Max(0, indent - 1);
                        sb.Append(new string(' ', indent * 2));
                        sb.Append(ch);
                        continue;
                    }
                    if (ch == ',')
                    {
                        sb.Append(ch);
                        sb.AppendLine();
                        sb.Append(new string(' ', indent * 2));
                        continue;
                    }
                    if (ch == ':')
                    {
                        sb.Append(": ");
                        continue;
                    }
                }
                sb.Append(ch);
            }
            return sb.ToString();
        }
    }
}
