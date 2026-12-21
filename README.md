<div align="center">

<img src="assets/icon.png" alt="DDNS-Go.Windows" width="128" />

# DDNS-Go.Windows

**Windows 端 DDNS-Go + NSSM 系统服务一键部署工具（自动识别 AMD64/ARM64 架构，在线拉取最新版）**

**中文** | [English](./README_EN.md)

</div>

---

> 前往 [Releases](https://github.com/Chuhe2333/DDNS-Go.Windows/releases/latest) 直接下载 **`DDNS-Go.Windows.exe`** 双击运行即可（自动 UAC 提权，零依赖开箱即用）。

## 核心功能

- **一键安装部署**：
  - 自动下载安装 NSSM 并写入系统环境变量 `PATH`（与 `Mihomo.Windows` 共用 `C:\Program Files\Nssm\nssm.exe`）
  - 自动识别真实系统架构（**AMD64 / ARM64 / x86**，可穿透 ARM64 的 x64 模拟层）并拉取最新 [jeessy2/ddns-go](https://github.com/jeessy2/ddns-go) 官方版本
  - 开放 `C:\Program Files\DDNS-Go` 目录读写权限，自动复制管理器副本并创建开始菜单快捷方式
  - 通过 NSSM 注册开机自启的 `DDNS-Go` 系统服务并启动（默认监听 `http://127.0.0.1:9876`，每 300 秒同步一次）
- **图形化运维管理**：
  - 实时显示系统架构、服务运行状态、`ddns-go` 版本与配置文件状态
  - 一键更新 `ddns-go`、启动 / 停止 / 重启服务、NSSM 图形编辑、卸载服务
  - 快捷按钮：一键打开 `http://127.0.0.1:9876` 管理面板、编辑 `ddns_go_config.yaml`、打开安装目录
- **支持命令行调用**：支持通过命令行参数静默部署与管理

## 目录与路径约定

| 项目 | 路径 |
| :--- | :--- |
| NSSM 主程序 | `C:\Program Files\Nssm\nssm.exe`（自动加入系统 `PATH`） |
| DDNS-Go 主程序 | `C:\Program Files\DDNS-Go\ddns-go.exe` |
| 管理工具副本 | `C:\Program Files\DDNS-Go\DDNS-Go.Windows.exe`（部署时自动复制并创建开始菜单快捷方式） |
| 配置文件 | `C:\Program Files\DDNS-Go\ddns_go_config.yaml`（首次在 Web 面板保存后自动生成） |
| Windows 服务名 | `DDNS-Go`（启动参数 `-l :9876 -f 300 -c "C:\Program Files\DDNS-Go\ddns_go_config.yaml"`） |

## 使用方法

### 图形界面（推荐）
1. 下载并双击运行 `DDNS-Go.Windows.exe`（接受 UAC 管理员授权）。
2. 点击 **「一键安装部署」** 完成 NSSM + `ddns-go` 安装与服务启动。
3. 点击 **「打开管理面板 (:9876)」**，在浏览器访问 `http://127.0.0.1:9876` 设置登录账号并配置你的 DNS 服务商（阿里云 / 腾讯云 / DNSPod / Cloudflare / 华为云等）与 IPv4 / IPv6 域名解析。

### 命令行参数（需管理员终端）
```powershell
DDNS-Go.Windows.exe --install   # 一键安装部署
DDNS-Go.Windows.exe --update    # 更新 ddns-go 到最新版
DDNS-Go.Windows.exe --start     # 启动服务
DDNS-Go.Windows.exe --stop      # 停止服务
DDNS-Go.Windows.exe --restart   # 重启服务
DDNS-Go.Windows.exe --status    # 查看架构、服务与版本状态
DDNS-Go.Windows.exe --remove    # 卸载服务（保留配置）
```

## 本地构建

无需安装 Visual Studio 或额外 SDK，使用 Windows 自带 .NET Framework 4.8 编译器即可一键编译：

```powershell
.\build.ps1
```

编译产物位于 `dist\DDNS-Go.Windows.exe`。

## 致谢

- [jeessy2/ddns-go](https://github.com/jeessy2/ddns-go)
- [NSSM - the Non-Sucking Service Manager](https://nssm.cc/)

## License

[MIT](LICENSE)
