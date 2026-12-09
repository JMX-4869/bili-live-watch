// BiliLiveWatch - 界面程序（WinForms，自绘控件 / 无边框圆角窗口 / 多 UID）
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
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
        public static readonly Font List = new Font("Microsoft YaHei UI", 9F);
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
        public Action OnEnterPressed;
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
            Box.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter && OnEnterPressed != null) { OnEnterPressed(); e.SuppressKeyPress = true; }
            };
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
        }

        private Rectangle MinRect { get { return new Rectangle(Width - 82, 22, 28, 24); } }
        private Rectangle CloseRect { get { return new Rectangle(Width - 48, 22, 28, 24); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width, Height);
            using (LinearGradientBrush b = new LinearGradientBrush(r,
                       Color.FromArgb(251, 114, 153), Color.FromArgb(255, 149, 180), 12f))
                e.Graphics.FillRectangle(b, r);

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
                new Rectangle(22, 18, Width - 130, 30), Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(e.Graphics, "检测到开播 · 自动用电脑客户端打开直播间", Ui.Small,
                new Rectangle(23, 50, Width - 130, 20), Color.FromArgb(235, 255, 255, 255),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            try
            {
                string ver = "v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(2);
                TextRenderer.DrawText(e.Graphics, ver, Ui.Small,
                    new Rectangle(Width - 168, 30, 84, 18), Color.FromArgb(210, 255, 255, 255),
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            catch { }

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

    // ------------------------------------------------------------ 数据

    internal class LogItem
    {
        public string Text;
        public string Level;
        public override string ToString() { return Text; }
    }

    internal class TargetState
    {
        public long Uid;
        public long RoomId;
        public int Live = -1;          // -1 未知 / 0 未开播 / 1 直播中 / 2 查询失败
        public bool OpenDone;
        public string Title = "";
        public string Uname = "";
        public string Error = "";
        public string Note = "";

        public string Describe()
        {
            string head = Note.Length > 0 ? Note + "  ·  " : "";
            string who = Uname.Length > 0 ? Uname + "  ·  " : "";
            switch (Live)
            {
                case 1: return head + Uid + "  ·  " + who + "直播中" + (Title.Length > 0 ? "  ·  " + Title : "");
                case 0: return head + Uid + "  ·  " + who + "未开播";
                case 2: return head + Uid + "  ·  查询失败";
                default: return head + Uid + "  ·  待查询";
            }
        }

        public string RoomLabel()
        {
            return RoomId > 0 ? "房间 " + RoomId : "";
        }
    }

    // ------------------------------------------------------------ 主窗口

    internal class MainForm : Form
    {
        private readonly Config _cfg;
        private Monitor _mon;
        private System.Windows.Forms.Timer _timer;
        private DateTime _nextPollAt = DateTime.MinValue;
        private int _failStreak;
        private bool _busy;
        private bool _loadingUi;
        private bool _reallyExit;

        private readonly Dictionary<long, TargetState> _states = new Dictionary<long, TargetState>();

        private Field _txtUid, _txtNote, _txtClient, _txtInterval;
        private CheckPill _chkToast, _chkNotifyOnly, _chkAutoStart, _chkAutoMonitor;
        private RoundedButton _btnToggle, _btnTest, _btnCheck, _btnSave, _btnExport, _btnLog, _btnRestart, _btnCopy, _btnClear, _btnDiag, _btnAdd, _btnRemove, _btnImport, _btnShortcut;
        private Label _lblLast, _lblWho;
        private StatusPill _pill;
        private ListBox _lstTargets, _lstLog;
        private NotifyIcon _tray;
        private Card _cardLog;
        private bool _logExpanded;
        private long _undoUid = -1;
        private int _undoIndex = -1;
        private string _undoNote = "";
        private Icon _iconNormal, _iconLive;
        private string _lastRoomText = "";
        private string _lastFileMessage = "";

        public MainForm()
        {
            _cfg = Config.Load();
            _cfg.EnsurePort();
            _mon = new Monitor(_cfg, Log);
            _mon.AskRestart = AskRestartPolicy;
            foreach (long u in _cfg.Uids) _states[u] = new TargetState { Uid = u };

            Text = "B站开播监视器";
            Font = Ui.Base;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(480, 764);
            BackColor = Ui.Bg;
            DoubleBuffered = true;

            BuildUi();
            LoadToUi();
            BuildTray();

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 1000;
            _timer.Tick += OnTick;

            Log("提示：填 UID 后点「添加」，再点「开始监视」", "INFO");
            if (File.Exists(_cfg.ClientExe)) Log("已找到客户端：" + _cfg.ClientExe, "OK");
            else Log("没找到客户端，请改路径：" + _cfg.ClientExe, "WARN");

            Shown += delegate
            {
                if (_cfg.AutoMonitor && _cfg.Uids.Count > 0 && !_timer.Enabled)
                {
                    Log("已启用启动即监视（autoMonitor=1）", "INFO");
                    ToggleMonitor();
                }
            };
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.RoundWindow(this);
        }

        // ---------------------------------------------------- 布局

        private Label Caption(string text, int x, int y, Control parent)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y);
            l.AutoSize = true;
            l.Font = Ui.Base;
            l.ForeColor = Ui.Sub;
            l.BackColor = Ui.Card;
            parent.Controls.Add(l);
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
            Header header = new Header();
            header.Dock = DockStyle.Top;
            header.Height = 88;
            header.OnMinimize = delegate { WindowState = FormWindowState.Minimized; };
            header.OnClose = delegate { Close(); };
            Controls.Add(header);

            // ---------- 卡片一：监视目标
            Card c1 = new Card();
            c1.Location = new Point(16, 100);
            c1.Size = new Size(448, 228);
            Controls.Add(c1);

            SectionTitle("监视目标", 16, 12, c1);
            Label hint = new Label();
            hint.Text = "双击可改备注";
            hint.AutoSize = true;
            hint.Font = Ui.Small;
            hint.ForeColor = Ui.Hint;
            hint.BackColor = Ui.Card;
            hint.Location = new Point(96, 15);
            c1.Controls.Add(hint);

            _lstTargets = new ListBox();
            _lstTargets.Location = new Point(16, 40);
            _lstTargets.Size = new Size(416, 88);
            _lstTargets.BorderStyle = BorderStyle.None;
            _lstTargets.BackColor = Ui.Card;
            _lstTargets.Font = Ui.List;
            _lstTargets.DrawMode = DrawMode.OwnerDrawFixed;
            _lstTargets.ItemHeight = 22;
            _lstTargets.DrawItem += DrawTargetItem;
            _lstTargets.SelectedIndexChanged += delegate { _btnRemove.Enabled = _lstTargets.SelectedIndex >= 0; };
            _lstTargets.DoubleClick += delegate { EditNote(); };

            ContextMenuStrip listMenu = new ContextMenuStrip();
            listMenu.Items.Add("改备注", null, delegate { EditNote(); });
            listMenu.Items.Add("复制直播间链接", null, delegate { CopySelectedRoomLink(); });
            listMenu.Items.Add("删除", null, delegate { RemoveTarget(); });
            listMenu.Items.Add(new ToolStripSeparator());
            listMenu.Items.Add("撤销删除", null, delegate { UndoRemove(); });
            _lstTargets.ContextMenuStrip = listMenu;
            c1.Controls.Add(_lstTargets);

            _txtUid = new Field("UID 或空间链接");
            _txtUid.Location = new Point(16, 136);
            _txtUid.Size = new Size(196, 32);
            _txtUid.OnEnterPressed = delegate { AddTarget(); };
            c1.Controls.Add(_txtUid);

            _txtNote = new Field("备注（可选）");
            _txtNote.Location = new Point(218, 136);
            _txtNote.Size = new Size(112, 32);
            _txtNote.OnEnterPressed = delegate { AddTarget(); };
            c1.Controls.Add(_txtNote);

            _btnAdd = Button("添加", 336, 136, 48, 32, true, c1);
            _btnAdd.Click += delegate { AddTarget(); };

            _btnRemove = Button("删除", 390, 136, 42, 32, false, c1);
            _btnRemove.Enabled = false;
            _btnRemove.Click += delegate { RemoveTarget(); };

            Caption("客户端", 16, 186, c1);
            _txtClient = new Field("");
            _txtClient.Location = new Point(86, 182);
            _txtClient.Size = new Size(272, 32);
            c1.Controls.Add(_txtClient);
            RoundedButton browse = Button("浏览", 364, 182, 68, 32, false, c1);
            browse.Click += delegate
            {
                OpenFileDialog d = new OpenFileDialog();
                d.Filter = "客户端程序|*.exe";
                if (File.Exists(_txtClient.Text)) d.InitialDirectory = System.IO.Path.GetDirectoryName(_txtClient.Text);
                if (d.ShowDialog(this) == DialogResult.OK) _txtClient.Text = d.FileName;
            };

            // ---------- 卡片二：设置
            Card c2 = new Card();
            c2.Location = new Point(16, 340);
            c2.Size = new Size(448, 132);
            Controls.Add(c2);

            Caption("间隔", 16, 18, c2);
            _txtInterval = new Field("");
            _txtInterval.Location = new Point(86, 14);
            _txtInterval.Size = new Size(72, 32);

            c2.Controls.Add(_txtInterval);
            Caption("秒", 164, 18, c2);

            Caption("重启策略", 192, 18, c2);
            _btnRestart = Button("询问", 264, 14, 96, 32, false, c2);
            _btnRestart.Font = Ui.Small;
            _btnRestart.Click += delegate { CycleRestartPolicy(); };
            c2.Controls.Add(_btnRestart);

            _btnShortcut = Button("一键：让客户端以后都带调试端口启动（免重启）", 16, 88, 416, 32, true, c2);
            _btnShortcut.Font = Ui.Small;
            _btnShortcut.Click += delegate { CreateClientShortcut(); };
            c2.Controls.Add(_btnShortcut);

            _chkToast = new CheckPill("开播弹提示");
            _chkToast.Location = new Point(16, 58);
            c2.Controls.Add(_chkToast);

            _chkNotifyOnly = new CheckPill("只提示不打开");
            _chkNotifyOnly.Location = new Point(122, 58);
            c2.Controls.Add(_chkNotifyOnly);

            _chkAutoStart = new CheckPill("开机自启");
            _chkAutoStart.Location = new Point(232, 58);
            _chkAutoStart.CheckedChanged += delegate { if (_loadingUi) return; ApplyAutoStart(_chkAutoStart.Checked); };
            c2.Controls.Add(_chkAutoStart);

            _chkAutoMonitor = new CheckPill("启动即监视");
            _chkAutoMonitor.Location = new Point(330, 58);
            _chkAutoMonitor.CheckedChanged += delegate
            {
                if (_loadingUi) return;
                _cfg.AutoMonitor = _chkAutoMonitor.Checked;
                _cfg.Save();
            };
            c2.Controls.Add(_chkAutoMonitor);

            // ---------- 卡片三：操作
            Card c3 = new Card();
            c3.Location = new Point(16, 484);
            c3.Size = new Size(448, 58);
            Controls.Add(c3);

            _btnToggle = Button("开始监视", 14, 11, 124, 36, true, c3);
            _btnToggle.Click += delegate { ToggleMonitor(); };

            _btnCheck = Button("查一次", 146, 11, 88, 36, false, c3);
            _btnCheck.Click += delegate { ManualCheck(); };

            _btnTest = Button("测试打开", 242, 11, 88, 36, false, c3);
            _btnTest.Click += delegate { TestOpen(); };

            _btnCopy = Button("复制链接", 338, 11, 96, 36, false, c3);
            _btnCopy.Enabled = false;
            _btnCopy.Click += delegate { CopySelectedRoomLink(); };

            // ---------- 状态行
            _pill = new StatusPill();
            _pill.Location = new Point(16, 552);
            _pill.Set(LiveState.Idle, "未运行");
            Controls.Add(_pill);

            _lblWho = new Label();
            _lblWho.Location = new Point(150, 556);
            _lblWho.AutoSize = true;
            _lblWho.Font = Ui.Base;
            _lblWho.ForeColor = Ui.Text;
            Controls.Add(_lblWho);

            _lblLast = new Label();
            _lblLast.Location = new Point(340, 557);
            _lblLast.AutoSize = true;
            _lblLast.Font = Ui.Small;
            _lblLast.ForeColor = Ui.Hint;
            Controls.Add(_lblLast);

            // ---------- 卡片四：日志
            Card c4 = new Card();
            c4.Location = new Point(16, 588);
            c4.Size = new Size(448, 126);
            Controls.Add(c4);
            _cardLog = c4;

            SectionTitle("运行日志", 16, 12, c4);
            Label logHint = new Label();
            logHint.Text = "双击展开";
            logHint.AutoSize = true;
            logHint.Font = Ui.Small;
            logHint.ForeColor = Ui.Hint;
            logHint.BackColor = Ui.Card;
            logHint.Location = new Point(80, 15);
            c4.Controls.Add(logHint);

            _btnDiag = Button("诊断", 330, 9, 48, 24, false, c4);
            _btnDiag.Font = Ui.Small;
            _btnDiag.Click += delegate { ShowDiagnostics(); };
            c4.Controls.Add(_btnDiag);

            _btnClear = Button("清空", 386, 9, 48, 24, false, c4);
            _btnClear.Font = Ui.Small;
            _btnClear.Click += delegate { _lstLog.Items.Clear(); };
            c4.Controls.Add(_btnClear);

            _lstLog = new ListBox();
            _lstLog.Location = new Point(12, 40);
            _lstLog.Size = new Size(424, 74);
            _lstLog.BorderStyle = BorderStyle.None;
            _lstLog.BackColor = Ui.Card;
            _lstLog.DrawMode = DrawMode.OwnerDrawFixed;
            _lstLog.ItemHeight = 18;
            _lstLog.Font = new Font("Consolas", 8.5F);
            _lstLog.SelectionMode = SelectionMode.None;
            _lstLog.DrawItem += DrawLogItem;
            _lstLog.DoubleClick += delegate { ToggleLogHeight(); };
            c4.Controls.Add(_lstLog);

            // ---------- 底部
            _btnSave = Button("保存", 16, 724, 84, 32, false, this);
            _btnSave.Click += delegate
            {
                SaveFromUi();
                Log("配置已保存到注册表 HKCU\\" + Config.RegPath, "OK");
            };

            _btnImport = Button("导入", 106, 724, 84, 32, false, this);
            _btnImport.Click += delegate { ImportConfig(); };

            _btnExport = Button("导出", 196, 724, 84, 32, false, this);
            _btnExport.Click += delegate { ExportConfig(); };

            _btnLog = Button(LogButtonText(), 286, 724, 88, 32, false, this);
            _btnLog.Click += delegate
            {
                _cfg.LogToFile = !_cfg.LogToFile;
                _cfg.Save();
                _btnLog.Text = LogButtonText();
                Log(_cfg.LogToFile ? "已开启运行日志：" + Config.LogPath : "已关闭运行日志（界面里仍能看到）", "INFO");
            };

            RoundedButton quit = Button("退出", 380, 724, 84, 32, false, this);
            quit.HoverColor = Color.FromArgb(255, 237, 236);
            quit.TextColor = Ui.Err;
            quit.BorderColor = Color.FromArgb(255, 224, 221);
            quit.Click += delegate { ReallyExit(); };
        }

        private void DrawTargetItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _lstTargets.Items.Count) return;
            TargetState st = _lstTargets.Items[e.Index] as TargetState;
            if (st == null) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using (SolidBrush bg = new SolidBrush(selected ? Color.FromArgb(255, 240, 245) : Ui.Card))
                e.Graphics.FillRectangle(bg, e.Bounds);

            Color c = Ui.Sub;
            if (st.Live == 1) c = Color.FromArgb(226, 66, 122);
            else if (st.Live == 2) c = Ui.Err;
            else if (st.Live == 0) c = Color.FromArgb(96, 105, 122);

            Rectangle dot = new Rectangle(e.Bounds.X + 4, e.Bounds.Y + 8, 6, 6);
            using (SolidBrush b = new SolidBrush(st.Live == 1 ? Ui.Pink : st.Live == 2 ? Ui.Err : Color.FromArgb(200, 206, 218)))
                e.Graphics.FillEllipse(b, dot);

            // 房间号固定贴右边，永远完整；左边内容再长也只截左边的
            string room = st.RoomLabel();
            int roomW = room.Length > 0 ? TextRenderer.MeasureText(room, Ui.Small).Width + 8 : 0;
            if (roomW > 0)
            {
                Rectangle rr = new Rectangle(e.Bounds.Right - roomW, e.Bounds.Y, roomW, e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, room, Ui.Small, rr, Color.FromArgb(150, 158, 172),
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            Rectangle tr = new Rectangle(e.Bounds.X + 16, e.Bounds.Y, e.Bounds.Width - 20 - roomW, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, st.Describe(), Ui.List, tr, c,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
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
            _lblWho.Top = 556;
            _lblLast.Top = 557;
        }

        private void BuildTray()
        {
            _tray = new NotifyIcon();
            try
            {
                _iconNormal = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                _tray.Icon = _iconNormal;
            }
            catch { try { _tray.Icon = SystemIcons.Information; } catch { } }

            _tray.Text = "B站开播监视器";
            _tray.Visible = true;
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("打开窗口", null, delegate { ShowFromTray(); });
            menu.Items.Add("立即查一次", null, delegate { ManualCheck(); });
            menu.Items.Add("诊断", null, delegate { ShowDiagnostics(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, delegate { ReallyExit(); });
            _tray.ContextMenuStrip = menu;
            _tray.DoubleClick += delegate { ShowFromTray(); };
        }

        /// <summary>托盘图标随状态变：有直播时加一个红点。</summary>
        private void UpdateTrayIcon(bool live)
        {
            try
            {
                if (_tray == null) return;
                if (!live)
                {
                    if (_iconNormal != null) _tray.Icon = _iconNormal;
                    _tray.Text = "B站开播监视器";
                    return;
                }
                if (_iconLive == null && _iconNormal != null)
                {
                    using (Bitmap bmp = new Bitmap(32, 32))
                    {
                        using (Graphics g = Graphics.FromImage(bmp))
                        {
                            g.SmoothingMode = SmoothingMode.AntiAlias;
                            g.DrawIcon(_iconNormal, new Rectangle(0, 0, 32, 32));
                            using (Pen ring = new Pen(Color.White, 2f)) g.DrawEllipse(ring, 19, 19, 12, 12);
                            using (SolidBrush dot = new SolidBrush(Color.FromArgb(245, 63, 63))) g.FillEllipse(dot, 20, 20, 10, 10);
                        }
                        _iconLive = Icon.FromHandle(bmp.GetHicon());
                    }
                }
                if (_iconLive != null) _tray.Icon = _iconLive;
                _tray.Text = "B站开播监视器 · 有直播";
            }
            catch { }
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

        // ---------------------------------------------------- 目标管理

        private void RefreshTargets()
        {
            long keepUid = -1;
            int idx = _lstTargets.SelectedIndex;
            if (idx >= 0 && idx < _lstTargets.Items.Count)
            {
                TargetState k = _lstTargets.Items[idx] as TargetState;
                if (k != null) keepUid = k.Uid;
            }

            _lstTargets.BeginUpdate();
            _lstTargets.Items.Clear();
            foreach (long u in _cfg.Uids)
            {
                TargetState st;
                if (!_states.TryGetValue(u, out st)) { st = new TargetState { Uid = u }; _states[u] = st; }
                st.Note = _cfg.GetNote(u);
                _lstTargets.Items.Add(st);
            }
            _lstTargets.EndUpdate();

            for (int i = 0; i < _lstTargets.Items.Count; i++)
            {
                TargetState st = _lstTargets.Items[i] as TargetState;
                if (st != null && st.Uid == keepUid) { _lstTargets.SelectedIndex = i; break; }
            }
            _btnRemove.Enabled = _lstTargets.SelectedIndex >= 0;
        }

        private static long ParseUid(string text)
        {
            string s = text.Trim();
            int q = s.IndexOfAny(new char[] { '?', '#' });
            if (q >= 0) s = s.Substring(0, q);
            StringBuilder digits = new StringBuilder();
            foreach (char c in s) if (char.IsDigit(c)) digits.Append(c);
            long uid;
            if (digits.Length > 0 && long.TryParse(digits.ToString(), out uid) && uid > 0) return uid;
            return 0;
        }

        private void AddTarget()
        {
            long uid = ParseUid(_txtUid.Text);
            if (uid <= 0)
            {
                Log("UID 不合法，只要数字或空间链接", "WARN");
                _txtUid.Box.Focus();
                return;
            }
            if (_cfg.Uids.Contains(uid))
            {
                Log("已经在列表里了：" + uid, "WARN");
                return;
            }
            _cfg.Uids.Add(uid);
            _cfg.SetNote(uid, _txtNote.Text);
            _cfg.Save();
            _states[uid] = new TargetState { Uid = uid, Note = _cfg.GetNote(uid) };
            _txtUid.Text = "";
            _txtNote.Text = "";
            RefreshTargets();
            Log("已添加 UID " + uid, "OK");
            if (_timer.Enabled) PollCycle(false);
        }

        private void RemoveTarget()
        {
            if (_lstTargets.SelectedIndex < 0) return;
            TargetState st = _lstTargets.Items[_lstTargets.SelectedIndex] as TargetState;
            if (st == null) return;

            string label = st.Note.Length > 0 ? st.Note + "（" + st.Uid + "）" : st.Uid.ToString();
            if (MessageBox.Show(this, "从监视列表移除 " + label + " ？\n（移除后可以用右键菜单“撤销删除”找回）",
                    "确认删除", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
                return;

            _undoUid = st.Uid;
            _undoIndex = _lstTargets.SelectedIndex;
            _undoNote = _cfg.GetNote(st.Uid);

            _cfg.Uids.Remove(st.Uid);
            _cfg.SetNote(st.Uid, "");
            _cfg.Save();
            _states.Remove(st.Uid);
            RefreshTargets();
            Log("已移除 UID " + st.Uid + "（可右键“撤销删除”）", "INFO");
        }

        private void UndoRemove()
        {
            if (_undoUid <= 0) { Log("没有可撤销的删除", "WARN"); return; }
            if (_cfg.Uids.Contains(_undoUid)) { Log("这个 UID 已经在列表里了", "WARN"); _undoUid = -1; return; }

            int at = Math.Max(0, Math.Min(_undoIndex, _cfg.Uids.Count));
            _cfg.Uids.Insert(at, _undoUid);
            if (_undoNote.Length > 0) _cfg.SetNote(_undoUid, _undoNote);
            _cfg.Save();
            Log("已撤销删除：UID " + _undoUid, "OK");
            _undoUid = -1;
            _undoNote = "";
            RefreshTargets();
        }

        /// <summary>复制当前选中目标的直播间链接；没选中就复制最近一次已知的。</summary>
        private void CopySelectedRoomLink()
        {
            TargetState st = null;
            if (_lstTargets.SelectedIndex >= 0)
                st = _lstTargets.Items[_lstTargets.SelectedIndex] as TargetState;
            if (st == null && _cfg.Uids.Count == 1)
                _states.TryGetValue(_cfg.Uids[0], out st);

            string url = null;
            if (st != null && st.RoomId > 0) url = "https://live.bilibili.com/" + st.RoomId;
            else if (_lastRoomText.Length > 0) url = _lastRoomText;

            if (url == null)
            {
                Log("还不知道房间号：先点「查一次」", "WARN");
                return;
            }
            try { Clipboard.SetText(url); Log("已复制：" + url, "OK"); }
            catch (Exception ex) { Log("复制失败：" + ex.Message, "ERR"); }
        }

        private void EditNote()        {
            if (_lstTargets.SelectedIndex < 0) return;
            TargetState st = _lstTargets.Items[_lstTargets.SelectedIndex] as TargetState;
            if (st == null) return;

            string note = PromptText("改备注", "给 UID " + st.Uid + " 加个备注（留空即清除）", _cfg.GetNote(st.Uid));
            if (note == null) return;

            _cfg.SetNote(st.Uid, note);
            _cfg.Save();
            st.Note = _cfg.GetNote(st.Uid);
            RefreshTargets();
            Log(st.Note.Length > 0 ? "备注已设为「" + st.Note + "」" : "已清除备注", "OK");
        }

        /// <summary>小输入框对话框；取消返回 null。</summary>
        private string PromptText(string title, string caption, string value)
        {
            Form dlg = new Form();
            dlg.Text = title;
            dlg.Font = Ui.Base;
            dlg.StartPosition = FormStartPosition.CenterParent;
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
            dlg.MinimizeBox = false;
            dlg.MaximizeBox = false;
            dlg.ShowInTaskbar = false;
            dlg.ClientSize = new Size(400, 150);
            dlg.BackColor = Ui.Card;

            Label lb = new Label();
            lb.Text = caption;
            lb.AutoSize = true;
            lb.Location = new Point(18, 18);
            lb.ForeColor = Ui.Sub;
            dlg.Controls.Add(lb);

            TextBox box = new TextBox();
            box.Font = new Font("Microsoft YaHei UI", 10F);
            box.Location = new Point(18, 48);
            box.Size = new Size(364, 28);
            box.Text = value;
            box.SelectAll();
            dlg.Controls.Add(box);

            Button ok = new Button();
            ok.Text = "确定";
            ok.DialogResult = DialogResult.OK;
            ok.Location = new Point(196, 96);
            ok.Size = new Size(88, 32);
            dlg.Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "取消";
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Location = new Point(294, 96);
            cancel.Size = new Size(88, 32);
            dlg.Controls.Add(cancel);

            dlg.AcceptButton = ok;
            dlg.CancelButton = cancel;

            if (dlg.ShowDialog(this) != DialogResult.OK) return null;
            return box.Text.Trim();
        }

        private void CycleRestartPolicy()
        {
            string[] order = { "ask", "auto", "never" };
            int i = Array.IndexOf(order, _cfg.ClientRestart);
            _cfg.ClientRestart = order[(i + 1) % order.Length];
            _cfg.Save();
            _btnRestart.Text = RestartPolicyText();
            Log("重启策略：" + RestartPolicyText() + " —— " + RestartPolicyHint(), "INFO");
        }

        private string RestartPolicyText()
        {
            if (_cfg.ClientRestart == "auto") return "自动重启";
            if (_cfg.ClientRestart == "never") return "不重启";
            return "询问";
        }

        private string RestartPolicyHint()
        {
            if (_cfg.ClientRestart == "auto") return "客户端没开调试端口时直接重启它";
            if (_cfg.ClientRestart == "never") return "不打断客户端，改用浏览器打开";
            return "每次弹窗问你";
        }

        private int AskRestartPolicy()
        {
            string msg =
                "要打开直播间，客户端必须带调试端口运行。\n" +
                "现在客户端在运行，但没有这个端口。\n\n" +
                "「是」重启客户端（关掉当前窗口，登录和历史不丢）\n" +
                "「否」改用浏览器打开直播间\n" +
                "「取消」这次先不打开";
            DialogResult r = MessageBox.Show(this, msg, "需要重启客户端？",
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Yes) return 0;
            if (r == DialogResult.No) return 1;
            return 2;
        }

        // ---------------------------------------------------- 配置读写

        private void LoadToUi()
        {
            _loadingUi = true;
            try
            {
                _txtClient.Text = _cfg.ClientExe;
                _txtInterval.Text = _cfg.IntervalSeconds.ToString(CultureInfo.InvariantCulture);
                _chkToast.Checked = _cfg.Toast;
                _chkNotifyOnly.Checked = _cfg.NotifyOnly;
                _chkAutoStart.Checked = _cfg.AutoStart;
                _chkAutoMonitor.Checked = _cfg.AutoMonitor;
                _btnRestart.Text = RestartPolicyText();
            }
            finally { _loadingUi = false; }
            RefreshTargets();
        }

        private void SaveFromUi()
        {
            int oldInterval = _cfg.IntervalSeconds;
            int iv = 0;
            bool intervalValid = int.TryParse(_txtInterval.Text.Trim(), out iv) && iv >= 5 && iv <= 3600;
            if (intervalValid) _cfg.IntervalSeconds = iv;

            if (_txtClient.Text.Trim().Length > 0) _cfg.ClientExe = _txtClient.Text.Trim().Trim('"');
            _cfg.Toast = _chkToast.Checked;
            _cfg.NotifyOnly = _chkNotifyOnly.Checked;
            _cfg.AutoStart = _chkAutoStart.Checked;
            _cfg.AutoMonitor = _chkAutoMonitor.Checked;
            _cfg.Save();
            _mon = new Monitor(_cfg, Log);
            _mon.AskRestart = AskRestartPolicy;

            if (!intervalValid)
            {
                _loadingUi = true;
                _txtInterval.Text = _cfg.IntervalSeconds.ToString(CultureInfo.InvariantCulture);
                _loadingUi = false;
                Log("间隔要在 5~3600 秒之间，已恢复为 " + _cfg.IntervalSeconds + " 秒", "WARN");
                return;
            }
            if (iv != oldInterval)
            {
                if (_timer.Enabled)
                {
                    _failStreak = 0;
                    _nextPollAt = DateTime.Now.AddSeconds(iv);
                }
                Log("查询间隔已设为 " + iv + " 秒（已保存）", "OK");
            }
        }

        private void ApplyAutoStart(bool on)
        {
            SaveFromUi();
            string taskName = "BiliLiveWatch";
            bool done = false;
            try
            {
                Type t = Type.GetTypeFromProgID("Schedule.Service");
                if (t != null)
                {
                    dynamic service = Activator.CreateInstance(t);
                    service.Connect();
                    dynamic folder = service.GetFolder("\\");
                    if (!on)
                    {
                        try { folder.DeleteTask(taskName, 0); } catch { }
                        SetRunKey(false);
                        _cfg.AutoStart = false; _cfg.Save();
                        Log("已取消开机自启", "OK");
                        return;
                    }
                    dynamic task = service.NewTask(0);
                    task.RegistrationInfo.Description = "B站开播监视器：登录后自动开始监视";
                    dynamic action = task.Actions.Create(0);
                    action.Path = Application.ExecutablePath;
                    action.Arguments = "--minimized";
                    action.WorkingDirectory = Config.AppDir;
                    dynamic trigger = task.Triggers.Create(9);
                    trigger.Enabled = true;
                    dynamic principal = task.Principal;
                    principal.LogonType = 3;
                    principal.RunLevel = 0;
                    dynamic settings = task.Settings;
                    settings.ExecutionTimeLimit = "PT0S";
                    settings.DisallowStartIfOnBatteries = false;
                    settings.StopIfGoingOnBatteries = false;
                    folder.RegisterTaskDefinition(taskName, task, 6, null, null, 3, null);
                    done = true;
                    Log("已设置开机自启（计划任务 BiliLiveWatch）", "OK");
                }
            }
            catch (Exception ex)
            {
                Log("计划任务不可用（" + ex.Message + "），改用注册表自启", "WARN");
            }

            if (on && !done)
            {
                if (SetRunKey(true)) Log("已设置开机自启（注册表 Run）", "OK");
                else { Log("设置开机自启失败", "ERR"); return; }
            }

            _cfg.AutoStart = on; _cfg.Save();
        }

        private static bool SetRunKey(bool on)
        {
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(
                           @"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (k == null) return false;
                    if (on) k.SetValue("BiliLiveWatch", "\"" + Application.ExecutablePath + "\" --minimized");
                    else k.DeleteValue("BiliLiveWatch", false);
                }
                return true;
            }
            catch { return false; }
        }

        private void ExportConfig()
        {
            SaveFromUi();
            SaveFileDialog d = new SaveFileDialog();
            d.Filter = "配置备份|*.ini";
            d.FileName = "BiliLiveWatch-config.ini";
            d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            if (d.ShowDialog(this) != DialogResult.OK) return;
            try { _cfg.ExportIni(d.FileName); Log("配置已导出：" + d.FileName, "OK"); }
            catch (Exception ex) { Log("导出失败：" + ex.Message, "ERR"); }
        }

        private void ImportConfig()
        {
            OpenFileDialog d = new OpenFileDialog();
            d.Filter = "配置备份|*.ini|所有文件|*.*";
            d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            if (d.ShowDialog(this) != DialogResult.OK) return;

            if (MessageBox.Show(this, "导入会覆盖当前的 UID 列表、备注和设置，继续？", "确认导入",
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK) return;

            try
            {
                string[] lines = File.ReadAllLines(d.FileName, Encoding.UTF8);
                List<long> uids = new List<long>();
                Dictionary<long, string> notes = new Dictionary<long, string>();
                int interval = _cfg.IntervalSeconds;
                string clientExe = _cfg.ClientExe;
                string restart = _cfg.ClientRestart;

                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string v = line.Substring(eq + 1).Trim();
                    switch (k)
                    {
                        case "uids":
                        case "uid":
                            foreach (string part in v.Split(new char[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries))
                            {
                                long u;
                                if (long.TryParse(part.Trim(), out u) && u > 0 && !uids.Contains(u)) uids.Add(u);
                            }
                            break;
                        case "notes":
                            foreach (string item in v.Split(new char[] { '|' }, StringSplitOptions.RemoveEmptyEntries))
                            {
                                int e2 = item.IndexOf('=');
                                long u2;
                                if (e2 > 0 && long.TryParse(item.Substring(0, e2).Trim(), out u2) && item.Substring(e2 + 1).Trim().Length > 0)
                                    notes[u2] = item.Substring(e2 + 1).Trim();
                            }
                            break;
                        case "interval": { int t; if (int.TryParse(v, out t) && t >= 5) interval = t; break; }
                        case "clientexe": if (v.Length > 0) clientExe = v; break;
                        case "clientrestart": if (v.Length > 0) restart = v; break;
                    }
                }

                if (uids.Count == 0)
                {
                    Log("导入失败：文件里没有 uids", "ERR");
                    return;
                }

                _cfg.Uids = uids;
                _cfg.Notes = notes;
                _cfg.IntervalSeconds = interval;
                _cfg.ClientExe = clientExe;
                _cfg.ClientRestart = restart;
                _cfg.Save();

                _states.Clear();
                foreach (long u in _cfg.Uids) _states[u] = new TargetState { Uid = u };
                LoadToUi();
                Log("已导入 " + uids.Count + " 个 UID：" + d.FileName, "OK");
            }
            catch (Exception ex)
            {
                Log("导入失败：" + ex.Message, "ERR");
            }
        }

        /// <summary>
        /// 在桌面生成一个带调试端口的客户端快捷方式。
        /// 用它启动客户端就不会再出现“需要重启客户端”的情况。
        /// </summary>
        private void CreateClientShortcut()
        {
            SaveFromUi();
            if (!File.Exists(_cfg.ClientExe))
            {
                MessageBox.Show(this, "客户端路径不存在：" + _cfg.ClientExe, "找不到客户端", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string link = Shortcut.Create(_cfg.ClientExe, _cfg.DebugPort);
                Log("已生成客户端快捷方式：" + link, "OK");

                bool already = _mon.DebugPortAlive();
                if (already)
                {
                    MessageBox.Show(this,
                        "已生成：\n" + link + "\n\n当前客户端已经带着调试端口的，直接就能用。\n" +
                        "以后用这个图标启动客户端就不会再要求重启。",
                        "已生成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                DialogResult r = MessageBox.Show(this,
                    "已生成：\n" + link + "\n\n以后用这个图标启动客户端，它会自带调试端口，" +
                    "开直播间时就不再需要重启客户端了。\n\n" +
                    "现在就重启一次客户端让它立即生效吗？（会关掉当前客户端窗口，登录和历史不丢）",
                    "快捷方式已生成", MessageBoxButtons.YesNo, MessageBoxIcon.Information);

                if (r == DialogResult.Yes) RestartClientViaShortcut(link);
            }
            catch (Exception ex)
            {
                Log("生成快捷方式失败：" + ex.Message, "ERR");
                MessageBox.Show(this, "生成失败：" + ex.Message, "失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>关掉客户端，改用快捷方式（带调试端口）重新启动。</summary>
        private void RestartClientViaShortcut(string link)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    Process[] running = Monitor.ClientProcesses(_cfg.ClientExe);
                    Log("正在关闭客户端（" + running.Length + " 个进程）…", "INFO");
                    foreach (Process p in running) { try { p.Kill(); } catch { } }
                    Thread.Sleep(5000);

                    Process.Start(link);
                    Log("已用快捷方式启动客户端，等待调试端口…", "INFO");
                    DateTime deadline = DateTime.Now.AddSeconds(90);
                    while (DateTime.Now < deadline)
                    {
                        if (_mon.DebugPortAlive())
                        {
                            Log("客户端已带调试端口启动（" + _cfg.DebugPort + "），以后不用再重启了", "OK");
                            return;
                        }
                        Thread.Sleep(1500);
                    }
                    Log("客户端启动了，但调试端口没响应，点「诊断」看看", "WARN");
                }
                catch (Exception ex)
                {
                    Log("重启客户端失败：" + ex.Message, "ERR");
                }
            });
        }

        /// <summary>日志区双击展开 / 收起。</summary>
        private void ToggleLogHeight()
        {
            _logExpanded = !_logExpanded;
            int listH = _logExpanded ? 208 : 74;
            int cardH = listH + 52;
            _lstLog.Height = listH;
            _cardLog.Height = cardH;

            int bottomTop = _cardLog.Top + cardH + 10;
            _btnSave.Top = bottomTop;
            _btnImport.Top = bottomTop;
            _btnExport.Top = bottomTop;
            _btnLog.Top = bottomTop;
            foreach (Control c in Controls)
            {
                RoundedButton b = c as RoundedButton;
                if (b != null && b.Text == "退出") b.Top = bottomTop;
            }
            ClientSize = new Size(480, bottomTop + 32 + 16);
            Native.RoundWindow(this);
        }

        // ---------------------------------------------------- 日志 / 提示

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
                bool routine = (level == "INFO");
                if (routine && message == _lastFileMessage) return;
                _lastFileMessage = message;

                string path = Config.LogPath;
                string dir = System.IO.Path.GetDirectoryName(path);
                if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
                System.IO.FileInfo fi = new System.IO.FileInfo(path);
                if (fi.Exists && fi.Length > 512 * 1024)
                {
                    System.IO.File.Copy(path, path + ".1", true);
                    System.IO.File.WriteAllText(path, "", new UTF8Encoding(false));
                }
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
                UpdateTrayIcon(false);
                Log("已停止监视", "INFO");
                return;
            }

            SaveFromUi();
            if (_cfg.Uids.Count == 0)
            {
                MessageBox.Show(this, "先添加要监视的 UID。", "还没有目标", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _failStreak = 0;
            _nextPollAt = DateTime.MinValue;
            _timer.Start();
            _btnToggle.Text = "停止监视";
            _btnToggle.FillColor = Color.FromArgb(94, 104, 122);
            _btnToggle.HoverColor = Color.FromArgb(112, 122, 140);
            _btnToggle.PressColor = Color.FromArgb(74, 84, 102);
            _pill.Set(LiveState.Idle, "监视中");
            LayoutStatus();
            Log("开始监视 " + _cfg.Uids.Count + " 个 UID，每 " + _cfg.IntervalSeconds + " 秒查一次", "OK");
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (!_timer.Enabled) return;
            if (_busy) return;
            if (DateTime.Now < _nextPollAt)
            {
                int left = (int)Math.Ceiling((_nextPollAt - DateTime.Now).TotalSeconds);
                if (left >= 0)
                {
                    _lblLast.Text = "下次查询 " + left + "s";
                    LayoutStatus();
                }
                return;
            }
            ScheduleNext();
            PollCycle(false);
        }

        /// <summary>按已保存的间隔排下一次；间隔只在点「保存」时更新。</summary>
        private void ScheduleNext()
        {
            int baseSec = Math.Max(5, _cfg.IntervalSeconds);
            double factor = Math.Pow(2, Math.Min(_failStreak, 4));
            int delay = (int)Math.Min(baseSec * factor, 300);
            Random r = new Random(Environment.TickCount);
            int jitter = (int)(delay * 0.15 * (r.NextDouble() * 2 - 1));
            delay = Math.Max(5, delay + jitter);
            _nextPollAt = DateTime.Now.AddSeconds(delay);
        }

        private void ManualCheck()
        {
            SaveFromUi();
            if (_cfg.Uids.Count == 0)
            {
                MessageBox.Show(this, "先添加要监视的 UID。", "还没有目标", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            PollCycle(true);
        }

        private void PollCycle(bool manual)
        {
            if (_busy) return;
            _busy = true;
            long[] uids = _cfg.Uids.ToArray();
            ThreadPool.QueueUserWorkItem(delegate
            {
                LiveInfo[] infos = new LiveInfo[uids.Length];
                int next = -1;
                int left = Math.Min(3, Math.Max(1, uids.Length));
                ManualResetEvent done = new ManualResetEvent(false);
                for (int w = 0; w < left; w++)
                {
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        while (true)
                        {
                            int i = Interlocked.Increment(ref next);
                            if (i >= uids.Length) break;
                            try { infos[i] = _mon.Query(uids[i]); }
                            catch (Exception ex) { infos[i] = new LiveInfo { Error = ex.Message }; }
                            Thread.Sleep(150);
                        }
                        if (Interlocked.Decrement(ref left) == 0) done.Set();
                    });
                }
                done.WaitOne(60000);

                List<KeyValuePair<long, LiveInfo>> results = new List<KeyValuePair<long, LiveInfo>>();
                for (int i = 0; i < uids.Length; i++)
                {
                    LiveInfo one = infos[i];
                    if (one == null) one = new LiveInfo { Error = "查询超时" };
                    results.Add(new KeyValuePair<long, LiveInfo>(uids[i], one));
                }
                try { BeginInvoke(new Action(delegate { ApplyResults(results, manual); })); }
                catch { _busy = false; }
            });
        }

        private void ApplyResults(List<KeyValuePair<long, LiveInfo>> results, bool manual)
        {
            try
            {
                int okCount = 0, liveCount = 0;
                List<KeyValuePair<long, LiveInfo>> toOpen = new List<KeyValuePair<long, LiveInfo>>();

                foreach (KeyValuePair<long, LiveInfo> kv in results)
                {
                    long uid = kv.Key;
                    LiveInfo info = kv.Value;
                    TargetState st;
                    if (!_states.TryGetValue(uid, out st)) { st = new TargetState { Uid = uid }; _states[uid] = st; }
                    int prev = st.Live;

                    if (!info.Ok)
                    {
                        st.Live = 2;
                        st.Error = info.Error;
                        Log("UID " + uid + " 查询失败：" + info.Error, "WARN");
                        continue;
                    }
                    if (info.RoomId <= 0)
                    {
                        st.Live = 2;
                        st.Error = info.Error.Length > 0 ? info.Error : "查不到直播间";
                        Log("UID " + uid + " 查不到直播间", "WARN");
                        continue;
                    }

                    okCount++;
                    st.RoomId = info.RoomId;
                    st.Title = info.Title;
                    st.Uname = info.Uname;
                    st.Error = "";
                    bool live = info.LiveStatus == 1;
                    st.Live = live ? 1 : 0;
                    if (live) liveCount++;

                    if (live && prev != 1)
                    {
                        Log("UID " + uid + " 开播了！房间 " + info.RoomId + "  " + info.Title, "OK");
                        toOpen.Add(kv);
                    }
                    else if (!live && prev == 1)
                    {
                        Log("UID " + uid + " 已下播", "INFO");
                        st.OpenDone = false;
                    }
                    else if (live && !st.OpenDone && !_cfg.NotifyOnly)
                    {
                        toOpen.Add(kv);
                    }
                    else if (manual)
                    {
                        Log("UID " + uid + " " + (live ? "直播中" : "未开播") + "  房间 " + info.RoomId +
                            (info.Title.Length > 0 ? "  " + info.Title : ""), "OK");
                    }

                    if (info.RoomId > 0) { _lastRoomText = "https://live.bilibili.com/" + info.RoomId; _btnCopy.Enabled = true; }
                }

                if (liveCount > 0)
                {
                    _pill.Set(LiveState.Live, liveCount == 1 ? "直播中" : liveCount + " 个直播中");
                    _lblWho.Text = _cfg.Uids.Count + " 个目标";
                }
                else if (okCount > 0)
                {
                    _pill.Set(LiveState.Offline, "未开播");
                    _lblWho.Text = _cfg.Uids.Count + " 个目标";
                }
                else
                {
                    _pill.Set(LiveState.Error, "查询失败");
                    _lblWho.Text = "";
                }
                _lblLast.Text = "最近查询 " + DateTime.Now.ToString("HH:mm:ss");
                LayoutStatus();
                UpdateTrayIcon(liveCount > 0);

                RefreshTargets();
                _failStreak = okCount > 0 ? 0 : Math.Min(_failStreak + 1, 5);

                if (toOpen.Count > 0) OpenRooms(toOpen);
            }
            catch (Exception ex)
            {
                Log("处理查询结果出错：" + ex.Message, "ERR");
            }
            finally
            {
                _busy = false;
            }
        }

        private void OpenRooms(List<KeyValuePair<long, LiveInfo>> rooms)
        {
            if (_cfg.NotifyOnly)
            {
                foreach (KeyValuePair<long, LiveInfo> kv in rooms)
                    Toast("B站开播提醒", kv.Value.Title + "\n直播间：" + kv.Value.RoomId + "\n（只提示，未打开）");
                return;
            }

            _busy = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                foreach (KeyValuePair<long, LiveInfo> kv in rooms)
                {
                    try
                    {
                        LiveInfo info = kv.Value;
                        Toast("B站开播提醒", info.Title + "\n直播间：" + info.RoomId);
                        bool ok = _mon.OpenRoom(info.RoomId);
                        string url = "https://live.bilibili.com/" + info.RoomId;

                        if (ok)
                        {
                            TargetState st;
                            if (_states.TryGetValue(kv.Key, out st)) st.OpenDone = true;
                            Log("已打开直播间：" + info.RoomId, "OK");
                        }
                        else if (_mon.WantsBrowser)
                        {
                            try { Process.Start(url); Log("已改用浏览器打开：" + url, "WARN"); }
                            catch (Exception ex) { Log("打开浏览器失败：" + ex.Message, "ERR"); }
                        }
                        else
                        {
                            try { Clipboard.SetText(url); } catch { }
                            Log("打开失败，链接已复制到剪贴板：" + url, "ERR");
                            Toast("没能打开直播间", "链接已复制，可以粘到浏览器\n" + url);
                        }
                    }
                    catch (Exception ex)
                    {
                        Log("打开直播间时出现异常：" + ex.Message, "ERR");
                    }
                    Thread.Sleep(1200);
                }
                try { BeginInvoke(new Action(delegate { _busy = false; })); }
                catch { _busy = false; }
            });
        }

        // ---------------------------------------------------- 诊断

        private string BuildDiagnostics()
        {
            StringBuilder sb = new StringBuilder();
            AssemblyName an = Assembly.GetExecutingAssembly().GetName();
            sb.AppendLine("BiliLiveWatch " + an.Version);
            sb.AppendLine("时间      : " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("监视中    : " + (_timer.Enabled ? "是" : "否") + "，失败连击 " + _failStreak);
            sb.AppendLine("目标      : " + (string.Join(", ", _cfg.Uids.ConvertAll(delegate(long u) { return u.ToString(CultureInfo.InvariantCulture); }).ToArray()).Length == 0
                                        ? "(空)"
                                        : string.Join(", ", _cfg.Uids.ConvertAll(delegate(long u) { return u.ToString(CultureInfo.InvariantCulture); }).ToArray())));
            sb.AppendLine("间隔      : " + _cfg.IntervalSeconds + "s");
            sb.AppendLine("客户端    : " + _cfg.ClientExe + "  exists=" + File.Exists(_cfg.ClientExe));
            sb.AppendLine("重启策略  : " + _cfg.ClientRestart);
            sb.AppendLine("调试端口  : " + _cfg.DebugPort);
            sb.AppendLine("客户端进程: " + Monitor.ClientProcesses(_cfg.ClientExe).Length);
            sb.AppendLine("配置位置  : HKCU\\" + Config.RegPath);
            sb.AppendLine();
            sb.AppendLine("── /json/list ──");
            try
            {
                string list = Util.HttpGet("http://127.0.0.1:" + _cfg.DebugPort + "/json/list", 3000);
                sb.AppendLine(list.Length > 900 ? list.Substring(0, 900) + "…" : list);
            }
            catch (Exception ex) { sb.AppendLine("(取不到) " + ex.Message); }

            sb.AppendLine();
            sb.AppendLine("── 主窗口 ──");
            try { sb.AppendLine(_mon.WaitMainReady(3) == null ? "未就绪" : "就绪（bridge 可用）"); }
            catch (Exception ex) { sb.AppendLine("(失败) " + ex.Message); }

            sb.AppendLine();
            sb.AppendLine("── 客户端日志（尾部 20 行）──");
            try
            {
                string log = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                                    @"bilibili\logs\main.log");
                if (File.Exists(log))
                {
                    using (FileStream fs = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        long take = Math.Min(fs.Length, 8192);
                        fs.Seek(-take, SeekOrigin.End);
                        byte[] buf = new byte[take];
                        int got = fs.Read(buf, 0, (int)take);
                        string[] lines = Encoding.UTF8.GetString(buf, 0, got).Split('\n');
                        int from = Math.Max(0, lines.Length - 20);
                        for (int i = from; i < lines.Length; i++) sb.AppendLine(lines[i]);
                    }
                }
                else sb.AppendLine("(没有 main.log)");
            }
            catch (Exception ex) { sb.AppendLine("(读取失败) " + ex.Message); }

            return sb.ToString();
        }

        private void ShowDiagnostics()
        {
            string text;
            try { text = BuildDiagnostics(); }
            catch (Exception ex) { text = "诊断失败：" + ex.Message; }

            Form dlg = new Form();
            dlg.Text = "诊断信息";
            dlg.Font = Ui.Base;
            dlg.StartPosition = FormStartPosition.CenterParent;
            dlg.ClientSize = new Size(620, 460);
            dlg.BackColor = Ui.Bg;
            dlg.ShowInTaskbar = false;

            TextBox box = new TextBox();
            box.Multiline = true;
            box.ReadOnly = true;
            box.ScrollBars = ScrollBars.Both;
            box.WordWrap = false;
            box.Font = new Font("Consolas", 9F);
            box.Location = new Point(14, 14);
            box.Size = new Size(592, 380);
            box.Text = text;
            dlg.Controls.Add(box);

            Button copy = new Button();
            copy.Text = "复制全部";
            copy.Location = new Point(14, 406);
            copy.Size = new Size(110, 34);
            copy.Click += delegate { try { Clipboard.SetText(box.Text); } catch { } };
            dlg.Controls.Add(copy);

            Button close = new Button();
            close.Text = "关闭";
            close.Location = new Point(496, 406);
            close.Size = new Size(110, 34);
            close.Click += delegate { dlg.Close(); };
            dlg.Controls.Add(close);

            dlg.ShowDialog(this);
        }

        // ---------------------------------------------------- 测试

        private void TestOpen()
        {
            SaveFromUi();
            if (_cfg.Uids.Count == 0)
            {
                MessageBox.Show(this, "先添加要监视的 UID。", "还没有目标", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _btnTest.Enabled = false;
            _btnTest.Text = "测试中…";
            Log("开始测试：打开直播间通道", "INFO");
            long firstUid = _cfg.Uids[0];
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = false, browser = false;
                long room = 1;
                try
                {
                    LiveInfo info = _mon.Query(firstUid);
                    room = (info.Ok && info.RoomId > 0) ? info.RoomId : 1;
                    ok = _mon.OpenRoom(room);
                    browser = _mon.WantsBrowser;
                    if (!ok && browser)
                    {
                        try { Process.Start("https://live.bilibili.com/" + room); } catch { }
                    }
                }
                catch (Exception ex)
                {
                    Log("测试线程异常：" + ex.Message, "ERR");
                }
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        _btnTest.Enabled = true;
                        _btnTest.Text = "测试打开";
                        MessageBox.Show(this,
                            ok ? "通道正常，已经让客户端打开了直播间 " + room + "。"
                               : browser ? "按设置改用浏览器打开了直播间 " + room + "。"
                                         : "没能打开直播间，看日志里的提示。",
                            ok ? "测试成功" : "测试结束",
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
                IntPtr rgn = CreateRoundRectRgn(0, 0, f.Width + 1, f.Height + 1, 20, 20);
                SetWindowRgn(f.Handle, rgn, true);
            }
            catch { }
        }

        public static void Cue(IntPtr hwnd, string text)
        {
            try { SendMessage(hwnd, EM_SETCUEBANNER, (IntPtr)1, text); } catch { }
        }
    }

    // ------------------------------------------------------------ 快捷方式

    internal static class Shortcut
    {
        /// <summary>在桌面生成“带调试端口启动客户端”的快捷方式，返回路径。</summary>
        public static string Create(string clientExe, int port)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string link = System.IO.Path.Combine(desktop, "哔哩哔哩（开播监视）.lnk");
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            if (t == null) throw new Exception("系统不支持创建快捷方式");
            dynamic sh = Activator.CreateInstance(t);
            dynamic lnk = sh.CreateShortcut(link);
            lnk.TargetPath = clientExe;
            lnk.Arguments = "--remote-debugging-port=" + port;
            lnk.WorkingDirectory = System.IO.Path.GetDirectoryName(clientExe);
            lnk.IconLocation = clientExe + ",0";
            lnk.Description = "启动哔哩哔哩，并开启开播监视用的本地端口";
            lnk.Save();
            return link;
        }
    }

    // ------------------------------------------------------------ 入口

    internal static class Program
    {
        private const string CrashRegValue = "lastCrash";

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
            if (args.Length > 0 && args[0].Equals("--make-shortcut", StringComparison.OrdinalIgnoreCase))
            {
                try { Console.OutputEncoding = Encoding.UTF8; } catch { }
                Config c = Config.Load();
                c.EnsurePort();
                try { Console.WriteLine("shortcut: " + Shortcut.Create(c.ClientExe, c.DebugPort)); }
                catch (Exception ex) { Console.WriteLine("failed: " + ex.Message); }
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
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { HandleCrash(e.Exception); };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                HandleCrash(e.ExceptionObject as Exception);
            };

            MainForm form = new MainForm();
            if (startMinimized)
            {
                form.WindowState = FormWindowState.Minimized;
                form.ShowInTaskbar = false;
            }
            Application.Run(form);
        }

        private static void HandleCrash(Exception ex)
        {
            string detail = ex == null ? "(未知异常)" : ex.ToString();
            string dir = System.IO.Path.GetDirectoryName(Config.LogPath);
            try
            {
                if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
                File.AppendAllText(System.IO.Path.Combine(dir, "crash.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + Environment.NewLine + detail +
                    Environment.NewLine + new string('-', 60) + Environment.NewLine,
                    new UTF8Encoding(false));
            }
            catch { }

            bool restart = true;
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Config.RegPath))
                {
                    if (k != null)
                    {
                        object v = k.GetValue(CrashRegValue);
                        if (v != null)
                        {
                            DateTime last = new DateTime(Convert.ToInt64(v, CultureInfo.InvariantCulture));
                            if ((DateTime.Now - last).TotalSeconds < 60) restart = false;
                        }
                        k.SetValue(CrashRegValue, DateTime.Now.Ticks, Microsoft.Win32.RegistryValueKind.QWord);
                    }
                }
            }
            catch { }

            try
            {
                MessageBox.Show("程序遇到错误，已记录到：\n" + System.IO.Path.Combine(dir, "crash.log") +
                    "\n\n" + (ex != null ? ex.Message : "") +
                    (restart ? "\n\n点确定后会自动重新启动。" : "\n\n短时间内重复出错，这次不再自动重启。"),
                    "出错了", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }

            if (restart)
            {
                try { Process.Start(Application.ExecutablePath, "--minimized"); } catch { }
            }
            Environment.Exit(1);
        }

        private static void SelfTest(bool openRoom)
        {
            try { Console.OutputEncoding = Encoding.UTF8; } catch { }
            Config cfg = Config.Load();
            cfg.EnsurePort();
            string uids = cfg.Uids.Count == 0 ? "(none)" :
                string.Join(",", cfg.Uids.ConvertAll(delegate(long u) { return u.ToString(CultureInfo.InvariantCulture); }).ToArray());

            Console.WriteLine("BiliLiveWatch self-test  v" + Assembly.GetExecutingAssembly().GetName().Version);
            Console.WriteLine("config     : HKCU\\" + Config.RegPath);
            Console.WriteLine("uids       : " + uids);
            Console.WriteLine("interval   : " + cfg.IntervalSeconds + "s");
            Console.WriteLine("client exe : " + cfg.ClientExe + "  exists=" + File.Exists(cfg.ClientExe));
            Console.WriteLine("debug port : " + cfg.DebugPort);
            Console.WriteLine("restart    : " + cfg.ClientRestart);
            Console.WriteLine("log file   : " + (cfg.LogToFile ? Config.LogPath : "(off)"));
            Monitor mon = new Monitor(cfg, delegate(string m, string l) { Console.WriteLine("  [" + l + "] " + m); });

            Console.WriteLine("port state : " + (mon.DebugPortAlive() ? "open" : "closed"));
            Console.WriteLine("client proc: " + Monitor.ClientProcesses(cfg.ClientExe).Length);

            foreach (long u in cfg.Uids)
            {
                LiveInfo info = mon.Query(u);
                if (!info.Ok) Console.WriteLine("query " + u + " : FAILED - " + info.Error);
                else Console.WriteLine("query " + u + " : " + (info.LiveStatus == 1 ? "LIVE" : "offline") +
                                       "  room=" + info.RoomId + "  title=" + info.Title);
            }

            if (openRoom && cfg.Uids.Count > 0)
            {
                LiveInfo info = mon.Query(cfg.Uids[0]);
                long room = info.Ok && info.RoomId > 0 ? info.RoomId : 1;
                Console.WriteLine("open test  : room " + room);
                bool ok = mon.OpenRoom(room);
                Console.WriteLine("open test  : " + (ok ? "SUCCESS" : "FAILED"));
            }
            Console.WriteLine("self-test done");
        }
    }
}
