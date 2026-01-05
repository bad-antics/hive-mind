# HIVE-MIND Command & Control System

```
╦ ╦╦╦  ╦╔═╗   ╔╦╗╦╔╗╔╔╦╗
╠═╣║╚╗╔╝║╣ ───║║║║║║║ ║║
╩ ╩╩ ╚╝ ╚═╝   ╩ ╩╩╝╚╝═╩╝
```

**Master Command & Control Application**  
*Developed by: bad-antics Development Team & antX*  
*Copyright (c) 2025*

## Overview

Hive-Mind is the master control application for managing network devices and Spawn clients. Features a retro WARGAMES terminal aesthetic with green phosphor CRT styling.

## Features

### Network Discovery
- **Quick Scan**: Fast ICMP ping-based network discovery
- **Deep Scan**: Advanced multi-method detection (ping + ARP cache)
- **Spawn Detection**: Identify and manage Spawn client installations

### Command Operations
- Network scanning and mapping
- Remote desktop connections (RDP/VNC/SSH)
- File sharing management
- Service detection and probing
- Data export to CSV

### WARGAMES Terminal Theme
- Classic green phosphor on black background
- Monospace terminal fonts
- ASCII art branding
- Bracket-style command buttons `[COMMAND]`
- Authentic 1980s CRT aesthetic

## System Requirements

- **OS**: Windows 10/11
- **Framework**: .NET 8.0
- **Privileges**: Administrator (for share management)

## Installation

```powershell
cd hive-mind
dotnet build
```

## Running Hive-Mind

### Standard Mode
```powershell
dotnet run
```

### Administrator Mode (Recommended)
```powershell
Start-Process -FilePath "dotnet" -ArgumentList "run" -Verb RunAs
```

## Usage

### Network Scanning
1. Click `[SCAN NETWORK]` for quick discovery
2. Click `[DEEP SCAN]` for comprehensive detection
3. Use search box to filter nodes

### Remote Connections
1. Select a node from the list
2. Click connection type:
   - `[RDP]` - Remote Desktop Protocol
   - `[VNC]` - VNC Viewer
   - `[SSH]` - SSH Terminal
   - `[FILES]` - Browse shared files
   - `[PROBE]` - Detect available services

### File Sharing
1. Click `[SHARE FOLDER]`
2. Select folder to share
3. Access via: `\\COMPUTERNAME\ShareName`

### Command Server
1. Click `[START SERVER]` to launch on port 8080
2. Server accepts commands from Spawn clients
3. Click `[STOP SERVER]` when done

## Architecture

```
Hive-Mind (Master)
     |
     ├── Network Discovery Service
     ├── File Sharing Service
     ├── Remote Desktop Service
     └── Command Server (port 8080)
          |
          └── Spawns (Clients on remote machines)
```

## Credits

**Developed by:**
- **bad-antics Development Team**
- **antX**

## License

Copyright (c) 2025 bad-antics Development Team & antX  
All rights reserved.

## Related Projects

- **Spawn** - Client application for remote machines (Windows/Linux/Mac)

## Version History

- **v1.0** (2025) - Initial release with WARGAMES theme
  - Network discovery (quick & deep scan)
  - Remote desktop integration
  - File sharing management
  - Command server
  - Terminal logging system
