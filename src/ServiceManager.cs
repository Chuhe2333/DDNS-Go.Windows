using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace DdnsGoWindows
{
    public sealed class ArchInfo
    {
        public string DdnsGoArch { get; set; }
        public string NssmArch { get; set; }
        public string Label { get; set; }
    }

    public sealed class ServiceStatusSnapshot
    {
        public bool Installed { get; set; }
        public string ServiceState { get; set; }
        public string CoreVersion { get; set; }
        public bool NssmExists { get; set; }
        public bool ConfigExists { get; set; }
    }

    public static class ServiceManager
    {
        public const string ServiceName = "DDNS-Go";
        public const string NssmDir = @"C:\Program Files\Nssm";
        public static readonly string NssmExe = Path.Combine(NssmDir, "nssm.exe");
        public const string InstallDir = @"C:\Program Files\DDNS-Go";
        public static readonly string DdnsGoExe = Path.Combine(InstallDir, "ddns-go.exe");
        public static readonly string ManagerExe = Path.Combine(InstallDir, "DDNS-Go.Windows.exe");
        public static readonly string ConfigFile = Path.Combine(InstallDir, "ddns_go_config.yaml");
        public const string WebUiUrl = "http://127.0.0.1:9876";

        private const string NssmZipUrl = "https://nssm.cc/release/nssm-2.24.zip";
        private const string DdnsGoLatestUrl = "https://github.com/jeessy2/ddns-go/releases/latest";
        private const string DdnsGoApiUrl = "https://api.github.com/repos/jeessy2/ddns-go/releases/latest";

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessageTimeout(
            IntPtr hWnd, uint msg, UIntPtr wParam, string lParam,
            uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool IsWow64Process2(IntPtr hProcess, out ushort processMachine, out ushort nativeMachine);

        static ServiceManager()
        {
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)3072 | (SecurityProtocolType)12288;
            }
            catch
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            }
        }

        public static ArchInfo GetArchInfo()
        {
            try
            {
                ushort procMachine, nativeMachine;
                if (IsWow64Process2(Process.GetCurrentProcess().Handle, out procMachine, out nativeMachine))
                {
                    if (nativeMachine == 0xAA64)
                        return new ArchInfo { DdnsGoArch = "arm64", NssmArch = "win64", Label = "ARM64" };
                    if (nativeMachine == 0x8664)
                        return new ArchInfo { DdnsGoArch = "x86_64", NssmArch = "win64", Label = "AMD64 (x64)" };
                    if (nativeMachine == 0x014C)
                        return new ArchInfo { DdnsGoArch = "i386", NssmArch = "win32", Label = "x86 (32-bit)" };
                }
            }
            catch { }

            string arch = Environment.GetEnvironmentVariable("PROCESSOR_ARCHITEW6432");
            if (string.IsNullOrEmpty(arch))
                arch = Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE") ?? "AMD64";
            arch = arch.ToUpperInvariant();

            if (arch.Contains("ARM64"))
                return new ArchInfo { DdnsGoArch = "arm64", NssmArch = "win64", Label = "ARM64" };
            if (arch.Contains("64"))
                return new ArchInfo { DdnsGoArch = "x86_64", NssmArch = "win64", Label = "AMD64 (x64)" };
            return new ArchInfo { DdnsGoArch = "i386", NssmArch = "win32", Label = "x86 (32-bit)" };
        }

        public static ServiceStatusSnapshot GetStatusSnapshot()
        {
            var snap = new ServiceStatusSnapshot
            {
                NssmExists = File.Exists(NssmExe),
                ConfigExists = File.Exists(ConfigFile),
                ServiceState = "未安装",
                CoreVersion = "未安装"
            };

            try
            {
                var svc = ServiceController.GetServices()
                    .FirstOrDefault(s => s.ServiceName.Equals(ServiceName, StringComparison.OrdinalIgnoreCase));
                if (svc != null)
                {
                    snap.Installed = true;
                    switch (svc.Status)
                    {
                        case ServiceControllerStatus.Running: snap.ServiceState = "运行中"; break;
                        case ServiceControllerStatus.Stopped: snap.ServiceState = "已停止"; break;
                        case ServiceControllerStatus.StartPending: snap.ServiceState = "正在启动"; break;
                        case ServiceControllerStatus.StopPending: snap.ServiceState = "正在停止"; break;
                        case ServiceControllerStatus.Paused: snap.ServiceState = "已暂停"; break;
                        default: snap.ServiceState = svc.Status.ToString(); break;
                    }
                    svc.Dispose();
                }
            }
            catch { }

            if (File.Exists(DdnsGoExe))
            {
                try
                {
                    string outText = RunProcessCapture(DdnsGoExe, "-v", 5000);
                    string firstLine = outText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                    snap.CoreVersion = string.IsNullOrWhiteSpace(firstLine) ? "已安装" : firstLine.Trim();
                }
                catch
                {
                    snap.CoreVersion = "已安装";
                }
            }

            return snap;
        }

        public static void Deploy(Action<string> log)
        {
            log("========== 开始一键安装部署 DDNS-Go.Windows ==========");
            InstallNssm(log);
            InstallDdnsGoBinary(log);
            InstallSelfManager(log);
            EnsureStartMenuShortcut(log);
            GrantInstallFolderPermissions(log);
            RegisterAndStartService(log);
            log("[OK] 部署完成！请打开管理面板 " + WebUiUrl + " 配置你的域名与 DNS 服务商。");
        }

        public static void UpdateCore(Action<string> log)
        {
            log("========== 开始更新 ddns-go 内核 ==========");
            if (!File.Exists(NssmExe)) InstallNssm(log);
            InstallDdnsGoBinary(log);
            if (IsServiceInstalled())
            {
                log("[*] 正在重新启动 DDNS-Go 服务...");
                RunNssm("start " + ServiceName, log, false);
                Thread.Sleep(1000);
            }
            log("[OK] ddns-go 更新完成。");
        }

        public static void StartService(Action<string> log)
        {
            EnsureNssmExists();
            log("[*] 正在启动 DDNS-Go 服务...");
            RunNssm("start " + ServiceName, log, true);
        }

        public static void StopService(Action<string> log)
        {
            EnsureNssmExists();
            log("[*] 正在停止 DDNS-Go 服务...");
            RunNssm("stop " + ServiceName, log, true);
        }

        public static void RestartService(Action<string> log)
        {
            EnsureNssmExists();
            log("[*] 正在重启 DDNS-Go 服务...");
            RunNssm("restart " + ServiceName, log, true);
        }

        public static void OpenNssmEdit(Action<string> log)
        {
            EnsureNssmExists();
            log("[*] 正在打开 NSSM 服务编辑窗口...");
            Process.Start(NssmExe, "edit " + ServiceName);
        }

        public static void RemoveService(bool cleanFiles, Action<string> log)
        {
            if (IsServiceInstalled())
            {
                if (File.Exists(NssmExe))
                {
                    log("[*] 正在停止并卸载 DDNS-Go 服务...");
                    RunNssm("stop " + ServiceName, log, false);
                    Thread.Sleep(1000);
                    RunNssm("remove " + ServiceName + " confirm", log, true);
                }
                else
                {
                    RunProcessCapture("sc.exe", "stop " + ServiceName, 5000);
                    Thread.Sleep(1000);
                    RunProcessCapture("sc.exe", "delete " + ServiceName, 5000);
                }
                log("[+] 已卸载系统服务 " + ServiceName);
            }
            else
            {
                log("[=] 服务 " + ServiceName + " 当前未安装");
            }

            if (cleanFiles)
            {
                Thread.Sleep(1000);
                TryDeleteDirectory(InstallDir, log);
                RemoveStartMenuShortcut(log);
                log("[+] 已清理 DDNS-Go 安装目录与开始菜单快捷方式（保留公共 NSSM）");
            }
        }

        public static void InstallNssm(Action<string> log)
        {
            Directory.CreateDirectory(NssmDir);
            string localNssm = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "nssm.exe");

            if (File.Exists(NssmExe))
            {
                log("[=] 已存在 " + NssmExe + "，跳过下载");
            }
            else if (File.Exists(localNssm))
            {
                File.Copy(localNssm, NssmExe, true);
                log("[+] 已复制同目录 nssm.exe 到 " + NssmExe);
            }
            else
            {
                var arch = GetArchInfo();
                string tmpZip = Path.Combine(Path.GetTempPath(), "nssm-2.24.zip");
                string tmpDir = Path.Combine(Path.GetTempPath(), "nssm-extract-" + Guid.NewGuid().ToString("N"));
                try
                {
                    DownloadFile(NssmZipUrl, tmpZip, log);
                    ZipFile.ExtractToDirectory(tmpZip, tmpDir);
                    string extracted = Directory.GetFiles(tmpDir, "nssm.exe", SearchOption.AllDirectories)
                        .FirstOrDefault(f => Path.GetDirectoryName(f).IndexOf(arch.NssmArch, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (string.IsNullOrEmpty(extracted))
                        throw new Exception("压缩包中未找到对应架构的 nssm.exe");
                    File.Copy(extracted, NssmExe, true);
                    log("[+] NSSM 已安装到 " + NssmExe);
                }
                finally
                {
                    TryDeleteFile(tmpZip);
                    TryDeleteDirectory(tmpDir, null);
                }
            }

            AddNssmToPath(log);
        }

        public static void InstallDdnsGoBinary(Action<string> log)
        {
            Directory.CreateDirectory(InstallDir);
            var arch = GetArchInfo();
            log(string.Format("[*] 正在获取 jeessy2/ddns-go 最新版本 ({0})...", arch.DdnsGoArch));

            string tag = ResolveLatestTag();
            string ver = tag.TrimStart('v', 'V');
            string zipName = string.Format("ddns-go_{0}_windows_{1}.zip", ver, arch.DdnsGoArch);
            string url = string.Format("https://github.com/jeessy2/ddns-go/releases/download/{0}/{1}", tag, zipName);

            string tmpZip = Path.Combine(Path.GetTempPath(), zipName);
            string tmpDir = Path.Combine(Path.GetTempPath(), "ddnsgo-extract-" + Guid.NewGuid().ToString("N"));

            try
            {
                DownloadFile(url, tmpZip, log);
                ZipFile.ExtractToDirectory(tmpZip, tmpDir);
                string exe = Directory.GetFiles(tmpDir, "ddns-go.exe", SearchOption.AllDirectories).FirstOrDefault()
                    ?? Directory.GetFiles(tmpDir, "*.exe", SearchOption.AllDirectories).FirstOrDefault();
                if (string.IsNullOrEmpty(exe))
                    throw new Exception("ddns-go 压缩包中未找到可执行文件");

                if (IsServiceRunning() && File.Exists(NssmExe))
                {
                    log("[*] 正在停止 DDNS-Go 服务以覆盖更新...");
                    RunNssm("stop " + ServiceName, log, false);
                    Thread.Sleep(2000);
                }

                File.Copy(exe, DdnsGoExe, true);
                log(string.Format("[+] ddns-go ({0}) 已安装到 {1}", tag, DdnsGoExe));
            }
            finally
            {
                TryDeleteFile(tmpZip);
                TryDeleteDirectory(tmpDir, null);
            }
        }

        private static string ResolveLatestTag()
        {
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(DdnsGoLatestUrl);
                req.AllowAutoRedirect = false;
                req.UserAgent = "DDNS-Go.Windows";
                req.Timeout = 10000;
                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    string loc = resp.Headers["Location"] ?? "";
                    var m = Regex.Match(loc, @"/tag/([^/?#]+)$");
                    if (m.Success) return m.Groups[1].Value.Trim();
                }
            }
            catch { }

            using (var wc = new WebClient())
            {
                wc.Encoding = Encoding.UTF8;
                wc.Headers.Add("User-Agent", "DDNS-Go.Windows");
                string json = wc.DownloadString(DdnsGoApiUrl);
                var m = Regex.Match(json, @"""tag_name""\s*:\s*""([^""]+)""");
                if (m.Success) return m.Groups[1].Value.Trim();
            }
            throw new Exception("无法获取 jeessy2/ddns-go 最新版本号");
        }

        public static void InstallSelfManager(Action<string> log)
        {
            try
            {
                Directory.CreateDirectory(InstallDir);
                string currentExe = Process.GetCurrentProcess().MainModule.FileName;
                if (string.IsNullOrEmpty(currentExe) || !File.Exists(currentExe)) return;

                string srcFull = Path.GetFullPath(currentExe);
                string dstFull = Path.GetFullPath(ManagerExe);
                if (srcFull.Equals(dstFull, StringComparison.OrdinalIgnoreCase))
                {
                    log("[=] 当前已从 " + ManagerExe + " 运行，跳过自复制");
                    return;
                }

                File.Copy(srcFull, dstFull, true);
                log("[+] 已将管理器复制到 " + ManagerExe);
            }
            catch (Exception ex)
            {
                log("[!] 复制管理器失败（不影响服务）: " + ex.Message);
            }
        }

        public static void EnsureStartMenuShortcut(Action<string> log)
        {
            try
            {
                string programsDir = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                if (string.IsNullOrEmpty(programsDir)) return;

                string lnkPath = Path.Combine(programsDir, "DDNS-Go.Windows.lnk");
                string targetExe = File.Exists(ManagerExe)
                    ? Path.GetFullPath(ManagerExe)
                    : Path.GetFullPath(Process.GetCurrentProcess().MainModule.FileName);

                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;

                object shell = Activator.CreateInstance(shellType);
                try
                {
                    object shortcut = shellType.InvokeMember("CreateShortcut",
                        System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                    Type scType = shortcut.GetType();
                    string existingTarget = (scType.InvokeMember("TargetPath",
                        System.Reflection.BindingFlags.GetProperty, null, shortcut, null) ?? "").ToString();

                    if (File.Exists(lnkPath) && existingTarget.Equals(targetExe, StringComparison.OrdinalIgnoreCase))
                        return;

                    scType.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { targetExe });
                    scType.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { Path.GetDirectoryName(targetExe) });
                    scType.InvokeMember("IconLocation", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { targetExe + ",0" });
                    scType.InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { "DDNS-Go.Windows - DDNS-Go + NSSM 系统服务管理工具" });
                    scType.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, shortcut, null);
                    if (log != null) log("[+] 已创建开始菜单快捷方式: " + lnkPath);
                }
                finally
                {
                    if (shell != null) Marshal.ReleaseComObject(shell);
                }
            }
            catch (Exception ex)
            {
                if (log != null) log("[!] 创建开始菜单快捷方式失败: " + ex.Message);
            }
        }

        public static void RemoveStartMenuShortcut(Action<string> log)
        {
            try
            {
                string programsDir = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                if (string.IsNullOrEmpty(programsDir)) return;
                string lnkPath = Path.Combine(programsDir, "DDNS-Go.Windows.lnk");
                if (File.Exists(lnkPath))
                {
                    File.Delete(lnkPath);
                    if (log != null) log("[-] 已删除开始菜单快捷方式: " + lnkPath);
                }
            }
            catch { }
        }

        public static void GrantInstallFolderPermissions(Action<string> log)
        {
            if (!Directory.Exists(InstallDir)) return;
            var di = new DirectoryInfo(InstallDir);
            var acl = di.GetAccessControl();
            var usersSid = new SecurityIdentifier("S-1-5-32-545");
            var rule = new FileSystemAccessRule(
                usersSid,
                FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None,
                AccessControlType.Allow);
            acl.SetAccessRule(rule);
            di.SetAccessControl(acl);
            log("[+] 已开放 " + InstallDir + " 目录读写权限");
        }

        private static void RegisterAndStartService(Action<string> log)
        {
            EnsureNssmExists();
            if (IsServiceInstalled())
            {
                log("[*] 检测到已存在服务 DDNS-Go，正在更新服务配置...");
                RunNssm("stop " + ServiceName, log, false);
                Thread.Sleep(1000);
                RunNssm(string.Format("set {0} Application \"{1}\"", ServiceName, DdnsGoExe), log, true);
            }
            else
            {
                RunNssm(string.Format("install {0} \"{1}\"", ServiceName, DdnsGoExe), log, true);
            }

            string appParams = string.Format("-l :9876 -f 300 -c \"{0}\"", ConfigFile);
            RunNssm(string.Format("set {0} AppDirectory \"{1}\"", ServiceName, InstallDir), log, true);
            RunNssm(string.Format("set {0} AppParameters {1}", ServiceName, appParams), log, true);
            RunNssm(string.Format("set {0} Start SERVICE_AUTO_START", ServiceName), log, true);
            RunNssm(string.Format("set {0} Description \"DDNS-Go Dynamic DNS Service\"", ServiceName), log, true);
            RunNssm("reset " + ServiceName + " AppStdout", log, false);
            RunNssm("reset " + ServiceName + " AppStderr", log, false);

            log("[*] 正在启动服务 DDNS-Go...");
            RunNssm("start " + ServiceName, log, true);
            Thread.Sleep(1000);
        }

        private static void AddNssmToPath(Action<string> log)
        {
            const string regPath = @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment";
            using (var key = Registry.LocalMachine.OpenSubKey(regPath, true))
            {
                if (key == null) return;
                string current = (key.GetValue("Path", "", RegistryValueOptions.DoNotExpandEnvironmentNames) ?? "").ToString();
                var entries = current.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();
                bool exists = entries.Any(e => e.TrimEnd('\\').Equals(NssmDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
                if (!exists)
                {
                    entries.Add(NssmDir);
                    key.SetValue("Path", string.Join(";", entries), RegistryValueKind.ExpandString);
                    try
                    {
                        UIntPtr result;
                        SendMessageTimeout((IntPtr)0xffff, 0x001A, UIntPtr.Zero, "Environment", 2, 5000, out result);
                    }
                    catch { }
                    log("[+] 已将 " + NssmDir + " 添加到系统环境变量 PATH");
                }
                else
                {
                    log("[=] 系统环境变量 PATH 已包含 " + NssmDir);
                }
            }
        }

        private static bool IsServiceInstalled()
        {
            return ServiceController.GetServices()
                .Any(s => s.ServiceName.Equals(ServiceName, StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsServiceRunning()
        {
            var svc = ServiceController.GetServices()
                .FirstOrDefault(s => s.ServiceName.Equals(ServiceName, StringComparison.OrdinalIgnoreCase));
            if (svc == null) return false;
            bool running = svc.Status != ServiceControllerStatus.Stopped;
            svc.Dispose();
            return running;
        }

        private static void EnsureNssmExists()
        {
            if (!File.Exists(NssmExe))
                throw new Exception("未找到 " + NssmExe + "，请先执行「一键安装部署」。");
        }

        private static void RunNssm(string args, Action<string> log, bool throwOnError)
        {
            var psi = new ProcessStartInfo
            {
                FileName = NssmExe,
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (var proc = Process.Start(psi))
            {
                string stdout = proc.StandardOutput.ReadToEnd();
                string stderr = proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                string combined = (stdout + "\n" + stderr).Replace("\0", "").Trim();
                if (!string.IsNullOrEmpty(combined))
                {
                    foreach (var line in combined.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        log("    [nssm] " + line.Trim());
                    }
                }
                if (throwOnError && proc.ExitCode != 0)
                {
                    throw new Exception(string.Format("nssm {0} 执行失败 (退出码 {1})", args, proc.ExitCode));
                }
            }
        }

        private static string RunProcessCapture(string fileName, string args, int timeoutMs)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (var proc = Process.Start(psi))
            {
                string stdout = proc.StandardOutput.ReadToEnd();
                string stderr = proc.StandardError.ReadToEnd();
                proc.WaitForExit(timeoutMs);
                return string.IsNullOrWhiteSpace(stdout) ? stderr : stdout;
            }
        }

        private static void DownloadFile(string url, string outFile, Action<string> log)
        {
            log("[*] 下载: " + url);
            string curl = Path.Combine(Environment.SystemDirectory, "curl.exe");
            if (File.Exists(curl))
            {
                var psi = new ProcessStartInfo
                {
                    FileName = curl,
                    Arguments = string.Format("-fSL --ssl-no-revoke --connect-timeout 15 --retry 3 --retry-delay 2 \"{0}\" -o \"{1}\"", url, outFile),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true
                };
                using (var proc = Process.Start(psi))
                {
                    string err = proc.StandardError.ReadToEnd();
                    proc.WaitForExit();
                    if (proc.ExitCode == 0) return;
                    log("[!] curl 失败，回退到内置下载器: " + err.Trim());
                }
            }

            using (var wc = new WebClient())
            {
                wc.Headers.Add("User-Agent", "DDNS-Go.Windows");
                wc.DownloadFile(url, outFile);
            }
        }

        private static void TryDeleteFile(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        private static void TryDeleteDirectory(string path, Action<string> log)
        {
            try
            {
                if (Directory.Exists(path)) Directory.Delete(path, true);
            }
            catch (Exception ex)
            {
                if (log != null) log("[!] 清理目录失败 (" + path + "): " + ex.Message);
            }
        }
    }
}
