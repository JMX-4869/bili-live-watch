// BiliLiveWatch - 界面程序（WinForms，自绘控件 / 无边框圆角窗口）
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace BiliLiveWatch
{
    // ------------------------------------------------------------ 视觉常量

    internal static class Ui
    {
        public static readonly Color Bg = Color.FromArgb(243, 245, 249);
        public static readonly Color Card = Color.White;
        public static readonly Color CardBorder = Color.FromArgb(234, 237, 243);
        public static readonly Color Field = Color.FromArgb(247, 248, 251);
        public static readonly Color FieldBorder = Color.FromArgb(227, 231, 239);
        public static readonly Color Text = Color.FromArgb(29, 33, 41);
        public static readonly Color Sub = Color.FromArgb(123, 132, 148);
        public static readonly Color Hint = Color.FromArgb(168, 175, 188);
        public static readonly Color Pink = Color.FromArgb(251, 114, 153);
        public static readonly Color PinkHover = Color.FromArgb(252, 138, 171);
        public static readonly Color PinkPress = Color.FromArgb(232, 90, 132);
        public static readonly Color PinkSoft = Color.FromArgb(255, 232, 240);
        public static readonly Color Ok = Color.FromArgb(0, 180, 42);
        public static readonly Color Warn = Color.FromArgb(255, 125, 0);
        public static readonly Color Err = Color.FromArgb(245, 63, 63);
        public static readonly Color Line = Color.FromArgb(238, 241, 246);

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (radius <= 0) { p.AddRectangle(r); return p; }
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static readonly Font Base = new Font("Microsoft YaHei UI", 9F);
        public static readonly Font Small = new Font("Microsoft YaHei UI", 8.25F);
        public static readonly Font Bold = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
        public static readonly Font Section = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
        public static readonly Font Title = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold);
    }

    // ------------------------------------------------------------ 圆角卡片

    internal class Card : Panel
    {
        public int Radius = 12;
        public Card()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Bg;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Ui.Round(r, Radius))
            {
                using (SolidBrush b = new SolidBrush(Ui.Card)) e.Graphics.FillPath(b, p);
                using (Pen pen = new Pen(Ui.CardBorder)) e.Graphics.DrawPath(pen, p);
            }
            base.OnPaint(e);
        }
    }

    // ------------------------------------------------------------ 圆角按钮

    internal class RoundedButton : Control
    {
        public Color FillColor = Color.White;
        public Color HoverColor = Color.FromArgb(248, 250, 253);
        public Color PressColor = Color.FromArgb(240, 243, 248);
        public Color TextColor = Ui.Text;
        public Color BorderColor = Ui.FieldBorder;
        public int Radius = 9;
        public bool DrawBorder = true;

        private bool _hover, _press;

        public RoundedButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = Ui.Base;
            BackColor = Ui.Card;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _press = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _press = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color fill = !Enabled ? Color.FromArgb(240, 242, 246)
                        : _press ? PressColor
                        : _hover ? HoverColor : FillColor;
            Color txt = !Enabled ? Ui.Hint : TextColor;

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Ui.Round(r, Radius))
            {
                using (SolidBrush b = new SolidBrush(fill)) e.Graphics.FillPath(b, p);
                if (DrawBorder)
                    using (Pen pen = new Pen(BorderColor)) e.Graphics.DrawPath(pen, p);
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, r, txt,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    // ------------------------------------------------------------ 输入框

    internal class Field : Panel
    {
        public readonly TextBox Box;
        private bool _focus;

        public Field(string cue)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Card;
            Box = new TextBox();
            Box.BorderStyle = BorderStyle.None;
            Box.Font = new Font("Microsoft YaHei UI", 10F);
            Box.BackColor = Ui.Field;
            Box.ForeColor = Ui.Text;
            Box.Location = new Point(11, 8);
            Box.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            Controls.Add(Box);
            if (cue != null) Box.HandleCreated += delegate { Native.Cue(Box.Handle, cue); };
            Box.GotFocus += delegate { _focus = true; Invalidate(); };
            Box.LostFocus += delegate { _focus = false; Invalidate(); };
            Resize += delegate { Box.Width = Width - 22; };
        }

        public override string Text
        {
            get { return Box.Text; }
            set { Box.Text = value; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Ui.Round(r, 8))
            {
                using (SolidBrush b = new SolidBrush(Ui.Field)) e.Graphics.FillPath(b, p);
                using (Pen pen = new Pen(_focus ? Ui.Pink : Ui.FieldBorder)) e.Graphics.DrawPath(pen, p);
            }
            base.OnPaint(e);
        }
    }

    // ------------------------------------------------------------ 勾选标签

    internal class CheckPill : Control
    {
        private bool _checked;

        public CheckPill(string text)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Text = text;
            Font = Ui.Base;
            Cursor = Cursors.Hand;
            BackColor = Ui.Card;
            Height = 22;
            Width = 18 + 6 + TextRenderer.MeasureText(text, Font).Width + 6;
        }

        public bool Checked
        {
            get { return _checked; }
            set { if (_checked != value) { _checked = value; Invalidate(); OnCheckedChanged(); } }
        }

        public event EventHandler CheckedChanged;
        private void OnCheckedChanged() { if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); }

        protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle box = new Rectangle(0, (Height - 18) / 2, 18, 18);
            using (GraphicsPath p = Ui.Round(box, 6))
            {
                using (SolidBrush b = new SolidBrush(_checked ? Ui.Pink : Color.White)) e.Graphics.FillPath(b, p);
                using (Pen pen = new Pen(_checked ? Ui.Pink : Color.FromArgb(214, 219, 229))) e.Graphics.DrawPath(pen, p);
            }
            if (_checked)
            {
                using (Pen pen = new Pen(Color.White, 2f))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    e.Graphics.DrawLines(pen, new Point[]
                    {
                        new Point(box.X + 4, box.Y + 9),
                        new Point(box.X + 8, box.Y + 13),
                        new Point(box.X + 14, box.Y + 5)
                    });
                }
            }
            Rectangle tr = new Rectangle(box.Right + 6, 0, Width - box.Right - 6, Height);
            TextRenderer.DrawText(e.Graphics, Text, Font, tr, Ui.Sub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    // ------------------------------------------------------------ 状态胶囊

    internal enum LiveState { Idle, Offline, Live, Error }

    internal class StatusPill : Control
    {
        public LiveState State = LiveState.Idle;

        public StatusPill()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            BackColor = Ui.Card;
            Height = 26;
        }

        public void Set(LiveState s, string text)
        {
            State = s;
            Text = text;
            Width = TextRenderer.MeasureText(text, Font).Width + 34;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg, fg, dot;
            switch (State)
            {
                case LiveState.Live: bg = Ui.PinkSoft; fg = Color.FromArgb(226, 66, 122); dot = Ui.Pink; break;
                case LiveState.Error: bg = Color.FromArgb(255, 237, 236); fg = Ui.Err; dot = Ui.Err; break;
                case LiveState.Offline: bg = Color.FromArgb(238, 240, 245); fg = Ui.Sub; dot = Color.FromArgb(184, 191, 204); break;
                default: bg = Color.FromArgb(238, 240, 245); fg = Ui.Sub; dot = Color.FromArgb(184, 191, 204); break;
            }
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Ui.Round(r, Height / 2))
                using (SolidBrush b = new SolidBrush(bg)) e.Graphics.FillPath(b, p);

            using (SolidBrush b = new SolidBrush(dot))
                e.Graphics.FillEllipse(b, 11, (Height - 7) / 2, 7, 7);

            TextRenderer.DrawText(e.Graphics, Text, Font,
                new Rectangle(22, 0, Width - 26, Height), fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    // ------------------------------------------------------------ 头部

    internal class Header : Control
    {
        public Action OnMinimize;
        public Action OnClose;
        private bool _hoverMin, _hoverClose;

        public Header()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Pink;
            Cursor = Cursors.Default;
        }

        private Rectangle MinRect { get { return new Rectangle(Width - 82, 20, 28, 24); } }
        private Rectangle CloseRect { get { return new Rectangle(Width - 48, 20, 28, 24); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width, Height);
            using (LinearGradientBrush b = new LinearGradientBrush(r,
                       Color.FromArgb(251, 114, 153), Color.FromArgb(255, 149, 180), 12f))
                e.Graphics.FillRectangle(b, r);

            // 右上角一圈柔光
            using (GraphicsPath glow = new GraphicsPath())
            {
                glow.AddEllipse(Width - 190, -120, 260, 260);
                using (PathGradientBrush pb = new PathGradientBrush(glow))
                {
                    pb.CenterColor = Color.FromArgb(46, 255, 255, 255);
                    pb.SurroundColors = new Color[] { Color.FromArgb(0, 255, 255, 255) };
                    e.Graphics.FillPath(pb, glow);
                }
            }

            TextRenderer.DrawText(e.Graphics, "B站开播监视器", Ui.Title,
                new Rectangle(22, 18, Width - 120, 30), Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(e.Graphics, "检测到开播 · 自动用电脑客户端打开直播间", Ui.Small,
                new Rectangle(23, 50, Width - 120, 20), Color.FromArgb(235, 255, 255, 255),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            DrawGlyph(e.Graphics, MinRect, _hoverMin, false);
            DrawGlyph(e.Graphics, CloseRect, _hoverClose, true);
        }

        private void DrawGlyph(Graphics g, Rectangle r, bool hover, bool isClose)
        {
            if (hover)
                using (GraphicsPath p = Ui.Round(r, 7))
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(isClose ? 70 : 46, 255, 255, 255)))
                        g.FillPath(b, p);
            using (Pen pen = new Pen(Color.White, 1.6f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                if (isClose)
                {
                    g.DrawLine(pen, r.X + 10, r.Y + 8, r.Right - 10, r.Y + 16);
                    g.DrawLine(pen, r.Right - 10, r.Y + 8, r.X + 10, r.Y + 16);
                }
                else
                {
                    g.DrawLine(pen, r.X + 10, r.Y + 16, r.Right - 10, r.Y + 16);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool hm = MinRect.Contains(e.Location);
            bool hc = CloseRect.Contains(e.Location);
            if (hm != _hoverMin || hc != _hoverClose)
            {
                _hoverMin = hm; _hoverClose = hc;
                Cursor = (hm || hc) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { _hoverMin = _hoverClose = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (MinRect.Contains(e.Location)) { if (OnMinimize != null) OnMinimize(); return; }
            if (CloseRect.Contains(e.Location)) { if (OnClose != null) OnClose(); return; }
            Native.Drag(this);
            base.OnMouseDown(e);
        }
    }

    // ------------------------------------------------------------ 日志项

    internal class LogItem
    {
        public string Text;
        public string Level;
        public override string ToString() { return Text; }
    }

    // ------------------------------------------------------------ 主窗口

    internal class MainForm : Form
    {
        private readonly Config _cfg;
        private Monitor _mon;
        private System.Windows.Forms.Timer _timer;
        private int _countdown;
        private int _lastStatus = -1;
        private bool _openDone;
        private bool _busy;
        private bool _loadingUi;
        private bool _reallyExit;

        private Field _txtUid, _txtClient, _txtInterval;
        private CheckPill _chkToast, _chkNotifyOnly, _chkAutoStart, _chkAutoMonitor;
        private RoundedButton _btnToggle, _btnTest, _btnCheck, _btnSave, _btnOpenCfg, _btnAutoRun, _btnCopy, _btnClear;
        private Label _lblLast, _lblWho;
        private StatusPill _pill;
        private ListBox _lstLog;
        private NotifyIcon _tray;
        private string _lastRoomText = "";

        public MainForm()
        {
            _cfg = Config.Load();
            _mon = new Monitor(_cfg, Log);

            Text = "B站开播监视器";
            Font = Ui.Base;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(480, 648);
            BackColor = Ui.Bg;
            DoubleBuffered = true;

            BuildUi();
            LoadToUi();
            BuildTray();

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 1000;
            _timer.Tick += OnTick;

            Log("提示：填好 UID 后点“开始监视”。检测到开播会自动用电脑客户端打开直播间。", "INFO");
            if (File.Exists(_cfg.ClientExe)) Log("已找到客户端：" + _cfg.ClientExe, "OK");
            else Log("没找到客户端，请在下面改路径：" + _cfg.ClientExe, "WARN");

            Shown += delegate
            {
                if (_cfg.AutoMonitor && _cfg.Uid > 0 && !_timer.Enabled)
                {
                    Log("已启用启动即监视（autoMonitor=1）", "INFO");
                    ToggleMonitor();
                }
            };
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; } // CS_DROPSHADOW
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.RoundWindow(this);
        }

        // ---------------------------------------------------- 布局

        private Label Caption(string text, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y);
            l.AutoSize = true;
            l.Font = Ui.Base;
            l.ForeColor = Ui.Sub;
            l.BackColor = Ui.Card;
            return l;
        }

        private Label SectionTitle(string text, int x, int y, Control parent)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y);
            l.AutoSize = true;
            l.Font = Ui.Section;
            l.ForeColor = Ui.Text;
            l.BackColor = Ui.Card;
            parent.Controls.Add(l);
            return l;
        }

        private RoundedButton Button(string text, int x, int y, int w, int h, bool primary, Control parent)
        {
            RoundedButton b = new RoundedButton();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            b.Font = primary ? Ui.Bold : Ui.Base;
            if (primary)
            {
                b.FillColor = Ui.Pink;
                b.HoverColor = Ui.PinkHover;
                b.PressColor = Ui.PinkPress;
                b.TextColor = Color.White;
                b.DrawBorder = false;
            }
            parent.Controls.Add(b);
            return b;
        }

        private void BuildUi()
        {
            // 头部
            Header header = new Header();
            header.Dock = DockStyle.Top;
            header.Height = 88;
            header.OnMinimize = delegate { WindowState = FormWindowState.Minimized; };
            header.OnClose = delegate { Close(); };
            Controls.Add(header);

            // ---- 卡片一：监视目标
            Card c1 = new Card();
            c1.Location = new Point(16, 100);
            c1.Size = new Size(448, 166);
            Controls.Add(c1);

            SectionTitle("监视目标", 16, 12, c1);

            Label l1 = Caption("主播 UID", 16, 46);
            c1.Controls.Add(l1);
            _txtUid = new Field("例如 507316149，也可粘贴空间链接");
            _txtUid.Location = new Point(86, 40);
            _txtUid.Size = new Size(178, 34);
            c1.Controls.Add(_txtUid);

            Label l2 = Caption("间隔", 278, 46);
            c1.Controls.Add(l2);
            _txtInterval = new Field("");
            _txtInterval.Location = new Point(318, 40);
            _txtInterval.Size = new Size(56, 34);
            c1.Controls.Add(_txtInterval);
            Label l2b = Caption("秒", 380, 46);
            c1.Controls.Add(l2b);

            Label l3 = Caption("客户端", 16, 90);
            c1.Controls.Add(l3);
            _txtClient = new Field("");
            _txtClient.Location = new Point(86, 84);
            _txtClient.Size = new Size(272, 34);
            c1.Controls.Add(_txtClient);
            RoundedButton browse = Button("浏览", 366, 84, 66, 34, false, c1);
            browse.Click += delegate
            {
                OpenFileDialog d = new OpenFileDialog();
                d.Filter = "客户端程序|*.exe";
                if (File.Exists(_txtClient.Text)) d.InitialDirectory = System.IO.Path.GetDirectoryName(_txtClient.Text);
                if (d.ShowDialog(this) == DialogResult.OK) _txtClient.Text = d.FileName;
            };

            _chkToast = new CheckPill("开播弹提示");
            _chkToast.Location = new Point(16, 130);
            c1.Controls.Add(_chkToast);

            _chkNotifyOnly = new CheckPill("只提示不打开");
            _chkNotifyOnly.Location = new Point(128, 130);
            c1.Controls.Add(_chkNotifyOnly);

            _chkAutoStart = new CheckPill("开机自启");
            _chkAutoStart.Location = new Point(244, 130);
            _chkAutoStart.CheckedChanged += delegate { if (_loadingUi) return; ApplyAutoStart(_chkAutoStart.Checked); };
            c1.Controls.Add(_chkAutoStart);

            _chkAutoMonitor = new CheckPill("启动即监视");
            _chkAutoMonitor.Location = new Point(330, 130);
            _chkAutoMonitor.CheckedChanged += delegate
            {
                if (_loadingUi) return;
                _cfg.AutoMonitor = _chkAutoMonitor.Checked;
                _cfg.Save();
                Log(_chkAutoMonitor.Checked ? "已开启：启动后自动开始监视" : "已关闭：启动后需手动点开始监视", "INFO");
            };
            c1.Controls.Add(_chkAutoMonitor);

            // ---- 卡片二：操作
            Card c2 = new Card();
            c2.Location = new Point(16, 278);
            c2.Size = new Size(448, 58);
            Controls.Add(c2);

            _btnToggle = Button("开始监视", 14, 11, 132, 36, true, c2);
            _btnToggle.Click += delegate { ToggleMonitor(); };

            _btnCheck = Button("查一次", 156, 11, 92, 36, false, c2);
            _btnCheck.Click += delegate { ManualCheck(); };

            _btnTest = Button("测试打开", 258, 11, 92, 36, false, c2);
            _btnTest.Click += delegate { TestOpen(); };

            _btnCopy = Button("复制链接", 360, 11, 74, 36, false, c2);
            _btnCopy.Enabled = false;
            _btnCopy.Click += delegate
            {
                if (_lastRoomText.Length > 0)
                {
                    try { Clipboard.SetText(_lastRoomText); Log("已复制：" + _lastRoomText, "OK"); }
                    catch { }
                }
            };

            // ---- 状态行
            _pill = new StatusPill();
            _pill.Location = new Point(16, 346);
            _pill.Set(LiveState.Idle, "未运行");
            Controls.Add(_pill);

            _lblWho = new Label();
            _lblWho.Location = new Point(16 + _pill.Width + 12, 350);
            _lblWho.AutoSize = true;
            _lblWho.Font = Ui.Base;
            _lblWho.ForeColor = Ui.Text;
            Controls.Add(_lblWho);

            _lblLast = new Label();
            _lblLast.Location = new Point(220, 351);
            _lblLast.AutoSize = true;
            _lblLast.Font = Ui.Small;
            _lblLast.ForeColor = Ui.Hint;
            Controls.Add(_lblLast);

            // ---- 卡片三：日志
            Card c3 = new Card();
            c3.Location = new Point(16, 382);
            c3.Size = new Size(448, 198);
            Controls.Add(c3);

            SectionTitle("运行日志", 16, 12, c3);
            _btnClear = Button("清空", 388, 9, 44, 24, false, c3);
            _btnClear.Font = Ui.Small;
            _btnClear.Click += delegate { _lstLog.Items.Clear(); };

            _lstLog = new ListBox();
            _lstLog.Location = new Point(12, 42);
            _lstLog.Size = new Size(424, 144);
            _lstLog.BorderStyle = BorderStyle.None;
            _lstLog.BackColor = Ui.Card;
            _lstLog.DrawMode = DrawMode.OwnerDrawFixed;
            _lstLog.ItemHeight = 19;
            _lstLog.Font = new Font("Consolas", 8.75F);
            _lstLog.HorizontalScrollbar = false;
            _lstLog.SelectionMode = SelectionMode.None;
            _lstLog.DrawItem += DrawLogItem;
            c3.Controls.Add(_lstLog);

            // ---- 底部
            _btnSave = Button("保存配置", 16, 596, 92, 32, false, this);
            _btnSave.Click += delegate
            {
                SaveFromUi();
                Log("配置已保存到注册表 HKCU\\" + Config.RegPath, "OK");
            };

            _btnOpenCfg = Button("导出配置", 114, 596, 96, 32, false, this);
            _btnOpenCfg.Click += delegate
            {
                SaveFromUi();
                SaveFileDialog d = new SaveFileDialog();
                d.Filter = "配置备份|*.ini";
                d.FileName = "BiliLiveWatch-config.ini";
                d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    try { _cfg.ExportIni(d.FileName); Log("配置已导出：" + d.FileName, "OK"); }
                    catch (Exception ex) { Log("导出失败：" + ex.Message, "ERR"); }
                }
            };

            _btnAutoRun = Button(LogButtonText(), 216, 596, 96, 32, false, this);
            _btnAutoRun.Click += delegate
            {
                _cfg.LogToFile = !_cfg.LogToFile;
                _cfg.Save();
                _btnAutoRun.Text = LogButtonText();
                Log(_cfg.LogToFile
                        ? "已开启运行日志：" + Config.LogPath
                        : "已关闭运行日志（界面里仍然能看到）", "INFO");
            };

            RoundedButton quit = Button("退出", 368, 596, 96, 32, false, this);
            quit.HoverColor = Color.FromArgb(255, 237, 236);
            quit.TextColor = Ui.Err;
            quit.BorderColor = Color.FromArgb(255, 224, 221);
            quit.Click += delegate { ReallyExit(); };
        }

        private void DrawLogItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _lstLog.Items.Count) return;
            LogItem it = _lstLog.Items[e.Index] as LogItem;
            if (it == null) return;
            e.Graphics.FillRectangle(new SolidBrush(Ui.Card), e.Bounds);
            Color c = Ui.Sub;
            if (it.Level == "OK") c = Ui.Ok;
            else if (it.Level == "WARN") c = Ui.Warn;
            else if (it.Level == "ERR") c = Ui.Err;
            else c = Color.FromArgb(96, 105, 122);
            TextRenderer.DrawText(e.Graphics, it.Text, e.Font, e.Bounds, c,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        private string LogButtonText() { return _cfg.LogToFile ? "日志：开" : "日志：关"; }

        private void LayoutStatus()
        {
            _lblWho.Left = 16 + _pill.Width + 12;
            _lblLast.Left = Math.Max(_lblWho.Left + _lblWho.Width + 8, 464 - _lblLast.Width);
            _lblWho.Top = 350;
            _lblLast.Top = 351;
        }

        private void BuildTray()
        {
            _tray = new NotifyIcon();
            try { _tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { try { _tray.Icon = SystemIcons.Information; } catch { } }

            _tray.Text = "B站开播监视器";
            _tray.Visible = true;
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("打开窗口", null, delegate { ShowFromTray(); });
            menu.Items.Add("立即查一次", null, delegate { ManualCheck(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, delegate { ReallyExit(); });
            _tray.ContextMenuStrip = menu;
            _tray.DoubleClick += delegate { ShowFromTray(); };
        }

        private void ShowFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void ReallyExit()
        {
            _reallyExit = true;
            _timer.Stop();
            if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_reallyExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                if (_tray != null)
                {
                    _tray.BalloonTipTitle = "还在后台监视";
                    _tray.BalloonTipText = "窗口已收起，检测到开播会自动打开直播间。双击托盘图标可打开窗口。";
                    try { _tray.ShowBalloonTip(3000); } catch { }
                }
                return;
            }
            base.OnFormClosing(e);
        }

        // ---------------------------------------------------- 配置读写

        private void LoadToUi()
        {
            _loadingUi = true;
            try
            {
                _txtUid.Text = _cfg.Uid > 0 ? _cfg.Uid.ToString(CultureInfo.InvariantCulture) : "";
                _txtClient.Text = _cfg.ClientExe;
                _txtInterval.Text = _cfg.IntervalSeconds.ToString(CultureInfo.InvariantCulture);
                _chkToast.Checked = _cfg.Toast;
                _chkNotifyOnly.Checked = _cfg.NotifyOnly;
                _chkAutoStart.Checked = _cfg.AutoStart;
                _chkAutoMonitor.Checked = _cfg.AutoMonitor;
            }
            finally { _loadingUi = false; }
        }

        private void SaveFromUi()
        {
            long uid;
            string uidText = _txtUid.Text.Trim();
            int q = uidText.IndexOfAny(new char[] { '?', '#' });
            if (q >= 0) uidText = uidText.Substring(0, q);
            StringBuilder digits = new StringBuilder();
            foreach (char c in uidText) if (char.IsDigit(c)) digits.Append(c);
            if (digits.Length > 0 && long.TryParse(digits.ToString(), out uid)) _cfg.Uid = uid;

            int iv;
            if (int.TryParse(_txtInterval.Text.Trim(), out iv) && iv >= 5) _cfg.IntervalSeconds = iv;
            if (_txtClient.Text.Trim().Length > 0) _cfg.ClientExe = _txtClient.Text.Trim().Trim('"');
            _cfg.Toast = _chkToast.Checked;
            _cfg.NotifyOnly = _chkNotifyOnly.Checked;
            _cfg.AutoStart = _chkAutoStart.Checked;
            _cfg.AutoMonitor = _chkAutoMonitor.Checked;
            _cfg.Save();
            _mon = new Monitor(_cfg, Log);
        }

        private void ApplyAutoStart(bool on)
        {
            SaveFromUi();
            string taskName = "BiliLiveWatch";
            try
            {
                Type t = Type.GetTypeFromProgID("Schedule.Service");
                if (t == null) { Log("系统不支持计划任务，无法设置开机自启", "ERR"); return; }
                dynamic service = Activator.CreateInstance(t);
                service.Connect();
                dynamic folder = service.GetFolder("\\");
                if (!on)
                {
                    try { folder.DeleteTask(taskName, 0); Log("已取消开机自启", "OK"); } catch { }
                    _cfg.AutoStart = false; _cfg.Save();
                    return;
                }
                dynamic task = service.NewTask(0);
                task.RegistrationInfo.Description = "B站开播监视器：登录后自动开始监视";
                dynamic action = task.Actions.Create(0);
                action.Path = Application.ExecutablePath;
                action.Arguments = "--minimized";
                action.WorkingDirectory = Config.AppDir;
                dynamic trigger = task.Triggers.Create(9);   // TASK_TRIGGER_LOGON
                trigger.Enabled = true;
                dynamic principal = task.Principal;
                principal.LogonType = 3;
                principal.RunLevel = 0;
                dynamic settings = task.Settings;
                settings.ExecutionTimeLimit = "PT0S";
                settings.DisallowStartIfOnBatteries = false;
                settings.StopIfGoingOnBatteries = false;
                folder.RegisterTaskDefinition(taskName, task, 6, null, null, 3, null);
                Log("已设置开机自启（任务名 BiliLiveWatch）", "OK");
                _cfg.AutoStart = true; _cfg.Save();
            }
            catch (Exception ex)
            {
                Log("设置开机自启失败：" + ex.Message, "ERR");
            }
        }

        // ---------------------------------------------------- 日志 / 提示

        private string _lastFileMessage = "";

        private void Log(string message, string level)
        {
            if (InvokeRequired) { try { BeginInvoke(new Action<string, string>(Log), message, level); } catch { } return; }
            LogItem item = new LogItem();
            item.Text = DateTime.Now.ToString("HH:mm:ss") + "   " + message;
            item.Level = level;
            _lstLog.Items.Add(item);
            while (_lstLog.Items.Count > 300) _lstLog.Items.RemoveAt(0);
            _lstLog.TopIndex = Math.Max(0, _lstLog.Items.Count - 1);

            if (!_cfg.LogToFile) return;
            try
            {
                // 例行状态（比如每 10 秒一次"未开播"）只在内容变化时记一行，不然一天就 1MB
                bool routine = (level == "INFO");
                if (routine && message == _lastFileMessage) return;
                _lastFileMessage = message;

                string path = Config.LogPath;
                try
                {
                    string dir = System.IO.Path.GetDirectoryName(path);
                    if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
                    System.IO.FileInfo fi = new System.IO.FileInfo(path);
                    if (fi.Exists && fi.Length > 512 * 1024)
                    {
                        System.IO.File.Copy(path, path + ".1", true);   // 只留一份上一代
                        System.IO.File.WriteAllText(path, "", new UTF8Encoding(false));
                    }
                }
                catch { }

                File.AppendAllText(path,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + level + "] " + message + Environment.NewLine,
                    new UTF8Encoding(false));
            }
            catch { }
        }

        private void Toast(string title, string message)
        {
            if (!_cfg.Toast) return;
            try
            {
                _tray.BalloonTipTitle = title;
                _tray.BalloonTipText = message;
                _tray.ShowBalloonTip(8000);
            }
            catch { }
        }

        // ---------------------------------------------------- 监视循环

        private void ToggleMonitor()
        {
            if (_timer.Enabled)
            {
                _timer.Stop();
                _btnToggle.Text = "开始监视";
                _btnToggle.FillColor = Ui.Pink;
                _btnToggle.HoverColor = Ui.PinkHover;
                _btnToggle.PressColor = Ui.PinkPress;
                _btnToggle.TextColor = Color.White;
                _pill.Set(LiveState.Idle, "未运行");
                _lblWho.Text = "";
                _lblLast.Text = "";
                LayoutStatus();
                Log("已停止监视", "INFO");
                return;
            }

            SaveFromUi();
            if (_cfg.Uid <= 0)
            {
                MessageBox.Show(this, "请先填写主播 UID。", "还没有 UID", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _lastStatus = -1;
            _openDone = false;
            _countdown = 0;
            _timer.Start();
            _btnToggle.Text = "停止监视";
            _btnToggle.FillColor = Color.FromArgb(94, 104, 122);
            _btnToggle.HoverColor = Color.FromArgb(112, 122, 140);
            _btnToggle.PressColor = Color.FromArgb(74, 84, 102);
            _pill.Set(LiveState.Idle, "监视中");
            LayoutStatus();
            Log("开始监视 UID=" + _cfg.Uid + "，每 " + _cfg.IntervalSeconds + " 秒查一次", "OK");
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (_busy) return;
            if (_countdown > 0)
            {
                _countdown--;
                if (_countdown == 0) return;
                _lblLast.Text = "下次查询 " + _countdown + "s";
                LayoutStatus();
                return;
            }
            _countdown = _cfg.IntervalSeconds;
            PollOnce(false);
        }

        private void ManualCheck()
        {
            SaveFromUi();
            if (_cfg.Uid <= 0)
            {
                MessageBox.Show(this, "请先填写主播 UID。", "还没有 UID", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            PollOnce(true);
        }

        private void PollOnce(bool manual)
        {
            if (_busy) return;
            _busy = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                LiveInfo info = _mon.Query();
                try { BeginInvoke(new Action<LiveInfo, bool>(HandleResult), info, manual); }
                catch { _busy = false; }
            });
        }

        private void HandleResult(LiveInfo info, bool manual)
        {
            try
            {
                _lblLast.Text = "最近查询 " + DateTime.Now.ToString("HH:mm:ss");
                LayoutStatus();

                if (!info.Ok)
                {
                    Log("查询失败：" + info.Error, "WARN");
                    _pill.Set(LiveState.Error, "查询失败");
                    LayoutStatus();
                    if (manual) MessageBox.Show(this, "查询失败：" + info.Error, "查询失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (info.RoomId <= 0)
                {
                    Log(info.Error.Length > 0 ? info.Error : "这个 UID 查不到直播间", "WARN");
                    _pill.Set(LiveState.Error, "无直播间");
                    LayoutStatus();
                    if (manual) MessageBox.Show(this, info.Error, "没有直播间", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                bool live = info.LiveStatus == 1;
                string title = info.Title.Length > 0 ? info.Title : "(无标题)";
                string who = info.Uname.Length > 0 ? info.Uname : "";
                _lastRoomText = "https://live.bilibili.com/" + info.RoomId;
                _btnCopy.Enabled = true;

                _pill.Set(live ? LiveState.Live : LiveState.Offline, live ? "直播中" : "未开播");
                if (who.Length > 10) who = who.Substring(0, 10) + "…";
                _lblWho.Text = (who.Length > 0 ? who + " · " : "") + "房间 " + info.RoomId;
                LayoutStatus();

                if (manual) Log("UID " + _cfg.Uid + (who.Length > 0 ? "（" + who + "）" : "") +
                                (live ? " 直播中" : " 未开播") + "  房间 " + info.RoomId + "  标题：" + title, "OK");

                if (live && _lastStatus != 1)
                {
                    Log("检测到开播！房间 " + info.RoomId + "  标题：" + title, "OK");
                    if (!_cfg.NotifyOnly)
                    {
                        Toast("B站开播提醒", title + "\n直播间：" + info.RoomId);
                        int roomId = (int)info.RoomId;
                        ThreadPool.QueueUserWorkItem(delegate
                        {
                            bool ok = _mon.OpenRoom(roomId);
                            try { BeginInvoke(new Action<bool>(delegate(bool r) { _openDone = r; _busy = false; }), ok); }
                            catch { _busy = false; }
                        });
                        return;
                    }
                    Toast("B站开播提醒", title + "\n直播间：" + info.RoomId + "\n（已设置为只提示）");
                }
                else if (!live && _lastStatus == 1)
                {
                    Log("已下播", "INFO");
                    _openDone = false;
                }
                else if (!live)
                {
                    Log("未开播  房间 " + info.RoomId + "  标题：" + title, "INFO");
                }
                else if (live && !_openDone && !_cfg.NotifyOnly)
                {
                    Log("仍在直播但还没打开过客户端，补开一次", "INFO");
                    int roomId = (int)info.RoomId;
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        bool ok = _mon.OpenRoom(roomId);
                        try { BeginInvoke(new Action<bool>(delegate(bool r) { _openDone = r; _busy = false; }), ok); }
                        catch { _busy = false; }
                    });
                    return;
                }

                _lastStatus = live ? 1 : 0;
            }
            finally
            {
                if (_busy) _busy = false;
            }
        }

        private void TestOpen()
        {
            SaveFromUi();
            _btnTest.Enabled = false;
            _btnTest.Text = "测试中…";
            Log("开始测试：打开直播间通道", "INFO");
            ThreadPool.QueueUserWorkItem(delegate
            {
                long room = 0;
                LiveInfo info = null;
                if (_cfg.Uid > 0)
                {
                    info = _mon.Query();
                    if (info.Ok && info.RoomId > 0) room = info.RoomId;
                }
                if (room <= 0) room = 1;
                bool ok = _mon.OpenRoom(room);
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        _btnTest.Enabled = true;
                        _btnTest.Text = "测试打开";
                        MessageBox.Show(this,
                            ok ? "通道正常，已经让客户端打开了直播间 " + room + "。"
                               : "没能打开直播间，请看下面日志里的提示。",
                            ok ? "测试成功" : "测试失败",
                            MessageBoxButtons.OK,
                            ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                    }));
                }
                catch { }
            });
        }
    }

    // ------------------------------------------------------------ Win32

    internal static class Native
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr handle);
        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateRoundRectRgn(int x1, int y1, int x2, int y2, int w, int h);
        [DllImport("user32.dll")]
        private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool redraw);
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public const int WM_NCLBUTTONDOWN = 0xA1;
        public const int HTCAPTION = 0x2;
        public const int EM_SETCUEBANNER = 0x1501;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWCP_ROUND = 2;

        public static void Drag(Control c)
        {
            ReleaseCapture();
            SendMessage(c.FindForm().Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
        }

        public static void RoundWindow(Form f)
        {
            try
            {
                int pref = DWMWCP_ROUND;
                DwmSetWindowAttribute(f.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, sizeof(int));
            }
            catch { }
            try
            {
                // DWM 圆角在无边框窗口上不一定生效，再裁一个圆角区域兜底
                IntPtr rgn = CreateRoundRectRgn(0, 0, f.Width + 1, f.Height + 1, 20, 20);
                SetWindowRgn(f.Handle, rgn, true);
            }
            catch { }
        }

        public static void Cue(IntPtr hwnd, string text)
        {
            try { SendMessage(hwnd, EM_SETCUEBANNER, (IntPtr)1, text); } catch { }
        }

        public static void KillIcon(IntPtr h)
        {
            if (h != IntPtr.Zero) DestroyIcon(h);
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            if (args.Length > 0 && args[0].Equals("--selftest", StringComparison.OrdinalIgnoreCase))
            {
                SelfTest(false);
                return;
            }
            if (args.Length > 0 && args[0].Equals("--open-test", StringComparison.OrdinalIgnoreCase))
            {
                SelfTest(true);
                return;
            }

            bool startMinimized = false;
            foreach (string a in args) if (a.Equals("--minimized", StringComparison.OrdinalIgnoreCase)) startMinimized = true;

            bool createdNew;
            Mutex single = new Mutex(true, @"Local\BiliLiveWatch_SingleInstance", out createdNew);
            if (!createdNew)
            {
                MessageBox.Show("B站开播监视器已经在运行了（看任务栏托盘里的小图标）。",
                                "已经在运行", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            GC.KeepAlive(single);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            MainForm form = new MainForm();
            if (startMinimized)
            {
                form.WindowState = FormWindowState.Minimized;
                form.ShowInTaskbar = false;
            }
            Application.Run(form);
        }

        private static void SelfTest(bool openRoom)
        {
            try { Console.OutputEncoding = Encoding.UTF8; } catch { }
            Config cfg = Config.Load();
            Console.WriteLine("BiliLiveWatch self-test");
            Console.WriteLine("config     : HKCU\\" + Config.RegPath + "  (legacy ini: " + File.Exists(Config.Path) + ")");
            Console.WriteLine("log file   : " + (cfg.LogToFile ? Config.LogPath : "(off)"));
            Console.WriteLine("uid        : " + cfg.Uid);
            Console.WriteLine("interval   : " + cfg.IntervalSeconds + "s");
            Console.WriteLine("client exe : " + cfg.ClientExe + "  exists=" + File.Exists(cfg.ClientExe));
            Console.WriteLine("debug port : " + cfg.DebugPort);
            Monitor mon = new Monitor(cfg, delegate(string m, string l) { Console.WriteLine("  [" + l + "] " + m); });

            Console.WriteLine("port state : " + (mon.DebugPortAlive() ? "open" : "closed"));
            Console.WriteLine("client proc: " + Monitor.ClientProcesses(cfg.ClientExe).Length);

            if (cfg.Uid > 0)
            {
                LiveInfo info = mon.Query();
                if (!info.Ok) Console.WriteLine("live query : FAILED - " + info.Error);
                else Console.WriteLine("live query : " + (info.LiveStatus == 1 ? "LIVE" : "offline") +
                                       "  room=" + info.RoomId + "  title=" + info.Title);

                if (openRoom)
                {
                    long room = info.Ok && info.RoomId > 0 ? info.RoomId : 1;
                    Console.WriteLine("open test  : room " + room);
                    bool ok = mon.OpenRoom(room);
                    Console.WriteLine("open test  : " + (ok ? "SUCCESS" : "FAILED"));
                }
            }
            Console.WriteLine("self-test done");
        }
    }
}
