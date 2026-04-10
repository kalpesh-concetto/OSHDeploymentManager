using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using System.Text.Json;
using Microsoft.Web.Administration;

namespace DNNDeployManager
{
    public class WebAppConfig
    {
        public string Name { get; set; } = string.Empty;
        public string SitePath { get; set; } = string.Empty;
        public string ConnectionString { get; set; } = string.Empty;
        public string AppPoolName { get; set; } = string.Empty;
        public bool Enabled { get; set; } = true;
    }

    public partial class MainForm : Form
    {
        private readonly string configFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DNNDeployManager", "webapps.json");
        private List<WebAppConfig> webApps = new List<WebAppConfig>();
        private RichTextBox logBox = null!;
        private DataGridView gridApps = null!;
        private Button btnDeploy = null!, btnAddApp = null!, btnRemoveApp = null!, btnBrowsePackage = null!, btnSaveConfig = null!, btnLoadConfig = null!;
        private TextBox txtPackagePath = null!;
        private ProgressBar progressBar = null!;
        private Label lblStatus = null!;
        private Panel topPanel = null!, gridPanel = null!, logPanel = null!, bottomPanel = null!;

        public MainForm()
        {
            InitializeComponent();
            // Try to load saved configuration; fall back to defaults
            if (!LoadConfigFromFile(configFilePath))
                LoadDefaultApps();
        }

        private void InitializeComponent()
        {
            this.Text = "DNN Multi-Site IIS Deployment Manager";
            this.Size = new Size(1000, 750);
            this.MinimumSize = new Size(800, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9.5f);
            this.BackColor = Color.FromArgb(245, 245, 245);

            // ── Top panel (package picker) ──────────────────────────────────
            topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 80,
                BackColor = Color.White,
                Padding = new Padding(16, 12, 16, 12)
            };
            topPanel.Paint += (s, e) =>
                e.Graphics.DrawLine(new Pen(Color.FromArgb(220, 220, 220)),
                    0, topPanel.Height - 1, topPanel.Width, topPanel.Height - 1);

            var lblPackage = new Label
            {
                Text = "DNN Package (.zip):",
                AutoSize = true,
                Location = new Point(16, 28),
                ForeColor = Color.FromArgb(80, 80, 80)
            };

            txtPackagePath = new TextBox
            {
                Location = new Point(160, 24),
                Width = 580,
                Height = 28,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5f)
            };

            btnBrowsePackage = new Button
            {
                Text = "Browse...",
                Location = new Point(750, 23),
                Width = 90,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(70, 130, 180),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnBrowsePackage.FlatAppearance.BorderSize = 0;
            btnBrowsePackage.Click += BtnBrowsePackage_Click;

            topPanel.Controls.AddRange(new Control[] { lblPackage, txtPackagePath, btnBrowsePackage });

            // ── Grid panel (web apps list) ──────────────────────────────────
            gridPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 280,
                BackColor = Color.White,
                Padding = new Padding(16, 8, 16, 8)
            };

            var lblApps = new Label
            {
                Text = "Web Applications",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 10),
                ForeColor = Color.FromArgb(40, 40, 40)
            };

            gridApps = new DataGridView
            {
                Location = new Point(16, 36),
                Width = 940,
                Height = 190,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                GridColor = Color.FromArgb(230, 230, 230),
                Font = new Font("Segoe UI", 9f)
            };

            gridApps.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "Enabled",
                HeaderText = "Deploy",
                Width = 60,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None
            });
            gridApps.Columns.Add("AppName", "App Name");
            gridApps.Columns.Add("SitePath", "IIS Site Path");
            gridApps.Columns.Add("AppPool", "App Pool");
            gridApps.Columns.Add("ConnStr", "Connection String");

            gridApps.DefaultCellStyle.SelectionBackColor = Color.FromArgb(210, 230, 250);
            gridApps.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 30, 30);
            gridApps.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
            gridApps.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            gridApps.EnableHeadersVisualStyles = false;

            btnAddApp = new Button
            {
                Text = "+ Add App",
                Location = new Point(16, 234),
                Width = 100,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 179, 113),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnAddApp.FlatAppearance.BorderSize = 0;
            btnAddApp.Click += BtnAddApp_Click;

            btnRemoveApp = new Button
            {
                Text = "- Remove",
                Location = new Point(124, 234),
                Width = 100,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(205, 92, 92),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnRemoveApp.FlatAppearance.BorderSize = 0;
            btnRemoveApp.Click += BtnRemoveApp_Click;

            btnSaveConfig = new Button
            {
                Text = "Save Config",
                Location = new Point(232, 234),
                Width = 100,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 179, 113),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnSaveConfig.FlatAppearance.BorderSize = 0;
            btnSaveConfig.Click += BtnSaveConfig_Click;

            btnLoadConfig = new Button
            {
                Text = "Load Config",
                Location = new Point(340, 234),
                Width = 100,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(70, 130, 180),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnLoadConfig.FlatAppearance.BorderSize = 0;
            btnLoadConfig.Click += BtnLoadConfig_Click;
            gridPanel.Controls.AddRange(new Control[] { lblApps, gridApps, btnAddApp, btnRemoveApp, btnSaveConfig, btnLoadConfig });

            // ── Log panel ───────────────────────────────────────────────────
            logPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(16, 8, 16, 8)
            };

            var lblLog = new Label
            {
                Text = "Deployment Log",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 10),
                ForeColor = Color.FromArgb(40, 40, 40)
            };

            logBox = new RichTextBox
            {
                Dock = DockStyle.None,
                Location = new Point(16, 36),
                ReadOnly = true,
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.FromArgb(200, 255, 200),
                Font = new Font("Consolas", 9.5f),
                BorderStyle = BorderStyle.None,
                ScrollBars = RichTextBoxScrollBars.Vertical
            };

            logPanel.Controls.AddRange(new Control[] { lblLog, logBox });
            logPanel.Resize += (s, e) =>
            {
                logBox.Width = logPanel.Width - 32;
                logBox.Height = logPanel.Height - 50;
            };

            // ── Bottom panel (deploy button + progress) ─────────────────────
            bottomPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                BackColor = Color.White,
                Padding = new Padding(16, 10, 16, 10)
            };
            bottomPanel.Paint += (s, e) =>
                e.Graphics.DrawLine(new Pen(Color.FromArgb(220, 220, 220)),
                    0, 0, bottomPanel.Width, 0);

            progressBar = new ProgressBar
            {
                Location = new Point(16, 18),
                Width = 700,
                Height = 24,
                Style = ProgressBarStyle.Blocks,
                Value = 0
            };

            lblStatus = new Label
            {
                Text = "Ready",
                AutoSize = true,
                Location = new Point(730, 22),
                ForeColor = Color.FromArgb(100, 100, 100)
            };

            btnDeploy = new Button
            {
                Text = "▶  Deploy All",
                Location = new Point(860, 14),
                Width = 110,
                Height = 32,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(70, 130, 180),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnDeploy.FlatAppearance.BorderSize = 0;
            btnDeploy.Click += BtnDeploy_Click;

            bottomPanel.Controls.AddRange(new Control[] { progressBar, lblStatus, btnDeploy });

            this.Controls.AddRange(new Control[] { logPanel, gridPanel, topPanel, bottomPanel });
        }

        private void LoadDefaultApps()
        {
            webApps = new List<WebAppConfig>
            {
                new WebAppConfig { Name="WebApp1", SitePath=@"C:\inetpub\webapp1", AppPoolName="WebApp1", ConnectionString="Server=.;Database=DNN1;User Id=dnn1;Password=pass1;" },
                new WebAppConfig { Name="WebApp2", SitePath=@"C:\inetpub\webapp2", AppPoolName="WebApp2", ConnectionString="Server=.;Database=DNN2;User Id=dnn2;Password=pass2;" },
                new WebAppConfig { Name="WebApp3", SitePath=@"C:\inetpub\webapp3", AppPoolName="WebApp3", ConnectionString="Server=.;Database=DNN3;User Id=dnn3;Password=pass3;" },
                new WebAppConfig { Name="WebApp4", SitePath=@"C:\inetpub\webapp4", AppPoolName="WebApp4", ConnectionString="Server=.;Database=DNN4;User Id=dnn4;Password=pass4;" },
                new WebAppConfig { Name="WebApp5", SitePath=@"C:\inetpub\webapp5", AppPoolName="WebApp5", ConnectionString="Server=.;Database=DNN5;User Id=dnn5;Password=pass5;" },
                new WebAppConfig { Name="WebApp6", SitePath=@"C:\inetpub\webapp6", AppPoolName="WebApp6", ConnectionString="Server=.;Database=DNN6;User Id=dnn6;Password=pass6;" }
            };
            RefreshGrid();
        }

        private void RefreshGrid()
        {
            gridApps.Rows.Clear();
            foreach (var app in webApps)
            {
                int idx = gridApps.Rows.Add(app.Enabled, app.Name, app.SitePath, app.AppPoolName, app.ConnectionString);
                gridApps.Rows[idx].Tag = app;
            }
        }

        private void BtnBrowsePackage_Click(object sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog
            {
                Filter = "ZIP Package (*.zip)|*.zip|All Files (*.*)|*.*",
                Title = "Select DNN Package"
            };
            if (dlg.ShowDialog() == DialogResult.OK)
                txtPackagePath.Text = dlg.FileName;
        }

        private void BtnAddApp_Click(object sender, EventArgs e)
        {
            using var dlg = new AppConfigDialog();
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                webApps.Add(dlg.Config);
                RefreshGrid();
            }
        }

        private void BtnRemoveApp_Click(object sender, EventArgs e)
        {
            if (gridApps.SelectedRows.Count == 0) return;
            var row = gridApps.SelectedRows[0];
            if (row.Tag is WebAppConfig cfg)
            {
                webApps.Remove(cfg);
                RefreshGrid();
            }
        }

        private async void BtnDeploy_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtPackagePath.Text) || !File.Exists(txtPackagePath.Text))
            {
                MessageBox.Show("Please select a valid DNN package (.zip).", "Package Required",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Sync grid edits back to model
            SyncGridToModel();

            var targets = webApps.FindAll(a => a.Enabled);
            if (targets.Count == 0)
            {
                MessageBox.Show("No web apps are selected for deployment.", "Nothing to Deploy",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            btnDeploy.Enabled = false;
            logBox.Clear();
            progressBar.Value = 0;
            progressBar.Maximum = targets.Count;

            var packagePath = txtPackagePath.Text;
            var progress = new Progress<(string message, bool isError, int step)>(report =>
            {
                AppendLog(report.message, report.isError);
                if (report.step > 0)
                {
                    progressBar.Value = Math.Min(report.step, progressBar.Maximum);
                    lblStatus.Text = $"Deploying {report.step}/{targets.Count}...";
                }
            });

            await Task.Run(() => RunDeployment(targets, packagePath, progress));

            progressBar.Value = progressBar.Maximum;
            lblStatus.Text = "Done";
            btnDeploy.Enabled = true;
            AppendLog("\n✔ All deployments complete.", false);
        }

        private void SyncGridToModel()
        {
            foreach (DataGridViewRow row in gridApps.Rows)
            {
                if (row.Tag is WebAppConfig cfg)
                {
                    cfg.Enabled = Convert.ToBoolean(row.Cells["Enabled"].Value);
                    cfg.Name = row.Cells["AppName"].Value?.ToString() ?? cfg.Name;
                    cfg.SitePath = row.Cells["SitePath"].Value?.ToString() ?? cfg.SitePath;
                    cfg.AppPoolName = row.Cells["AppPool"].Value?.ToString() ?? cfg.AppPoolName;
                    cfg.ConnectionString = row.Cells["ConnStr"].Value?.ToString() ?? cfg.ConnectionString;
                }
            }
        }

        private void SaveConfigToFile(string path)
        {
            try
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                var options = new JsonSerializerOptions { WriteIndented = true };
                var json = JsonSerializer.Serialize(webApps, options);
                File.WriteAllText(path, json);
                AppendLog($"Saved configuration to {path}", false);
            }
            catch (Exception ex)
            {
                AppendLog($"Error saving config: {ex.Message}", true);
            }
        }

        private bool LoadConfigFromFile(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    AppendLog($"Config file not found: {path}", false);
                    return false;
                }
                var json = File.ReadAllText(path);
                var list = JsonSerializer.Deserialize<List<WebAppConfig>>(json);
                if (list == null)
                {
                    AppendLog($"Failed to parse config: {path}", true);
                    return false;
                }
                webApps = list;
                RefreshGrid();
                AppendLog($"Loaded configuration from {path}", false);
                return true;
            }
            catch (Exception ex)
            {
                AppendLog($"Error loading config: {ex.Message}", true);
                return false;
            }
        }

        private void BtnSaveConfig_Click(object sender, EventArgs e)
        {
            using var sfd = new SaveFileDialog
            {
                Filter = "JSON Files (*.json)|*.json",
                Title = "Save App Configurations",
                FileName = Path.GetFileName(configFilePath),
                InitialDirectory = Path.GetDirectoryName(configFilePath)
            };
            if (sfd.ShowDialog() == DialogResult.OK)
            {
                SaveConfigToFile(sfd.FileName);
            }
        }

        private void BtnLoadConfig_Click(object sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog
            {
                Filter = "JSON Files (*.json)|*.json",
                Title = "Load App Configurations",
                InitialDirectory = Path.GetDirectoryName(configFilePath)
            };
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                if (!LoadConfigFromFile(ofd.FileName))
                    MessageBox.Show("Failed to load configuration file.", "Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RunDeployment(List<WebAppConfig> targets, string packagePath,
            IProgress<(string, bool, int)> progress)
        {
            int step = 0;
            foreach (var app in targets)
            {
                step++;
                progress.Report(($"\n[{DateTime.Now:HH:mm:ss}] ── Deploying {app.Name} ──", false, step));

                try
                {
                    // 1. Stop App Pool
                    progress.Report(($"  → Stopping app pool '{app.AppPoolName}'...", false, 0));
                    RunIISCommand($"stop apppool /apppool.name:\"{app.AppPoolName}\"");

                    // 2. Backup existing site
                    string backupPath = Path.Combine(
                        Path.GetDirectoryName(app.SitePath) ?? "C:\\Backup",
                        $"{app.Name}_backup_{DateTime.Now:yyyyMMdd_HHmmss}");
                    if (Directory.Exists(app.SitePath))
                    {
                        progress.Report(($"  → Backing up to {backupPath}...", false, 0));
                        CopyDirectory(app.SitePath, backupPath);
                    }

                    // 3. Extract package
                    progress.Report(($"  → Extracting package to {app.SitePath}...", false, 0));
                    if (!Directory.Exists(app.SitePath))
                        Directory.CreateDirectory(app.SitePath);
                    ZipFile.ExtractToDirectory(packagePath, app.SitePath, overwriteFiles: true);

                    // 4. Update web.config connection string
                    progress.Report(($"  → Updating web.config...", false, 0));
                    UpdateWebConfig(app);

                    // 5. Set IIS permissions
                    progress.Report(($"  → Setting folder permissions...", false, 0));
                    RunProcess("icacls",
                        $"\"{app.SitePath}\" /grant \"IIS AppPool\\{app.AppPoolName}\":(OI)(CI)M /T /Q");

                    // 6. Start App Pool
                    progress.Report(($"  → Starting app pool '{app.AppPoolName}'...", false, 0));
                    RunIISCommand($"start apppool /apppool.name:\"{app.AppPoolName}\"");

                    progress.Report(($"  ✔ {app.Name} deployed successfully.", false, 0));
                }
                catch (Exception ex)
                {
                    progress.Report(($"  ✘ ERROR deploying {app.Name}: {ex.Message}", true, 0));
                }
            }
        }

        private void UpdateWebConfig(WebAppConfig app)
        {
            string configPath = Path.Combine(app.SitePath, "web.config");
            if (!File.Exists(configPath))
                throw new FileNotFoundException($"web.config not found at {configPath}");

            var doc = new XmlDocument();
            doc.Load(configPath);

            var ns = new XmlNamespaceManager(doc.NameTable);
            var connNodes = doc.SelectNodes("//connectionStrings/add[@name='SiteSqlServer']");
            if (connNodes != null)
            {
                foreach (XmlNode node in connNodes)
                {
                    if (node.Attributes?["connectionString"] != null)
                        node.Attributes["connectionString"].Value = app.ConnectionString;
                }
            }

            doc.Save(configPath);
        }

        private void RunIISCommand(string args)
        {
            RunProcess("C:\\Windows\\System32\\inetsrv\\appcmd.exe", args);
        }

        private void RunProcess(string exe, string args)
        {
            var psi = new ProcessStartInfo(exe, args)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            proc?.WaitForExit(30000);
        }

        private void CopyDirectory(string source, string dest)
        {
            Directory.CreateDirectory(dest);
            foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                string relative = file.Substring(source.Length + 1);
                string destFile = Path.Combine(dest, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(destFile)!);
                File.Copy(file, destFile, overwrite: true);
            }
        }

        private void AppendLog(string text, bool isError)
        {
            if (logBox.InvokeRequired)
            {
                logBox.Invoke(new Action(() => AppendLog(text, isError)));
                return;
            }
            logBox.SelectionStart = logBox.TextLength;
            logBox.SelectionLength = 0;
            logBox.SelectionColor = isError ? Color.FromArgb(255, 100, 100) : Color.FromArgb(180, 255, 180);
            logBox.AppendText(text + "\n");
            logBox.ScrollToCaret();
        }
    }

    // ── Add App Dialog ─────────────────────────────────────────────────────
    public class AppConfigDialog : Form
    {
        public WebAppConfig Config { get; private set; } = new WebAppConfig();
        private TextBox txtName, txtPath, txtPool, txtConn;

        public AppConfigDialog()
        {
            this.Text = "Add Web Application";
            this.Size = new Size(520, 300);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.Font = new Font("Segoe UI", 9.5f);
            this.BackColor = Color.White;

            int y = 20;
            txtName = AddField("App Name:", ref y);
            txtPath = AddField("IIS Site Path:", ref y);
            txtPool = AddField("App Pool Name:", ref y);
            txtConn = AddField("Connection String:", ref y);

            var btnOk = new Button { Text = "Add", DialogResult = DialogResult.OK, Location = new Point(310, y + 10), Width = 80, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(70, 130, 180), ForeColor = Color.White };
            btnOk.FlatAppearance.BorderSize = 0;
            var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(400, y + 10), Width = 80, Height = 28, FlatStyle = FlatStyle.Flat };
            btnOk.Click += (s, e) =>
            {
                Config = new WebAppConfig
                {
                    Name = txtName.Text,
                    SitePath = txtPath.Text,
                    AppPoolName = txtPool.Text,
                    ConnectionString = txtConn.Text,
                    Enabled = true
                };
            };
            this.Controls.AddRange(new Control[] { btnOk, btnCancel });
            this.AcceptButton = btnOk;
            this.CancelButton = btnCancel;
        }

        private TextBox AddField(string label, ref int y)
        {
            var lbl = new Label { Text = label, Location = new Point(16, y + 4), AutoSize = true, ForeColor = Color.FromArgb(80, 80, 80) };
            var txt = new TextBox { Location = new Point(160, y), Width = 320, BorderStyle = BorderStyle.FixedSingle };
            this.Controls.AddRange(new Control[] { lbl, txt });
            y += 40;
            return txt;
        }
    }

    // ── Program entry point ────────────────────────────────────────────────
    static class Program
    {
        [STAThread]
        static void Main()
        {
            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
            System.Windows.Forms.Application.Run(new MainForm());
        }
    }
}
