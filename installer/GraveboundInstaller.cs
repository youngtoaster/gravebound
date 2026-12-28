using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Gravebound Installer")]
[assembly: AssemblyDescription("One-click installer for the Gravebound tModLoader mod by FatGoats")]
[assembly: AssemblyCompany("FatGoats")]
[assembly: AssemblyProduct("Gravebound")]
[assembly: AssemblyVersion("3.3.0.0")]

namespace GraveboundInstaller
{
    static class Program
    {
        public const string ModFileName = "Gravebound.tmod";
        public const string ModInternalName = "Gravebound";
        public const string ModVersion = "3.3.0";

        [STAThread]
        static int Main(string[] args)
        {
            bool silent = false;
            string customPath = null;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].Trim().ToLowerInvariant();
                if (a == "--silent" || a == "-s" || a == "/s")
                {
                    silent = true;
                }
                else if ((a == "--path" || a == "-p") && i + 1 < args.Length)
                {
                    customPath = args[++i];
                }
            }

            if (silent)
            {
                try
                {
                    string target = !string.IsNullOrEmpty(customPath) ? customPath : InstallerCore.DetectModsFolder();
                    InstallerCore.InstallMod(target, true, null);
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex.Message);
                    return 1;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new InstallerForm(customPath));
            return 0;
        }
    }

    static class InstallerCore
    {
        public static string DetectModsFolder()
        {
            var candidates = new List<string>();

            try
            {
                string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (!string.IsNullOrEmpty(docs))
                {
                    candidates.Add(Path.Combine(docs, "My Games", "Terraria", "tModLoader", "Mods"));
                }
            }
            catch { }

            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(profile))
            {
                candidates.Add(Path.Combine(profile, "OneDrive", "Documents", "My Games", "Terraria", "tModLoader", "Mods"));
                candidates.Add(Path.Combine(profile, "Documents", "My Games", "Terraria", "tModLoader", "Mods"));
            }

            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("Personal");
                        if (val != null)
                        {
                            string expanded = Environment.ExpandEnvironmentVariables(val.ToString());
                            candidates.Add(Path.Combine(expanded, "My Games", "Terraria", "tModLoader", "Mods"));
                        }
                    }
                }
            }
            catch { }

            foreach (string c in candidates)
            {
                if (Directory.Exists(c))
                    return c;
            }

            foreach (string c in candidates)
            {
                string parent = Path.GetDirectoryName(c);
                if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
                    return c;
            }

            return candidates.Count > 0
                ? candidates[0]
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games", "Terraria", "tModLoader", "Mods");
        }

        public static void InstallMod(string modsFolder, bool autoEnable, Action<int, string> progress)
        {
            if (string.IsNullOrWhiteSpace(modsFolder))
                throw new InvalidOperationException("Please select a valid tModLoader Mods folder.");

            Report(progress, 15, "Preparing target Mods directory...");
            Directory.CreateDirectory(modsFolder);

            string destFile = Path.Combine(modsFolder, Program.ModFileName);
            Report(progress, 35, "Extracting bundled Gravebound.tmod...");

            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream stream = asm.GetManifestResourceStream(Program.ModFileName))
            {
                if (stream == null)
                    throw new InvalidOperationException("Embedded resource 'Gravebound.tmod' was not found inside the installer.");

                string tempFile = destFile + ".tmp";
                using (FileStream fs = new FileStream(tempFile, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.CopyTo(fs);
                }

                if (File.Exists(destFile))
                {
                    try
                    {
                        File.Replace(tempFile, destFile, null);
                    }
                    catch
                    {
                        File.Copy(tempFile, destFile, true);
                        File.Delete(tempFile);
                    }
                }
                else
                {
                    File.Move(tempFile, destFile);
                }
            }

            if (autoEnable)
            {
                Report(progress, 75, "Enabling Gravebound in enabled.json...");
                EnableModInJson(Path.Combine(modsFolder, "enabled.json"));
            }

            Report(progress, 100, "Installed Gravebound v" + Program.ModVersion + " successfully!");
        }

        private static void EnableModInJson(string enabledJsonPath)
        {
            var serializer = new JavaScriptSerializer();
            var mods = new List<string>();

            if (File.Exists(enabledJsonPath))
            {
                string raw = File.ReadAllText(enabledJsonPath, Encoding.UTF8);
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    try
                    {
                        var parsed = serializer.Deserialize<List<string>>(raw);
                        if (parsed != null)
                        {
                            foreach (string m in parsed)
                            {
                                if (!string.IsNullOrWhiteSpace(m) && !mods.Contains(m))
                                    mods.Add(m);
                            }
                        }
                    }
                    catch
                    {
                        // Preserve a backup if the existing file is malformed before rewriting.
                        File.Copy(enabledJsonPath, enabledJsonPath + ".bak", true);
                    }
                }
            }

            if (!mods.Contains(Program.ModInternalName))
            {
                mods.Add(Program.ModInternalName);
            }

            var sb = new StringBuilder();
            sb.AppendLine("[");
            for (int i = 0; i < mods.Count; i++)
            {
                string comma = (i < mods.Count - 1) ? "," : "";
                sb.AppendLine("  \"" + EscapeJson(mods[i]) + "\"" + comma);
            }
            sb.AppendLine("]");

            File.WriteAllText(enabledJsonPath, sb.ToString(), new UTF8Encoding(false));
        }

        private static string EscapeJson(string s)
        {
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        public static bool CanLaunchTModLoader()
        {
            // Check Steam URI availability or direct install
            return true;
        }

        public static void LaunchTModLoader()
        {
            try
            {
                Process.Start(new ProcessStartInfo("steam://rungameid/1281930") { UseShellExecute = true });
            }
            catch
            {
                string fallback = @"C:\Program Files (x86)\Steam\steamapps\common\tModLoader\start-tModLoader.bat";
                if (File.Exists(fallback))
                {
                    Process.Start(new ProcessStartInfo(fallback) { UseShellExecute = true });
                }
            }
        }

        private static void Report(Action<int, string> progress, int pct, string msg)
        {
            if (progress != null) progress(pct, msg);
        }
    }

    sealed class InstallerForm : Form
    {
        private readonly Color BgObsidian = Color.FromArgb(16, 20, 29);
        private readonly Color PanelSlate = Color.FromArgb(24, 31, 44);
        private readonly Color BorderIron = Color.FromArgb(62, 78, 102);
        private readonly Color GoldAccent = Color.FromArgb(218, 174, 82);
        private readonly Color SpectralCyan = Color.FromArgb(96, 198, 240);
        private readonly Color TextLight = Color.FromArgb(240, 244, 250);
        private readonly Color TextMuted = Color.FromArgb(162, 176, 198);

        private readonly TextBox _pathBox;
        private readonly CheckBox _enableCheck;
        private readonly ProgressBar _progressBar;
        private readonly Label _statusLabel;
        private readonly Button _installBtn;
        private readonly Button _launchBtn;
        private readonly Button _browseBtn;

        public InstallerForm(string overridePath)
        {
            Text = "Gravebound Installer — FatGoats";
            Size = new Size(560, 326);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgObsidian;
            ForeColor = TextLight;
            Font = new Font("Segoe UI", 9.5f);

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            // Left artwork card
            var artBox = new PictureBox
            {
                Location = new Point(20, 20),
                Size = new Size(156, 156),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = PanelSlate,
                BorderStyle = BorderStyle.FixedSingle
            };
            using (Stream imgStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("banner.png"))
            {
                if (imgStream != null)
                {
                    artBox.Image = Image.FromStream(imgStream);
                }
            }
            Controls.Add(artBox);

            // Title & tagline
            var titleLbl = new Label
            {
                Text = "GRAVEBOUND",
                Location = new Point(196, 18),
                Size = new Size(330, 32),
                Font = new Font("Segoe UI", 19f, FontStyle.Bold),
                ForeColor = GoldAccent,
                BackColor = Color.Transparent
            };
            Controls.Add(titleLbl);

            var subLbl = new Label
            {
                Text = "by FatGoats  •  v" + Program.ModVersion + "  •  tModLoader 1.4.4+",
                Location = new Point(198, 52),
                Size = new Size(330, 20),
                Font = new Font("Segoe UI", 9f),
                ForeColor = SpectralCyan,
                BackColor = Color.Transparent
            };
            Controls.Add(subLbl);

            var descLbl = new Label
            {
                Text = "One-click offline installer for the Spirit-Anchor, Revive Ritual, and Ashen Gaol multiplayer death overhaul.",
                Location = new Point(198, 76),
                Size = new Size(326, 40),
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = TextMuted,
                BackColor = Color.Transparent
            };
            Controls.Add(descLbl);

            // Folder label + input + browse
            var folderLbl = new Label
            {
                Text = "tModLoader Mods Folder:",
                Location = new Point(198, 124),
                Size = new Size(200, 18),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = TextLight
            };
            Controls.Add(folderLbl);

            _pathBox = new TextBox
            {
                Location = new Point(198, 145),
                Size = new Size(256, 26),
                BackColor = PanelSlate,
                ForeColor = TextLight,
                BorderStyle = BorderStyle.FixedSingle,
                Text = !string.IsNullOrEmpty(overridePath) ? overridePath : InstallerCore.DetectModsFolder()
            };
            Controls.Add(_pathBox);

            _browseBtn = new Button
            {
                Text = "Browse",
                Location = new Point(460, 144),
                Size = new Size(68, 25),
                FlatStyle = FlatStyle.Flat,
                BackColor = PanelSlate,
                ForeColor = TextLight,
                Cursor = Cursors.Hand
            };
            _browseBtn.FlatAppearance.BorderColor = BorderIron;
            _browseBtn.Click += BrowseBtn_Click;
            Controls.Add(_browseBtn);

            _enableCheck = new CheckBox
            {
                Text = "Auto-enable Gravebound in tModLoader (enabled.json)",
                Location = new Point(20, 192),
                Size = new Size(360, 22),
                Checked = true,
                ForeColor = TextLight,
                BackColor = Color.Transparent
            };
            Controls.Add(_enableCheck);

            // Progress bar
            _progressBar = new ProgressBar
            {
                Location = new Point(20, 220),
                Size = new Size(508, 14),
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Style = ProgressBarStyle.Continuous
            };
            Controls.Add(_progressBar);

            // Status text
            _statusLabel = new Label
            {
                Text = "Ready to install Gravebound.tmod.",
                Location = new Point(20, 240),
                Size = new Size(280, 24),
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = TextMuted,
                TextAlign = ContentAlignment.MiddleLeft
            };
            Controls.Add(_statusLabel);

            // Action buttons
            _launchBtn = new Button
            {
                Text = "Launch tModLoader",
                Location = new Point(256, 244),
                Size = new Size(132, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = PanelSlate,
                ForeColor = SpectralCyan,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                Visible = false,
                Cursor = Cursors.Hand
            };
            _launchBtn.FlatAppearance.BorderColor = SpectralCyan;
            _launchBtn.Click += (s, e) => InstallerCore.LaunchTModLoader();
            Controls.Add(_launchBtn);

            _installBtn = new Button
            {
                Text = "Install Gravebound",
                Location = new Point(394, 244),
                Size = new Size(134, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = GoldAccent,
                ForeColor = Color.FromArgb(18, 20, 26),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _installBtn.FlatAppearance.BorderSize = 0;
            _installBtn.Click += InstallBtn_Click;
            Controls.Add(_installBtn);
        }

        private void BrowseBtn_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Select your Terraria tModLoader Mods folder";
                if (Directory.Exists(_pathBox.Text))
                    dlg.SelectedPath = _pathBox.Text;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _pathBox.Text = dlg.SelectedPath;
                }
            }
        }

        private void InstallBtn_Click(object sender, EventArgs e)
        {
            _installBtn.Enabled = false;
            _browseBtn.Enabled = false;

            try
            {
                InstallerCore.InstallMod(_pathBox.Text.Trim(), _enableCheck.Checked, (pct, msg) =>
                {
                    _progressBar.Value = Math.Max(0, Math.Min(100, pct));
                    _statusLabel.Text = msg;
                    _statusLabel.Refresh();
                });

                _statusLabel.ForeColor = Color.FromArgb(115, 224, 165);
                _installBtn.Text = "Reinstall";
                _installBtn.Enabled = true;
                _browseBtn.Enabled = true;
                _launchBtn.Visible = true;
                _statusLabel.Size = new Size(228, 24);
            }
            catch (Exception ex)
            {
                _statusLabel.ForeColor = Color.FromArgb(245, 110, 95);
                _statusLabel.Text = "Install failed — see details.";
                _installBtn.Enabled = true;
                _browseBtn.Enabled = true;
                MessageBox.Show(this, ex.Message, "Gravebound Installer Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(BorderIron, 1))
            {
                e.Graphics.DrawRectangle(pen, 8, 8, ClientSize.Width - 17, ClientSize.Height - 17);
            }
        }
    }
}
