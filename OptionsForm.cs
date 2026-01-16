using System;
using System.Drawing;
using System.Windows.Forms;

namespace HLServerMonitor
{
    public partial class OptionsForm : Form
    {
        private NumericUpDown numCheckInterval;
        private NumericUpDown numProcessCheckTimes;
        private NumericUpDown numNetworkCheckTimes;
        private NumericUpDown numMaxStartCount;
        private CheckBox cbUseBossKey;
        private CheckBox cbEnableBoost;
        private NumericUpDown numBoostLevel;
        private Button btnOK;
        private Button btnCancel;

        public OptionsForm()
        {
            InitializeComponent();
            LoadSettings();
        }

        private void InitializeComponent()
        {
            this.Text = "Options";
            this.Size = new Size(450, 400);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            int y = 20;

            // Check Options Group
            var gbCheckOptions = new GroupBox
            {
                Text = "Check Options",
                Location = new Point(20, y),
                Size = new Size(400, 140)
            };

            var lblCheckInterval = new Label { 
                Text = "Check Interval (secs):", 
                Location = new Point(10, 25), 
                Width = 150 
            };
            numCheckInterval = new NumericUpDown
            {
                Location = new Point(170, 23),
                Width = 80,
                Minimum = 1,
                Maximum = 3600,
                Value = 5
            };
            gbCheckOptions.Controls.Add(lblCheckInterval);
            gbCheckOptions.Controls.Add(numCheckInterval);

            var lblProcessCheckTimes = new Label { 
                Text = "Process check times:", 
                Location = new Point(10, 55), 
                Width = 150 
            };
            numProcessCheckTimes = new NumericUpDown
            {
                Location = new Point(170, 53),
                Width = 80,
                Minimum = 1,
                Maximum = 100,
                Value = 5
            };
            gbCheckOptions.Controls.Add(lblProcessCheckTimes);
            gbCheckOptions.Controls.Add(numProcessCheckTimes);

            var lblNetworkCheckTimes = new Label { 
                Text = "Network check times:", 
                Location = new Point(10, 85), 
                Width = 150 
            };
            numNetworkCheckTimes = new NumericUpDown
            {
                Location = new Point(170, 83),
                Width = 80,
                Minimum = 1,
                Maximum = 100,
                Value = 6
            };
            gbCheckOptions.Controls.Add(lblNetworkCheckTimes);
            gbCheckOptions.Controls.Add(numNetworkCheckTimes);

            var lblMaxStartCount = new Label { 
                Text = "Max start count at same time:", 
                Location = new Point(10, 115), 
                Width = 200 
            };
            numMaxStartCount = new NumericUpDown
            {
                Location = new Point(220, 113),
                Width = 80,
                Minimum = 1,
                Maximum = 20,
                Value = 2
            };
            gbCheckOptions.Controls.Add(lblMaxStartCount);
            gbCheckOptions.Controls.Add(numMaxStartCount);

            this.Controls.Add(gbCheckOptions);
            y += 150;

            // Boss Key Group
            var gbBossKey = new GroupBox
            {
                Text = "Boss Key",
                Location = new Point(20, y),
                Size = new Size(400, 60)
            };

            cbUseBossKey = new CheckBox
            {
                Text = "Use boss key (Not implemented)",
                Location = new Point(10, 25),
                Width = 380,
                Enabled = false
            };
            gbBossKey.Controls.Add(cbUseBossKey);

            this.Controls.Add(gbBossKey);
            y += 70;

            // Boost Group
            var gbBoost = new GroupBox
            {
                Text = "HL Server Boost",
                Location = new Point(20, y),
                Size = new Size(400, 80)
            };

            cbEnableBoost = new CheckBox
            {
                Text = "Enable Boost",
                Location = new Point(10, 25),
                Width = 300
            };
            cbEnableBoost.CheckedChanged += CbEnableBoost_CheckedChanged;
            gbBoost.Controls.Add(cbEnableBoost);

            var lblBoostLevel = new Label { 
                Text = "Boost level:", 
                Location = new Point(10, 55), 
                Width = 100 
            };
            numBoostLevel = new NumericUpDown
            {
                Location = new Point(120, 53),
                Width = 80,
                Minimum = 1,
                Maximum = 10,
                Value = 4
            };
            gbBoost.Controls.Add(lblBoostLevel);
            gbBoost.Controls.Add(numBoostLevel);

            var lblBoostDesc = new Label
            {
                Text = "Higher levels = more aggressive optimizations\n(Affects priority, memory, threads)",
                Location = new Point(220, 50),
                Width = 170,
                Height = 35,
                Font = new System.Drawing.Font("Arial", 7.5f)
            };
            gbBoost.Controls.Add(lblBoostDesc);

            this.Controls.Add(gbBoost);
            y += 90;

            // OK and Cancel buttons
            btnOK = new Button { Text = "OK", Location = new Point(230, y), Width = 90 };
            btnOK.Click += BtnOK_Click;
            btnCancel = new Button { 
                Text = "Cancel", 
                Location = new Point(330, y), 
                Width = 90,
                DialogResult = DialogResult.Cancel
            };
            this.Controls.Add(btnOK);
            this.Controls.Add(btnCancel);
            this.AcceptButton = btnOK;
            this.CancelButton = btnCancel;
        }

        private void CbEnableBoost_CheckedChanged(object sender, EventArgs e)
        {
            numBoostLevel.Enabled = cbEnableBoost.Checked;
        }

        private void LoadSettings()
        {
            numCheckInterval.Value = MonitorSettings.Instance.CheckInterval;
            numProcessCheckTimes.Value = MonitorSettings.Instance.ProcessCheckTimes;
            numNetworkCheckTimes.Value = MonitorSettings.Instance.NetworkCheckTimes;
            numMaxStartCount.Value = MonitorSettings.Instance.MaxStartCount;
            cbUseBossKey.Checked = MonitorSettings.Instance.UseBossKey;
            cbEnableBoost.Checked = MonitorSettings.Instance.EnableBoost;
            numBoostLevel.Value = MonitorSettings.Instance.BoostLevel;
            numBoostLevel.Enabled = cbEnableBoost.Checked;
        }

        private void BtnOK_Click(object sender, EventArgs e)
        {
            MonitorSettings.Instance.CheckInterval = (int)numCheckInterval.Value;
            MonitorSettings.Instance.ProcessCheckTimes = (int)numProcessCheckTimes.Value;
            MonitorSettings.Instance.NetworkCheckTimes = (int)numNetworkCheckTimes.Value;
            MonitorSettings.Instance.MaxStartCount = (int)numMaxStartCount.Value;
            MonitorSettings.Instance.UseBossKey = cbUseBossKey.Checked;
            MonitorSettings.Instance.EnableBoost = cbEnableBoost.Checked;
            MonitorSettings.Instance.BoostLevel = (int)numBoostLevel.Value;

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
