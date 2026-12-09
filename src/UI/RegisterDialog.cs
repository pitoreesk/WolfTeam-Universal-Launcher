using System;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using WolfTeamUniversalLauncher.Services;

namespace WolfTeamUniversalLauncher.UI
{
    public sealed class RegisterDialog : Form
    {
        private static readonly Regex UsernamePattern = new Regex("^[A-Za-z0-9_]{3,20}$");

        private readonly string patcherBaseUrl;
        private readonly TextBox txtUser;
        private readonly TextBox txtPass;
        private readonly TextBox txtPassConfirm;
        private readonly Button btnSubmit;

        public string RegisteredUsername { get; private set; }
        public string RegisteredPassword { get; private set; }

        public RegisterDialog(string patcherBaseUrl)
        {
            this.patcherBaseUrl = patcherBaseUrl;

            Text = "Yeni Oyun Hesabi Olustur";
            Size = new Size(410, 360);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(18, 21, 31);
            ForeColor = Color.FromArgb(235, 240, 248);
            Font = new Font("Segoe UI", 9.5f);

            var lblHeader = new Label
            {
                Text = "HESAP KAYDI (/register)",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Color.FromArgb(56, 189, 248),
                Location = new Point(24, 18),
                AutoSize = true
            };
            Controls.Add(lblHeader);

            var lblSub = new Label
            {
                Text = "3-20 karakter (harf, rakam, _) ve en az 8 karakter sifre belirleyin.",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(24, 46),
                AutoSize = true
            };
            Controls.Add(lblSub);

            AddLabel("Kullanici Adi:", 24, 80);
            txtUser = AddInput(24, 102, 345, false);

            AddLabel("Sifre:", 24, 140);
            txtPass = AddInput(24, 162, 345, true);

            AddLabel("Sifre (Tekrar):", 24, 200);
            txtPassConfirm = AddInput(24, 222, 345, true);

            btnSubmit = new Button
            {
                Text = "HESABI OLUSTUR",
                Location = new Point(24, 268),
                Size = new Size(345, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(2, 132, 199),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSubmit.FlatAppearance.BorderSize = 0;
            btnSubmit.Click += BtnSubmit_Click;
            Controls.Add(btnSubmit);

            AcceptButton = btnSubmit;
        }

        private void AddLabel(string text, int x, int y)
        {
            Controls.Add(new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                ForeColor = Color.FromArgb(203, 213, 225)
            });
        }

        private TextBox AddInput(int x, int y, int width, bool password)
        {
            var tb = new TextBox
            {
                Location = new Point(x, y),
                Width = width,
                BackColor = Color.FromArgb(30, 36, 52),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                UseSystemPasswordChar = password
            };
            Controls.Add(tb);
            return tb;
        }

        private async void BtnSubmit_Click(object sender, EventArgs e)
        {
            string u = txtUser.Text.Trim();
            string p1 = txtPass.Text;
            string p2 = txtPassConfirm.Text;

            if (!UsernamePattern.IsMatch(u))
            {
                MessageBox.Show("Kullanici adi 3-20 karakter olmali ve sadece harf, rakam veya alt cizgi (_) icermelidir.",
                    "Gecersiz Kullanici Adi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int byteLen = Encoding.UTF8.GetByteCount(p1);
            if (byteLen < 8 || byteLen > 64)
            {
                MessageBox.Show("Sifre en az 8, en fazla 64 karakter olmalidir.",
                    "Gecersiz Sifre", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (p1 != p2)
            {
                MessageBox.Show("Girilen sifreler birbiriyle eslesmiyor.",
                    "Sifre Hatasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnSubmit.Enabled = false;
            btnSubmit.Text = "KAYDEDILIYOR...";

            var res = await ServerProbeAndPatchService.RegisterViaPatcherAsync(patcherBaseUrl, u, p1, p2);

            btnSubmit.Enabled = true;
            btnSubmit.Text = "HESABI OLUSTUR";

            if (res.Item1)
            {
                RegisteredUsername = u;
                RegisteredPassword = p1;
                MessageBox.Show(res.Item2, "Kayit Basarili", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                MessageBox.Show(res.Item2, "Kayit Basarisiz", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
