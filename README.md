# HL Server Monitor

A C# Windows Forms application for monitoring and automatically restarting Half-Life Dedicated Servers (HLDS) and Source Engine servers.

## Features

- **Advanced Process Monitoring**: Continuously checks if server processes are running with immediate crash detection (5-second response time)
- **Multi-Protocol Network Monitoring**: Supports multiple server query protocols
  - Half-Life 1 "details" protocol (CS 1.5, HL1)
  - GoldSrc A2S_INFO protocol (CS 1.6, HL1)
  - Source Engine A2S_INFO protocol (CS:S, TF2, HL2DM)
- **Automatic Restart**: Automatically restarts servers when they crash or become unresponsive
- **Async Query System**: Non-blocking server queries keep UI responsive even when monitoring multiple servers
- **Multi-Server Support**: Monitor unlimited HLDS/Source servers simultaneously with parallel checking
- **Process Priority Management**: Set process priority (Normal, High, Real Time)
- **CPU Affinity Control**: Assign servers to specific CPU cores for optimal performance
- **Performance Boost**: Optional boost system with 10 configurable levels for server optimization
- **Configurable Thresholds**: Customize check intervals and failure thresholds
- **Activity Logs**: Detailed tracking of all server events, crashes, and restarts with PID information
- **System Tray Support**: Run minimized to system tray
- **INI Configuration**: Servers and settings stored in easy-to-edit INI files

## Requirements

- Windows 10/11
- .NET 8.0 Runtime
- Half-Life Dedicated Server (HLDS), Counter-Strike 1.5/1.6, or Source Engine servers

## Supported Games/Servers

| Game | Version | Protocol | Status |
|------|---------|----------|--------|
| Counter-Strike | 1.5 (pre-Steam) | HL1 Details | ✅ Fully Tested |
| Counter-Strike | 1.6 (Steam) | GoldSrc A2S_INFO | ✅ Supported |
| Half-Life | 1.x | HL1/GoldSrc | ✅ Supported |
| Counter-Strike: Source | All | Source Engine | ✅ Supported |
| Team Fortress 2 | All | Source Engine | ✅ Supported |
| Half-Life 2 Deathmatch | All | Source Engine | ✅ Supported |
| Day of Defeat | All | GoldSrc | ✅ Supported |
| Team Fortress Classic | All | GoldSrc | ✅ Supported |

## Building

```powershell
dotnet build
```

## Running

```powershell
dotnet run
```

Or build the release version:

```powershell
dotnet publish -c Release -r win-x64 --self-contained false
```

## Configuration

### Main Configuration (`HLServerMonitor.ini`)

- **CheckInterval**: How often to check servers in seconds (default: 5)
- **ProcessCheckTimes**: Number of failed process checks before restart (default: 5)
- **NetworkCheckTimes**: Number of failed network checks before restart (default: 60)
- **MaxStartCount**: Maximum servers to start simultaneously (default: 2)
- **EnableBoost**: Enable performance boost features (default: false)
- **BoostLevel**: Boost level 1-10 for server optimization (default: 4)

### Server Configuration (`Servers/*.ini`)

Each server is stored as a separate INI file in the `Servers` folder:

```ini
[Server]
Name=My Server
IPAddress=127.0.0.1
Port=27015
ExecutableFile=C:\HLServers\hlds.exe
RunParameters=-console -game cstrike +map de_dust2 +maxplayers 20 -port 27015
Priority=1
HideServer=0
ProcessorAffinity=1
IsPaused=1
```

**Important**: Always use `-console` parameter for proper process monitoring!

## Usage

### Adding a Server

1. Click **Server List** (right-click) → **New Server...**
2. Enter server name and details
3. Browse to select the server executable (hlds.exe)
4. Enter run parameters (must include `-console`)
5. Set priority and CPU affinity
6. Click **OK**

### Starting Monitoring

1. Right-click on a server in the list
2. Select **Unpause Monitor**
3. The monitor will automatically start the server if not running
4. Process and network status will be checked at configured intervals

### Manual Restart

1. Select one or more servers
2. Right-click → **Restart Server(s)...**
3. Confirm the restart

## How It Works

### Process Monitoring

The monitor uses advanced process tracking:
1. **PID Tracking**: Monitors specific Process ID assigned when server starts
2. **Immediate Crash Detection**: Detects process death within 5 seconds (next check cycle)
3. **Smart Process Adoption**: Can find and adopt existing processes by executable path
4. **Detailed Logging**: Records PID information for all process events

**Before Update:**
- Crash detected after 25 seconds (5 failures × 5 second interval)
- Status remained "Normal" during failures

**After Update:**
- Crash detected within 5 seconds (immediate on next check)
- Status shows "Lost" immediately with failure count
- Auto-restart triggered faster

### Network Monitoring (Multi-Protocol)

The monitor queries servers using multiple protocols with automatic fallback:

**Query Sequence:**
1. **HL1 Details Protocol** - Original Half-Life 1 query (CS 1.5, old HLDS)
2. **GoldSrc A2S_INFO** - Standard GoldSrc query (CS 1.6, HL1)
3. **Source Engine A2S_INFO** - Modern Source Engine query (CS:S, TF2)
4. **Port Fallback** - Tries alternate ports (port+1, port-5 for legacy servers)

**Query Process:**
1. Sends UDP query packet to server IP:Port (2-second timeout)
2. Parses response for server info (name, map, players, max players)
3. Updates server status in real-time
4. If query fails multiple times, marks network as lost

**All queries run asynchronously in parallel** - no UI blocking even with many servers!

### Auto-Restart Logic

A server is automatically restarted when:
- Process is lost (not running)
- Network is lost (not responding to queries) but process is still running

Restart protection:
- Maximum concurrent starts limit (prevents system overload)
- Minimum 10 seconds between restarts (prevents restart loops)

## Differences from Original

This is a modern C# recreation of the original C++ HL Server Monitor. Changes include:

### ✅ Improvements
- Built with C# and .NET 8.0 instead of C++
- Updated for Windows 10/11 compatibility
- **Multi-protocol query support** (HL1, GoldSrc, Source Engine)
- **Async query system** - no UI freezing
- **Immediate crash detection** (5 seconds vs. 25 seconds)
- **Smart process tracking** with PID logging
- Enhanced error handling and detailed logging
- Modern Windows Forms UI with better responsiveness
- **Performance boost system** with 10 configurable levels

### ⚠️ Changes
- Service installation not recommended (use startup programs instead)
- Boss key feature not implemented
- Task scheduling UI present but not fully functional

### 🆕 New Features
- Support for Counter-Strike 1.5 (pre-Steam) servers
- PowerShell test script for query diagnostics
- Comprehensive troubleshooting documentation
- Process adoption for existing server instances
- Parallel server checking (all servers queried simultaneously)

## Auto-Start on Windows Login

To make the monitor start automatically when Windows boots:

1. Build the release version (see [Building](#building) section)
2. Create a shortcut to `HLServerMonitor.exe`
3. Press `Win+R` and type `shell:startup`
4. Move the shortcut to the Startup folder that opens
5. The monitor will now start automatically when you log in

**Alternative:** Use Task Scheduler for more control:
1. Open Task Scheduler (`taskschd.msc`)
2. Create Basic Task → "Start a program"
3. Browse to `HLServerMonitor.exe`
4. Set trigger to "When I log on"

## Troubleshooting

### Server won't start?
- Verify the executable path is correct
- Make sure `-console` is in the run parameters (required for HLDS)
- Check the Logs tab for error messages
- Verify file permissions and Windows Defender exclusions

### Network status shows "Timeout" or "Lost"?
- **For CS 1.5 servers**: Ensure `sv_lan 0` is set in server.cfg
- **For all servers**: Remove `-nomaster` from startup parameters if present
- Verify the IP address and port are correct
- Check Windows Firewall - allow UDP traffic on server port
- Test query manually using PowerShell script: `.\test-hlds-query.ps1`

### Process status shows "Lost" but server is running?
- Verify the executable path matches exactly (case-sensitive)
- Check if server was started manually vs. by the monitor
- Try pausing and unpausing the monitor to re-detect process
- Check Logs tab for "Found existing process" message

### UI freezes or becomes unresponsive?
- **Fixed in v2.4.1** - All queries now run asynchronously
- If still experiencing issues, reduce number of monitored servers
- Increase CheckInterval to reduce query frequency

### Server restarts too frequently?
- Check Logs tab to identify cause (process crash vs. network timeout)
- Increase ProcessCheckTimes or NetworkCheckTimes in Settings
- Verify server isn't actually crashing (check server logs)
- Ensure server has sufficient resources (RAM, CPU)

### Additional Resources
- See `TROUBLESHOOTING_HLDS_QUERY.md` for detailed network query troubleshooting
- See `CS15_QUERY_GUIDE.md` for Counter-Strike 1.5 specific setup
- Use `test-hlds-query.ps1` PowerShell script to test server queries manually

## Testing Tools

### PowerShell Query Test Script

Test server queries manually using the included PowerShell script:

```powershell
.\test-hlds-query.ps1 -ServerIP "127.0.0.1" -Port 27015
```

This will test:
- HL1 Details protocol (CS 1.5)
- GoldSrc protocol (CS 1.6, HL1)
- Source Engine protocol (CS:S, TF2)
- Alternate ports (port+1)

Useful for:
- Verifying server responds to queries
- Diagnosing network/firewall issues
- Testing before adding to monitor
- Troubleshooting query failures

## Performance Characteristics

### Query Performance
- **Timeout**: 2 seconds per query
- **Multiple Servers**: Parallel execution (non-blocking)
- **Example**: 5 servers = ~2 seconds total (not 10 seconds)

### Crash Detection Speed
- **Process Death**: 5 seconds (immediate on next check)
- **Network Failure**: Configurable (default: 60 failures × 5 seconds = 5 minutes)

### Resource Usage
- **CPU**: Minimal (async I/O, parallel queries)
- **Memory**: ~20-30 MB base + ~1 MB per monitored server
- **Network**: ~100 bytes per query per server per check interval

## Version History

### v2.4.1 (2026-01-22)
- ✅ Added Counter-Strike 1.5 query support
- ✅ Implemented async query system (no UI blocking)
- ✅ Immediate process crash detection (5s vs 25s)
- ✅ Smart process adoption with PID tracking
- ✅ Multi-protocol query support (HL1, GoldSrc, Source)
- ✅ Port fallback for legacy servers
- ✅ Enhanced logging with PID information
- ✅ Parallel server checking
- ✅ Performance boost system implementation
- 📝 Comprehensive troubleshooting documentation

## License

Free software, released by Rulzy Studio.  
Recreated in C# 2026.

This software is free software and does not provide any warranty.

## Credits

Original HL Server Monitor: Copyright © 2010 Rulzy Studio  
C# Recreation: 2026

## Additional Documentation

- **TROUBLESHOOTING_HLDS_QUERY.md** - Detailed network query troubleshooting
- **CS15_QUERY_GUIDE.md** - Counter-Strike 1.5 specific setup guide
- **PROCESS_MONITORING_IMPROVEMENTS.md** - Technical details on process monitoring
- **SESSION_SUMMARY.md** - Complete changelog of recent improvements
