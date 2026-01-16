using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace HLServerMonitor
{
    public partial class EditServerForm : Form
    {
        private TextBox txtServerName;
        private TextBox txtIPAddress;
        private NumericUpDown numPort;
        private TextBox txtExecutableFile;
        private Button btnBrowse;
        private TextBox txtRunParameters;
        private ComboBox cmbPriority;
        private CheckBox cbHideServer;
        private Button btnProcessAffinity;
        private Button btnOK;
        private Button btnCancel;
        private CheckedListBox clbCPUs;

        public ServerInfo Server { get; private set; }
        private long processorAffinity;

        public EditServerForm(ServerInfo existingServer)
        {
            InitializeComponent();

            if (existingServer != null)
            {
                Server = existingServer;
                LoadServerData();
            }
            else
            {
                Server = new ServerInfo();
                processorAffinity = 1; // Default CPU_0
            }
        }

        private void InitializeComponent()
        {
            this.Text = "Edit Server";
            this.Size = new Size(550, 450);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            int y = 20;

            // Server Name
            var lblServerName = new Label { Text = "Server Name:", Location = new Point(20, y), Width = 120 };
            txtServerName = new TextBox { Location = new Point(150, y), Width = 350 };
            this.Controls.Add(lblServerName);
            this.Controls.Add(txtServerName);
            y += 30;

            // IP Address
            var lblIPAddress = new Label { Text = "IP Address:", Location = new Point(20, y), Width = 120 };
            txtIPAddress = new TextBox { Location = new Point(150, y), Width = 150, Text = "127.0.0.1" };
            this.Controls.Add(lblIPAddress);
            this.Controls.Add(txtIPAddress);
            y += 30;

            // Port
            var lblPort = new Label { Text = "Port:", Location = new Point(20, y), Width = 120 };
            numPort = new NumericUpDown { 
                Location = new Point(150, y), 
                Width = 100, 
                Minimum = 1, 
                Maximum = 65535, 
                Value = 27015 
            };
            this.Controls.Add(lblPort);
            this.Controls.Add(numPort);
            y += 30;

            // Executable File
            var lblExeFile = new Label { Text = "Executable File:", Location = new Point(20, y), Width = 120 };
            txtExecutableFile = new TextBox { Location = new Point(150, y), Width = 270 };
            btnBrowse = new Button { Text = "Browse...", Location = new Point(430, y - 2), Width = 70 };
            btnBrowse.Click += BtnBrowse_Click;
            this.Controls.Add(lblExeFile);
            this.Controls.Add(txtExecutableFile);
            this.Controls.Add(btnBrowse);
            y += 30;

            // Run Parameters
            var lblParams = new Label { 
                Text = "Run Parameters (Must use console mode \"-console\"):", 
                Location = new Point(20, y), 
                Width = 480 
            };
            this.Controls.Add(lblParams);
            y += 20;
            txtRunParameters = new TextBox { 
                Location = new Point(20, y), 
                Width = 480, 
                Height = 60, 
                Multiline = true 
            };
            this.Controls.Add(txtRunParameters);
            y += 70;

            // Priority
            var lblPriority = new Label { Text = "Priority:", Location = new Point(20, y), Width = 120 };
            cmbPriority = new ComboBox { 
                Location = new Point(150, y), 
                Width = 120,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbPriority.Items.AddRange(new object[] { "Normal", "High", "Real Time" });
            cmbPriority.SelectedIndex = 1; // Default to High
            this.Controls.Add(lblPriority);
            this.Controls.Add(cmbPriority);
            y += 30;

            // Hide Server
            cbHideServer = new CheckBox { 
                Text = "Hide The Server", 
                Location = new Point(150, y), 
                Width = 200 
            };
            this.Controls.Add(cbHideServer);
            y += 30;

            // Process Affinity Button
            btnProcessAffinity = new Button { 
                Text = "Process Affinity", 
                Location = new Point(150, y), 
                Width = 150 
            };
            btnProcessAffinity.Click += BtnProcessAffinity_Click;
            this.Controls.Add(btnProcessAffinity);
            y += 40;

            // OK and Cancel buttons
            btnOK = new Button { Text = "OK", Location = new Point(300, y), Width = 90 };
            btnOK.Click += BtnOK_Click;
            btnCancel = new Button { 
                Text = "Cancel", 
                Location = new Point(410, y), 
                Width = 90,
                DialogResult = DialogResult.Cancel
            };
            this.Controls.Add(btnOK);
            this.Controls.Add(btnCancel);
            this.AcceptButton = btnOK;
            this.CancelButton = btnCancel;
        }

        private void LoadServerData()
        {
            if (Server == null) return;

            txtServerName.Text = Server.ServerName;
            txtIPAddress.Text = Server.IPAddress;
            numPort.Value = Server.Port;
            txtExecutableFile.Text = Server.ExecutableFile;
            txtRunParameters.Text = Server.RunParameters;
            cmbPriority.SelectedIndex = (int)Server.Priority;
            cbHideServer.Checked = Server.HideServer;
            processorAffinity = Server.ProcessorAffinity;
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Executable file (*.exe)|*.exe|Any file (*.*)|*.*",
                Title = "Select Server Executable"
            };

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                txtExecutableFile.Text = dialog.FileName;

                // Auto-extract port from filename if possible
                string fileName = Path.GetFileNameWithoutExtension(dialog.FileName);
                if (string.IsNullOrEmpty(txtServerName.Text))
                {
                    txtServerName.Text = fileName;
                }
            }
        }

        private void BtnProcessAffinity_Click(object sender, EventArgs e)
        {
            var affinityForm = new Form
            {
                Text = "Process Affinity",
                Size = new Size(400, 350),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var gb = new GroupBox
            {
                Text = "Process Affinity",
                Location = new Point(10, 10),
                Size = new Size(360, 250)
            };

            clbCPUs = new CheckedListBox
            {
                Location = new Point(10, 20),
                Size = new Size(340, 220),
                CheckOnClick = true,
                MultiColumn = true,
                ColumnWidth = 80
            };

            int cpuCount = Environment.ProcessorCount;
            for (int i = 0; i < cpuCount && i < 32; i++)
            {
                clbCPUs.Items.Add($"CPU_{i}");
                if ((processorAffinity & (1L << i)) != 0)
                {
                    clbCPUs.SetItemChecked(i, true);
                }
            }

            gb.Controls.Add(clbCPUs);
            affinityForm.Controls.Add(gb);

            var btnAffinityOK = new Button
            {
                Text = "OK",
                Location = new Point(200, 270),
                Width = 80,
                DialogResult = DialogResult.OK
            };
            btnAffinityOK.Click += (s, ev) =>
            {
                long newAffinity = 0;
                for (int i = 0; i < clbCPUs.Items.Count; i++)
                {
                    if (clbCPUs.GetItemChecked(i))
                    {
                        newAffinity |= (1L << i);
                    }
                }

                if (newAffinity == 0)
                {
                    MessageBox.Show("Must select at least one CPU!", "Error", 
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    affinityForm.DialogResult = DialogResult.None;
                }
                else
                {
                    processorAffinity = newAffinity;
                }
            };

            var btnAffinityCancel = new Button
            {
                Text = "Cancel",
                Location = new Point(290, 270),
                Width = 80,
                DialogResult = DialogResult.Cancel
            };

            affinityForm.Controls.Add(btnAffinityOK);
            affinityForm.Controls.Add(btnAffinityCancel);
            affinityForm.AcceptButton = btnAffinityOK;
            affinityForm.CancelButton = btnAffinityCancel;

            affinityForm.ShowDialog();
        }

        private void BtnOK_Click(object sender, EventArgs e)
        {
            // Validation
            if (string.IsNullOrWhiteSpace(txtServerName.Text))
            {
                MessageBox.Show("Please enter a server name!", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtExecutableFile.Text))
            {
                MessageBox.Show("Please select a executable file!", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!File.Exists(txtExecutableFile.Text))
            {
                MessageBox.Show("The selected executable file isn't exists!", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!txtRunParameters.Text.Contains("-console"))
            {
                var result = MessageBox.Show(
                    "The run parameters should include \"-console\" for proper monitoring.\nContinue anyway?",
                    "Warning", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                
                if (result != DialogResult.Yes)
                    return;
            }

            // Save data
            if (Server == null)
                Server = new ServerInfo();

            Server.ServerName = txtServerName.Text.Trim();
            Server.IPAddress = txtIPAddress.Text.Trim();
            Server.Port = (int)numPort.Value;
            Server.ExecutableFile = txtExecutableFile.Text.Trim();
            Server.RunParameters = txtRunParameters.Text.Trim();
            Server.Priority = (ServerPriority)cmbPriority.SelectedIndex;
            Server.HideServer = cbHideServer.Checked;
            Server.ProcessorAffinity = processorAffinity;

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
