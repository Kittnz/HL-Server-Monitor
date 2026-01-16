# HL Server Monitor

A C# Windows Forms application for monitoring and automatically restarting Half-Life Dedicated Servers (HLDS).

## Features

- **Process Monitoring**: Continuously checks if server processes are running
- **Network Monitoring**: Queries servers using A2S_INFO protocol to verify network responsiveness  
- **Automatic Restart**: Automatically restarts servers when they crash or become unresponsive
- **Multi-Server Support**: Monitor multiple HLDS servers simultaneously
- **Process Priority**: Set process priority (Normal, High, Real Time)
- **CPU Affinity**: Assign servers to specific CPU cores
- **Configurable Thresholds**: Customize check intervals and failure thresholds
- **Activity Logs**: Track all server events and restarts
- **System Tray Support**: Run minimized to system tray
- **INI Configuration**: Servers and settings stored in easy-to-edit INI files

## Requirements

- Windows 10/11
- .NET 8.0 Runtime
- Half-Life Dedicated Server (HLDS) or compatible Source/GoldSrc servers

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

- **CheckInterval**: How often to check servers (seconds)
- **ProcessCheckTimes**: Number of failed process checks before restart
- **NetworkCheckTimes**: Number of failed network checks before restart  
- **MaxStartCount**: Maximum servers to start simultaneously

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

The monitor checks if the server process is running by:
1. Checking the stored Process ID
2. Searching for processes with matching executable path
3. If process check fails multiple times (configurable), marks server as lost

### Network Monitoring  

The monitor queries each server using the Source/GoldSrc A2S_INFO protocol:
1. Sends UDP query packet to server IP:Port
2. Parses response for server info (name, map, players)
3. If query fails multiple times (configurable), marks network as lost

### Auto-Restart Logic

A server is automatically restarted when:
- Process is lost (not running)
- Network is lost (not responding to queries) but process is still running

Restart protection:
- Maximum concurrent starts limit (prevents system overload)
- Minimum 10 seconds between restarts (prevents restart loops)

## Differences from Original

This is a modern C# recreation of the original C++ HL Server Monitor. Changes include:

- ✅ Built with C# and .NET 8.0 instead of C++
- ✅ Updated for Windows 10/11 compatibility
- ⚠️ Service installation not recommended (use startup programs instead)
- ⚠️ Boss key feature not implemented
- ⚠️ Server boost feature not implemented
- ⚠️ Task scheduling partially implemented (UI only)
- ✅ Improved UI with modern Windows Forms
- ✅ Better error handling and logging

## Service Installation (Not Recommended)

The original version supported Windows service installation. On Windows 11, this is not recommended due to security and compatibility changes. Instead:

1. Create a shortcut to the executable
2. Press `Win+R` and type `shell:startup`
3. Place the shortcut in the Startup folder
4. The application will start automatically when you log in

## Troubleshooting

**Server won't start?**
- Verify the executable path is correct
- Make sure `-console` is in the run parameters
- Check the Logs tab for error messages

**Network status always shows "Lost"?**
- Verify the IP address and port are correct
- Make sure the server is configured to respond to queries
- Check if firewall is blocking UDP traffic

**Process status shows "Lost" but server is running?**
- Verify the executable path matches exactly
- Try pausing and unpausing the monitor

## License

Free software, released by Rulzy Studio.  
Recreated in C# 2026.

This software is free software and does not provide any warranty.

## Credits

Original HL Server Monitor: Copyright © 2010 Rulzy Studio  
C# Recreation: 2026
