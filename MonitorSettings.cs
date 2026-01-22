using System;
using System.IO;

namespace HLServerMonitor
{
    public class MonitorSettings
    {
        private static MonitorSettings _instance;
        public static MonitorSettings Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new MonitorSettings();
                return _instance;
            }
        }

        public string ConfigFile { get; private set; } = "HLServerMonitor.ini";
        public int CheckInterval { get; set; } = 5;
        public int ProcessCheckTimes { get; set; } = 5;
        public int NetworkCheckTimes { get; set; } = 60;
        public int MaxStartCount { get; set; } = 2;
        public bool UseBossKey { get; set; } = false;
        public int HotKey { get; set; } = 0;
        public bool EnableBoost { get; set; } = false;
        public int BoostLevel { get; set; } = 4;
        public int FormWidth { get; set; } = 1148;
        public int FormHeight { get; set; } = 607;

        public void LoadSettings()
        {
            var ini = new IniFile(ConfigFile);
            
            CheckInterval = ini.ReadInt("HLSM", "CheckInterval", 5);
            ProcessCheckTimes = ini.ReadInt("HLSM", "ProcessCheckTimes", 5);
            NetworkCheckTimes = ini.ReadInt("HLSM", "NetworkCheckTimes", 6);
            MaxStartCount = ini.ReadInt("HLSM", "MaxStartCount", 2);
            UseBossKey = ini.ReadInt("HLSM", "UseBossKey", 0) == 1;
            HotKey = ini.ReadInt("HLSM", "HotKey", 0);
            EnableBoost = ini.ReadInt("HLSM", "EnableBoost", 0) == 1;
            BoostLevel = ini.ReadInt("HLSM", "BoostLevel", 4);
            FormWidth = ini.ReadInt("HLSM", "frmHlServerMonitor.Width", 1148);
            FormHeight = ini.ReadInt("HLSM", "frmHlServerMonitor.Height", 607);
        }

        public void SaveSettings()
        {
            var ini = new IniFile(ConfigFile);
            
            ini.WriteInt("HLSM", "CheckInterval", CheckInterval);
            ini.WriteInt("HLSM", "ProcessCheckTimes", ProcessCheckTimes);
            ini.WriteInt("HLSM", "NetworkCheckTimes", NetworkCheckTimes);
            ini.WriteInt("HLSM", "MaxStartCount", MaxStartCount);
            ini.WriteInt("HLSM", "UseBossKey", UseBossKey ? 1 : 0);
            ini.WriteInt("HLSM", "HotKey", HotKey);
            ini.WriteInt("HLSM", "EnableBoost", EnableBoost ? 1 : 0);
            ini.WriteInt("HLSM", "BoostLevel", BoostLevel);
            ini.WriteInt("HLSM", "frmHlServerMonitor.Width", FormWidth);
            ini.WriteInt("HLSM", "frmHlServerMonitor.Height", FormHeight);
        }
    }
}
