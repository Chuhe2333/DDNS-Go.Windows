using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DdnsGoWindows
{
    internal sealed class RoundedPanel : Panel
    {
        public int CornerRadius { get; set; }
        public Color BorderColor { get; set; }
        public Color FillColor { get; set; }

        public RoundedPanel()
        {
            CornerRadius = 10;
            BorderColor = Color.FromArgb(226, 232, 240);
            FillColor = Color.White;
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = CreateRoundRect(rect, CornerRadius))
            using (var fill = new SolidBrush(FillColor))
            using (var pen = new Pen(BorderColor, 1f))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(pen, path);
            }
        }

        public static GraphicsPath CreateRoundRect(Rectangle r, int radius)
        {
            int d = Math.Max(2, radius * 2);
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class FluentButton : Control
    {
        public int CornerRadius { get; set; }
        public Color NormalBack { get; set; }
        public Color HoverBack { get; set; }
        public Color PressedBack { get; set; }
        public Color DisabledBack { get; set; }
        public Color NormalFore { get; set; }
        public Color DisabledFore { get; set; }
        public Color BorderColor { get; set; }

        private bool _hover;
        private bool _pressed;

        public FluentButton()
        {
            CornerRadius = 8;
            NormalBack = Color.White;
            HoverBack = Color.FromArgb(241, 245, 249);
            PressedBack = Color.FromArgb(226, 232, 240);
            DisabledBack = Color.FromArgb(241, 245, 249);
            NormalFore = Color.FromArgb(30, 41, 59);
            DisabledFore = Color.FromArgb(148, 163, 184);
            BorderColor = Color.FromArgb(203, 213, 225);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            Color bg = !Enabled ? DisabledBack : (_pressed ? PressedBack : (_hover ? HoverBack : NormalBack));
            Color fg = !Enabled ? DisabledFore : NormalFore;

            using (var path = RoundedPanel.CreateRoundRect(rect, CornerRadius))
            using (var fill = new SolidBrush(bg))
            {
                e.Graphics.FillPath(fill, path);
                if (BorderColor.A > 0)
                {
                    using (var pen = new Pen(Enabled ? BorderColor : Color.FromArgb(226, 232, 240), 1f))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            }

            TextRenderer.DrawText(e.Graphics, Text, Font, rect, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    internal sealed class StatusPill : Control
    {
        public Color PillBack { get; set; }
        public Color PillFore { get; set; }
        public Color DotColor { get; set; }
        public float DpiScale { get; set; }

        public StatusPill()
        {
            DpiScale = 1f;
            PillBack = Color.FromArgb(241, 245, 249);
            PillFore = Color.FromArgb(100, 116, 139);
            DotColor = Color.FromArgb(148, 163, 184);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = Math.Max(4, (Height - 2) / 2);
            using (var path = RoundedPanel.CreateRoundRect(rect, radius))
            using (var fill = new SolidBrush(PillBack))
            {
                e.Graphics.FillPath(fill, path);
            }

            int dotSize = Math.Max(6, (int)Math.Round(8 * DpiScale));
            int dotX = (int)Math.Round(12 * DpiScale);
            int dotY = (Height - dotSize) / 2;
            using (var dotBrush = new SolidBrush(DotColor))
            {
                e.Graphics.FillEllipse(dotBrush, dotX, dotY, dotSize, dotSize);
            }

            int textX = dotX + dotSize + (int)Math.Round(6 * DpiScale);
            var textRect = new Rectangle(textX, 0, Width - textX - (int)Math.Round(8 * DpiScale), Height);
            TextRenderer.DrawText(e.Graphics, Text, Font, textRect, PillFore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    public sealed class MainForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly float _dpi;
        private bool _isBusy;

        private StatusPill _statusPill;
        private Label _lblArchValue;
        private Label _lblVersionValue;
        private Label _lblPathValue;
        private Label _lblConfigValue;

        private FluentButton _btnDeploy;
        private FluentButton _btnUpdate;
        private FluentButton _btnOpenWeb;
        private FluentButton _btnRemove;

        private FluentButton _btnStart;
        private FluentButton _btnStop;
        private FluentButton _btnRestart;
        private FluentButton _btnNssmEdit;

        private FluentButton _btnEditConfig;
        private FluentButton _btnOpenDir;
        private FluentButton _btnOpenDocs;
        private FluentButton _btnRefreshStatus;
        private FluentButton _btnClearLog;

        private TextBox _txtLog;

        public MainForm()
        {
            using (var g = CreateGraphics())
            {
                _dpi = g.DpiX / 96f;
            }
            if (_dpi < 1f) _dpi = 1f;

            InitializeUi();
            Load += (s, e) =>
            {
                Task.Run(() => ServiceManager.EnsureStartMenuShortcut(Log));
                RefreshStatusAsync();
            };
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _dpi);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int cornerPref = 2;
                DwmSetWindowAttribute(Handle, 33, ref cornerPref, sizeof(int));
                int captionColor = ColorTranslator.ToWin32(Color.FromArgb(243, 246, 250));
                DwmSetWindowAttribute(Handle, 35, ref captionColor, sizeof(int));
            }
            catch { }
        }

        private void InitializeUi()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = "DDNS-Go.Windows";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(S(740), S(680));
            BackColor = Color.FromArgb(243, 246, 250);
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application; }
            catch { Icon = SystemIcons.Application; }

            int pad = S(18);
            int cardW = ClientSize.Width - pad * 2;
            int colValX = S(116);
            int y = S(16);

            // Header Card
            var headerCard = new RoundedPanel
            {
                Location = new Point(pad, y),
                Size = new Size(cardW, S(78)),
                CornerRadius = S(12)
            };
            var lblTitle = new Label
            {
                Text = "DDNS-Go.Windows",
                Font = new Font("Microsoft YaHei UI", 13.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(S(20), S(12))
            };
            var lblSub = new Label
            {
                Text = "Windows 端 DDNS-Go + NSSM 系统服务一键部署工具（自动识别 AMD64/ARM64，在线拉取最新版）",
                Font = new Font("Microsoft YaHei UI", 8.5f),
                ForeColor = Color.FromArgb(100, 116, 139),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(S(20), S(46))
            };
            _statusPill = new StatusPill
            {
                Text = "检测中",
                DpiScale = _dpi,
                Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold),
                Size = new Size(S(112), S(30)),
                Location = new Point(cardW - S(130), S(24))
            };
            headerCard.Controls.AddRange(new Control[] { lblTitle, lblSub, _statusPill });
            Controls.Add(headerCard);
            y += headerCard.Height + S(12);

            // Status Card
            var statusCard = new RoundedPanel
            {
                Location = new Point(pad, y),
                Size = new Size(cardW, S(132)),
                CornerRadius = S(12)
            };
            var l1 = new Label { Text = "系统架构", Location = new Point(S(20), S(16)), AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139), BackColor = Color.Transparent };
            _lblArchValue = new Label { Text = ServiceManager.GetArchInfo().Label, Location = new Point(colValX, S(16)), AutoSize = true, ForeColor = Color.FromArgb(15, 23, 42), BackColor = Color.Transparent };

            var l2 = new Label { Text = "内核版本", Location = new Point(S(20), S(45)), AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139), BackColor = Color.Transparent };
            _lblVersionValue = new Label { Text = "检测中...", Location = new Point(colValX, S(45)), AutoSize = true, ForeColor = Color.FromArgb(15, 23, 42), BackColor = Color.Transparent };

            var l3 = new Label { Text = "安装目录", Location = new Point(S(20), S(74)), AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139), BackColor = Color.Transparent };
            _lblPathValue = new Label { Text = ServiceManager.InstallDir, Location = new Point(colValX, S(74)), AutoSize = true, ForeColor = Color.FromArgb(15, 23, 42), BackColor = Color.Transparent };

            var l4 = new Label { Text = "配置文件", Location = new Point(S(20), S(103)), AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139), BackColor = Color.Transparent };
            _lblConfigValue = new Label { Text = "检测中...", Location = new Point(colValX, S(103)), AutoSize = true, ForeColor = Color.FromArgb(15, 23, 42), BackColor = Color.Transparent };

            _btnRefreshStatus = new FluentButton
            {
                Text = "刷新状态",
                Location = new Point(cardW - S(100), S(14)),
                Size = new Size(S(82), S(30)),
                CornerRadius = S(7)
            };
            _btnRefreshStatus.Click += (s, e) => RefreshStatusAsync();

            statusCard.Controls.AddRange(new Control[]
            {
                l1, _lblArchValue, l2, _lblVersionValue, l3, _lblPathValue, l4, _lblConfigValue, _btnRefreshStatus
            });
            Controls.Add(statusCard);
            y += statusCard.Height + S(12);

            // Row 1: Deploy / Update / Open WebUI / Remove
            int gap = S(10);
            int btnH = S(40);
            int wDeploy = S(200);
            int wUpdate = S(162);
            int wWeb = S(178);
            int wRemove = cardW - wDeploy - wUpdate - wWeb - gap * 3;

            _btnDeploy = new FluentButton
            {
                Text = "一键安装部署",
                Location = new Point(pad, y),
                Size = new Size(wDeploy, btnH),
                CornerRadius = S(8),
                NormalBack = Color.FromArgb(13, 148, 136),
                HoverBack = Color.FromArgb(15, 118, 110),
                PressedBack = Color.FromArgb(17, 94, 89),
                DisabledBack = Color.FromArgb(153, 246, 228),
                NormalFore = Color.White,
                DisabledFore = Color.White,
                BorderColor = Color.Transparent,
                Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold)
            };
            _btnDeploy.Click += (s, e) => RunTaskAsync("一键安装部署", ServiceManager.Deploy);

            _btnUpdate = new FluentButton
            {
                Text = "更新 ddns-go",
                Location = new Point(pad + wDeploy + gap, y),
                Size = new Size(wUpdate, btnH),
                CornerRadius = S(8)
            };
            _btnUpdate.Click += (s, e) => RunTaskAsync("更新 ddns-go", ServiceManager.UpdateCore);

            _btnOpenWeb = new FluentButton
            {
                Text = "打开管理面板 (:9876)",
                Location = new Point(pad + wDeploy + wUpdate + gap * 2, y),
                Size = new Size(wWeb, btnH),
                CornerRadius = S(8),
                NormalFore = Color.FromArgb(15, 118, 110),
                BorderColor = Color.FromArgb(94, 234, 212)
            };
            _btnOpenWeb.Click += (s, e) => OpenUrlSafe(ServiceManager.WebUiUrl);

            _btnRemove = new FluentButton
            {
                Text = "卸载服务",
                Location = new Point(pad + wDeploy + wUpdate + wWeb + gap * 3, y),
                Size = new Size(wRemove, btnH),
                CornerRadius = S(8),
                NormalBack = Color.White,
                HoverBack = Color.FromArgb(254, 242, 242),
                PressedBack = Color.FromArgb(254, 226, 226),
                NormalFore = Color.FromArgb(185, 28, 28),
                BorderColor = Color.FromArgb(252, 165, 165)
            };
            _btnRemove.Click += (s, e) => OnRemoveClick();

            Controls.AddRange(new Control[] { _btnDeploy, _btnUpdate, _btnOpenWeb, _btnRemove });
            y += btnH + S(10);

            // Row 2: Service Control
            int qW = (cardW - gap * 3) / 4;
            int qLast = cardW - qW * 3 - gap * 3;
            int subH = S(36);

            _btnStart = new FluentButton { Text = "启动服务", Location = new Point(pad, y), Size = new Size(qW, subH), CornerRadius = S(7) };
            _btnStart.Click += (s, e) => RunTaskAsync("启动服务", ServiceManager.StartService);

            _btnStop = new FluentButton { Text = "停止服务", Location = new Point(pad + qW + gap, y), Size = new Size(qW, subH), CornerRadius = S(7) };
            _btnStop.Click += (s, e) => RunTaskAsync("停止服务", ServiceManager.StopService);

            _btnRestart = new FluentButton { Text = "重启服务", Location = new Point(pad + (qW + gap) * 2, y), Size = new Size(qW, subH), CornerRadius = S(7) };
            _btnRestart.Click += (s, e) => RunTaskAsync("重启服务", ServiceManager.RestartService);

            _btnNssmEdit = new FluentButton { Text = "NSSM 服务设置", Location = new Point(pad + (qW + gap) * 3, y), Size = new Size(qLast, subH), CornerRadius = S(7) };
            _btnNssmEdit.Click += (s, e) =>
            {
                try { ServiceManager.OpenNssmEdit(Log); }
                catch (Exception ex) { Log("[错误] " + ex.Message); }
            };

            Controls.AddRange(new Control[] { _btnStart, _btnStop, _btnRestart, _btnNssmEdit });
            y += subH + S(10);

            // Row 3: Quick Tools (3 equal buttons)
            int tW = (cardW - gap * 2) / 3;
            int tLast = cardW - tW * 2 - gap * 2;

            _btnEditConfig = new FluentButton { Text = "编辑 ddns_go_config.yaml", Location = new Point(pad, y), Size = new Size(tW, subH), CornerRadius = S(7) };
            _btnEditConfig.Click += (s, e) => OpenFileSafe(ServiceManager.ConfigFile);

            _btnOpenDir = new FluentButton { Text = "打开安装目录", Location = new Point(pad + tW + gap, y), Size = new Size(tW, subH), CornerRadius = S(7) };
            _btnOpenDir.Click += (s, e) => OpenDirSafe(ServiceManager.InstallDir);

            _btnOpenDocs = new FluentButton { Text = "ddns-go 官方文档", Location = new Point(pad + (tW + gap) * 2, y), Size = new Size(tLast, subH), CornerRadius = S(7) };
            _btnOpenDocs.Click += (s, e) => OpenUrlSafe("https://github.com/jeessy2/ddns-go");

            Controls.AddRange(new Control[] { _btnEditConfig, _btnOpenDir, _btnOpenDocs });
            y += subH + S(14);

            // Dark Terminal Log Card
            var logCard = new RoundedPanel
            {
                Location = new Point(pad, y),
                Size = new Size(cardW, ClientSize.Height - y - pad),
                CornerRadius = S(12),
                FillColor = Color.FromArgb(22, 27, 34),
                BorderColor = Color.FromArgb(48, 54, 61)
            };

            var lblLogTitle = new Label
            {
                Text = "操作日志",
                Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(139, 148, 158),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(S(16), S(10))
            };

            _btnClearLog = new FluentButton
            {
                Text = "清空",
                Location = new Point(cardW - S(68), S(7)),
                Size = new Size(S(54), S(24)),
                CornerRadius = S(5),
                Font = new Font("Microsoft YaHei UI", 8f),
                NormalBack = Color.FromArgb(33, 38, 45),
                HoverBack = Color.FromArgb(48, 54, 61),
                PressedBack = Color.FromArgb(60, 68, 76),
                NormalFore = Color.FromArgb(180, 190, 200),
                BorderColor = Color.FromArgb(48, 54, 61)
            };
            _btnClearLog.Click += (s, e) => _txtLog.Clear();

            _txtLog = new TextBox
            {
                Location = new Point(S(14), S(36)),
                Size = new Size(cardW - S(28), logCard.Height - S(48)),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(22, 27, 34),
                ForeColor = Color.FromArgb(201, 209, 217),
                Font = new Font("Consolas", 9f),
                BorderStyle = BorderStyle.None
            };

            logCard.Controls.AddRange(new Control[] { lblLogTitle, _btnClearLog, _txtLog });
            Controls.Add(logCard);
        }

        private async void RefreshStatusAsync()
        {
            var snap = await Task.Run(() => ServiceManager.GetStatusSnapshot());
            _lblVersionValue.Text = snap.CoreVersion;
            _lblConfigValue.Text = snap.ConfigExists
                ? ServiceManager.ConfigFile + " (已存在)"
                : "首次打开 http://127.0.0.1:9876 保存配置后自动生成";

            if (snap.ServiceState == "运行中")
                SetStatus("运行中", Color.FromArgb(21, 128, 61), Color.FromArgb(220, 252, 231), Color.FromArgb(34, 197, 94));
            else if (snap.ServiceState == "已停止")
                SetStatus("已停止", Color.FromArgb(180, 83, 9), Color.FromArgb(254, 243, 199), Color.FromArgb(245, 158, 11));
            else
                SetStatus(snap.ServiceState, Color.FromArgb(100, 116, 139), Color.FromArgb(241, 245, 249), Color.FromArgb(148, 163, 184));
        }

        private async void RunTaskAsync(string taskName, Action<Action<string>> action)
        {
            if (_isBusy) return;
            _isBusy = true;
            SetButtonsEnabled(false);
            SetStatus("执行中...", Color.FromArgb(15, 118, 110), Color.FromArgb(204, 251, 241), Color.FromArgb(20, 184, 166));

            try
            {
                await Task.Run(() => action(Log));
            }
            catch (Exception ex)
            {
                Log("[错误] " + taskName + " 失败: " + ex.Message);
            }
            finally
            {
                _isBusy = false;
                SetButtonsEnabled(true);
                RefreshStatusAsync();
            }
        }

        private void OnRemoveClick()
        {
            if (_isBusy) return;
            var res = MessageBox.Show(
                "确认卸载 DDNS-Go 系统服务吗？\n\n点击「是」：卸载服务并删除 DDNS-Go 安装目录与开始菜单快捷方式\n点击「否」：仅卸载服务（保留配置文件与程序目录）\n点击「取消」：放弃操作",
                "卸载确认",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Warning);

            if (res == DialogResult.Cancel) return;
            bool cleanAll = (res == DialogResult.Yes);
            RunTaskAsync("卸载服务", log => ServiceManager.RemoveService(cleanAll, log));
        }

        private void OpenFileSafe(string path)
        {
            if (!File.Exists(path))
            {
                Log("[!] 配置文件尚未生成，请先打开管理面板 " + ServiceManager.WebUiUrl + " 保存一次配置。");
                return;
            }
            try { Process.Start("notepad.exe", "\"" + path + "\""); }
            catch (Exception ex) { Log("[错误] 打开文件失败: " + ex.Message); }
        }

        private void OpenDirSafe(string dir)
        {
            if (!Directory.Exists(dir))
            {
                Log("[!] 目录不存在: " + dir);
                return;
            }
            try { Process.Start("explorer.exe", "\"" + dir + "\""); }
            catch (Exception ex) { Log("[错误] 打开目录失败: " + ex.Message); }
        }

        private void OpenUrlSafe(string url)
        {
            try { Process.Start(url); }
            catch (Exception ex) { Log("[错误] 打开浏览器失败: " + ex.Message); }
        }

        private void SetButtonsEnabled(bool enabled)
        {
            _btnDeploy.Enabled = enabled;
            _btnUpdate.Enabled = enabled;
            _btnRemove.Enabled = enabled;
            _btnStart.Enabled = enabled;
            _btnStop.Enabled = enabled;
            _btnRestart.Enabled = enabled;
            _btnNssmEdit.Enabled = enabled;
            _btnRefreshStatus.Enabled = enabled;
        }

        private void SetStatus(string text, Color fg, Color bg, Color dot)
        {
            _statusPill.Text = text;
            _statusPill.PillFore = fg;
            _statusPill.PillBack = bg;
            _statusPill.DotColor = dot;
            _statusPill.Invalidate();
        }

        private void Log(string message)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(Log), message);
                return;
            }
            string line = string.Format("[{0}] {1}{2}", DateTime.Now.ToString("HH:mm:ss"), message, Environment.NewLine);
            _txtLog.AppendText(line);
        }
    }
}
