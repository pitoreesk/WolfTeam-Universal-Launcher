using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using WolfTeamUniversalLauncher.Models;
using WolfTeamUniversalLauncher.Services;

namespace WolfTeamUniversalLauncher.UI
{
    public sealed class MainForm : Form
    {
        private readonly string configPath;
        private readonly LauncherConfig config;
        private readonly AvitalBypassService avitalService;
        private readonly BrokerLoopbackRelayService relayService;
        private bool suppressProfileEvents;

        private ComboBox cmbProfiles;
        private Button btnNewProfile;
        private Button btnDeleteProfile;
        private ComboBox cmbEra;
        private ComboBox cmbMethod;
        private TextBox txtGameDir;
        private Button btnBrowse;
        private TextBox txtHost;
        private TextBox txtBrokerPort;
        private TextBox txtPatchPort;
        private TextBox txtPortalUrl;
        private TextBox txtUser;
        private TextBox txtPass;
        private CheckBox chkAvital;
        private CheckBox chkRelay2012;

        private Label lblTelemetryBadge;
        private Label lblAdminBadge;
        private Button btnElevate;
        private Button btnCheck;
        private Button btnRegister;
        private Button btnLaunch;

        private Label lblServerStatus;
        private Label lblPatchStatus;
        private Label lblAvitalStatus;
        private Label lblRelayStatus;

        public MainForm()
        {
            configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "launcher_profiles.json");
            config = LauncherConfig.LoadOrCreate(configPath);

            avitalService = new AvitalBypassService(() => GetSafeText(txtGameDir));
            avitalService.StatusChanged += (msg, ok) => SetLabel(lblAvitalStatus, msg, ok ? Color.FromArgb(110, 231, 183) : Color.FromArgb(251, 191, 36));

            relayService = new BrokerLoopbackRelayService(() =>
            {
                int port;
                if (!int.TryParse(GetSafeText(txtBrokerPort), out port)) port = 40706;
                return Tuple.Create(GetSafeText(txtHost), port);
            });
            relayService.StatusChanged += (msg, ok) => SetLabel(lblRelayStatus, msg, ok ? Color.FromArgb(110, 231, 183) : Color.FromArgb(252, 165, 165));

            BuildUi();
            PopulateProfilesDropdown();
            LoadSelectedProfileIntoUi();

            Shown += async (s, e) =>
            {
                await ApplyCompatibilityServicesAsync();
                await RefreshServerProbeAsync();
            };
            FormClosing += (s, e) =>
            {
                SaveCurrentProfileFromUi();
                avitalService.Dispose();
                relayService.Dispose();
            };
        }

        private void BuildUi()
        {
            Text = "WolfTeam Universal Launcher (2012 / 2013 / 2016 TR)";
            Size = new Size(640, 650);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(15, 17, 26);
            ForeColor = Color.FromArgb(232, 237, 245);
            Font = new Font("Segoe UI", 9.25f);

            bool isAdmin = IsRunningAsAdministrator();

            var lblTitle = new Label
            {
                Text = "WOLFTEAM UNIVERSAL LAUNCHER",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(56, 189, 248),
                Location = new Point(22, 14),
                AutoSize = true
            };
            Controls.Add(lblTitle);

            var lblSubtitle = new Label
            {
                Text = "Eylul 2012 TR  ·  2013 TR  ·  2016 TR (NyxLauncher & Canli Telemetri)",
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(24, 42),
                AutoSize = true
            };
            Controls.Add(lblSubtitle);

            lblTelemetryBadge = new Label
            {
                Text = "Canli: -",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(125, 211, 252),
                BackColor = Color.FromArgb(22, 30, 48),
                Location = new Point(440, 16),
                Size = new Size(165, 24),
                TextAlign = ContentAlignment.MiddleCenter
            };
            Controls.Add(lblTelemetryBadge);

            lblAdminBadge = new Label
            {
                Text = isAdmin ? "Yetki: Yonetici (Admin)" : "Yetki: Standart Kullanici",
                Font = new Font("Segoe UI", 8f),
                ForeColor = isAdmin ? Color.FromArgb(110, 231, 183) : Color.FromArgb(148, 163, 184),
                Location = new Point(440, 43),
                AutoSize = true
            };
            Controls.Add(lblAdminBadge);

            if (!isAdmin)
            {
                btnElevate = CreateFlatButton("Admin Baslat", 545, 40, 60, 20, Color.FromArgb(36, 44, 66));
                btnElevate.Font = new Font("Segoe UI", 7.5f);
                btnElevate.Click += (s, e) => RestartElevated();
                Controls.Add(btnElevate);
            }

            int y = 76;
            // Profile Bar
            AddFieldLabel("Sunucu Profili:", 24, y + 4);
            cmbProfiles = new ComboBox
            {
                Location = new Point(145, y),
                Width = 315,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(26, 31, 46),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            cmbProfiles.SelectedIndexChanged += CmbProfiles_SelectedIndexChanged;
            Controls.Add(cmbProfiles);

            btnNewProfile = CreateFlatButton("+ Yeni", 468, y - 1, 66, 26, Color.FromArgb(30, 41, 59));
            btnNewProfile.Click += BtnNewProfile_Click;
            Controls.Add(btnNewProfile);

            btnDeleteProfile = CreateFlatButton("Sil", 540, y - 1, 64, 26, Color.FromArgb(58, 30, 40));
            btnDeleteProfile.Click += BtnDeleteProfile_Click;
            Controls.Add(btnDeleteProfile);

            y += 36;
            AddFieldLabel("Istemci Surumu:", 24, y + 4);
            cmbEra = new ComboBox
            {
                Location = new Point(145, y),
                Width = 210,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(26, 31, 46),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            cmbEra.Items.AddRange(new object[]
            {
                "Eylul 2012 TR (Loopback + Avital)",
                "2013 TR (Patcher /register + Bin)",
                "2016 TR (Nyx fetch.dll + Telemetri)"
            });
            cmbEra.SelectedIndexChanged += CmbEra_SelectedIndexChanged;
            Controls.Add(cmbEra);

            AddFieldLabel("Baslatma:", 366, y + 4);
            cmbMethod = new ComboBox
            {
                Location = new Point(435, y),
                Width = 169,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(26, 31, 46),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            cmbMethod.Items.AddRange(new object[]
            {
                "Wolfteam.bin (Dogrudan)",
                "NyxLauncher (_!!DEBUG!!_)",
                "wtloader.exe (2016 Yükleyici)"
            });
            Controls.Add(cmbMethod);

            y += 36;
            AddFieldLabel("Oyun Klasoru:", 24, y + 4);
            txtGameDir = AddTextBox(145, y, 385, "");
            btnBrowse = CreateFlatButton("Gozat...", 536, y - 1, 68, 26, Color.FromArgb(36, 42, 58));
            btnBrowse.Click += BtnBrowse_Click;
            Controls.Add(btnBrowse);

            y += 36;
            AddFieldLabel("Sunucu IP / Host:", 24, y + 4);
            txtHost = AddTextBox(145, y, 175, "127.0.0.1");
            AddFieldLabel("Broker:", 330, y + 4);
            txtBrokerPort = AddTextBox(382, y, 68, "40706");
            AddFieldLabel("HTTP Patch:", 460, y + 4);
            txtPatchPort = AddTextBox(536, y, 68, "8080");

            y += 36;
            AddFieldLabel("Web Portal URL:", 24, y + 4);
            txtPortalUrl = AddTextBox(145, y, 459, "http://127.0.0.1:8095");

            y += 38;
            // Credentials panel
            var pnlCreds = new Panel
            {
                Location = new Point(24, y),
                Size = new Size(580, 90),
                BackColor = Color.FromArgb(21, 25, 38),
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(pnlCreds);

            pnlCreds.Controls.Add(new Label
            {
                Text = "Kullanici Adi:",
                Location = new Point(14, 16),
                AutoSize = true,
                ForeColor = Color.FromArgb(203, 213, 225)
            });
            txtUser = new TextBox
            {
                Location = new Point(120, 13),
                Width = 440,
                BackColor = Color.FromArgb(30, 36, 52),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            pnlCreds.Controls.Add(txtUser);

            pnlCreds.Controls.Add(new Label
            {
                Text = "Sifre:",
                Location = new Point(14, 52),
                AutoSize = true,
                ForeColor = Color.FromArgb(203, 213, 225)
            });
            txtPass = new TextBox
            {
                Location = new Point(120, 49),
                Width = 440,
                BackColor = Color.FromArgb(30, 36, 52),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                UseSystemPasswordChar = true
            };
            pnlCreds.Controls.Add(txtPass);

            y += 102;
            chkAvital = new CheckBox
            {
                Text = "Avital / update.u Yerel HTTP 206 Bypass (127.0.0.1:80 + Hosts)",
                Location = new Point(26, y),
                AutoSize = true,
                ForeColor = Color.FromArgb(147, 197, 253)
            };
            chkAvital.CheckedChanged += async (s, e) => { if (!suppressProfileEvents) await ApplyCompatibilityServicesAsync(); };
            Controls.Add(chkAvital);

            y += 25;
            chkRelay2012 = new CheckBox
            {
                Text = "Eylul 2012 TR Broker Loopback Relay (212.68.41.11:30706 -> Sunucu)",
                Location = new Point(26, y),
                AutoSize = true,
                ForeColor = Color.FromArgb(253, 224, 71)
            };
            chkRelay2012.CheckedChanged += async (s, e) => { if (!suppressProfileEvents) await ApplyCompatibilityServicesAsync(); };
            Controls.Add(chkRelay2012);

            y += 34;
            btnCheck = CreateFlatButton("SUNUCU KONTROL", 24, y, 155, 42, Color.FromArgb(36, 42, 58));
            btnCheck.Font = new Font("Segoe UI", 9.25f, FontStyle.Bold);
            btnCheck.Click += async (s, e) => await RefreshServerProbeAsync();
            Controls.Add(btnCheck);

            btnRegister = CreateFlatButton("KAYIT OL", 188, y, 140, 42, Color.FromArgb(30, 58, 95));
            btnRegister.Font = new Font("Segoe UI", 9.25f, FontStyle.Bold);
            btnRegister.ForeColor = Color.FromArgb(125, 211, 252);
            btnRegister.Click += BtnRegister_Click;
            Controls.Add(btnRegister);

            btnLaunch = CreateFlatButton("OYUNU BASLAT", 337, y, 267, 42, Color.FromArgb(2, 132, 199));
            btnLaunch.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            btnLaunch.FlatAppearance.BorderSize = 0;
            btnLaunch.Click += BtnLaunch_Click;
            Controls.Add(btnLaunch);

            y += 54;
            var pnlStatus = new Panel
            {
                Location = new Point(24, y),
                Size = new Size(580, 102),
                BackColor = Color.FromArgb(19, 23, 35),
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(pnlStatus);

            lblServerStatus = CreateStatusLabel("Sunucu Durumu: Kontrol bekleniyor...", 10, 8);
            lblPatchStatus = CreateStatusLabel("Yama / Surum: -", 10, 31);
            lblAvitalStatus = CreateStatusLabel("Avital HTTP: Kapali", 10, 54);
            lblRelayStatus = CreateStatusLabel("2012 Broker Relay: Kapali", 10, 77);

            pnlStatus.Controls.Add(lblServerStatus);
            pnlStatus.Controls.Add(lblPatchStatus);
            pnlStatus.Controls.Add(lblAvitalStatus);
            pnlStatus.Controls.Add(lblRelayStatus);

            AcceptButton = btnLaunch;
        }

        private void PopulateProfilesDropdown()
        {
            suppressProfileEvents = true;
            cmbProfiles.Items.Clear();
            foreach (var p in config.Profiles)
            {
                cmbProfiles.Items.Add(p.Name);
            }
            if (config.SelectedProfileIndex >= 0 && config.SelectedProfileIndex < cmbProfiles.Items.Count)
            {
                cmbProfiles.SelectedIndex = config.SelectedProfileIndex;
            }
            suppressProfileEvents = false;
        }

        private void LoadSelectedProfileIntoUi()
        {
            suppressProfileEvents = true;
            ServerProfile p = config.Profiles[config.SelectedProfileIndex];
            cmbEra.SelectedIndex = (int)p.Era;
            cmbMethod.SelectedIndex = (int)p.Method;
            txtGameDir.Text = p.GameDirectory ?? "";
            txtHost.Text = p.ServerHost ?? "127.0.0.1";
            txtBrokerPort.Text = p.BrokerPort.ToString();
            txtPatchPort.Text = p.HttpPatchPort.ToString();
            txtPortalUrl.Text = p.WebPortalUrl ?? "";
            txtUser.Text = p.LastUsername ?? "";
            chkAvital.Checked = p.EnableAvitalBypass;
            chkRelay2012.Checked = p.Enable2012BrokerRelay;
            suppressProfileEvents = false;
        }

        private void SaveCurrentProfileFromUi()
        {
            if (config.SelectedProfileIndex < 0 || config.SelectedProfileIndex >= config.Profiles.Count) return;
            ServerProfile p = config.Profiles[config.SelectedProfileIndex];
            p.Era = (ClientEra)Math.Max(0, cmbEra.SelectedIndex);
            p.Method = (LaunchMethod)Math.Max(0, cmbMethod.SelectedIndex);
            p.GameDirectory = txtGameDir.Text.Trim();
            p.ServerHost = txtHost.Text.Trim();

            int bp;
            p.BrokerPort = int.TryParse(txtBrokerPort.Text.Trim(), out bp) ? bp : 40706;
            int hp;
            p.HttpPatchPort = int.TryParse(txtPatchPort.Text.Trim(), out hp) ? hp : 8080;

            p.WebPortalUrl = txtPortalUrl.Text.Trim();
            p.LastUsername = txtUser.Text.Trim();
            p.EnableAvitalBypass = chkAvital.Checked;
            p.Enable2012BrokerRelay = chkRelay2012.Checked;

            try { config.Save(configPath); } catch { }
        }

        private async void CmbProfiles_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (suppressProfileEvents || cmbProfiles.SelectedIndex < 0) return;
            SaveCurrentProfileFromUi();
            config.SelectedProfileIndex = cmbProfiles.SelectedIndex;
            LoadSelectedProfileIntoUi();
            await ApplyCompatibilityServicesAsync();
            await RefreshServerProbeAsync();
        }

        private async void CmbEra_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (suppressProfileEvents) return;
            ClientEra era = (ClientEra)Math.Max(0, cmbEra.SelectedIndex);
            suppressProfileEvents = true;
            if (era == ClientEra.Era2012)
            {
                chkAvital.Checked = true;
                chkRelay2012.Checked = true;
                cmbMethod.SelectedIndex = (int)LaunchMethod.DirectWolfTeamBin;
            }
            else if (era == ClientEra.Era2013)
            {
                chkAvital.Checked = true;
                chkRelay2012.Checked = false;
                cmbMethod.SelectedIndex = (int)LaunchMethod.DirectWolfTeamBin;
            }
            else
            {
                chkAvital.Checked = false;
                chkRelay2012.Checked = false;
            }
            suppressProfileEvents = false;
            await ApplyCompatibilityServicesAsync();
        }

        private void BtnNewProfile_Click(object sender, EventArgs e)
        {
            SaveCurrentProfileFromUi();
            string name = "Yeni Sunucu Profili " + (config.Profiles.Count + 1);
            config.Profiles.Add(new ServerProfile { Name = name });
            config.SelectedProfileIndex = config.Profiles.Count - 1;
            PopulateProfilesDropdown();
            LoadSelectedProfileIntoUi();
            try { config.Save(configPath); } catch { }
        }

        private void BtnDeleteProfile_Click(object sender, EventArgs e)
        {
            if (config.Profiles.Count <= 1)
            {
                MessageBox.Show("En az bir sunucu profili kalmalidir.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            config.Profiles.RemoveAt(config.SelectedProfileIndex);
            config.SelectedProfileIndex = 0;
            PopulateProfilesDropdown();
            LoadSelectedProfileIntoUi();
            try { config.Save(configPath); } catch { }
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Wolfteam.bin veya NyxLauncher.exe'nin bulundugu oyun klasorunu secin";
                if (Directory.Exists(txtGameDir.Text)) dlg.SelectedPath = txtGameDir.Text;
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    txtGameDir.Text = dlg.SelectedPath;
                    SaveCurrentProfileFromUi();
                }
            }
        }

        private async Task ApplyCompatibilityServicesAsync()
        {
            if (chkAvital.Checked) avitalService.Start(true);
            else avitalService.Stop();

            if (chkRelay2012.Checked) await relayService.StartAsync();
            else relayService.Stop();
        }

        private async Task RefreshServerProbeAsync()
        {
            SaveCurrentProfileFromUi();
            string host = txtHost.Text.Trim();
            int brokerPort;
            if (!int.TryParse(txtBrokerPort.Text.Trim(), out brokerPort)) brokerPort = 40706;
            int patchPort;
            if (!int.TryParse(txtPatchPort.Text.Trim(), out patchPort)) patchPort = 8080;

            btnCheck.Enabled = false;
            SetLabel(lblServerStatus, string.Format("Sunucu kontrol ediliyor ({0}:{1})...", host, brokerPort), Color.FromArgb(251, 191, 36));

            ServerStatusReport rep = await ServerProbeAndPatchService.ProbeAsync(host, brokerPort, patchPort, txtPortalUrl.Text.Trim());

            if (rep.BrokerReachable && rep.GameReachable)
            {
                SetLabel(lblServerStatus,
                    string.Format("Sunucu ACIK: Broker ({0}) & Game ({1}) aktif  |  Gecikme: {2} ms",
                        brokerPort, brokerPort + 1, rep.BrokerPingMs),
                    Color.FromArgb(110, 231, 183));
            }
            else if (rep.BrokerReachable)
            {
                SetLabel(lblServerStatus,
                    string.Format("Kismi Erisim: Broker ({0}, {1} ms) ACIK, Game ({2}) kapali.",
                        brokerPort, rep.BrokerPingMs, brokerPort + 1),
                    Color.FromArgb(251, 191, 36));
            }
            else
            {
                SetLabel(lblServerStatus,
                    string.Format("Sunucuya ulasilamadi ({0}:{1}). Firewall veya IP kontrol edin.", host, brokerPort),
                    Color.FromArgb(252, 165, 165));
            }

            string healthTag = rep.HealthzOk ? "HTTP /healthz: OK" : "HTTP /healthz: Yanit yok";
            SetLabel(lblPatchStatus, string.Format("Yama Servisi: {0}  |  fetch.dll: {1}", healthTag, rep.PatchSummary),
                rep.HealthzOk ? Color.FromArgb(147, 197, 253) : Color.FromArgb(148, 163, 184));

            if (rep.HasTelemetry)
            {
                SetLabel(lblTelemetryBadge, string.Format("Aktif: {0} Oyuncu · {1} Oda", rep.OnlinePlayers, rep.ActiveRooms),
                    Color.FromArgb(110, 231, 183));
            }
            else
            {
                SetLabel(lblTelemetryBadge, rep.BrokerReachable ? "Durum: Cevrimici" : "Durum: Cevrimdisi",
                    rep.BrokerReachable ? Color.FromArgb(125, 211, 252) : Color.FromArgb(252, 165, 165));
            }

            btnCheck.Enabled = true;
        }

        private void BtnRegister_Click(object sender, EventArgs e)
        {
            SaveCurrentProfileFromUi();
            ClientEra era = (ClientEra)Math.Max(0, cmbEra.SelectedIndex);
            string portal = txtPortalUrl.Text.Trim();

            // 2016 wtsite servers host web registration on the portal URL
            if (era == ClientEra.Era2016 && !string.IsNullOrEmpty(portal))
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = portal,
                        UseShellExecute = true
                    });
                    return;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Web portali acilamadi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }

            string patchBase = string.Format("http://{0}:{1}", txtHost.Text.Trim(), txtPatchPort.Text.Trim());
            using (var dlg = new RegisterDialog(patchBase))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    txtUser.Text = dlg.RegisteredUsername;
                    txtPass.Text = dlg.RegisteredPassword;
                    SaveCurrentProfileFromUi();
                }
            }
        }

        private async void BtnLaunch_Click(object sender, EventArgs e)
        {
            SaveCurrentProfileFromUi();

            string gameDir = txtGameDir.Text.Trim();
            string host = txtHost.Text.Trim();
            string port = txtBrokerPort.Text.Trim();
            string user = txtUser.Text.Trim();
            string pass = txtPass.Text;
            LaunchMethod method = (LaunchMethod)Math.Max(0, cmbMethod.SelectedIndex);

            if (!Directory.Exists(gameDir))
            {
                MessageBox.Show("Oyun klasoru bulunamadi:\n" + gameDir, "Klasor Hatasi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string targetExe;
            string launchArgs;

            if (method == LaunchMethod.NativeLoader2016)
            {
                targetExe = "wtloader.exe";
                launchArgs = "";
            }
            else if (method == LaunchMethod.NyxLauncherDebug)
            {
                targetExe = "NyxLauncher.exe";
                if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
                {
                    MessageBox.Show("Kullanici adi ve sifre giriniz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                launchArgs = string.Format("_!!DEBUG!!_ {0} {1} {2} {3}", host, port, user, pass);
            }
            else
            {
                targetExe = "Wolfteam.bin";
                if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
                {
                    MessageBox.Show("Kullanici adi ve sifre giriniz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                launchArgs = string.Format("{0} {1}", user, ToHexUtf8(pass));
            }

            string fullPath = Path.Combine(gameDir, targetExe);
            if (!File.Exists(fullPath))
            {
                MessageBox.Show(targetExe + " oyun klasorunde bulunamadi:\n" + fullPath, "Dosya Eksik", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            await ApplyCompatibilityServicesAsync();

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = fullPath,
                    WorkingDirectory = gameDir,
                    Arguments = launchArgs,
                    UseShellExecute = false
                };
                Process.Start(psi);
                SetLabel(lblServerStatus, string.Format("{0} baslatildi ({1}:{2}).", targetExe, host, port), Color.FromArgb(110, 231, 183));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Oyun baslatilamadi:\n" + ex.Message, "Baslatma Hatasi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string ToHexUtf8(string value)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(value);
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        private static bool IsRunningAsAdministrator()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                {
                    return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        private void RestartElevated()
        {
            try
            {
                SaveCurrentProfileFromUi();
                var psi = new ProcessStartInfo
                {
                    FileName = Application.ExecutablePath,
                    WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory,
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
                Close();
            }
            catch
            {
            }
        }

        private void AddFieldLabel(string text, int x, int y)
        {
            Controls.Add(new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                ForeColor = Color.FromArgb(203, 213, 225)
            });
        }

        private TextBox AddTextBox(int x, int y, int width, string text)
        {
            var tb = new TextBox
            {
                Location = new Point(x, y),
                Width = width,
                Text = text,
                BackColor = Color.FromArgb(26, 31, 46),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(tb);
            return tb;
        }

        private static Button CreateFlatButton(string text, int x, int y, int w, int h, Color bg)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            return btn;
        }

        private static Label CreateStatusLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(558, 20),
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 8.75f)
            };
        }

        private string GetSafeText(Control ctrl)
        {
            if (ctrl == null) return "";
            if (InvokeRequired)
            {
                string val = "";
                Invoke((Action)(() => val = ctrl.Text.Trim()));
                return val;
            }
            return ctrl.Text.Trim();
        }

        private void SetLabel(Label lbl, string text, Color color)
        {
            if (lbl == null) return;
            if (InvokeRequired)
            {
                BeginInvoke((Action)(() => SetLabel(lbl, text, color)));
                return;
            }
            lbl.Text = text;
            lbl.ForeColor = color;
        }
    }
}
