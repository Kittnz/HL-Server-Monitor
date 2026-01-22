using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;

namespace HLServerMonitor
{
    public class ServerMonitor
    {
        private List<ServerInfo> servers;
        private Action<string> logCallback;
        private int concurrentStarts = 0;
        private bool isChecking = false;

        public ServerMonitor(List<ServerInfo> serverList, Action<string> logger)
        {
            servers = serverList;
            logCallback = logger;
        }

        public async void CheckServers()
        {
            // Prevent overlapping checks
            if (isChecking)
                return;

            isChecking = true;

            try
            {
                var tasks = new List<Task>();

                foreach (var server in servers)
                {
                    if (server.IsPaused)
                        continue;

                    // Run each server check asynchronously
                    tasks.Add(CheckServerAsync(server));
                }

                await Task.WhenAll(tasks);
            }
            finally
            {
                isChecking = false;
            }
        }

        private async Task CheckServerAsync(ServerInfo server)
        {
            await Task.Run(() => CheckProcessStatus(server));
            await CheckNetworkStatusAsync(server);

            // Auto-restart if needed
            if (ShouldRestartServer(server))
            {
                RestartServer(server);
            }
        }

        private void CheckProcessStatus(ServerInfo server)
        {
            bool isRunning = false;
            int currentPid = server.ProcessId;

            if (server.ProcessId > 0)
            {
                try
                {
                    var process = Process.GetProcessById(server.ProcessId);
                    isRunning = !process.HasExited;
                }
                catch
                {
                    isRunning = false;
                    // If we had a tracked process and it's gone, that's an immediate failure
                    if (currentPid > 0)
                    {
                        logCallback($"Process lost: {server.ServerName} (PID {currentPid} exited)");
                        server.ProcessId = 0;
                        server.ProcessStatus = ProcessStatus.Lost;
                        server.ProcessCheckFailures = MonitorSettings.Instance.ProcessCheckTimes; // Max it out
                        return;
                    }
                }
            }

            // Also check by executable name ONLY if we don't have a tracked PID
            if (!isRunning && currentPid == 0)
            {
                var processes = Process.GetProcesses();
                foreach (var proc in processes)
                {
                    try
                    {
                        if (proc.MainModule?.FileName?.Equals(server.ExecutableFile, StringComparison.OrdinalIgnoreCase) == true)
                        {
                            // Found a matching process, adopt it
                            isRunning = true;
                            server.ProcessId = proc.Id;
                            logCallback($"Found existing process: {server.ServerName} (PID: {proc.Id})");
                            break;
                        }
                    }
                    catch
                    {
                        // Access denied or process exited
                    }
                }
            }

            if (isRunning)
            {
                server.ProcessCheckFailures = 0;
                if (server.ProcessStatus != ProcessStatus.Restarting)
                    server.ProcessStatus = ProcessStatus.Running;
            }
            else
            {
                server.ProcessCheckFailures++;
                if (server.ProcessCheckFailures >= MonitorSettings.Instance.ProcessCheckTimes)
                {
                    server.ProcessStatus = ProcessStatus.Lost;
                    if (server.ProcessId > 0)
                    {
                        logCallback($"Process lost: {server.ServerName}");
                        server.ProcessId = 0;
                    }
                }
                else
                {
                    // Show intermediate state
                    server.ProcessStatus = ProcessStatus.Lost;
                }
            }
        }

        private async Task CheckNetworkStatusAsync(ServerInfo server)
        {
            if (server.ProcessStatus != ProcessStatus.Running)
            {
                server.NetworkStatus = NetworkStatus.Lost;
                return;
            }

            var result = await HLDSQuery.QueryServerAsync(server.IPAddress, server.Port);

            if (result.Success)
            {
                server.NetworkCheckFailures = 0;
                server.NetworkStatus = NetworkStatus.Normal;
                server.Map = result.Map;
                server.Players = result.Players;
                server.MaxPlayers = result.MaxPlayers;
            }
            else
            {
                server.NetworkCheckFailures++;
                if (server.NetworkCheckFailures >= MonitorSettings.Instance.NetworkCheckTimes)
                {
                    server.NetworkStatus = NetworkStatus.Lost;
                    logCallback($"No network response: {server.ServerName}");
                }
                else
                {
                    server.NetworkStatus = NetworkStatus.Timeout;
                }
            }
        }

        private bool ShouldRestartServer(ServerInfo server)
        {
            if (server.ProcessStatus == ProcessStatus.Restarting)
                return false;

            if (server.ProcessStatus == ProcessStatus.Lost)
                return true;

            if (server.NetworkStatus == NetworkStatus.Lost && 
                server.ProcessStatus == ProcessStatus.Running)
                return true;

            return false;
        }

        public void RestartServer(ServerInfo server)
        {
            // Check max concurrent starts
            if (concurrentStarts >= MonitorSettings.Instance.MaxStartCount)
            {
                logCallback($"Restart delayed (max concurrent starts): {server.ServerName}");
                return;
            }

            // Prevent too frequent restarts
            if ((DateTime.Now - server.LastRestartTime).TotalSeconds < 10)
            {
                logCallback($"Restart delayed (too soon): {server.ServerName}");
                return;
            }

            server.ProcessStatus = ProcessStatus.Restarting;
            logCallback($"Restarting server: {server.ServerName}");

            // Stop existing process
            StopServer(server);

            // Wait a moment for cleanup
            Thread.Sleep(1000);

            // Start new process
            StartServer(server);

            server.Restarts++;
            server.LastRestartTime = DateTime.Now;
            server.ProcessCheckFailures = 0;
            server.NetworkCheckFailures = 0;
        }

        public void StartServer(ServerInfo server)
        {
            try
            {
                Interlocked.Increment(ref concurrentStarts);

                var startInfo = new ProcessStartInfo
                {
                    FileName = server.ExecutableFile,
                    Arguments = server.RunParameters,
                    UseShellExecute = !server.HideServer,
                    CreateNoWindow = server.HideServer,
                    WorkingDirectory = System.IO.Path.GetDirectoryName(server.ExecutableFile)
                };

                var process = Process.Start(startInfo);
                if (process != null)
                {
                    server.ProcessId = process.Id;

                    // Set priority
                    try
                    {
                        process.PriorityClass = server.Priority switch
                        {
                            ServerPriority.High => ProcessPriorityClass.High,
                            ServerPriority.RealTime => ProcessPriorityClass.RealTime,
                            _ => ProcessPriorityClass.Normal
                        };

                        // Set processor affinity
                        process.ProcessorAffinity = new IntPtr(server.ProcessorAffinity);

                        // Apply boost if enabled
                        if (MonitorSettings.Instance.EnableBoost)
                        {
                            ApplyBoost(process, server);
                        }
                    }
                    catch (Exception ex)
                    {
                        logCallback($"Failed to set process priority/affinity: {ex.Message}");
                    }

                    logCallback($"Started server: {server.ServerName} (PID: {server.ProcessId})");
                    server.ProcessStatus = ProcessStatus.Running;
                }
            }
            catch (Exception ex)
            {
                logCallback($"Failed to start server {server.ServerName}: {ex.Message}");
                server.ProcessStatus = ProcessStatus.Lost;
            }
            finally
            {
                Interlocked.Decrement(ref concurrentStarts);
            }
        }

        public void StopServer(ServerInfo server)
        {
            if (server.ProcessId > 0)
            {
                try
                {
                    var process = Process.GetProcessById(server.ProcessId);
                    if (!process.HasExited)
                    {
                        process.Kill();
                        process.WaitForExit(5000);
                        logCallback($"Stopped server: {server.ServerName}");
                    }
                    server.ProcessId = 0;
                }
                catch (Exception ex)
                {
                    logCallback($"Error stopping server {server.ServerName}: {ex.Message}");
                }
            }

            server.ProcessStatus = ProcessStatus.PausedMonitor;
            server.NetworkStatus = NetworkStatus.PausedMonitor;
        }

        private void ApplyBoost(Process process, ServerInfo server)
        {
            try
            {
                int boostLevel = MonitorSettings.Instance.BoostLevel;

                // Boost Level 1-3: Basic optimizations
                if (boostLevel >= 1)
                {
                    process.PriorityBoostEnabled = true;
                }

                // Boost Level 4-6: Increase thread priority
                if (boostLevel >= 4)
                {
                    foreach (ProcessThread thread in process.Threads)
                    {
                        try
                        {
                            if (boostLevel >= 6)
                                thread.PriorityLevel = ThreadPriorityLevel.Highest;
                            else
                                thread.PriorityLevel = ThreadPriorityLevel.AboveNormal;
                        }
                        catch { /* Some threads may not be accessible */ }
                    }
                }

                // Boost Level 7-8: Increase working set size
                if (boostLevel >= 7)
                {
                    long minWorkingSet = boostLevel >= 8 ? 50 * 1024 * 1024 : 30 * 1024 * 1024; // 50MB or 30MB
                    long maxWorkingSet = boostLevel >= 8 ? 200 * 1024 * 1024 : 120 * 1024 * 1024; // 200MB or 120MB
                    
                    try
                    {
                        process.MinWorkingSet = new IntPtr(minWorkingSet);
                        process.MaxWorkingSet = new IntPtr(maxWorkingSet);
                    }
                    catch { /* May fail on some systems */ }
                }

                // Boost Level 9-10: Maximum performance (use with caution)
                if (boostLevel >= 9)
                {
                    try
                    {
                        // Set process to highest priority class if not already
                        if (server.Priority != ServerPriority.RealTime)
                        {
                            process.PriorityClass = ProcessPriorityClass.High;
                        }

                        // Boost all threads to highest
                        foreach (ProcessThread thread in process.Threads)
                        {
                            try
                            {
                                thread.PriorityLevel = ThreadPriorityLevel.TimeCritical;
                            }
                            catch { }
                        }
                    }
                    catch { }
                }

                logCallback($"Applied boost level {boostLevel} to {server.ServerName}");
            }
            catch (Exception ex)
            {
                logCallback($"Failed to apply boost to {server.ServerName}: {ex.Message}");
            }
        }
    }
}
