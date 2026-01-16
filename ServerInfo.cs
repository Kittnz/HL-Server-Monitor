using System;
using System.Collections.Generic;

namespace HLServerMonitor
{
    public enum ServerPriority
    {
        Normal = 0,
        High = 1,
        RealTime = 2
    }

    public enum ProcessStatus
    {
        Running,
        PausedMonitor,
        Restarting,
        Lost
    }

    public enum NetworkStatus
    {
        Normal,
        PausedMonitor,
        Timeout,
        Lost
    }

    public class TaskSchedule
    {
        public bool Enabled { get; set; }
        public DateTime ExecuteTime { get; set; }
        public int DateType { get; set; } // 0=Daily, 1=Weekly, 2=Monthly, 3=Once
        public int DayOfWeek { get; set; }
        public int DayOfMonth { get; set; }
        public int OperateType { get; set; } // 0=Restart, 1=Start, 2=Stop
        public int IgnorePlayerCount { get; set; }
        public bool IgnoreIfPlayers { get; set; }
    }

    public class ServerInfo
    {
        public string ServerName { get; set; } = "";
        public string IPAddress { get; set; } = "127.0.0.1";
        public int Port { get; set; } = 27015;
        public string ExecutableFile { get; set; } = "";
        public string RunParameters { get; set; } = "";
        public ServerPriority Priority { get; set; } = ServerPriority.High;
        public bool HideServer { get; set; } = false;
        public ProcessStatus ProcessStatus { get; set; } = ProcessStatus.PausedMonitor;
        public NetworkStatus NetworkStatus { get; set; } = NetworkStatus.PausedMonitor;
        public string Map { get; set; } = "";
        public int Players { get; set; } = 0;
        public int MaxPlayers { get; set; } = 0;
        public int Restarts { get; set; } = 0;
        public int ProcessCheckFailures { get; set; } = 0;
        public int NetworkCheckFailures { get; set; } = 0;
        public bool IsPaused { get; set; } = true;
        public int ProcessId { get; set; } = 0;
        public DateTime LastRestartTime { get; set; } = DateTime.MinValue;
        public List<TaskSchedule> TaskSchedules { get; set; } = new List<TaskSchedule>();
        public long ProcessorAffinity { get; set; } = 1; // Default to CPU_0

        public string GetProcessStatusText()
        {
            return ProcessStatus switch
            {
                HLServerMonitor.ProcessStatus.Running => "Normal",
                HLServerMonitor.ProcessStatus.PausedMonitor => "Paused Monitor",
                HLServerMonitor.ProcessStatus.Restarting => "Restarting",
                HLServerMonitor.ProcessStatus.Lost => $"Lost ({ProcessCheckFailures}/{MonitorSettings.Instance.ProcessCheckTimes})",
                _ => "Unknown"
            };
        }

        public string GetNetworkStatusText()
        {
            return NetworkStatus switch
            {
                HLServerMonitor.NetworkStatus.Normal => "Normal",
                HLServerMonitor.NetworkStatus.PausedMonitor => "Paused Monitor",
                HLServerMonitor.NetworkStatus.Timeout => $"Timeout ({NetworkCheckFailures}/{MonitorSettings.Instance.NetworkCheckTimes})",
                HLServerMonitor.NetworkStatus.Lost => $"Lost ({NetworkCheckFailures}/{MonitorSettings.Instance.NetworkCheckTimes})",
                _ => "Unknown"
            };
        }

        public string GetPlayersText()
        {
            if (Players == 0 && MaxPlayers == 0)
                return "-";
            return $"{Players}/{MaxPlayers}";
        }
    }
}
