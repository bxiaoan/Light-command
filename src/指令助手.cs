using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

#region 指令数据

class CustomCommand
{
    public string Phrase;
    public string Target;
    public CustomCommand(string phrase, string target) { Phrase = phrase; Target = target; }
    public override string ToString() { return Phrase; }
}

static class Cmd
{
    static readonly Dictionary<string, string> Map = new Dictionary<string, string>();
    public static readonly List<CustomCommand> CustomCommands = new List<CustomCommand>();

    static void Add(string id, params string[] phrases)
    {
        foreach (string p in phrases) Map[p] = id;
    }

    static Cmd()
    {
        Add("notepad", "打开记事本", "记事本");
        Add("calc", "打开计算器", "计算器");
        Add("paint", "打开画图", "画图");
        Add("explorer", "打开资源管理器", "打开文件管理器", "资源管理器");
        Add("taskmgr", "打开任务管理器", "任务管理器");
        Add("settings", "打开设置", "设置");
        Add("cmd", "打开命令提示符", "打开命令行", "命令提示符");
        Add("browser", "打开浏览器", "浏览器");
        Add("recyclebin", "打开回收站", "回收站");
        Add("baidu", "打开百度", "百度");
        Add("bilibili", "打开哔哩哔哩", "打开b站", "哔哩哔哩");
        Add("zhihu", "打开知乎", "知乎");
        Add("taobao", "打开淘宝", "淘宝");
        Add("jd", "打开京东", "京东");
        Add("bing", "打开必应", "必应");
        Add("volup", "音量调大", "调大音量", "音量大一点");
        Add("voldown", "音量调小", "调小音量", "音量小一点");
        Add("mute", "静音", "取消静音", "切换静音");
        Add("shot", "截图", "截屏", "截个屏", "屏幕截图");
        Add("lock", "锁屏", "锁定电脑");
        Add("desktop", "显示桌面");
        Add("next", "下一首", "切歌");
        Add("prev", "上一首");
        Add("play", "播放音乐", "暂停播放", "播放", "暂停");
        Add("closewin", "关闭窗口", "关闭当前窗口");
        Add("time", "查看时间", "现在几点", "时间");
        Add("date", "查看日期", "今天几号", "日期");
        Add("shutdown", "关机", "关闭电脑");
        Add("restart", "重启", "重启电脑");
        Add("emptybin", "清空回收站");
        Add("exit", "退出", "退出助手", "关闭助手");
    }

    public static int BuiltInCount
    {
        get
        {
            HashSet<string> ids = new HashSet<string>();
            foreach (string v in Map.Values) ids.Add(v);
            return ids.Count;
        }
    }

    public static string CustomFile
    {
        get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "自定义指令.tsv"); }
    }

    public static string Normalize(string raw)
    {
        if (raw == null) return "";
        string s = raw.Trim().ToLowerInvariant();
        StringBuilder b = new StringBuilder();
        foreach (char c in s)
        {
            if (char.IsWhiteSpace(c)) continue;
            if ("，。！？、,.!?;；:：\"'“”‘’".IndexOf(c) >= 0) continue;
            b.Append(c);
        }
        s = b.ToString();
        string[] prefixes = { "请帮我", "麻烦帮我", "帮我", "请", "麻烦", "我要" };
        bool changed = true;
        while (changed)
        {
            changed = false;
            foreach (string p in prefixes)
            {
                if (s.StartsWith(p) && s.Length > p.Length)
                {
                    s = s.Substring(p.Length);
                    changed = true;
                }
            }
        }
        if (s.EndsWith("吧")) s = s.Substring(0, s.Length - 1);
        if (s.EndsWith("一下")) s = s.Substring(0, s.Length - 2);
        return s;
    }

    public static bool IsBuiltIn(string phrase) { return Map.ContainsKey(phrase); }

    public static string Lookup(string raw)
    {
        string s = Normalize(raw);
        if (s.Length == 0) return null;
        string id;
        if (Map.TryGetValue(s, out id)) return id;
        foreach (CustomCommand c in CustomCommands)
            if (c.Phrase == s) return "@" + c.Target;
        return null;
    }

    public static void LoadCustom()
    {
        CustomCommands.Clear();
        if (!File.Exists(CustomFile)) return;
        string[] lines;
        try { lines = File.ReadAllLines(CustomFile, Encoding.UTF8); }
        catch { return; }
        foreach (string line in lines)
        {
            if (line.Length == 0 || line.StartsWith("#")) continue;
            string[] parts = line.Split(new char[] { '\t' }, 2);
            if (parts.Length < 2) continue;
            string p = Normalize(parts[0]);
            string t = parts[1].Trim();
            if (p.Length == 0 || t.Length == 0 || Map.ContainsKey(p)) continue;
            bool dup = false;
            foreach (CustomCommand c in CustomCommands)
                if (c.Phrase == p) { dup = true; break; }
            if (!dup) CustomCommands.Add(new CustomCommand(p, t));
        }
    }

    public static void SaveCustom()
    {
        List<string> lines = new List<string>();
        lines.Add("# 指令\t目标（可用记事本编辑；指令不要和内置指令重复）");
        foreach (CustomCommand c in CustomCommands)
            lines.Add(c.Phrase + "\t" + c.Target);
        File.WriteAllLines(CustomFile, lines.ToArray(), new UTF8Encoding(false));
    }
}

#endregion

#region 设计系统

enum IconKind { Globe, Doc, Calc, Camera, Volume, Desktop, Clock, Check, Alert, Arrow, Clear, Wave }

static class Ui
{
    public static readonly Color Bg = Color.FromArgb(8, 9, 11);
    public static readonly Color BgTop = Color.FromArgb(12, 13, 17);
    public static readonly Color Card = Color.FromArgb(20, 22, 27);
    public static readonly Color CardDeep = Color.FromArgb(15, 17, 21);
    public static readonly Color InputBg = Color.FromArgb(11, 13, 17);
    public static readonly Color Border = Color.FromArgb(39, 43, 52);
    public static readonly Color BorderHover = Color.FromArgb(61, 67, 79);
    public static readonly Color Text = Color.FromArgb(240, 242, 246);
    public static readonly Color Sub = Color.FromArgb(163, 169, 181);
    public static readonly Color Muted = Color.FromArgb(105, 112, 126);
    public static readonly Color Accent = Color.FromArgb(52, 211, 153);
    public static readonly Color AccentSoft = Color.FromArgb(110, 231, 183);
    public static readonly Color Danger = Color.FromArgb(248, 113, 113);
    public static readonly Color Warn = Color.FromArgb(251, 191, 36);
    public static float Phase = 0f;

    public static GraphicsPath RoundRect(Rectangle r, int radius)
    {
        GraphicsPath p = new GraphicsPath();
        int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static Color Mix(Color a, Color b, float t)
    {
        t = Math.Max(0f, Math.Min(1f, t));
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }

    public static void DrawGlow(Graphics g, Rectangle bounds, Color color, int alpha)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0) return;
        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddEllipse(bounds);
            using (PathGradientBrush b = new PathGradientBrush(p))
            {
                b.CenterColor = Color.FromArgb(alpha, color);
                b.SurroundColors = new Color[] { Color.FromArgb(0, color) };
                g.FillEllipse(b, bounds);
            }
        }
    }

    public static void DrawShadow(Graphics g, Rectangle bounds, int radius, int depth)
    {
        for (int i = depth; i >= 1; i--)
        {
            Rectangle r = new Rectangle(bounds.X - i, bounds.Y - i + 2, bounds.Width + i * 2, bounds.Height + i * 2);
            int alpha = 6 + (depth - i) * 2;
            using (GraphicsPath p = RoundRect(r, radius + i))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, 0, 0, 0)))
                g.FillPath(b, p);
        }
    }

    public static void DrawIcon(Graphics g, IconKind kind, Rectangle r, Color color)
    {
        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float x = r.X, y = r.Y, w = r.Width, h = r.Height;
        using (Pen p = new Pen(color, 1.6f))
        {
            p.StartCap = LineCap.Round;
            p.EndCap = LineCap.Round;
            p.LineJoin = LineJoin.Round;
            switch (kind)
            {
                case IconKind.Globe:
                    g.DrawEllipse(p, x + 1, y + 1, w - 2, h - 2);
                    g.DrawEllipse(p, x + w * 0.33f, y + 1, w * 0.34f, h - 2);
                    g.DrawLine(p, x + 1, y + h / 2, x + w - 1, y + h / 2);
                    break;
                case IconKind.Doc:
                    g.DrawRectangle(p, x + 3, y + 1, w - 7, h - 2);
                    g.DrawLine(p, x + 7, y + h * 0.36f, x + w - 7, y + h * 0.36f);
                    g.DrawLine(p, x + 7, y + h * 0.55f, x + w - 7, y + h * 0.55f);
                    g.DrawLine(p, x + 7, y + h * 0.74f, x + w - 10, y + h * 0.74f);
                    break;
                case IconKind.Calc:
                    g.DrawRectangle(p, x + 3, y + 1, w - 6, h - 2);
                    using (SolidBrush b = new SolidBrush(color))
                    {
                        for (int row = 0; row < 3; row++)
                            for (int col = 0; col < 2; col++)
                                g.FillEllipse(b, x + 7 + col * (w - 14) / 2f, y + 7 + row * (h - 14) / 3f, 2.2f, 2.2f);
                    }
                    break;
                case IconKind.Camera:
                    g.DrawRectangle(p, x + 1, y + 5, w - 2, h - 7);
                    g.DrawLine(p, x + w * 0.3f, y + 5, x + w * 0.4f, y + 1);
                    g.DrawLine(p, x + w * 0.7f, y + 5, x + w * 0.6f, y + 1);
                    g.DrawEllipse(p, x + w * 0.35f, y + h * 0.4f, w * 0.3f, h * 0.3f);
                    break;
                case IconKind.Volume:
                    g.DrawPolygon(p, new PointF[] {
                        new PointF(x + 1, y + h * 0.36f), new PointF(x + w * 0.3f, y + h * 0.36f),
                        new PointF(x + w * 0.53f, y + h * 0.16f), new PointF(x + w * 0.53f, y + h * 0.84f),
                        new PointF(x + w * 0.3f, y + h * 0.64f), new PointF(x + 1, y + h * 0.64f) });
                    g.DrawArc(p, x + w * 0.45f, y + h * 0.25f, w * 0.34f, h * 0.5f, -55, 110);
                    g.DrawLine(p, x + w * 0.72f, y + h * 0.24f, x + w * 0.92f, y + h * 0.76f);
                    break;
                case IconKind.Desktop:
                    g.DrawRectangle(p, x + 1, y + 2, w - 2, h - 8);
                    g.DrawLine(p, x + w * 0.28f, y + h - 1, x + w * 0.72f, y + h - 1);
                    g.DrawLine(p, x + w * 0.5f, y + h - 6, x + w * 0.5f, y + h - 1);
                    break;
                case IconKind.Clock:
                    g.DrawEllipse(p, x + 1, y + 1, w - 2, h - 2);
                    g.DrawLine(p, x + w / 2, y + h / 2, x + w / 2, y + h * 0.28f);
                    g.DrawLine(p, x + w / 2, y + h / 2, x + w * 0.68f, y + h * 0.58f);
                    break;
                case IconKind.Check:
                    g.DrawLines(p, new PointF[] {
                        new PointF(x + w * 0.2f, y + h * 0.52f), new PointF(x + w * 0.43f, y + h * 0.74f),
                        new PointF(x + w * 0.82f, y + h * 0.26f) });
                    break;
                case IconKind.Alert:
                    g.DrawEllipse(p, x + 1, y + 1, w - 2, h - 2);
                    g.DrawLine(p, x + w / 2, y + h * 0.3f, x + w / 2, y + h * 0.56f);
                    using (SolidBrush b = new SolidBrush(color))
                        g.FillEllipse(b, x + w / 2 - 1, y + h * 0.7f, 2, 2);
                    break;
                case IconKind.Arrow:
                    g.DrawLine(p, x + 2, y + h / 2, x + w - 3, y + h / 2);
                    g.DrawLine(p, x + w * 0.58f, y + h * 0.3f, x + w - 3, y + h / 2);
                    g.DrawLine(p, x + w * 0.58f, y + h * 0.7f, x + w - 3, y + h / 2);
                    break;
                case IconKind.Clear:
                    g.DrawLine(p, x + w * 0.28f, y + h * 0.28f, x + w * 0.72f, y + h * 0.72f);
                    g.DrawLine(p, x + w * 0.72f, y + h * 0.28f, x + w * 0.28f, y + h * 0.72f);
                    break;
                case IconKind.Wave:
                    g.DrawLine(p, x + 1, y + h * 0.55f, x + 1, y + h * 0.45f);
                    g.DrawLine(p, x + w * 0.32f, y + h * 0.3f, x + w * 0.32f, y + h * 0.7f);
                    g.DrawLine(p, x + w * 0.64f, y + h * 0.18f, x + w * 0.64f, y + h * 0.82f);
                    g.DrawLine(p, x + w - 1, y + h * 0.42f, x + w - 1, y + h * 0.58f);
                    break;
            }
        }
        g.SmoothingMode = old;
    }
}

#endregion

#region 基础控件

class CardPanel : Panel
{
    public bool ShowOrb = false;
    bool hover;

    public CardPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Ui.Card;
        MouseEnter += delegate { hover = true; Invalidate(); };
        MouseLeave += delegate { hover = false; Invalidate(); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath path = Ui.RoundRect(r, 16))
        {
            using (SolidBrush b = new SolidBrush(Ui.Card))
                e.Graphics.FillPath(b, path);
            using (Pen sheen = new Pen(Color.FromArgb(18, 255, 255, 255)))
                e.Graphics.DrawLine(sheen, 16, 1, Width - 17, 1);
            if (ShowOrb) DrawOrb(e.Graphics);
            using (Pen p = new Pen(hover ? Ui.BorderHover : Ui.Border))
                e.Graphics.DrawPath(p, path);
        }
    }

    void DrawOrb(Graphics g)
    {
        float cx = Width - 52, cy = Height - 50, rr = 30;
        int a = 26 + (int)(8 * Math.Sin(Ui.Phase));
        using (Pen p = new Pen(Color.FromArgb(a, Ui.Accent), 1f))
        {
            g.DrawEllipse(p, cx - rr, cy - rr, rr * 2, rr * 2);
            g.DrawEllipse(p, cx - rr, cy - rr * 0.42f, rr * 2, rr * 0.84f);
            g.DrawEllipse(p, cx - rr * 0.42f, cy - rr, rr * 0.84f, rr * 2);
        }
        using (Pen p = new Pen(Color.FromArgb(a + 18, Ui.AccentSoft), 1.4f))
        {
            float start = Ui.Phase * 40f;
            g.DrawArc(p, cx - rr - 5, cy - rr - 5, rr * 2 + 10, rr * 2 + 10, start, 52);
        }
        double ang = Ui.Phase * 0.8;
        float px = cx + (float)(Math.Cos(ang) * (rr + 5));
        float py = cy + (float)(Math.Sin(ang) * (rr + 5));
        using (SolidBrush b = new SolidBrush(Color.FromArgb(90, Ui.Accent)))
            g.FillEllipse(b, px - 1.6f, py - 1.6f, 3.2f, 3.2f);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width <= 0 || Height <= 0) return;
        using (GraphicsPath p = Ui.RoundRect(new Rectangle(0, 0, Width, Height), 16))
        {
            Region old = Region;
            Region = new Region(p);
            if (old != null) old.Dispose();
        }
    }
}

enum SoftStyle { Primary, Secondary, Ghost, Danger }

class SoftButton : Button
{
    public SoftStyle Style = SoftStyle.Secondary;
    public int Radius = 10;
    bool hover, down;

    public SoftButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        TabStop = false;
        Cursor = Cursors.Hand;
        Font = new Font("Microsoft YaHei UI", 9F);
        BackColor = Ui.Card;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        Color fill, text, border;
        switch (Style)
        {
            case SoftStyle.Primary:
                fill = down ? Color.FromArgb(34, 180, 128) : (hover ? Ui.AccentSoft : Ui.Accent);
                text = Color.FromArgb(7, 20, 14);
                border = Color.FromArgb(0, 0, 0, 0);
                break;
            case SoftStyle.Ghost:
                fill = down ? Color.FromArgb(30, 34, 41) : (hover ? Color.FromArgb(24, 27, 33) : Ui.Card);
                text = hover ? Ui.Text : Ui.Sub;
                border = Color.FromArgb(0, 0, 0, 0);
                break;
            case SoftStyle.Danger:
                fill = down ? Color.FromArgb(66, 28, 32) : (hover ? Color.FromArgb(54, 24, 28) : Color.FromArgb(38, 21, 24));
                text = Ui.Danger;
                border = Color.FromArgb(92, 46, 52);
                break;
            default:
                fill = down ? Color.FromArgb(31, 35, 43) : (hover ? Color.FromArgb(34, 38, 46) : Color.FromArgb(26, 29, 36));
                text = Ui.Text;
                border = hover ? Ui.BorderHover : Ui.Border;
                break;
        }
        using (GraphicsPath p = Ui.RoundRect(r, Radius))
        {
            using (SolidBrush b = new SolidBrush(fill)) e.Graphics.FillPath(b, p);
            if (border.A > 0)
                using (Pen pen = new Pen(border)) e.Graphics.DrawPath(pen, p);
            if (Focused)
                using (Pen pen = new Pen(Color.FromArgb(110, Ui.Accent))) e.Graphics.DrawPath(pen, p);
        }
        TextRenderer.DrawText(e.Graphics, Text, Font, r, text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width <= 0 || Height <= 0) return;
        using (GraphicsPath p = Ui.RoundRect(new Rectangle(0, 0, Width, Height), Radius))
        {
            Region old = Region;
            Region = new Region(p);
            if (old != null) old.Dispose();
        }
    }
}

class InputShell : Panel
{
    public readonly TextBox Box = new TextBox();
    public string Placeholder = "";
    bool focused;

    public InputShell()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Ui.InputBg;
        Box.BorderStyle = BorderStyle.None;
        Box.BackColor = Ui.InputBg;
        Box.ForeColor = Ui.Text;
        Box.Font = new Font("Microsoft YaHei UI", 12.5F);
        Box.SetBounds(14, 12, 100, 26);
        Box.Enter += delegate { focused = true; Invalidate(); };
        Box.Leave += delegate { focused = false; Invalidate(); };
        Controls.Add(Box);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SendMessage(Box.Handle, 0x1501, (IntPtr)1, Placeholder ?? "");
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Box.SetBounds(14, (Height - Box.Height) / 2, Math.Max(20, Width - 28), Box.Height);
        if (Width <= 0 || Height <= 0) return;
        using (GraphicsPath p = Ui.RoundRect(new Rectangle(0, 0, Width, Height), 12))
        {
            Region old = Region;
            Region = new Region(p);
            if (old != null) old.Dispose();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath p = Ui.RoundRect(r, 12))
        {
            using (SolidBrush b = new SolidBrush(Ui.InputBg)) e.Graphics.FillPath(b, p);
            using (Pen pen = new Pen(focused ? Color.FromArgb(95, Ui.Accent) : Ui.Border))
                e.Graphics.DrawPath(pen, p);
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
}

class PulseDot : Control
{
    public Color DotColor = Ui.Accent;
    public bool Pulse = true;

    public PulseDot()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Size = new Size(16, 16);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        float cx = Width / 2f, cy = Height / 2f;
        if (Pulse)
        {
            float rr = 3.2f + (float)(Math.Sin(Ui.Phase) * 1.2);
            using (SolidBrush ring = new SolidBrush(Color.FromArgb(36, DotColor)))
                e.Graphics.FillEllipse(ring, cx - rr - 2, cy - rr - 2, (rr + 2) * 2, (rr + 2) * 2);
        }
        using (SolidBrush b = new SolidBrush(DotColor))
            e.Graphics.FillEllipse(b, cx - 3, cy - 3, 6, 6);
    }
}

class ToastView : Control
{
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly Font msgFont = new Font("Microsoft YaHei UI", 9F);
    string message = "";
    bool error;
    int elapsed, targetTop;

    public ToastView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.FromArgb(24, 27, 33);
        Size = new Size(372, 46);
        Visible = false;
        timer.Interval = 16;
        timer.Tick += delegate { Tick(); };
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width <= 0 || Height <= 0) return;
        using (GraphicsPath p = Ui.RoundRect(new Rectangle(0, 0, Width, Height), 12))
        {
            Region old = Region;
            Region = new Region(p);
            if (old != null) old.Dispose();
        }
    }

    public void Pop(string text, bool isError, int y)
    {
        message = text;
        error = isError;
        targetTop = y;
        elapsed = 0;
        Top = y - 8;
        Left = (Parent == null ? 0 : (Parent.ClientSize.Width - Width) / 2);
        Visible = true;
        BringToFront();
        timer.Start();
        Invalidate();
    }

    void Tick()
    {
        elapsed += timer.Interval;
        if (elapsed < 160)
        {
            float t = elapsed / 160f;
            float e = 1 - (1 - t) * (1 - t);
            Top = targetTop - (int)(8 * (1 - e));
        }
        else if (elapsed < 2800)
        {
            Top = targetTop;
        }
        else if (elapsed < 3050)
        {
            float t = (elapsed - 2800) / 250f;
            Top = targetTop - (int)(8 * t);
        }
        else
        {
            timer.Stop();
            Visible = false;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath p = Ui.RoundRect(r, 12))
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(24, 27, 33))) e.Graphics.FillPath(b, p);
            using (Pen pen = new Pen(error ? Color.FromArgb(96, Ui.Danger) : Color.FromArgb(74, Ui.Accent)))
                e.Graphics.DrawPath(pen, p);
        }
        using (SolidBrush b = new SolidBrush(error ? Color.FromArgb(32, Ui.Danger) : Color.FromArgb(28, Ui.Accent)))
            e.Graphics.FillEllipse(b, 14, 13, 20, 20);
        Ui.DrawIcon(e.Graphics, error ? IconKind.Alert : IconKind.Check,
            new Rectangle(19, 18, 10, 10), error ? Ui.Danger : Ui.Accent);
        TextRenderer.DrawText(e.Graphics, message, msgFont,
            new Rectangle(44, 0, Width - 58, Height), Ui.Text,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }
}

class ActionTile : Control
{
    public string Label = "";
    public string Hint = "";
    public string Command = "";
    public IconKind Icon = IconKind.Globe;
    public event EventHandler Activated;
    readonly Font labelFont = new Font("Microsoft YaHei UI", 9.5F);
    readonly Font hintFont = new Font("Microsoft YaHei UI", 7.5F);
    bool hover;

    public ActionTile()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Ui.Card;
        Cursor = Cursors.Hand;
        MouseEnter += delegate { hover = true; Invalidate(); };
        MouseLeave += delegate { hover = false; Invalidate(); };
        Click += delegate { if (Activated != null) Activated(this, EventArgs.Empty); };
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width <= 0 || Height <= 0) return;
        using (GraphicsPath p = Ui.RoundRect(new Rectangle(0, 0, Width, Height), 12))
        {
            Region old = Region;
            Region = new Region(p);
            if (old != null) old.Dispose();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath p = Ui.RoundRect(r, 12))
        {
            using (SolidBrush b = new SolidBrush(hover ? Color.FromArgb(26, 29, 36) : Color.FromArgb(20, 22, 27)))
                e.Graphics.FillPath(b, p);
            using (Pen pen = new Pen(hover ? Color.FromArgb(58, 65, 78) : Color.FromArgb(34, 38, 46)))
                e.Graphics.DrawPath(pen, p);
            using (GraphicsPath ip = Ui.RoundRect(new Rectangle(12, 17, 30, 30), 8))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(16, 18, 23))) e.Graphics.FillPath(b, ip);
                using (Pen pen = new Pen(Color.FromArgb(32, 37, 46))) e.Graphics.DrawPath(pen, ip);
            }
            Ui.DrawIcon(e.Graphics, Icon, new Rectangle(19, 24, 16, 16),
                hover ? Ui.AccentSoft : Color.FromArgb(150, 157, 171));
            TextRenderer.DrawText(e.Graphics, Label, labelFont,
                new Rectangle(52, 13, Width - 72, 22), Ui.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, Hint, hintFont,
                new Rectangle(52, 33, Width - 72, 18), Ui.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            if (hover)
            {
                Ui.DrawIcon(e.Graphics, IconKind.Arrow, new Rectangle(Width - 24, Height / 2 - 6, 12, 12), Ui.Accent);
            }
        }
    }
}

class RecentRow : Control
{
    public string Message = "";
    public string TimeText = "";
    public bool Ok = true;
    public event EventHandler Activated;
    readonly Font msgFont = new Font("Microsoft YaHei UI", 8.5F);
    readonly Font timeFont = new Font("Microsoft YaHei UI", 7F);
    bool hover;

    public RecentRow()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Ui.Card;
        Cursor = Cursors.Hand;
        MouseEnter += delegate { hover = true; Invalidate(); };
        MouseLeave += delegate { hover = false; Invalidate(); };
        Click += delegate { if (Activated != null) Activated(this, EventArgs.Empty); };
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width <= 0 || Height <= 0) return;
        using (GraphicsPath p = Ui.RoundRect(new Rectangle(0, 0, Width, Height), 9))
        {
            Region old = Region;
            Region = new Region(p);
            if (old != null) old.Dispose();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        if (hover)
        {
            using (GraphicsPath p = Ui.RoundRect(new Rectangle(0, 0, Width, Height), 9))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(24, 27, 33)))
                e.Graphics.FillPath(b, p);
        }
        using (SolidBrush b = new SolidBrush(Ok ? Ui.Accent : Ui.Danger))
            e.Graphics.FillEllipse(b, 8, Height / 2 - 2, 4, 4);
        TextRenderer.DrawText(e.Graphics, Message, msgFont,
            new Rectangle(20, 0, Width - 76, Height), Ui.Sub,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(e.Graphics, TimeText, timeFont,
            new Rectangle(Width - 54, 0, 46, Height), Ui.Muted,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }
}

class EmptyState : Control
{
    public string Title = "还没有记录";
    public string Hint = "";
    readonly Font titleFont = new Font("Microsoft YaHei UI", 8.5F);
    readonly Font hintFont = new Font("Microsoft YaHei UI", 7.5F);

    public EmptyState()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Ui.Card;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        int cx = Width / 2;
        int top = 16;
        using (Pen p = new Pen(Color.FromArgb(38, 43, 53)))
            e.Graphics.DrawEllipse(p, cx - 16, top, 32, 32);
        Ui.DrawIcon(e.Graphics, IconKind.Clock, new Rectangle(cx - 8, top + 8, 16, 16), Ui.Muted);
        TextRenderer.DrawText(e.Graphics, Title, titleFont,
            new Rectangle(0, top + 40, Width, 20), Ui.Sub,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine);
        TextRenderer.DrawText(e.Graphics, Hint, hintFont,
            new Rectangle(8, top + 60, Width - 16, 34), Ui.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
    }
}

class LogoMark : Control
{
    public LogoMark()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Ui.BgTop;
        Size = new Size(40, 40);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath p = Ui.RoundRect(new Rectangle(0, 0, 39, 39), 11))
        {
            using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, 40, 40),
                Color.FromArgb(24, 27, 33), Color.FromArgb(13, 15, 19), 90f))
                e.Graphics.FillPath(b, p);
            using (Pen pen = new Pen(Color.FromArgb(48, 54, 66))) e.Graphics.DrawPath(pen, p);
        }
        using (Pen pen = new Pen(Ui.Accent, 2f))
        {
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            e.Graphics.DrawLine(pen, 14, 16, 14, 24);
            e.Graphics.DrawLine(pen, 20, 11, 20, 29);
            e.Graphics.DrawLine(pen, 26, 14, 26, 26);
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width <= 0 || Height <= 0) return;
        using (GraphicsPath p = Ui.RoundRect(new Rectangle(0, 0, Width, Height), 11))
        {
            Region old = Region;
            Region = new Region(p);
            if (old != null) old.Dispose();
        }
    }
}

#endregion

#region 主窗口

class RecentEntry
{
    public string Text;
    public string Message;
    public bool Ok;
    public DateTime At;
}

class MainForm : Form
{
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] static extern bool LockWorkStation();
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHEmptyRecycleBin(IntPtr hwnd, string root, uint flags);

    const int WM_HOTKEY = 0x0312;
    const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_NOREPEAT = 0x4000;
    const byte VK_VOL_UP = 0xAF, VK_VOL_DOWN = 0xAE, VK_VOL_MUTE = 0xAD;
    const byte VK_MEDIA_NEXT = 0xB0, VK_MEDIA_PREV = 0xB1, VK_MEDIA_PLAY = 0xB3;
    const byte VK_LWIN = 0x5B, VK_D = 0x44, VK_F4 = 0x73, VK_ALT = 0x12;

    readonly InputShell commandInput = new InputShell();
    readonly Label statusLabel = new Label();
    readonly PulseDot statusDot = new PulseDot();
    readonly Label engineValue = new Label();
    readonly Label countValue = new Label();
    readonly Label customValue = new Label();
    readonly CardPanel commandCard = new CardPanel();
    readonly CardPanel statusCard = new CardPanel();
    readonly CardPanel quickCard = new CardPanel();
    readonly CardPanel recentCard = new CardPanel();
    readonly List<RecentRow> recentRows = new List<RecentRow>();
    readonly EmptyState recentEmpty = new EmptyState();
    readonly SoftButton clearRecent = new SoftButton();
    readonly ToastView toast = new ToastView();
    readonly Font headerLabelFont = new Font("Microsoft YaHei UI", 7.5F);
    readonly Font headerValueFont = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold);
    readonly List<RecentEntry> recent = new List<RecentEntry>();
    readonly List<Particle> particles = new List<Particle>();
    readonly Random rnd = new Random(7);
    Bitmap background;
    Bitmap noise;
    bool hotkeyOk;
    System.Windows.Forms.Timer animTimer = new System.Windows.Forms.Timer();
    System.Windows.Forms.Timer fadeTimer = new System.Windows.Forms.Timer();
    System.Windows.Forms.Timer introTimer = new System.Windows.Forms.Timer();
    int[] targetTops = new int[4];
    DateTime introStart;

    class Particle
    {
        public float X, Y, R, Speed, Alpha, Phase;
    }

    public MainForm()
    {
        Text = "轻指令 · 语音控制台";
        ClientSize = new Size(900, 624);
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = true;
        BackColor = Ui.Bg;
        ForeColor = Ui.Text;
        Font = new Font("Microsoft YaHei UI", 9F);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        DoubleBuffered = true;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        Cmd.LoadCustom();
        BuildHeader();
        BuildCards();
        BuildFooter();
        BuildParticles();

        toast.SetBounds((ClientSize.Width - toast.Width) / 2, 82, toast.Width, toast.Height);
        Controls.Add(toast);

        animTimer.Interval = 80;
        animTimer.Tick += delegate { Animate(); };
        animTimer.Start();

        fadeTimer.Interval = 18;
        fadeTimer.Tick += delegate
        {
            Opacity += 0.08;
            if (Opacity >= 1) { Opacity = 1; fadeTimer.Stop(); }
        };

        introTimer.Interval = 16;
        introTimer.Tick += delegate { IntroTick(); };

        MouseDown += DragWindow;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ClassStyle |= 0x20000;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int pref = 2;
        try { DwmSetWindowAttribute(Handle, 33, ref pref, 4); } catch { }
        hotkeyOk = RegisterHotKey(Handle, 1, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, 0x20);
        if (!hotkeyOk) SetStatus("快捷键被占用，可从任务栏打开", Ui.Warn);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Opacity = 0;
        fadeTimer.Start();
        targetTops[0] = commandCard.Top;
        targetTops[1] = statusCard.Top;
        targetTops[2] = quickCard.Top;
        targetTops[3] = recentCard.Top;
        commandCard.Top += 8;
        statusCard.Top += 8;
        quickCard.Top += 8;
        recentCard.Top += 8;
        introStart = DateTime.Now;
        introTimer.Start();
        commandInput.Box.Focus();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (hotkeyOk) UnregisterHotKey(Handle, 1);
        base.OnFormClosing(e);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        background = null;
        if (toast != null && toast.Visible)
            toast.Left = (ClientSize.Width - toast.Width) / 2;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (background == null || background.Width != ClientSize.Width || background.Height != ClientSize.Height)
            BuildBackground();
        if (background != null) e.Graphics.DrawImageUnscaled(background, 0, 0);
        DrawParticles(e.Graphics);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        CardPanel[] cards = { commandCard, statusCard, quickCard, recentCard };
        foreach (CardPanel c in cards)
        {
            if (c != null && c.Visible)
                Ui.DrawShadow(e.Graphics, c.Bounds, 16, 6);
        }
        DrawHeaderStatus(e.Graphics);
        using (Pen p = new Pen(Color.FromArgb(30, 34, 42)))
            e.Graphics.DrawLine(p, 28, ClientSize.Height - 46, ClientSize.Width - 28, ClientSize.Height - 46);
    }

    void DrawHeaderStatus(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle r = new Rectangle(552, 22, 139, 29);
        using (GraphicsPath p = Ui.RoundRect(r, 15))
        using (Pen pen = new Pen(Color.FromArgb(72, 63, 70, 83)))
            g.DrawPath(pen, p);

        float cx = 567, cy = 37;
        float rr = 3.5f + (float)(Math.Sin(Ui.Phase) * 0.8);
        using (SolidBrush ring = new SolidBrush(Color.FromArgb(38, Ui.Accent)))
            g.FillEllipse(ring, cx - rr - 2, cy - rr - 2, (rr + 2) * 2, (rr + 2) * 2);
        using (SolidBrush b = new SolidBrush(Ui.Accent))
            g.FillEllipse(b, cx - 3, cy - 3, 6, 6);

        TextRenderer.DrawText(g, "本地引擎", headerLabelFont, new Rectangle(579, 22, 60, 30),
            Ui.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        using (Pen div = new Pen(Color.FromArgb(42, 46, 55)))
            g.DrawLine(div, 646, 31, 646, 53);
        TextRenderer.DrawText(g, "就绪", headerValueFont, new Rectangle(654, 22, 28, 30),
            Ui.Accent, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    void BuildHeader()
    {
        LogoMark logo = new LogoMark();
        logo.SetBounds(28, 18, 40, 40);
        logo.MouseDown += DragWindow;
        Controls.Add(logo);

        Label title = MakeLabel(this, "轻指令", 82, 15, 180, 28, 15F, Ui.Text, FontStyle.Bold);
        title.MouseDown += DragWindow;
        Label sub = MakeLabel(this, "VOICE COMMAND CONSOLE", 84, 42, 240, 18, 7.2F, Ui.Muted, FontStyle.Regular);
        sub.MouseDown += DragWindow;

        SoftButton custom = new SoftButton();
        custom.Text = "自定义指令";
        custom.Style = SoftStyle.Secondary;
        custom.SetBounds(704, 20, 96, 32);
        custom.Click += delegate { OpenSettings(); };
        Controls.Add(custom);

        SoftButton min = new SoftButton();
        min.Text = "—";
        min.Style = SoftStyle.Ghost;
        min.SetBounds(812, 20, 28, 32);
        min.Click += delegate { WindowState = FormWindowState.Minimized; };
        Controls.Add(min);

        SoftButton close = new SoftButton();
        close.Text = "×";
        close.Style = SoftStyle.Ghost;
        close.Font = new Font("Microsoft YaHei UI", 12F);
        close.SetBounds(846, 20, 30, 32);
        close.Click += delegate { Close(); };
        Controls.Add(close);
    }

    void BuildCards()
    {
        commandCard.SetBounds(28, 88, 560, 240);
        statusCard.SetBounds(608, 88, 264, 240);
        statusCard.ShowOrb = true;
        quickCard.SetBounds(28, 344, 560, 216);
        recentCard.SetBounds(608, 344, 264, 216);
        Controls.Add(commandCard);
        Controls.Add(statusCard);
        Controls.Add(quickCard);
        Controls.Add(recentCard);

        // 指令卡
        MakeLabel(commandCard, "COMMAND INPUT", 24, 18, 160, 18, 7.2F, Ui.Muted, FontStyle.Regular);
        PulseDot voiceDot = new PulseDot();
        voiceDot.SetBounds(424, 17, 14, 14);
        voiceDot.Pulse = false;
        voiceDot.DotColor = Ui.Accent;
        voiceDot.BackColor = Ui.Card;
        commandCard.Controls.Add(voiceDot);
        MakeLabel(commandCard, "语音适配器就绪", 442, 14, 110, 20, 7.5F, Ui.Sub, FontStyle.Regular);

        MakeLabel(commandCard, "让一句话，替你做一件事。", 24, 42, 500, 32, 18F, Ui.Text, FontStyle.Bold);

        commandInput.SetBounds(24, 96, 420, 52);
        commandInput.Placeholder = "说“打开计算器”，或在这里输入…";
        commandInput.Box.KeyDown += InputKeyDown;
        commandCard.Controls.Add(commandInput);

        SoftButton run = new SoftButton();
        run.Text = "执行";
        run.Style = SoftStyle.Primary;
        run.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        run.SetBounds(456, 96, 80, 52);
        run.Click += delegate { ExecuteText(commandInput.Box.Text, false); };
        commandCard.Controls.Add(run);

        statusDot.SetBounds(24, 164, 16, 16);
        statusDot.BackColor = Ui.Card;
        commandCard.Controls.Add(statusDot);
        statusLabel.Text = "等待指令";
        statusLabel.ForeColor = Ui.Muted;
        statusLabel.BackColor = Ui.Card;
        statusLabel.AutoEllipsis = true;
        statusLabel.Font = new Font("Microsoft YaHei UI", 8.5F);
        statusLabel.SetBounds(42, 160, 330, 24);
        commandCard.Controls.Add(statusLabel);

        MakeLabel(commandCard, "回车执行   ·   Ctrl + Alt + 空格 聚焦", 330, 208, 206, 18, 7.5F, Ui.Muted,
            FontStyle.Regular).TextAlign = ContentAlignment.MiddleRight;

        // 状态卡
        MakeLabel(statusCard, "SYSTEM", 24, 18, 120, 18, 7.2F, Ui.Muted, FontStyle.Regular);
        MakeLabel(statusCard, "LIVE", 204, 15, 36, 20, 7.2F, Ui.Accent, FontStyle.Bold).TextAlign = ContentAlignment.MiddleRight;
        AddDivider(statusCard, 24, 44, 216);

        MakeLabel(statusCard, "引擎状态", 24, 58, 100, 22, 8.5F, Ui.Muted, FontStyle.Regular);
        engineValue.Text = "运行中";
        StyleValue(engineValue, 128, 58, 112);
        statusCard.Controls.Add(engineValue);

        MakeLabel(statusCard, "可用指令", 24, 96, 100, 22, 8.5F, Ui.Muted, FontStyle.Regular);
        countValue.Text = Cmd.BuiltInCount.ToString();
        StyleValue(countValue, 128, 96, 112);
        statusCard.Controls.Add(countValue);

        MakeLabel(statusCard, "自定义", 24, 134, 100, 22, 8.5F, Ui.Muted, FontStyle.Regular);
        customValue.Text = Cmd.CustomCommands.Count.ToString();
        StyleValue(customValue, 128, 134, 112);
        statusCard.Controls.Add(customValue);

        AddDivider(statusCard, 24, 172, 130);

        // 快捷操作
        MakeLabel(quickCard, "快捷操作", 24, 18, 120, 24, 11F, Ui.Text, FontStyle.Bold);
        MakeLabel(quickCard, "点击立即执行", 430, 20, 106, 20, 7.5F, Ui.Muted, FontStyle.Regular)
            .TextAlign = ContentAlignment.MiddleRight;

        string[,] actions = {
            { "浏览器", "默认浏览器", "打开浏览器" },
            { "记事本", "快速记录", "打开记事本" },
            { "计算器", "系统计算器", "打开计算器" },
            { "截图", "保存并复制", "截图" },
            { "静音", "切换声音", "静音" },
            { "显示桌面", "收拢窗口", "显示桌面" }
        };
        IconKind[] icons = { IconKind.Globe, IconKind.Doc, IconKind.Calc, IconKind.Camera, IconKind.Volume, IconKind.Desktop };
        for (int i = 0; i < 6; i++)
        {
            ActionTile tile = new ActionTile();
            tile.Label = actions[i, 0];
            tile.Hint = actions[i, 1];
            tile.Command = actions[i, 2];
            tile.Icon = icons[i];
            int col = i % 3, row = i / 3;
            tile.SetBounds(24 + col * 174, 54 + row * 72, 162, 64);
            tile.Activated += delegate(object s, EventArgs a)
            {
                ActionTile t = (ActionTile)s;
                ExecuteText(t.Command, true);
            };
            quickCard.Controls.Add(tile);
        }

        // 最近执行
        MakeLabel(recentCard, "最近执行", 24, 18, 120, 24, 11F, Ui.Text, FontStyle.Bold);
        clearRecent.Text = "清除";
        clearRecent.Style = SoftStyle.Ghost;
        clearRecent.Font = new Font("Microsoft YaHei UI", 7.5F);
        clearRecent.SetBounds(196, 16, 44, 26);
        clearRecent.Click += delegate { recent.Clear(); RebuildRecent(); };
        recentCard.Controls.Add(clearRecent);

        recentEmpty.SetBounds(24, 52, 216, 148);
        recentEmpty.Title = "还没有执行记录";
        recentEmpty.Hint = "执行一条指令后\n会出现在这里";
        recentCard.Controls.Add(recentEmpty);
        RebuildRecent();
        RefreshStats();
    }

    void BuildFooter()
    {
        MakeLabel(this, "Ctrl + Alt + 空格 唤出   ·   本地运行，数据不上传", 28, ClientSize.Height - 32, 420, 20,
            7.5F, Ui.Muted, FontStyle.Regular);
        MakeLabel(this, "v1.0", ClientSize.Width - 70, ClientSize.Height - 32, 42, 20,
            7.5F, Ui.Muted, FontStyle.Regular).TextAlign = ContentAlignment.MiddleRight;
    }

    void BuildParticles()
    {
        for (int i = 0; i < 30; i++)
        {
            Particle p = new Particle();
            p.X = rnd.Next(0, ClientSize.Width);
            p.Y = rnd.Next(0, ClientSize.Height);
            p.R = (float)(rnd.NextDouble() * 1.4 + 0.4);
            p.Speed = (float)(rnd.NextDouble() * 0.18 + 0.05);
            p.Alpha = (float)(rnd.NextDouble() * 30 + 12);
            p.Phase = (float)(rnd.NextDouble() * 6.28);
            particles.Add(p);
        }
    }

    void BuildBackground()
    {
        if (noise == null)
        {
            noise = new Bitmap(96, 96);
            Random nr = new Random(11);
            for (int y = 0; y < 96; y++)
                for (int x = 0; x < 96; x++)
                {
                    int a = nr.Next(0, 12);
                    noise.SetPixel(x, y, Color.FromArgb(a, 255, 255, 255));
                }
        }
        background = new Bitmap(Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height));
        using (Graphics g = Graphics.FromImage(background))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Ui.Bg);
            using (LinearGradientBrush b = new LinearGradientBrush(
                new Rectangle(0, 0, ClientSize.Width, ClientSize.Height), Ui.BgTop, Ui.Bg, 90f))
                g.FillRectangle(b, ClientRectangle);
            Ui.DrawGlow(g, new Rectangle(ClientSize.Width - 460, -220, 720, 480), Ui.Accent, 26);
            Ui.DrawGlow(g, new Rectangle(-240, ClientSize.Height - 420, 560, 500), Color.FromArgb(56, 189, 248), 13);
            using (Pen grid = new Pen(Color.FromArgb(7, 255, 255, 255)))
            {
                for (int x = 28; x < ClientSize.Width; x += 64)
                    g.DrawLine(grid, x, 78, x, ClientSize.Height);
                for (int y = 88; y < ClientSize.Height; y += 64)
                    g.DrawLine(grid, 0, y, ClientSize.Width, y);
            }
            using (TextureBrush tb = new TextureBrush(noise))
            {
                tb.WrapMode = WrapMode.Tile;
                g.FillRectangle(tb, ClientRectangle);
            }
        }
    }

    void DrawParticles(Graphics g)
    {
        foreach (Particle p in particles)
        {
            int a = (int)(p.Alpha * (0.65 + 0.35 * Math.Sin(Ui.Phase + p.Phase)));
            if (a <= 0) continue;
            using (SolidBrush b = new SolidBrush(Color.FromArgb(a, Ui.Accent)))
                g.FillEllipse(b, p.X, p.Y, p.R * 2, p.R * 2);
        }
    }

    void Animate()
    {
        Ui.Phase += 0.07f;
        foreach (Particle p in particles)
        {
            p.Y -= p.Speed;
            p.X += (float)Math.Sin(Ui.Phase * 0.4 + p.Phase) * 0.04f;
            if (p.Y < -4) { p.Y = ClientSize.Height + 4; p.X = rnd.Next(0, ClientSize.Width); }
        }
        Invalidate();
        statusCard.Invalidate();
        statusDot.Invalidate();
    }

    void IntroTick()
    {
        int elapsed = (int)(DateTime.Now - introStart).TotalMilliseconds;
        CardPanel[] cards = { commandCard, statusCard, quickCard, recentCard };
        int[] delays = { 0, 40, 80, 120 };
        for (int i = 0; i < cards.Length; i++)
        {
            float t = (elapsed - delays[i]) / 420f;
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            float e = 1 - (float)Math.Pow(1 - t, 3);
            cards[i].Top = targetTops[i] + (int)((1 - e) * 8);
        }
        if (elapsed > 700) introTimer.Stop();
    }

    void InputKeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            ExecuteText(commandInput.Box.Text, false);
        }
        else if (e.KeyCode == Keys.Escape)
        {
            commandInput.Box.Clear();
            SetStatus("已清空", Ui.Muted);
        }
    }

    void ExecuteText(string text, bool fromQuick)
    {
        text = (text ?? "").Trim();
        if (text.Length == 0) return;
        string id = Cmd.Lookup(text);
        if (id == null)
        {
            SetStatus("没听懂“" + text + "”，可在自定义指令里添加", Ui.Danger);
            toast.Pop("没有匹配到指令，试试“打开计算器”", true, 82);
            System.Media.SystemSounds.Hand.Play();
            commandInput.Box.SelectAll();
            return;
        }
        if (id == "exit") { Close(); return; }
        if ((id == "shutdown" || id == "restart" || id == "emptybin") && !ConfirmFor(id))
        {
            SetStatus("已取消", Ui.Muted);
            return;
        }
        try
        {
            string msg;
            if (id.StartsWith("@"))
            {
                Open(id.Substring(1));
                msg = "已执行：" + text;
            }
            else
            {
                msg = Run(id);
            }
            SetStatus(msg, Ui.Accent);
            AddRecent(text, msg, true);
            commandInput.Box.Clear();
            commandInput.Box.Focus();
        }
        catch (Exception ex)
        {
            SetStatus("执行失败：" + ex.Message, Ui.Danger);
            toast.Pop("执行失败：" + ex.Message, true, 82);
            AddRecent(text, "失败", false);
        }
    }

    bool ConfirmFor(string id)
    {
        string message = "确定要关机吗？";
        if (id == "restart") message = "确定要重启吗？";
        if (id == "emptybin") message = "确定清空回收站吗？此操作不可恢复。";
        Opacity = 0.55;
        bool ok;
        using (ConfirmForm f = new ConfirmForm(message))
            ok = f.ShowDialog(this) == DialogResult.OK;
        Opacity = 1;
        commandInput.Box.Focus();
        return ok;
    }

    void AddRecent(string text, string message, bool ok)
    {
        RecentEntry e = new RecentEntry();
        e.Text = text;
        e.Message = message;
        e.Ok = ok;
        e.At = DateTime.Now;
        recent.Insert(0, e);
        while (recent.Count > 3) recent.RemoveAt(recent.Count - 1);
        RebuildRecent();
    }

    void RebuildRecent()
    {
        foreach (RecentRow row in recentRows) recentCard.Controls.Remove(row);
        recentRows.Clear();
        clearRecent.Visible = recent.Count > 0;
        recentEmpty.Visible = recent.Count == 0;
        for (int i = 0; i < recent.Count && i < 3; i++)
        {
            RecentEntry e = recent[i];
            RecentRow row = new RecentRow();
            row.Message = e.Text;
            row.TimeText = Ago(e.At);
            row.Ok = e.Ok;
            row.SetBounds(20, 52 + i * 42, 224, 38);
            row.Activated += delegate(object s, EventArgs a)
            {
                RecentRow r = (RecentRow)s;
                ExecuteText(r.Message, true);
            };
            recentCard.Controls.Add(row);
            recentRows.Add(row);
        }
    }

    static string Ago(DateTime t)
    {
        int s = (int)(DateTime.Now - t).TotalSeconds;
        if (s < 60) return "刚刚";
        if (s < 3600) return (s / 60) + " 分钟前";
        return (s / 3600) + " 小时前";
    }

    void RefreshStats()
    {
        countValue.Text = Cmd.BuiltInCount.ToString();
        customValue.Text = Cmd.CustomCommands.Count.ToString();
    }

    void OpenSettings()
    {
        Opacity = 0.55;
        using (SettingsForm f = new SettingsForm())
            f.ShowDialog(this);
        Opacity = 1;
        Cmd.LoadCustom();
        RefreshStats();
        SetStatus("自定义指令已更新", Ui.Muted);
        commandInput.Box.Focus();
    }

    void DragWindow(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        }
    }

    void SetStatus(string text, Color color)
    {
        statusLabel.Text = text;
        statusLabel.ForeColor = color;
        statusDot.DotColor = color;
        statusDot.Invalidate();
    }

    static Label MakeLabel(Control parent, string text, int x, int y, int w, int h, float size, Color color, FontStyle style)
    {
        Label l = new Label();
        l.Text = text;
        l.Bounds = new Rectangle(x, y, w, h);
        l.AutoSize = false;
        l.BackColor = (parent is CardPanel) ? Ui.Card : Color.Transparent;
        l.ForeColor = color;
        l.Font = new Font("Microsoft YaHei UI", size, style);
        l.TextAlign = ContentAlignment.MiddleLeft;
        l.AutoEllipsis = true;
        parent.Controls.Add(l);
        return l;
    }

    static void StyleValue(Label l, int x, int y, int w)
    {
        l.Bounds = new Rectangle(x, y, w, 22);
        l.AutoSize = false;
        l.BackColor = Ui.Card;
        l.ForeColor = Ui.Text;
        l.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);
        l.TextAlign = ContentAlignment.MiddleRight;
    }

    static void AddDivider(Control parent, int x, int y, int w)
    {
        Panel p = new Panel();
        p.BackColor = Color.FromArgb(34, 38, 46);
        p.SetBounds(x, y, w, 1);
        parent.Controls.Add(p);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == 1)
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            commandInput.Box.Focus();
            commandInput.Box.SelectAll();
            return;
        }
        base.WndProc(ref m);
    }

    static void Key(byte vk, int times)
    {
        for (int i = 0; i < times; i++)
        {
            keybd_event(vk, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, 2, UIntPtr.Zero);
        }
    }

    static void WinKey(byte vk)
    {
        keybd_event(VK_LWIN, 0, 0, UIntPtr.Zero);
        keybd_event(vk, 0, 0, UIntPtr.Zero);
        keybd_event(vk, 0, 2, UIntPtr.Zero);
        keybd_event(VK_LWIN, 0, 2, UIntPtr.Zero);
    }

    internal static void Open(string target)
    {
        target = Environment.ExpandEnvironmentVariables(target);
        ProcessStartInfo psi = new ProcessStartInfo(target);
        psi.UseShellExecute = true;
        if (File.Exists(target)) psi.WorkingDirectory = Path.GetDirectoryName(target);
        Process.Start(psi);
    }

    string Run(string id)
    {
        switch (id)
        {
            case "notepad": Open("notepad.exe"); return "已打开记事本";
            case "calc": Open("calc.exe"); return "已打开计算器";
            case "paint": Open("mspaint.exe"); return "已打开画图";
            case "explorer": Open("explorer.exe"); return "已打开资源管理器";
            case "taskmgr": Open("taskmgr.exe"); return "已打开任务管理器";
            case "settings": Open("ms-settings:"); return "已打开设置";
            case "cmd": Open("cmd.exe"); return "已打开命令提示符";
            case "browser": Open("https://www.bing.com"); return "已打开浏览器";
            case "recyclebin": Open("shell:RecycleBinFolder"); return "已打开回收站";
            case "baidu": Open("https://www.baidu.com"); return "已打开百度";
            case "bilibili": Open("https://www.bilibili.com"); return "已打开哔哩哔哩";
            case "zhihu": Open("https://www.zhihu.com"); return "已打开知乎";
            case "taobao": Open("https://www.taobao.com"); return "已打开淘宝";
            case "jd": Open("https://www.jd.com"); return "已打开京东";
            case "bing": Open("https://www.bing.com"); return "已打开必应";
            case "volup": Key(VK_VOL_UP, 5); return "音量已调大";
            case "voldown": Key(VK_VOL_DOWN, 5); return "音量已调小";
            case "mute": Key(VK_VOL_MUTE, 1); return "已切换静音";
            case "shot": return Screenshot();
            case "lock": LockWorkStation(); return "已锁屏";
            case "desktop": WinKey(VK_D); return "已显示桌面";
            case "next": Key(VK_MEDIA_NEXT, 1); return "下一首";
            case "prev": Key(VK_MEDIA_PREV, 1); return "上一首";
            case "play": Key(VK_MEDIA_PLAY, 1); return "已播放/暂停";
            case "closewin":
                keybd_event(VK_ALT, 0, 0, UIntPtr.Zero);
                keybd_event(VK_F4, 0, 0, UIntPtr.Zero);
                keybd_event(VK_F4, 0, 2, UIntPtr.Zero);
                keybd_event(VK_ALT, 0, 2, UIntPtr.Zero);
                return "已关闭当前窗口";
            case "time": return "现在时间 " + DateTime.Now.ToString("HH:mm");
            case "date": return "今天是 " + DateTime.Now.ToString("yyyy年M月d日 dddd");
            case "shutdown": Process.Start("shutdown", "/s /t 0"); return "正在关机";
            case "restart": Process.Start("shutdown", "/r /t 0"); return "正在重启";
            case "emptybin": SHEmptyRecycleBin(IntPtr.Zero, null, 0x7); return "回收站已清空";
            case "exit": Close(); return "已退出";
        }
        return "未实现";
    }

    static string Screenshot()
    {
        Rectangle r = SystemInformation.VirtualScreen;
        using (Bitmap bmp = new Bitmap(r.Width, r.Height))
        {
            using (Graphics g = Graphics.FromImage(bmp)) g.CopyFromScreen(r.Left, r.Top, 0, 0, r.Size);
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "指令助手截图");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "截图_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
            bmp.Save(file, ImageFormat.Png);
            Clipboard.SetImage(bmp);
            return "截图已保存并复制：" + file;
        }
    }
}

#endregion

#region 确认弹窗

class ConfirmForm : Form
{
    [DllImport("user32.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    public ConfirmForm(string message)
    {
        Text = "确认操作";
        ClientSize = new Size(440, 216);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Ui.Bg;
        ForeColor = Ui.Text;
        Font = new Font("Microsoft YaHei UI", 9F);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        TopMost = true;

        Label title = new Label();
        title.Text = "执行确认";
        title.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        title.ForeColor = Ui.Text;
        title.BackColor = Ui.Bg;
        title.SetBounds(24, 20, 240, 26);
        Controls.Add(title);

        Label msg = new Label();
        msg.Text = message;
        msg.ForeColor = Ui.Sub;
        msg.BackColor = Ui.Bg;
        msg.Font = new Font("Microsoft YaHei UI", 9F);
        msg.SetBounds(24, 62, 392, 70);
        Controls.Add(msg);

        SoftButton cancel = new SoftButton();
        cancel.Text = "取消";
        cancel.Style = SoftStyle.Secondary;
        cancel.SetBounds(222, 156, 92, 38);
        cancel.DialogResult = DialogResult.Cancel;
        Controls.Add(cancel);

        SoftButton ok = new SoftButton();
        ok.Text = "确认执行";
        ok.Style = SoftStyle.Danger;
        ok.SetBounds(322, 156, 94, 38);
        ok.DialogResult = DialogResult.OK;
        Controls.Add(ok);

        AcceptButton = ok;
        CancelButton = cancel;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int pref = 2;
        try { DwmSetWindowAttribute(Handle, 33, ref pref, 4); } catch { }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath p = Ui.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 14))
        using (Pen pen = new Pen(Ui.Border))
            e.Graphics.DrawPath(pen, p);
    }
}

#endregion

#region 设置窗口

class DarkListBox : ListBox
{
    readonly Font phraseFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
    readonly Font targetFont = new Font("Microsoft YaHei UI", 7F);

    public DarkListBox()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        ItemHeight = 48;
        BorderStyle = BorderStyle.None;
        BackColor = Ui.Card;
        ForeColor = Ui.Text;
        IntegralHeight = false;
        Font = new Font("Microsoft YaHei UI", 9F);
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        bool sel = (e.State & DrawItemState.Selected) != 0;
        Rectangle r = new Rectangle(e.Bounds.X + 2, e.Bounds.Y + 2, e.Bounds.Width - 4, e.Bounds.Height - 4);
        using (GraphicsPath p = Ui.RoundRect(r, 9))
        {
            using (SolidBrush b = new SolidBrush(sel ? Color.FromArgb(26, 42, 36) : Ui.Card))
                e.Graphics.FillPath(b, p);
            if (sel)
                using (Pen pen = new Pen(Color.FromArgb(72, Ui.Accent))) e.Graphics.DrawPath(pen, p);
        }
        CustomCommand c = Items[e.Index] as CustomCommand;
        if (c == null) return;
        TextRenderer.DrawText(e.Graphics, c.Phrase, phraseFont,
            new Rectangle(e.Bounds.X + 14, e.Bounds.Y + 6, e.Bounds.Width - 28, 20), Ui.Text,
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(e.Graphics, c.Target, targetFont,
            new Rectangle(e.Bounds.X + 14, e.Bounds.Y + 26, e.Bounds.Width - 28, 16), Ui.Muted,
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }
}

class SettingsForm : Form
{
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    readonly DarkListBox list = new DarkListBox();
    readonly InputShell phraseShell = new InputShell();
    readonly InputShell targetShell = new InputShell();
    readonly Label status = new Label();
    readonly Label emptyHint = new Label();
    CustomCommand editing;
    bool changed;
    System.Windows.Forms.Timer fade = new System.Windows.Forms.Timer();

    TextBox phraseBox { get { return phraseShell.Box; } }
    TextBox targetBox { get { return targetShell.Box; } }

    public SettingsForm()
    {
        Text = "自定义指令";
        ClientSize = new Size(720, 520);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Ui.Bg;
        ForeColor = Ui.Text;
        Font = new Font("Microsoft YaHei UI", 9F);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        TopMost = true;
        DoubleBuffered = true;

        BuildHeader();
        BuildListCard();
        BuildFormCard();
        Cmd.LoadCustom();
        ReloadList();

        fade.Interval = 18;
        fade.Tick += delegate
        {
            Opacity += 0.09;
            if (Opacity >= 1) { Opacity = 1; fade.Stop(); }
        };
        Shown += delegate
        {
            Opacity = 0;
            fade.Start();
            phraseBox.Focus();
        };
        MouseDown += DragWindow;
        KeyPreview = true;
    }

    public bool Changed { get { return changed; } }

    void BuildHeader()
    {
        Label title = new Label();
        title.Text = "自定义指令";
        title.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold);
        title.ForeColor = Ui.Text;
        title.BackColor = Ui.Bg;
        title.SetBounds(24, 18, 300, 30);
        title.MouseDown += DragWindow;
        Controls.Add(title);

        Label sub = new Label();
        sub.Text = "把常用程序、网址或文件夹变成一句话。";
        sub.ForeColor = Ui.Muted;
        sub.BackColor = Ui.Bg;
        sub.Font = new Font("Microsoft YaHei UI", 8F);
        sub.SetBounds(26, 48, 460, 20);
        sub.MouseDown += DragWindow;
        Controls.Add(sub);

        SoftButton close = new SoftButton();
        close.Text = "×";
        close.Style = SoftStyle.Ghost;
        close.Font = new Font("Microsoft YaHei UI", 12F);
        close.SetBounds(672, 16, 30, 30);
        close.Click += delegate { Close(); };
        Controls.Add(close);
    }

    void BuildListCard()
    {
        CardPanel card = new CardPanel();
        card.SetBounds(24, 82, 320, 390);
        Controls.Add(card);

        Label t = new Label();
        t.Text = "已添加";
        t.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        t.ForeColor = Ui.Text;
        t.BackColor = Ui.Card;
        t.SetBounds(20, 18, 140, 22);
        card.Controls.Add(t);

        list.SetBounds(18, 50, 284, 258);
        list.SelectedIndexChanged += delegate
        {
            editing = list.SelectedItem as CustomCommand;
            if (editing == null) return;
            phraseBox.Text = editing.Phrase;
            targetBox.Text = editing.Target;
            SetStatus("正在编辑：" + editing.Phrase, Ui.Muted);
        };
        card.Controls.Add(list);

        emptyHint.Text = "还没有自定义指令\n点下方“新增”开始";
        emptyHint.ForeColor = Ui.Muted;
        emptyHint.BackColor = Ui.Card;
        emptyHint.TextAlign = ContentAlignment.MiddleCenter;
        emptyHint.Font = new Font("Microsoft YaHei UI", 8F);
        emptyHint.SetBounds(18, 150, 284, 50);
        card.Controls.Add(emptyHint);
        emptyHint.BringToFront();

        SoftButton add = new SoftButton();
        add.Text = "新增";
        add.Style = SoftStyle.Secondary;
        add.SetBounds(18, 330, 80, 34);
        add.Click += delegate { NewItem(); };
        card.Controls.Add(add);

        SoftButton del = new SoftButton();
        del.Text = "删除";
        del.Style = SoftStyle.Ghost;
        del.SetBounds(106, 330, 80, 34);
        del.Click += delegate { DeleteItem(); };
        card.Controls.Add(del);
    }

    void BuildFormCard()
    {
        CardPanel card = new CardPanel();
        card.SetBounds(360, 82, 336, 390);
        Controls.Add(card);

        Label t = new Label();
        t.Text = "新增 / 编辑";
        t.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        t.ForeColor = Ui.Text;
        t.BackColor = Ui.Card;
        t.SetBounds(20, 18, 160, 22);
        card.Controls.Add(t);

        AddFieldLabel(card, "指令说法", 20, 52);
        phraseShell.Placeholder = "例如：打开微信";
        phraseShell.SetBounds(20, 74, 296, 46);
        phraseShell.Box.Font = new Font("Microsoft YaHei UI", 10F);
        card.Controls.Add(phraseShell);

        AddFieldLabel(card, "程序 / 网址 / 文件夹", 20, 132);
        targetShell.Placeholder = "选择程序或粘贴路径";
        targetShell.SetBounds(20, 154, 212, 46);
        targetShell.Box.Font = new Font("Microsoft YaHei UI", 9F);
        card.Controls.Add(targetShell);

        SoftButton browse = new SoftButton();
        browse.Text = "浏览…";
        browse.Style = SoftStyle.Secondary;
        browse.Font = new Font("Microsoft YaHei UI", 8F);
        browse.SetBounds(240, 154, 76, 46);
        browse.Click += delegate { Browse(); };
        card.Controls.Add(browse);

        Label hint = new Label();
        hint.Text = "支持 .exe / .lnk / 文件夹 / https:// 网址";
        hint.ForeColor = Ui.Muted;
        hint.BackColor = Ui.Card;
        hint.Font = new Font("Microsoft YaHei UI", 7F);
        hint.SetBounds(20, 206, 300, 18);
        card.Controls.Add(hint);

        SoftButton save = new SoftButton();
        save.Text = "保存";
        save.Style = SoftStyle.Primary;
        save.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
        save.SetBounds(20, 234, 94, 40);
        save.Click += delegate { SaveItem(); };
        card.Controls.Add(save);

        SoftButton test = new SoftButton();
        test.Text = "试运行";
        test.Style = SoftStyle.Secondary;
        test.SetBounds(124, 234, 94, 40);
        test.Click += delegate { TestTarget(); };
        card.Controls.Add(test);

        status.Text = "选择左侧指令可修改，或直接填写后保存。";
        status.ForeColor = Ui.Muted;
        status.BackColor = Ui.Card;
        status.Font = new Font("Microsoft YaHei UI", 8F);
        status.SetBounds(20, 292, 296, 54);
        card.Controls.Add(status);

        Label foot = new Label();
        foot.Text = "保存后立即生效，无需重启。";
        foot.ForeColor = Ui.Muted;
        foot.BackColor = Ui.Bg;
        foot.Font = new Font("Microsoft YaHei UI", 7.5F);
        foot.SetBounds(24, 486, 300, 20);
        Controls.Add(foot);
    }

    static void AddFieldLabel(Control parent, string text, int x, int y)
    {
        Label l = new Label();
        l.Text = text;
        l.ForeColor = Ui.Sub;
        l.BackColor = Ui.Card;
        l.Font = new Font("Microsoft YaHei UI", 8F);
        l.SetBounds(x, y, 300, 18);
        parent.Controls.Add(l);
    }

    void ReloadList()
    {
        list.BeginUpdate();
        list.Items.Clear();
        foreach (CustomCommand c in Cmd.CustomCommands) list.Items.Add(c);
        list.EndUpdate();
        emptyHint.Visible = list.Items.Count == 0;
    }

    void NewItem()
    {
        editing = null;
        list.ClearSelected();
        phraseBox.Clear();
        targetBox.Clear();
        phraseBox.Focus();
        SetStatus("填写新指令后点保存。", Ui.Muted);
    }

    void SaveItem()
    {
        string phrase = Cmd.Normalize(phraseBox.Text);
        string target = targetBox.Text.Trim();
        if (phrase.Length == 0) { SetStatus("请填写指令说法。", Ui.Danger); phraseBox.Focus(); return; }
        if (Cmd.IsBuiltIn(phrase)) { SetStatus("“" + phrase + "”是内置指令，换一个说法。", Ui.Danger); phraseBox.Focus(); return; }
        if (target.Length == 0) { SetStatus("请选择程序或填写目标。", Ui.Danger); targetBox.Focus(); return; }
        foreach (CustomCommand c in Cmd.CustomCommands)
        {
            if (c != editing && c.Phrase == phrase)
            {
                SetStatus("已经有同样的指令了。", Ui.Danger);
                return;
            }
        }
        if (editing == null)
        {
            editing = new CustomCommand(phrase, target);
            Cmd.CustomCommands.Add(editing);
        }
        else
        {
            editing.Phrase = phrase;
            editing.Target = target;
        }
        try
        {
            Cmd.SaveCustom();
            changed = true;
            ReloadList();
            list.SelectedItem = editing;
            SetStatus("已保存，现在就可以用了。", Ui.Accent);
        }
        catch (Exception ex)
        {
            SetStatus("保存失败：" + ex.Message, Ui.Danger);
        }
    }

    void DeleteItem()
    {
        if (editing == null) { SetStatus("先在左侧选择要删除的指令。", Ui.Danger); return; }
        if (MessageBox.Show("删除“" + editing.Phrase + "”？", "请确认", MessageBoxButtons.YesNo,
            MessageBoxIcon.Question) != DialogResult.Yes) return;
        Cmd.CustomCommands.Remove(editing);
        try
        {
            Cmd.SaveCustom();
            changed = true;
            NewItem();
            ReloadList();
            SetStatus("已删除。", Ui.Muted);
        }
        catch (Exception ex)
        {
            SetStatus("删除失败：" + ex.Message, Ui.Danger);
        }
    }

    void Browse()
    {
        using (OpenFileDialog d = new OpenFileDialog())
        {
            d.Title = "选择要打开的程序";
            d.Filter = "程序 (*.exe;*.lnk;*.bat;*.cmd)|*.exe;*.lnk;*.bat;*.cmd|所有文件 (*.*)|*.*";
            d.CheckFileExists = true;
            if (d.ShowDialog(this) != DialogResult.OK) return;
            targetBox.Text = d.FileName;
            if (phraseBox.Text.Trim().Length == 0)
                phraseBox.Text = "打开" + Path.GetFileNameWithoutExtension(d.FileName);
            SetStatus("已选择，点保存即可。", Ui.Muted);
        }
    }

    void TestTarget()
    {
        string target = targetBox.Text.Trim();
        if (target.Length == 0) { SetStatus("先填写或选择一个程序。", Ui.Danger); return; }
        try
        {
            MainForm.Open(target);
            SetStatus("已尝试打开。", Ui.Accent);
        }
        catch (Exception ex)
        {
            SetStatus("打不开：" + ex.Message, Ui.Danger);
        }
    }

    void SetStatus(string text, Color color)
    {
        status.Text = text;
        status.ForeColor = color;
    }

    void DragWindow(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int pref = 2;
        try { DwmSetWindowAttribute(Handle, 33, ref pref, 4); } catch { }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) Close();
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Ui.DrawShadow(e.Graphics, new Rectangle(24, 82, 320, 390), 16, 5);
        Ui.DrawShadow(e.Graphics, new Rectangle(360, 82, 336, 390), 16, 5);
        using (GraphicsPath p = Ui.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 14))
        using (Pen pen = new Pen(Ui.Border))
            e.Graphics.DrawPath(pen, p);
    }
}

#endregion

static class Program
{
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main(string[] args)
    {
        SetProcessDPIAware();
        Cmd.LoadCustom();

        if (args.Length >= 2 && args[0] == "--selftest")
        {
            string[] samples = { "打开记事本", "请帮我打开计算器", "截个屏吧", "音量小一点", "打开B站", "现在几点", "退出" };
            StringBuilder log = new StringBuilder();
            foreach (string s in samples) log.AppendLine(s + " => " + (Cmd.Lookup(s) ?? "NONE"));
            File.WriteAllText(args[1], log.ToString(), Encoding.UTF8);
            return;
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length > 0 && args[0] == "--settings") Application.Run(new SettingsForm());
        else Application.Run(new MainForm());
    }
}
