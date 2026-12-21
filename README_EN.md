<div align="center">

<img src="assets/icon.png" alt="DDNS-Go.Windows" width="128" />

# DDNS-Go.Windows

**One-click DDNS-Go + NSSM Windows service deployment and management tool (auto-detects AMD64/ARM64/x86)**

[中文](./README.md) | **English**

</div>

---

> Download **`DDNS-Go.Windows.exe`** from [Releases](https://github.com/Chuhe2333/DDNS-Go.Windows/releases/latest) and double-click to run (built-in UAC elevation, zero external runtime dependencies).

## Features

- **One-Click Deployment**:
  - Installs NSSM (`C:\Program Files\Nssm\nssm.exe`) and adds it to system `PATH`
  - Auto-detects native OS architecture (**AMD64 / ARM64 / x86**) and downloads the latest [jeessy2/ddns-go](https://github.com/jeessy2/ddns-go) release
  - Copies itself to `C:\Program Files\DDNS-Go\DDNS-Go.Windows.exe`, creates a Start Menu shortcut, and grants user read/write ACLs
  - Registers and starts the `DDNS-Go` Windows service (`-l :9876 -f 300 -c "C:\Program Files\DDNS-Go\ddns_go_config.yaml"`, auto-start on boot)
- **Visual Management**:
  - Live architecture, service status, `ddns-go` version, and config file indicators
  - One-click update, Start / Stop / Restart / NSSM Edit / Uninstall
  - Quick buttons to open the Web UI (`http://127.0.0.1:9876`), edit `ddns_go_config.yaml`, or open the install directory
- **CLI Mode**: Supports `--install`, `--update`, `--start`, `--stop`, `--restart`, `--status`, `--remove`

## Paths & Conventions

| Item | Path |
| :--- | :--- |
| NSSM Binary | `C:\Program Files\Nssm\nssm.exe` (added to system `PATH`) |
| DDNS-Go Binary | `C:\Program Files\DDNS-Go\ddns-go.exe` |
| Manager Copy | `C:\Program Files\DDNS-Go\DDNS-Go.Windows.exe` |
| Config File | `C:\Program Files\DDNS-Go\ddns_go_config.yaml` |
| Service Name | `DDNS-Go` (`http://127.0.0.1:9876`) |

## Build Locally

```powershell
.\build.ps1
```

Output: `dist\DDNS-Go.Windows.exe`.

## Credits

- [jeessy2/ddns-go](https://github.com/jeessy2/ddns-go)
- [NSSM](https://nssm.cc/)

## License

[MIT](LICENSE)
