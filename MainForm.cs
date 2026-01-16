using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.IO;

namespace HLServerMonitor
{
    public partial class MainForm : Form
    {
        private ListView lvServerList;
        private TabControl tabControl;
        private TabPage tsServerList;
        private TabPage tsLogs;
        private TextBox txtLogs;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel statusLabel;
        private MenuStrip menuStrip;
        private ContextMenuStrip serverContextMenu;
        private System.Windows.Forms.Timer monitorTimer;
        private NotifyIcon trayIcon;

        private List<ServerInfo> servers = new List<ServerInfo>();
        private ServerMonitor serverMonitor;

        public MainForm()
        {
            InitializeComponent();
            LoadSettings();
            LoadServers();
            InitializeMonitor();
        }

        private void InitializeComponent()
        {
            this.Text = "HL Server Monitor v2.4.1";
            this.Size = new Size(MonitorSettings.Instance.FormWidth, MonitorSettings.Instance.FormHeight);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Icon = SystemIcons.Application;

            // Menu Strip
            menuStrip = new MenuStrip();
            var menuFile = new ToolStripMenuItem("&File");
            var menuInstallService = new ToolStripMenuItem("&Install Service", null, MenuInstallService_Click);
            var menuUninstallService = new ToolStripMenuItem("&Uninstall Service", null, MenuUninstallService_Click);
            var menuStartService = new ToolStripMenuItem("&Start Service", null, MenuStartService_Click);
            var menuStopService = new ToolStripMenuItem("S&top Service", null, MenuStopService_Click);
            var menuExit = new ToolStripMenuItem("E&xit", null, MenuExit_Click);
            menuFile.DropDownItems.AddRange(new ToolStripItem[] { 
                menuInstallService, menuUninstallService, menuStartService, menuStopService, 
                new ToolStripSeparator(), menuExit 
            });

            var menuSettings = new ToolStripMenuItem("&Settings");
            var menuOptions = new ToolStripMenuItem("&Options...", null, MenuOptions_Click);
            menuSettings.DropDownItems.Add(menuOptions);

            var menuHelp = new ToolStripMenuItem("&Help");
            var menuAbout = new ToolStripMenuItem("&About...", null, MenuAbout_Click);
            menuHelp.DropDownItems.Add(menuAbout);

            menuStrip.Items.AddRange(new ToolStripItem[] { menuFile, menuSettings, menuHelp });

            // Tab Control
            tabControl = new TabControl();
            tabControl.Dock = DockStyle.Fill;

            // Server List Tab
            tsServerList = new TabPage("Server List");
            lvServerList = new ListView();
            lvServerList.Dock = DockStyle.Fill;
            lvServerList.View = View.Details;
            lvServerList.FullRowSelect = true;
            lvServerList.GridLines = true;
            lvServerList.Columns.Add("Server Name", 194);
            lvServerList.Columns.Add("IP Address", 100);
            lvServerList.Columns.Add("Port", 60);
            lvServerList.Columns.Add("Executable File", 233);
            lvServerList.Columns.Add("Priority", 80);
            lvServerList.Columns.Add("Process Status", 120);
            lvServerList.Columns.Add("Network Status", 120);
            lvServerList.Columns.Add("Map", 100);
            lvServerList.Columns.Add("Players", 80);
            lvServerList.Columns.Add("Restarts", 80);
            tsServerList.Controls.Add(lvServerList);

            // Context Menu for Server List
            serverContextMenu = new ContextMenuStrip();
            serverContextMenu.Items.Add("&Pause Monitor", null, MenuPauseServer_Click);
            serverContextMenu.Items.Add("Un&pause Monitor", null, MenuUnPauseServer_Click);
            serverContextMenu.Items.Add(new ToolStripSeparator());
            serverContextMenu.Items.Add("&Task schedule...", null, MenuTaskSchedule_Click);
            serverContextMenu.Items.Add("&Zero Restarts", null, MenuZeroRestarts_Click);
            serverContextMenu.Items.Add(new ToolStripSeparator());
            serverContextMenu.Items.Add("&Edit Server...", null, MenuEditServer_Click);
            serverContextMenu.Items.Add("&New Server...", null, MenuNewServer_Click);
            serverContextMenu.Items.Add("&Delete Server(s)...", null, MenuDeleteServer_Click);
            serverContextMenu.Items.Add(new ToolStripSeparator());
            serverContextMenu.Items.Add("&Restart Server(s)...", null, MenuRestartServer_Click);
            serverContextMenu.Items.Add("&Close Server(s)...", null, MenuCloseServer_Click);
            lvServerList.ContextMenuStrip = serverContextMenu;

            // Logs Tab
            tsLogs = new TabPage("Logs");
            txtLogs = new TextBox();
            txtLogs.Dock = DockStyle.Fill;
            txtLogs.Multiline = true;
            txtLogs.ScrollBars = ScrollBars.Vertical;
            txtLogs.ReadOnly = true;
            tsLogs.Controls.Add(txtLogs);

            tabControl.TabPages.Add(tsServerList);
            tabControl.TabPages.Add(tsLogs);

            // Status Strip
            statusStrip = new StatusStrip();
            statusLabel = new ToolStripStatusLabel("Network Status Self Test: Normal");
            statusStrip.Items.Add(statusLabel);

            // Tray Icon
            trayIcon = new NotifyIcon();
            trayIcon.Icon = SystemIcons.Application;
            trayIcon.Text = "HL Server Monitor";
            trayIcon.Visible = true;
            trayIcon.DoubleClick += TrayIcon_DoubleClick;

            // Monitor Timer
            monitorTimer = new System.Windows.Forms.Timer();
            monitorTimer.Interval = MonitorSettings.Instance.CheckInterval * 1000;
            monitorTimer.Tick += MonitorTimer_Tick;
            monitorTimer.Start();

            // Add controls to form
            this.Controls.Add(tabControl);
            this.Controls.Add(statusStrip);
            this.Controls.Add(menuStrip);
            this.MainMenuStrip = menuStrip;

            this.FormClosing += MainForm_FormClosing;
        }

        private void LoadSettings()
        {
            MonitorSettings.Instance.LoadSettings();
        }

        private void LoadServers()
        {
            string serverDir = "Servers";
            if (!Directory.Exists(serverDir))
            {
                Directory.CreateDirectory(serverDir);
                return;
            }

            foreach (string file in Directory.GetFiles(serverDir, "*.ini"))
            {
                var server = LoadServerFromIni(file);
                if (server != null)
                {
                    servers.Add(server);
                }
            }

            RefreshServerList();
        }

        private ServerInfo LoadServerFromIni(string filePath)
        {
            var ini = new IniFile(filePath);
            var server = new ServerInfo
            {
                ServerName = ini.Read("Server", "Name", ""),
                IPAddress = ini.Read("Server", "IPAddress", "127.0.0.1"),
                Port = ini.ReadInt("Server", "Port", 27015),
                ExecutableFile = ini.Read("Server", "ExecutableFile", ""),
                RunParameters = ini.Read("Server", "RunParameters", ""),
                Priority = (ServerPriority)ini.ReadInt("Server", "Priority", 1),
                HideServer = ini.ReadInt("Server", "HideServer", 0) == 1,
                ProcessorAffinity = ini.ReadInt("Server", "ProcessorAffinity", 1),
                IsPaused = ini.ReadInt("Server", "IsPaused", 1) == 1
            };

            return server;
        }

        private void SaveServerToIni(ServerInfo server)
        {
            string serverDir = "Servers";
            if (!Directory.Exists(serverDir))
                Directory.CreateDirectory(serverDir);

            string fileName = Path.Combine(serverDir, $"{server.ServerName.Replace(" ", "_")}.ini");
            var ini = new IniFile(fileName);

            ini.Write("Server", "Name", server.ServerName);
            ini.Write("Server", "IPAddress", server.IPAddress);
            ini.WriteInt("Server", "Port", server.Port);
            ini.Write("Server", "ExecutableFile", server.ExecutableFile);
            ini.Write("Server", "RunParameters", server.RunParameters);
            ini.WriteInt("Server", "Priority", (int)server.Priority);
            ini.WriteInt("Server", "HideServer", server.HideServer ? 1 : 0);
            ini.WriteInt("Server", "ProcessorAffinity", (int)server.ProcessorAffinity);
            ini.WriteInt("Server", "IsPaused", server.IsPaused ? 1 : 0);
        }

        private void InitializeMonitor()
        {
            serverMonitor = new ServerMonitor(servers, AddLog);
        }

        private void RefreshServerList()
        {
            lvServerList.Items.Clear();
            foreach (var server in servers)
            {
                var item = new ListViewItem(server.ServerName);
                item.SubItems.Add(server.IPAddress);
                item.SubItems.Add(server.Port.ToString());
                item.SubItems.Add(server.ExecutableFile);
                item.SubItems.Add(server.Priority.ToString());
                item.SubItems.Add(server.GetProcessStatusText());
                item.SubItems.Add(server.GetNetworkStatusText());
                item.SubItems.Add(server.Map);
                item.SubItems.Add(server.GetPlayersText());
                item.SubItems.Add(server.Restarts.ToString());
                item.Tag = server;
                lvServerList.Items.Add(item);
            }
        }

        private void UpdateServerListItem(ServerInfo server)
        {
            foreach (ListViewItem item in lvServerList.Items)
            {
                if (item.Tag == server)
                {
                    item.SubItems[5].Text = server.GetProcessStatusText();
                    item.SubItems[6].Text = server.GetNetworkStatusText();
                    item.SubItems[7].Text = server.Map;
                    item.SubItems[8].Text = server.GetPlayersText();
                    item.SubItems[9].Text = server.Restarts.ToString();
                    break;
                }
            }
        }

        private void MonitorTimer_Tick(object sender, EventArgs e)
        {
            if (serverMonitor != null)
                serverMonitor.CheckServers();
            foreach (var server in servers)
            {
                UpdateServerListItem(server);
            }
        }

        private void AddLog(string message)
        {
            if (txtLogs.InvokeRequired)
            {
                txtLogs.Invoke(new Action<string>(AddLog), message);
                return;
            }

            string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            txtLogs.AppendText($"[{timestamp}] {message}\r\n");
        }

        // Menu Event Handlers
        private void MenuNewServer_Click(object sender, EventArgs e)
        {
            var form = new EditServerForm(null);
            if (form.ShowDialog() == DialogResult.OK && form.Server != null)
            {
                servers.Add(form.Server);
                SaveServerToIni(form.Server);
                RefreshServerList();
                AddLog($"Added new server: {form.Server.ServerName}");
            }
        }

        private void MenuEditServer_Click(object sender, EventArgs e)
        {
            if (lvServerList.SelectedItems.Count == 0)
                return;

            var server = (ServerInfo)lvServerList.SelectedItems[0].Tag;
            var form = new EditServerForm(server);
            if (form.ShowDialog() == DialogResult.OK)
            {
                SaveServerToIni(server);
                RefreshServerList();
                AddLog($"Edited server: {server.ServerName}");
            }
        }

        private void MenuDeleteServer_Click(object sender, EventArgs e)
        {
            if (lvServerList.SelectedItems.Count == 0)
                return;

            var server = (ServerInfo)lvServerList.SelectedItems[0].Tag;
            var result = MessageBox.Show($"Are you sure to Delete \"{server.ServerName}\"?", 
                "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            
            if (result == DialogResult.Yes)
            {
                servers.Remove(server);
                string fileName = Path.Combine("Servers", $"{server.ServerName.Replace(" ", "_")}.ini");
                if (File.Exists(fileName))
                    File.Delete(fileName);
                RefreshServerList();
                AddLog($"Deleted server: {server.ServerName}");
            }
        }

        private void MenuPauseServer_Click(object sender, EventArgs e)
        {
            foreach (ListViewItem item in lvServerList.SelectedItems)
            {
                var server = (ServerInfo)item.Tag;
                server.IsPaused = true;
                server.ProcessStatus = ProcessStatus.PausedMonitor;
                server.NetworkStatus = NetworkStatus.PausedMonitor;
                SaveServerToIni(server);
                AddLog($"Paused monitoring: {server.ServerName}");
            }
            RefreshServerList();
        }

        private void MenuUnPauseServer_Click(object sender, EventArgs e)
        {
            foreach (ListViewItem item in lvServerList.SelectedItems)
            {
                var server = (ServerInfo)item.Tag;
                server.IsPaused = false;
                SaveServerToIni(server);
                AddLog($"Unpaused monitoring: {server.ServerName}");
            }
            RefreshServerList();
        }

        private void MenuZeroRestarts_Click(object sender, EventArgs e)
        {
            foreach (ListViewItem item in lvServerList.SelectedItems)
            {
                var server = (ServerInfo)item.Tag;
                server.Restarts = 0;
            }
            RefreshServerList();
        }

        private void MenuRestartServer_Click(object sender, EventArgs e)
        {
            foreach (ListViewItem item in lvServerList.SelectedItems)
            {
                var server = (ServerInfo)item.Tag;
                var result = MessageBox.Show($"Are you sure to Restart \"{server.ServerName}\"?",
                    "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    if (serverMonitor != null)
                        serverMonitor.RestartServer(server);
                    AddLog($"Manual restart: {server.ServerName}");
                }
            }
        }

        private void MenuCloseServer_Click(object sender, EventArgs e)
        {
            foreach (ListViewItem item in lvServerList.SelectedItems)
            {
                var server = (ServerInfo)item.Tag;
                var result = MessageBox.Show($"Are you sure to Close \"{server.ServerName}\"?",
                    "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    if (serverMonitor != null)
                        serverMonitor.StopServer(server);
                    AddLog($"Stopped server: {server.ServerName}");
                }
            }
        }

        private void MenuTaskSchedule_Click(object sender, EventArgs e)
        {
            if (lvServerList.SelectedItems.Count == 0)
                return;

            var server = (ServerInfo)lvServerList.SelectedItems[0].Tag;
            MessageBox.Show("Task scheduling feature coming soon!", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void MenuOptions_Click(object sender, EventArgs e)
        {
            var form = new OptionsForm();
            if (form.ShowDialog() == DialogResult.OK)
            {
                MonitorSettings.Instance.SaveSettings();
                monitorTimer.Interval = MonitorSettings.Instance.CheckInterval * 1000;
                AddLog("Settings updated");
            }
        }

        private void MenuAbout_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "\"HL Server Monitor\" is a free software, released by Rulzy Studio.\n\n" +
                "Using this software, when HL servers have fatal error, process lost or no network response, " +
                "it can automatically restart the HL servers to ensure your HL servers can continue to work.\n\n" +
                "This software is free software, does not provide any warranty.\n\n" +
                "Copyright © 2010 Rulzy Studio\n" +
                "Recreated in C# 2026",
                "About HL Server Monitor",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void MenuInstallService_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Service installation is not recommended on Windows 11.\n" +
                "Consider running the application as a startup program instead.",
                "Service Installation", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void MenuUninstallService_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Service not installed.", "Service", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void MenuStartService_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Service not installed.", "Service", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void MenuStopService_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Service not installed.", "Service", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void MenuExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void TrayIcon_DoubleClick(object sender, EventArgs e)
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.BringToFront();
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            MonitorSettings.Instance.FormWidth = this.Width;
            MonitorSettings.Instance.FormHeight = this.Height;
            MonitorSettings.Instance.SaveSettings();

            foreach (var server in servers)
            {
                SaveServerToIni(server);
            }

            trayIcon.Visible = false;
            trayIcon.Dispose();
        }
    }
}
