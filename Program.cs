// VRCT Companion — VRCT 附属字幕工具（UI 对齐 VRCT 开源版美术/体验 + SteamVR Overlay(VR)）
// 桌面：原生 WinForms 自绘深色 UI（侧栏开关 + 日志 + 输入条，仿 VRCT 主界面），GDI 软渲染显存≈0
// VR：OpenVR 官方绑定；贴图仅新消息时更新 PNG，透明度/淡出用 SetOverlayAlpha 不重传贴图
// 编译：csc /target:winexe /platform:x64 /optimize+ /codepage:65001 /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll Program.cs openvr_api.cs
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Valve.VR;

static class Program
{
    public static bool Demo;
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread]
    static void Main(string[] args)
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Demo = Array.IndexOf(args, "--demo") >= 0;
        string url = null;
        foreach (string a in args) if (a != "--demo") url = a;
        Application.Run(new MainForm(url));
    }
}

static class Ui
{
    public static readonly Color Bg = Color.FromArgb(43, 45, 49);
    public static readonly Color BgDark = Color.FromArgb(33, 34, 38);
    public static readonly Color Panel = Color.FromArgb(58, 60, 66);
    public static readonly Color PanelHi = Color.FromArgb(74, 77, 82);
    public static readonly Color Border = Color.FromArgb(60, 63, 68);
    public static readonly Color Text = Color.FromArgb(235, 237, 240);
    public static readonly Color Muted = Color.FromArgb(154, 160, 166);
    public static readonly Color OrigText = Color.FromArgb(138, 180, 248); // 原文：柔蓝
    public static readonly Color TransText = Color.FromArgb(255, 213, 145); // 译文：暖琥珀
    public static readonly Color Accent = Color.FromArgb(77, 182, 172);
    public static readonly Color TagRecv = Color.FromArgb(192, 101, 192);
    public static readonly Color Danger = Color.FromArgb(232, 17, 35);
    public static string MsgFontName = "Yu Gothic UI";
    public static Font Make(float px, FontStyle st)
    {
        FontFamily fam;
        try { fam = new FontFamily("Yu Gothic UI"); }
        catch { try { fam = new FontFamily("Microsoft YaHei UI"); } catch { try { fam = new FontFamily("Microsoft YaHei"); } catch { fam = FontFamily.GenericSansSerif; } } }
        return new Font(fam, px, st, GraphicsUnit.Pixel);
    }
    public static Font MakeMsg(float px, FontStyle st)
    {
        try { return new Font(new FontFamily(MsgFontName), px, st, GraphicsUnit.Pixel); }
        catch { return Make(px, st); }
    }
    public static void DarkTitle(IntPtr h)
    {
        try { int v = 1; DwmSetWindowAttribute(h, 20, ref v, 4); }
        catch { }
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);
}

class Msg
{
    public string Orig, Trans;
    public bool Sent;
    public string Time;
}

class VrCfg
{
    public bool Enabled = true;
    public int Tracker = 0;
    public float PX, PY, PZ;
    public float RX, RY, RZ;
    public bool Locked;
    public int Opacity = 90;
    public int Scale = 100;
    public float Display;
    public float Fade;
    public string Serialize()
    {
        return string.Join(",", new string[] {
            Enabled ? "1" : "0", Tracker.ToString(),
            PX.ToString("0.###"), PY.ToString("0.###"), PZ.ToString("0.###"),
            RX.ToString("0.#"), RY.ToString("0.#"), RZ.ToString("0.#"),
            Locked ? "1" : "0", Opacity.ToString(), Scale.ToString(),
            Display.ToString("0.#"), Fade.ToString("0.#") });
    }
    public static VrCfg Parse(string s, VrCfg def)
    {
        try
        {
            string[] a = s.Split(',');
            if (a.Length < 13) return def;
            VrCfg c = new VrCfg();
            c.Enabled = a[0] == "1"; c.Tracker = int.Parse(a[1]);
            c.PX = float.Parse(a[2]); c.PY = float.Parse(a[3]); c.PZ = float.Parse(a[4]);
            c.RX = float.Parse(a[5]); c.RY = float.Parse(a[6]); c.RZ = float.Parse(a[7]);
            c.Locked = a[8] == "1"; c.Opacity = int.Parse(a[9]); c.Scale = int.Parse(a[10]);
            c.Display = float.Parse(a[11]); c.Fade = float.Parse(a[12]);
            return c;
        }
        catch { return def; }
    }
}

// UI 语言（简体中文/日本語/English）；示例文本随语言：示例文本/サンプルテキスト/Sample text
static class Lang
{
    public static int Idx;
    public static string Sample { get { return Idx == 1 ? "サンプルテキスト" : Idx == 2 ? "Sample text" : "示例文本"; } }
    public static string Count(int n) { return Idx == 1 ? n + " 件のメッセージ" : Idx == 2 ? n + " messages" : n + " 条消息"; }
    static readonly Dictionary<string, string[]> M = new Dictionary<string, string[]> {
        { "VRCT 附属字幕", new[]{ "VRCT 附属字幕", "VRCT Companion" } },
        { "VRCT 附属工具", new[]{ "VRCT 附属ツール", "VRCT Companion" } },
        { "转录与翻译日志", new[]{ "文字起こし・翻訳ログ", "Transcription & translation log" } },
        { "单行 Overlay", new[]{ "単行 Overlay", "Single-line overlay" } },
        { "多行 Overlay", new[]{ "複数行 Overlay", "Multi-line overlay" } },
        { "只显示译文", new[]{ "訳文のみ表示", "Translation only" } },
        { "置顶窗口", new[]{ "常に最前面", "Always on top" } },
        { "示例文本", new[]{ "サンプルテキスト", "Sample text" } },
        { "VR 已连接", new[]{ "VR 接続済み", "VR connected" } },
        { "VR 未连接", new[]{ "VR 未接続", "VR not connected" } },
        { "配置", new[]{ "設定", "Settings" } },
        { "字体字号", new[]{ "フォントとサイズ", "Font & size" } },
        { "清屏", new[]{ "ログ消去", "Clear log" } },
        { "立即重连", new[]{ "今すぐ再接続", "Reconnect now" } },
        { "配置…", new[]{ "設定…", "Settings…" } },
        { "输入消息（回车本地测试，不会发进 VRChat）", new[]{ "メッセージ入力（Enter はローカルテスト、VRChat へは送信しません）", "Type a message (Enter = local test, not sent to VRChat)" } },
        { "连接中…", new[]{ "接続中…", "Connecting…" } },
        { "已连接", new[]{ "接続済み", "Connected" } },
        { "已断开 · 3 秒后重连", new[]{ "切断 · 3 秒後に再接続", "Disconnected · retry in 3 s" } },
        { "VRCT 附属工具 · 配置", new[]{ "VRCT 附属ツール · 設定", "VRCT Companion · Settings" } },
        { "连接", new[]{ "接続", "Connection" } },
        { "VRCT 主机 IP（运行 VRCT 的机器）", new[]{ "VRCT ホスト IP（VRCT を実行中のマシン）", "VRCT host IP (machine running VRCT)" } },
        { "端口", new[]{ "ポート", "Port" } },
        { "访问令牌 Token", new[]{ "アクセストークン Token", "Access token" } },
        { "修改后自动重连；地址自动拼为 ws://主机:端口/?token=…", new[]{ "変更後に自動再接続；アドレスは ws://ホスト:ポート/?token=… に自動構成", "Auto-reconnect on change; URL built as ws://host:port/?token=…" } },
        { "启用单行 Overlay", new[]{ "単行 Overlay を有効化", "Enable single-line overlay" } },
        { "启用多行 Overlay", new[]{ "複数行 Overlay を有効化", "Enable multi-line overlay" } },
        { "锁定位置（VR 内不可抓取）", new[]{ "位置をロック（VR 内で掴めない）", "Lock position (not grabbable in VR)" } },
        { "左手", new[]{ "左手", "Left hand" } },
        { "右手", new[]{ "右手", "Right hand" } },
        { "单行", new[]{ "単行", "Single" } },
        { "多行", new[]{ "複数行", "Multi" } },
        { "重置位置", new[]{ "位置をリセット", "Reset position" } },
        { "重置旋转", new[]{ "回転をリセット", "Reset rotation" } },
        { "全部恢复默认", new[]{ "すべて既定に戻す", "Reset all to defaults" } },
        { "发送测试文本到 Overlay", new[]{ "サンプルテキストを Overlay へ送信", "Send sample text to overlay" } },
        { "位置 X (厘米)", new[]{ "位置 X (cm)", "Position X (cm)" } },
        { "位置 Y (厘米)", new[]{ "位置 Y (cm)", "Position Y (cm)" } },
        { "位置 Z (厘米)", new[]{ "位置 Z (cm)", "Position Z (cm)" } },
        { "不透明度 (%)", new[]{ "不透明度 (%)", "Opacity (%)" } },
        { "显示时长 (秒)", new[]{ "表示時間 (秒)", "Display time (s)" } },
        { "旋转 X (度)", new[]{ "回転 X (度)", "Rotation X (°)" } },
        { "旋转 Y (度)", new[]{ "回転 Y (度)", "Rotation Y (°)" } },
        { "旋转 Z (度)", new[]{ "回転 Z (度)", "Rotation Z (°)" } },
        { "UI 缩放 (%)", new[]{ "UI スケール (%)", "UI scale (%)" } },
        { "淡出时长 (秒)", new[]{ "フェード時間 (秒)", "Fade time (s)" } },
        { "VR 内：激光指向未锁定 Overlay，按住扳机/侧键拖动；显示时长 0=常驻，淡出 0=不渐隐；单行只显示接收消息。滑条：滚轮/方向键微调(Shift×10)、靠近 5 的倍数自动吸附、右侧数值框可直接输入回车生效。", new[]{ "VR 内：ロックされていない Overlay にレーザーを向け、トリガー/サイドキー長押しでドラッグ；表示時間 0=常駐、フェード 0=フェードなし；単行は受信メッセージのみ。スライダー：ホイール/矢印キーで微調整(Shift×10)、5 の倍数付近で自動スナップ、右の数値欄は直接入力+Enter で反映。", "In VR: point the laser at an unlocked overlay and hold trigger/grip to drag; display time 0 = permanent, fade 0 = no fade; single-line shows received only. Sliders: wheel/arrow keys nudge (Shift×10), magnetic snap near multiples of 5, right-hand box accepts typed values + Enter." } },
        { "字体与字号", new[]{ "フォントとサイズ", "Font & size" } },
        { "消息字号 60% - 200%", new[]{ "メッセージ字号 60% - 200%", "Message size 60% - 200%" } },
        { "消息字体", new[]{ "メッセージフォント", "Message font" } },
        { "等待语音输入…  可在下方输入框或配置页发送测试文本", new[]{ "音声入力を待機中…  下の入力欄または設定ページからサンプル送信可能", "Waiting for voice input… send samples from the input box or settings" } },
        { "等待语音输入…", new[]{ "音声入力を待機中…", "Waiting for voice input…" } },
        { "发送", new[]{ "送信", "Sent" } },
        { "接收", new[]{ "受信", "Received" } },
        { "VRCT 附属 · 单行", new[]{ "VRCT 附属 · 単行", "VRCT Companion · Single" } },
        { "VRCT 附属 · 多行", new[]{ "VRCT 附属 · 複数行", "VRCT Companion · Multi" } },
        { "UI 语言", new[]{ "UI 言語", "UI language" } }
    };
    public static string T(string zh) { if (Idx == 0) return zh; string[] v; return M.TryGetValue(zh, out v) ? v[Idx - 1] : zh; }
}

// 仿 VRCT 拨动开关
class Toggle : Control
{
    bool on;
    public bool On { get { return on; } set { on = value; Invalidate(); } }
    public event EventHandler Toggled;
    public Toggle()
    {
        Size = new Size(46, 24);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF r = new RectangleF(0, 2, Width - 1, Height - 5);
        using (GraphicsPath p = Round(r, r.Height / 2))
        using (SolidBrush b = new SolidBrush(on ? Ui.Accent : Ui.PanelHi)) g.FillPath(b, p);
        float kx = on ? r.Right - r.Height + 2 : r.X + 2;
        using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, kx, r.Y + 2, r.Height - 4, r.Height - 4);
    }
    protected override void OnMouseClick(MouseEventArgs e)
    {
        on = !on; Invalidate();
        if (Toggled != null) Toggled(this, EventArgs.Empty);
    }
    static GraphicsPath Round(RectangleF r, float rad)
    {
        GraphicsPath p = new GraphicsPath();
        float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

class DarkSlider : Control
{
    int min, max, val;
    float drawVal;
    public int Minimum { get { return min; } set { min = value; } }
    public int Maximum { get { return max; } set { max = value; } }
    public int Value { get { return val; } set { val = value; drawVal = value; Invalidate(); } }
    public event EventHandler ValueChanged;
    bool dragging, hover;
    readonly Timer anim = new Timer();
    public DarkSlider(int minimum, int maximum, int value)
    {
        min = minimum; max = maximum; val = value; drawVal = value;
        Height = 28; Cursor = Cursors.Hand;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        anim.Interval = 16;
        anim.Tick += delegate
        {
            float d = val - drawVal;
            if (Math.Abs(d) < 0.05f) { drawVal = val; anim.Stop(); }
            else drawVal += d * 0.45f; // 圆球平滑跟随，消除跳变
            Invalidate();
        };
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int y = Height / 2;
        using (Pen p = new Pen(Ui.PanelHi, 4f)) g.DrawLine(p, 10, y, Width - 10, y);
        float t = max == min ? 0 : (drawVal - min) / (max - min);
        float x = 10 + t * (Width - 20);
        float r = dragging || hover ? 10f : 8.5f;
        using (SolidBrush b = new SolidBrush(Ui.Accent)) g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
        if (dragging || hover) using (Pen p = new Pen(Color.FromArgb(90, Ui.Accent), 3f)) g.DrawEllipse(p, x - r - 3, y - r - 3, (r + 3) * 2, (r + 3) * 2);
    }
    void Commit(int v)
    {
        v = Math.Max(min, Math.Min(max, v));
        if (v != val) { val = v; if (!anim.Enabled) anim.Start(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }
        Invalidate();
    }
    void SetFromX(int x)
    {
        float t = Math.Max(0, Math.Min(1, (x - 10f) / (Width - 20f)));
        int v = min + (int)Math.Round(t * (max - min));
        int snap = (int)Math.Round(v / 5.0) * 5;
        if (Math.Abs(v - snap) <= 1) v = snap; // 磁吸：靠近 5 的倍数(含 0)自动吸附
        Commit(v);
    }
    protected override void OnMouseDown(MouseEventArgs e) { Focus(); dragging = true; SetFromX(e.X); }
    protected override void OnMouseMove(MouseEventArgs e) { if (dragging) SetFromX(e.X); }
    protected override void OnMouseUp(MouseEventArgs e) { dragging = false; Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); }
    protected override void OnMouseWheel(MouseEventArgs e) { Commit(val + (e.Delta > 0 ? 1 : -1)); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        int step = e.Shift ? 10 : 1;
        if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) { Commit(val - step); e.Handled = true; }
        else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) { Commit(val + step); e.Handled = true; }
        else if (e.KeyCode == Keys.Home) { Commit(min); e.Handled = true; }
        else if (e.KeyCode == Keys.End) { Commit(max); e.Handled = true; }
    }
    protected override bool IsInputKey(Keys keyData) { return true; }
}

class FontPopup : Form
{
    public DarkSlider Slider;
    public ComboBox CmbFont;
    public Action<int> Apply;
    public Action<string> ApplyFont;
    public FontPopup(int pct, string fontName)
    {
        Text = Lang.T("字体与字号");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ClientSize = new Size(320, 140);
        BackColor = Ui.Bg; ForeColor = Ui.Text;
        Font = Ui.Make(13, FontStyle.Regular);
        Label lb = new Label();
        lb.Text = Lang.T("消息字号 60% - 200%");
        lb.Location = new Point(16, 14); lb.AutoSize = true; lb.ForeColor = Ui.Muted;
        Controls.Add(lb);
        Slider = new DarkSlider(60, 200, pct);
        Slider.Location = new Point(16, 40); Slider.Width = 288;
        Slider.ValueChanged += delegate { if (Apply != null) Apply(Slider.Value); };
        Controls.Add(Slider);
        Label lf = new Label();
        lf.Text = Lang.T("消息字体");
        lf.Location = new Point(16, 76); lf.AutoSize = true; lf.ForeColor = Ui.Muted;
        Controls.Add(lf);
        CmbFont = new ComboBox();
        CmbFont.DropDownStyle = ComboBoxStyle.DropDownList;
        CmbFont.Location = new Point(16, 98); CmbFont.Width = 288;
        CmbFont.BackColor = Ui.Panel; CmbFont.ForeColor = Ui.Text; CmbFont.FlatStyle = FlatStyle.Flat;
        List<string> names = new List<string>();
        names.Add("Microsoft YaHei UI");
        try
        {
            foreach (FontFamily f in new InstalledFontCollection().Families)
                if (!names.Contains(f.Name)) names.Add(f.Name);
        }
        catch { }
        CmbFont.Items.AddRange(names.ToArray());
        int sel = names.IndexOf(fontName);
        CmbFont.SelectedIndex = sel >= 0 ? sel : 0;
        CmbFont.SelectedIndexChanged += delegate
        {
            if (ApplyFont != null && CmbFont.SelectedItem != null) ApplyFont(CmbFont.SelectedItem.ToString());
        };
        Controls.Add(CmbFont);
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Ui.DarkTitle(Handle); }
}

// ===== 配置窗口：左导航 + TableLayoutPanel 自动布局（杜绝重叠）=====
class SettingsForm : Form
{
    public TextBox Host, Port, Token;
    public CheckBox ChkSingle, ChkMulti, ChkOnly, ChkLock;
    public ComboBox CmbWhich;
    public RadioButton RbHmd, RbLeft, RbRight;
    public DarkSlider SlPX, SlPY, SlPZ, SlRX, SlRY, SlRZ, SlOp, SlSc, SlDu, SlFa;
    public TextBox[] Vals;
    public Button BtnResetPos, BtnResetRot, BtnSample, BtnResetAll;
    public Action Changed;
    bool loading;
    readonly VrCfg[] cfgs;
    readonly Func<bool> onlyGetter;
    readonly Action<bool> onlySetter;

    public SettingsForm(VrCfg[] cfgs, bool only, Func<bool> og, Action<bool> os, string h, string p, string t)
    {
        this.cfgs = cfgs; onlyGetter = og; onlySetter = os;
        Text = Lang.T("VRCT 附属工具 · 配置");
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = false;
        MinimumSize = new Size(860, 620);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ClientSize = new Size(900, 640);
        BackColor = Ui.Bg; ForeColor = Ui.Text;
        Font = Ui.Make(14, FontStyle.Regular);

        Panel nav = new Panel();
        nav.Dock = DockStyle.Left; nav.Width = 180; nav.BackColor = Ui.BgDark;
        Label title = new Label();
        title.Text = Lang.T("VRCT 附属工具");
        title.ForeColor = Ui.Accent;
        title.Font = Ui.Make(16, FontStyle.Bold);
        title.Location = new Point(18, 20); title.AutoSize = true;
        nav.Controls.Add(title);
        Button navConn = NavBtn(Lang.T("连接"), 62);
        Button navVr = NavBtn("Overlay (VR)", 102);
        nav.Controls.Add(navConn); nav.Controls.Add(navVr);

        TableLayoutPanel pageConn = new TableLayoutPanel();
        pageConn.Dock = DockStyle.Fill; pageConn.BackColor = Ui.Bg;
        pageConn.AutoScroll = true; pageConn.Padding = new Padding(28, 24, 28, 24);
        pageConn.ColumnCount = 1;
        pageConn.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        TableLayoutPanel pageVr = new TableLayoutPanel();
        pageVr.Dock = DockStyle.Fill; pageVr.BackColor = Ui.Bg;
        pageVr.AutoScroll = true; pageVr.Padding = new Padding(28, 20, 28, 24);
        pageVr.ColumnCount = 2;
        pageVr.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        pageVr.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

        Controls.Add(pageVr);
        Controls.Add(pageConn);
        Controls.Add(nav);
        pageVr.Visible = false;
        pageConn.BringToFront();
        navConn.Click += delegate { pageVr.Visible = false; pageConn.Visible = true; pageConn.BringToFront(); };
        navVr.Click += delegate { pageConn.Visible = false; pageVr.Visible = true; pageVr.BringToFront(); };

        // 连接页
        Host = Box(360); Host.Text = h;
        Port = Box(120); Port.Text = p;
        Token = Box(560); Token.Text = t;
        AddRow(pageConn, Lbl(Lang.T("VRCT 主机 IP（运行 VRCT 的机器）")));
        AddRow(pageConn, Host);
        AddRow(pageConn, Lbl(Lang.T("端口")));
        AddRow(pageConn, Port);
        AddRow(pageConn, Lbl(Lang.T("访问令牌 Token")));
        AddRow(pageConn, Token);
        AddRow(pageConn, Lbl(Lang.T("修改后自动重连；地址自动拼为 ws://主机:端口/?token=…")));
        Host.TextChanged += delegate { Fire(); };
        Port.TextChanged += delegate { Fire(); };
        Token.TextChanged += delegate { Fire(); };

        // VR 页
        ChkSingle = Chk(Lang.T("启用单行 Overlay"), true);
        ChkMulti = Chk(Lang.T("启用多行 Overlay"), true);
        ChkOnly = Chk(Lang.T("只显示译文"), only);
        ChkLock = Chk(Lang.T("锁定位置（VR 内不可抓取）"), false);
        pageVr.Controls.Add(ChkSingle, 0, 0);
        pageVr.Controls.Add(ChkMulti, 1, 0);
        pageVr.Controls.Add(ChkOnly, 0, 1);
        pageVr.Controls.Add(ChkLock, 1, 1);
        ChkSingle.CheckedChanged += delegate { cfgs[0].Enabled = ChkSingle.Checked; Fire(); };
        ChkMulti.CheckedChanged += delegate { cfgs[1].Enabled = ChkMulti.Checked; Fire(); };
        ChkOnly.CheckedChanged += delegate { onlySetter(ChkOnly.Checked); Fire(); };
        ChkLock.CheckedChanged += delegate { Cur().Locked = ChkLock.Checked; Fire(); };

        FlowLayoutPanel flTrack = new FlowLayoutPanel();
        flTrack.AutoSize = true; flTrack.Margin = new Padding(3, 10, 3, 6);
        RbHmd = Radio("HMD"); RbLeft = Radio(Lang.T("左手")); RbRight = Radio(Lang.T("右手"));
        flTrack.Controls.Add(RbHmd); flTrack.Controls.Add(RbLeft); flTrack.Controls.Add(RbRight);
        pageVr.Controls.Add(flTrack, 0, 2);
        RbHmd.CheckedChanged += delegate { if (RbHmd.Checked) { Cur().Tracker = 0; Fire(); } };
        RbLeft.CheckedChanged += delegate { if (RbLeft.Checked) { Cur().Tracker = 1; Fire(); } };
        RbRight.CheckedChanged += delegate { if (RbRight.Checked) { Cur().Tracker = 2; Fire(); } };

        FlowLayoutPanel flWhich = new FlowLayoutPanel();
        flWhich.AutoSize = true; flWhich.Margin = new Padding(3, 8, 3, 6);
        CmbWhich = new ComboBox();
        CmbWhich.DropDownStyle = ComboBoxStyle.DropDownList;
        CmbWhich.Items.AddRange(new object[] { Lang.T("单行"), Lang.T("多行") });
        CmbWhich.SelectedIndex = 0;
        CmbWhich.Width = 86;
        CmbWhich.BackColor = Ui.Panel; CmbWhich.ForeColor = Ui.Text; CmbWhich.FlatStyle = FlatStyle.Flat;
        BtnResetPos = Btn(Lang.T("重置位置"), 92);
        BtnResetRot = Btn(Lang.T("重置旋转"), 92);
        flWhich.Controls.Add(CmbWhich); flWhich.Controls.Add(BtnResetPos); flWhich.Controls.Add(BtnResetRot);
        pageVr.Controls.Add(flWhich, 1, 2);
        CmbWhich.SelectedIndexChanged += delegate { LoadOverlay(); };
        BtnResetPos.Click += delegate { VrCfg c = Cur(); if (c.Tracker == 0) { c.PX = 0; c.PY = -0.35f; c.PZ = -0.9f; } else { c.PX = -0.092f; c.PY = -0.065f; c.PZ = 0.309f; } LoadOverlay(); Fire(); };
        BtnResetRot.Click += delegate { VrCfg c = Cur(); if (c.Tracker == 0) { c.RX = c.RY = c.RZ = 0; } else { c.RX = 111.5f; c.RY = 15f; c.RZ = -64.7f; } LoadOverlay(); Fire(); };

        string[] names = { Lang.T("位置 X (厘米)"), Lang.T("位置 Y (厘米)"), Lang.T("位置 Z (厘米)"), Lang.T("不透明度 (%)"), Lang.T("显示时长 (秒)"),
                           Lang.T("旋转 X (度)"), Lang.T("旋转 Y (度)"), Lang.T("旋转 Z (度)"), Lang.T("UI 缩放 (%)"), Lang.T("淡出时长 (秒)") };
        DarkSlider[] sls = new DarkSlider[10];
        sls[0] = SlPX = new DarkSlider(-150, 150, 0);
        sls[1] = SlPY = new DarkSlider(-150, 150, 0);
        sls[2] = SlPZ = new DarkSlider(-150, 150, 0);
        sls[3] = SlOp = new DarkSlider(0, 100, 90);
        sls[4] = SlDu = new DarkSlider(0, 30, 0);
        sls[5] = SlRX = new DarkSlider(-180, 180, 0);
        sls[6] = SlRY = new DarkSlider(-180, 180, 0);
        sls[7] = SlRZ = new DarkSlider(-180, 180, 0);
        sls[8] = SlSc = new DarkSlider(50, 200, 100);
        sls[9] = SlFa = new DarkSlider(0, 50, 0);
        Vals = new TextBox[10];
        for (int i = 0; i < 10; i++)
        {
            int col = i < 5 ? 0 : 1;
            int row = 3 + (i < 5 ? i : i - 5);
            Vals[i] = new TextBox();
            Vals[i].Width = 56; Vals[i].BackColor = Ui.Panel; Vals[i].ForeColor = Ui.Text;
            Vals[i].BorderStyle = BorderStyle.FixedSingle; Vals[i].TextAlign = HorizontalAlignment.Right;
            Vals[i].Font = Ui.Make(13f, FontStyle.Regular);
            pageVr.Controls.Add(SliderRow(names[i], sls[i], Vals[i]), col, row);
            int idx = i;
            sls[i].ValueChanged += delegate { WriteSlider(idx); Fire(); };
            Vals[i].KeyDown += delegate (object s, KeyEventArgs ke) { if (ke.KeyCode == Keys.Enter) { CommitVal(idx); ke.Handled = true; ke.SuppressKeyPress = true; } };
            Vals[i].Leave += delegate { CommitVal(idx); };
        }
        BtnSample = Btn(Lang.T("发送测试文本到 Overlay"), 200);
        BtnResetAll = Btn(Lang.T("全部恢复默认"), 140);
        pageVr.Controls.Add(BtnSample, 0, 8);
        pageVr.Controls.Add(BtnResetAll, 1, 8);
        Label hint = Lbl(Lang.T("VR 内：激光指向未锁定 Overlay，按住扳机/侧键拖动；显示时长 0=常驻，淡出 0=不渐隐；单行只显示接收消息。滑条：滚轮/方向键微调(Shift×10)、靠近 5 的倍数自动吸附、右侧数值框可直接输入回车生效。"));
        hint.MaximumSize = new Size(800, 0);
        pageVr.Controls.Add(hint, 0, 9);
        pageVr.SetColumnSpan(hint, 2);
        for (int r = 0; r < 10; r++) pageVr.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        LoadOverlay();
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Ui.DarkTitle(Handle); }

    static void AddRow(TableLayoutPanel p, Control c)
    {
        c.Margin = new Padding(3, 6, 3, 6);
        p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        p.Controls.Add(c, 0, p.RowCount++);
    }
    static TableLayoutPanel SliderRow(string name, DarkSlider sl, Control val)
    {
        TableLayoutPanel t = new TableLayoutPanel();
        t.Dock = DockStyle.Fill;
        t.Height = 52;
        t.Margin = new Padding(3, 4, 12, 4);
        t.ColumnCount = 3;
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        t.RowCount = 2;
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Label lb = Lbl(name);
        lb.Margin = new Padding(3, 0, 3, 2);
        t.Controls.Add(lb, 0, 0);
        t.SetColumnSpan(lb, 3);
        sl.Dock = DockStyle.Fill;
        sl.Margin = new Padding(3, 4, 8, 4);
        t.Controls.Add(sl, 0, 1);
        t.SetColumnSpan(sl, 2);
        val.Margin = new Padding(0, 8, 3, 4);
        t.Controls.Add(val, 2, 1);
        return t;
    }

    VrCfg Cur() { return cfgs[CmbWhich.SelectedIndex]; }
    // 各轨道默认姿态即 0 基准：滑条显示相对偏移，重置归零
    static float[] BaseP(int tr) { return tr == 0 ? new float[] { 0, -0.35f, -0.9f } : new float[] { -0.092f, -0.065f, 0.309f }; }
    static float[] BaseR(int tr) { return tr == 0 ? new float[] { 0, 0, 0 } : new float[] { 111.5f, 15f, -64.7f }; }
    static int Clamp(int v, int lo, int hi) { return Math.Max(lo, Math.Min(hi, v)); }
    void Fire() { if (!loading && Changed != null) Changed(); }
    void WriteSlider(int i)
    {
        VrCfg c = Cur();
        switch (i)
        {
            case 0: c.PX = BaseP(c.Tracker)[0] + SlPX.Value / 100f; break;
            case 1: c.PY = BaseP(c.Tracker)[1] + SlPY.Value / 100f; break;
            case 2: c.PZ = BaseP(c.Tracker)[2] + SlPZ.Value / 100f; break;
            case 3: c.Opacity = SlOp.Value; break;
            case 4: c.Display = SlDu.Value; break;
            case 5: c.RX = BaseR(c.Tracker)[0] + SlRX.Value; break;
            case 6: c.RY = BaseR(c.Tracker)[1] + SlRY.Value; break;
            case 7: c.RZ = BaseR(c.Tracker)[2] + SlRZ.Value; break;
            case 8: c.Scale = SlSc.Value; break;
            case 9: c.Fade = SlFa.Value / 10f; break;
        }
        ShowVals();
    }
    void ShowVals()
    {
        int[] v = { SlPX.Value, SlPY.Value, SlPZ.Value, SlOp.Value, SlDu.Value, SlRX.Value, SlRY.Value, SlRZ.Value, SlSc.Value };
        for (int i = 0; i < 9; i++) if (!Vals[i].Focused) Vals[i].Text = v[i].ToString();
        if (!Vals[9].Focused) Vals[9].Text = (SlFa.Value / 10f).ToString("0.0");
    }
    DarkSlider SlByIndex(int i)
    {
        switch (i) { case 0: return SlPX; case 1: return SlPY; case 2: return SlPZ; case 3: return SlOp; case 4: return SlDu; case 5: return SlRX; case 6: return SlRY; case 7: return SlRZ; case 8: return SlSc; default: return SlFa; }
    }
    // 右侧数值框手动输入：回车或失焦生效
    void CommitVal(int i)
    {
        DarkSlider s = SlByIndex(i);
        float f;
        if (!float.TryParse(Vals[i].Text.Trim(), out f)) { ShowVals(); return; }
        int v = i == 9 ? (int)Math.Round(f * 10) : (int)Math.Round(f);
        s.Value = Math.Max(s.Minimum, Math.Min(s.Maximum, v));
        WriteSlider(i); Fire(); ShowVals();
    }
    public void LoadOverlay()
    {
        loading = true;
        VrCfg c = Cur();
        ChkLock.Checked = c.Locked;
        RbHmd.Checked = c.Tracker == 0; RbLeft.Checked = c.Tracker == 1; RbRight.Checked = c.Tracker == 2;
        float[] bp = BaseP(c.Tracker), br = BaseR(c.Tracker);
        SlPX.Value = Clamp((int)Math.Round((c.PX - bp[0]) * 100), -150, 150); SlPY.Value = Clamp((int)Math.Round((c.PY - bp[1]) * 100), -150, 150); SlPZ.Value = Clamp((int)Math.Round((c.PZ - bp[2]) * 100), -150, 150);
        SlOp.Value = c.Opacity; SlDu.Maximum = c.Tracker == 0 ? 30 : 60; SlDu.Value = Clamp((int)Math.Round(c.Display), 0, SlDu.Maximum);
        SlRX.Value = Clamp((int)Math.Round(c.RX - br[0]), -180, 180); SlRY.Value = Clamp((int)Math.Round(c.RY - br[1]), -180, 180); SlRZ.Value = Clamp((int)Math.Round(c.RZ - br[2]), -180, 180);
        SlSc.Value = c.Scale; SlFa.Value = (int)Math.Round(c.Fade * 10);
        foreach (DarkSlider s in new DarkSlider[] { SlPX, SlPY, SlPZ, SlRX, SlRY, SlRZ, SlOp, SlSc, SlDu, SlFa }) s.Invalidate();
        ShowVals();
        loading = false;
    }
    public void LoadToggles()
    {
        loading = true;
        ChkSingle.Checked = cfgs[0].Enabled; ChkMulti.Checked = cfgs[1].Enabled; ChkOnly.Checked = onlyGetter();
        loading = false;
    }
    Button NavBtn(string text, int y)
    {
        Button b = new Button();
        b.Text = text;
        b.Location = new Point(10, y);
        b.Size = new Size(160, 36);
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.BackColor = Ui.BgDark;
        b.ForeColor = Ui.Text;
        b.TextAlign = ContentAlignment.MiddleLeft;
        b.Padding = new Padding(12, 0, 0, 0);
        b.Font = Ui.Make(14, FontStyle.Regular);
        return b;
    }
    static Label Lbl(string t)
    {
        Label l = new Label(); l.Text = t; l.AutoSize = true; l.ForeColor = Ui.Muted; return l;
    }
    static TextBox Box(int w)
    {
        TextBox b = new TextBox(); b.Width = w;
        b.BorderStyle = BorderStyle.FixedSingle; b.BackColor = Ui.Panel; b.ForeColor = Ui.Text;
        b.Font = Ui.Make(14, FontStyle.Regular);
        return b;
    }
    static CheckBox Chk(string t, bool v)
    {
        CheckBox c = new CheckBox(); c.Text = t; c.AutoSize = true; c.Checked = v; c.ForeColor = Ui.Text;
        c.Margin = new Padding(3, 8, 3, 8);
        return c;
    }
    static RadioButton Radio(string t)
    {
        RadioButton r = new RadioButton(); r.Text = t; r.AutoSize = true; r.ForeColor = Ui.Text; r.Cursor = Cursors.Hand; return r;
    }
    static Button Btn(string t, int w)
    {
        Button b = new Button(); b.Text = t; b.Width = w; b.Height = 34;
        b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; b.BackColor = Ui.Panel; b.ForeColor = Ui.Text;
        b.Cursor = Cursors.Hand; b.FlatAppearance.MouseOverBackColor = Ui.PanelHi; b.FlatAppearance.MouseDownBackColor = Ui.Border;
        b.Margin = new Padding(3, 10, 3, 6);
        return b;
    }
}

class MainForm : Form
{
    const int TitleH = 40, ToolH = 48, BottomH = 84, SideW = 216;
    readonly List<Msg> msgs = new List<Msg>();
    const int MaxMsgs = 300;
    float msgPx = 17f;
    Font fTag, fOrig, fTrans, fTime, fTitle, fIcon, fUi;
    int scrollOffset, maxOffset;
    bool autoScroll = true;
    bool connected, closing;
    string statusText = Lang.T("连接中…");
    int wsMode;
    ContextMenuStrip menu;
    ComboBox cmbLang;
    int total;
    ClientWebSocket ws;
    string cfgPath;

    Button btnMin, btnMax, btnClose, btnFont, btnCfg, btnSend;
    Toggle tgSingle, tgMulti, tgOnly, tgPin, tgSample;
    // 仿 VRCT：开关开启后按 1s 间隔持续发送示例文本（原文=译文=当前 UI 语言示例）到头显；关闭即停、存量按默认淡出
    readonly Timer sampleTimer = new Timer();
    void SampleTick(object s, EventArgs e) { AddMsg(Lang.Sample, Lang.Sample, false); }
    TextBox txtInput;
    Panel logPanel, bottomPanel, sidePanel;
    FontPopup fontPopup;
    SettingsForm settings;

    string cfgHost = "192.168.10.102", cfgPort = "2231";
    string cfgToken = "";
    string cfgFont = "Yu Gothic UI";
    string wsUrl; readonly string urlOverride;

    VrCfg[] cfgs = new VrCfg[2];
    bool onlyTrans;
    bool vrReady; ulong[] ov = new ulong[2];
    uint[] lastIdx = new uint[2];
    bool[] shown = new bool[2];
    bool[] wristFacing = new bool[2];
    int[] wristChange = new int[2];
    float[] wristAlpha = new float[2];
    Dictionary<uint, bool> handDev = new Dictionary<uint, bool>();
    Dictionary<uint, float[]> handCal = new Dictionary<uint, float[]>();
    // 手势追踪设备识别（SteamVR 把手占用左右手 role，ControllerType/ModelNumber 含 hand）
    bool IsHand(uint idx)
    {
        bool v;
        if (handDev.TryGetValue(idx, out v)) return v;
        v = false;
        try
        {
            ETrackedPropertyError er = ETrackedPropertyError.TrackedProp_Success;
            StringBuilder sb = new StringBuilder(64);
            OpenVR.System.GetStringTrackedDeviceProperty(idx, ETrackedDeviceProperty.Prop_ControllerType_String, sb, 64, ref er);
            if (sb.ToString().ToLower().Contains("hand")) v = true;
            else
            {
                sb = new StringBuilder(64);
                OpenVR.System.GetStringTrackedDeviceProperty(idx, ETrackedDeviceProperty.Prop_ModelNumber_String, sb, 64, ref er);
                v = sb.ToString().ToLower().Contains("hand");
            }
        }
        catch { }
        handDev[idx] = v;
        return v;
    }
    bool[] tDirty = new bool[2];
    float[] lastAlpha = new float[2];
    int[] renderedVer = new int[2];
    int contentVer, lastMsgTick;
    int grabOverlay = -1; uint grabCtrl;
    float[] grabStartPos, grabStartP;
    int vrAttempt;
    readonly Timer vrTimer = new Timer();
    string[] pngPath = new string[2];

    public MainForm(string overrideUrl)
    {
        urlOverride = overrideUrl;
        cfgs[0] = new VrCfg();
        cfgs[0].Tracker = 0; cfgs[0].PY = -0.35f; cfgs[0].PZ = -0.9f; cfgs[0].Opacity = 85; cfgs[0].Display = 8; cfgs[0].Fade = 1;
        cfgs[1] = new VrCfg();
        cfgs[1].Tracker = 1; cfgs[1].PX = -0.092f; cfgs[1].PY = -0.065f; cfgs[1].PZ = 0.309f;
        cfgs[1].RX = 111.5f; cfgs[1].RY = 15f; cfgs[1].RZ = -64.7f;
        cfgs[1].Opacity = 100; cfgs[1].Display = 24; cfgs[1].Scale = 88; cfgs[1].Fade = 0;
        Text = Lang.T("VRCT 附属字幕");
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Ui.Bg;
        MinimumSize = new Size(760, 480);
        StartPosition = FormStartPosition.Manual;
        Size = new Size(1000, 700);
        TopMost = false; // 启动默认不置顶，可用侧栏"置顶窗口"开关手动开启
        ShowInTaskbar = true;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
        catch { try { Icon = new Icon(Path.Combine(Application.StartupPath, "app.ico")); } catch { Icon = SystemIcons.Application; } }
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        cfgPath = Path.Combine(Application.StartupPath, "vrctplugin.cfg");
        pngPath[0] = Path.Combine(Path.GetTempPath(), "vrct_single.png");
        pngPath[1] = Path.Combine(Path.GetTempPath(), "vrct_multi.png");
        LoadCfg();
        wsUrl = urlOverride != null ? urlOverride : BuildWs();
        RebuildFonts();

        btnMin = TitleBtn(""); btnMax = TitleBtn(""); btnClose = TitleBtn("");
        btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };
        btnMax.Click += delegate { ToggleMax(); };
        btnClose.Click += delegate { Close(); };
        btnClose.MouseEnter += delegate { btnClose.BackColor = Ui.Danger; };
        btnClose.MouseLeave += delegate { btnClose.BackColor = Ui.BgDark; };
        Controls.Add(btnMin); Controls.Add(btnMax); Controls.Add(btnClose);

        // 侧栏（仿 VRCT 左侧开关栏）
        sidePanel = new Panel();
        sidePanel.BackColor = Ui.Bg;
        sidePanel.Paint += SidePaint;
        tgSingle = new Toggle(); tgMulti = new Toggle(); tgOnly = new Toggle(); tgPin = new Toggle(); tgSample = new Toggle();
        tgSingle.Toggled += delegate { cfgs[0].Enabled = tgSingle.On; SyncSettings(); SaveCfg(); };
        tgMulti.Toggled += delegate { cfgs[1].Enabled = tgMulti.On; SyncSettings(); SaveCfg(); };
        tgOnly.Toggled += delegate { onlyTrans = tgOnly.On; SyncSettings(); contentVer++; SaveCfg(); };
        tgPin.Toggled += delegate { TopMost = tgPin.On; };
        sampleTimer.Interval = 1000;
        sampleTimer.Tick += SampleTick;
        tgSample.Toggled += delegate
        {
            if (tgSample.On) { SampleTick(null, EventArgs.Empty); sampleTimer.Start(); }
            else sampleTimer.Stop(); // 停发后存量消息按各自显示时长/淡出自然消失
        };
        sidePanel.Controls.Add(tgSingle); sidePanel.Controls.Add(tgMulti);
        sidePanel.Controls.Add(tgOnly); sidePanel.Controls.Add(tgPin); sidePanel.Controls.Add(tgSample);
        btnCfg = new Button();
        btnCfg.Text = Lang.T("配置");
        btnCfg.FlatStyle = FlatStyle.Flat;
        btnCfg.FlatAppearance.BorderSize = 0;
        btnCfg.BackColor = Ui.Panel;
        btnCfg.ForeColor = Ui.Text;
        btnCfg.Font = Ui.Make(14, FontStyle.Regular);
        btnCfg.Height = 36;
        btnCfg.Click += delegate { ShowSettings(); };
        sidePanel.Controls.Add(btnCfg);
        Controls.Add(sidePanel);

        btnFont = ToolBtn(Lang.T("字体字号"));
        btnFont.Click += delegate { ShowFontPopup(); };
        Controls.Add(btnFont);
        cmbLang = new ComboBox();
        cmbLang.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbLang.FlatStyle = FlatStyle.Flat;
        cmbLang.BackColor = Ui.Panel; cmbLang.ForeColor = Ui.Text;
        cmbLang.Font = Ui.Make(13, FontStyle.Regular);
        cmbLang.Items.AddRange(new object[] { "简体中文", "日本語", "English" });
        cmbLang.SelectedIndex = Lang.Idx;
        cmbLang.Width = 96;
        cmbLang.SelectedIndexChanged += delegate
        {
            Lang.Idx = cmbLang.SelectedIndex;
            SaveCfg(); RefreshLang();
            if (settings != null && !settings.IsDisposed) { settings.Close(); settings = null; }
            if (fontPopup != null && !fontPopup.IsDisposed) { fontPopup.Close(); fontPopup = null; }
            contentVer++; sidePanel.Invalidate(); logPanel.Invalidate();
        };
        Controls.Add(cmbLang);

        logPanel = new Panel();
        logPanel.BackColor = Ui.Bg;
        logPanel.Paint += LogPaint;
        logPanel.MouseWheel += LogWheel;
        logPanel.MouseDown += delegate(object s, MouseEventArgs e) { logPanel.Focus(); };
        ContextMenuStrip menu = new ContextMenuStrip();
        this.menu = menu;
        menu.Items.Add(Lang.T("清屏"), null, delegate { msgs.Clear(); scrollOffset = 0; contentVer++; logPanel.Invalidate(); });
        menu.Items.Add(Lang.T("立即重连"), null, delegate { AbortWs(); });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Lang.T("配置…"), null, delegate { ShowSettings(); });
        logPanel.ContextMenuStrip = menu;
        Controls.Add(logPanel);

        bottomPanel = new Panel();
        bottomPanel.BackColor = Ui.Bg;
        bottomPanel.Paint += BottomPaint;
        txtInput = new TextBox();
        txtInput.BorderStyle = BorderStyle.FixedSingle;
        txtInput.BackColor = Ui.Panel;
        txtInput.ForeColor = Ui.Text;
        txtInput.Font = Ui.Make(15, FontStyle.Regular);
        txtInput.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { SendInput(); e.SuppressKeyPress = true; }
        };
        btnSend = new Button();
        btnSend.Text = "";
        btnSend.Font = new Font("Segoe MDL2 Assets", 14f);
        btnSend.FlatStyle = FlatStyle.Flat;
        btnSend.FlatAppearance.BorderSize = 0;
        btnSend.BackColor = Ui.Panel;
        btnSend.ForeColor = Ui.Text;
        btnSend.Click += delegate { SendInput(); };
        bottomPanel.Controls.Add(txtInput);
        bottomPanel.Controls.Add(btnSend);
        Controls.Add(bottomPanel);

        vrTimer.Interval = 100;
        vrTimer.Tick += delegate { VrTick(); };
        vrTimer.Start();

        KeyPreview = true;
        KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); };
        Resize += delegate { LayoutChildren(); logPanel.Invalidate(); };
        FormClosing += delegate { closing = true; SaveCfg(); AbortWs(); TeardownVr(); };
        Shown += delegate
        {
            LayoutChildren(); RefreshToggles(); logPanel.Invalidate(); ConnectLoop();
            if (Program.Demo)
            {
                SendSample();
                AddMsg("沖縄県はアメリカ軍普天間基地の名護市辺野古への移設を容認する立場の小蛇元太氏が", "冲绳县配合支持将美军普天间基地迁移到名护市边野古的立场者小蛇元太就任知事", false);
                AddMsg("接下来的第三局也被对手以4比11拿下，第四局在已经没有退路的情况下，连得3分。", "接下来的第三局也被对手以4比11拿下，第四局在已经没有退路的情况下，连得3分。", false);
            }
        };
    }

    void SyncSettings()
    {
        if (settings != null && !settings.IsDisposed) settings.LoadToggles();
    }

    void SendInput()
    {
        string t = txtInput.Text.Trim();
        if (t.Length == 0) return;
        txtInput.Clear();
        AddMsg("", t, true);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try { SendMessage(txtInput.Handle, 0x1501, (IntPtr)1, Lang.T("输入消息（回车本地测试，不会发进 VRChat）")); }
        catch { }
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr wp, string lp);

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x84 && WindowState == FormWindowState.Normal)
        {
            int lp = (int)m.LParam;
            Point p = PointToClient(new Point((short)(lp & 0xFFFF), (short)(lp >> 16)));
            int b = 6;
            bool l = p.X < b, r = p.X >= Width - b, t = p.Y < b, bo = p.Y >= Height - b;
            if (t && l) { m.Result = (IntPtr)13; return; }
            if (t && r) { m.Result = (IntPtr)14; return; }
            if (bo && l) { m.Result = (IntPtr)16; return; }
            if (bo && r) { m.Result = (IntPtr)17; return; }
            if (l) { m.Result = (IntPtr)10; return; }
            if (r) { m.Result = (IntPtr)11; return; }
            if (t) { m.Result = (IntPtr)12; return; }
            if (bo) { m.Result = (IntPtr)15; return; }
            if (p.Y < TitleH) { m.Result = (IntPtr)2; return; }
        }
        base.WndProc(ref m);
    }

    void ToggleMax()
    {
        if (WindowState == FormWindowState.Maximized) WindowState = FormWindowState.Normal;
        else WindowState = FormWindowState.Maximized;
        btnMax.Text = WindowState == FormWindowState.Maximized ? "" : "";
    }

    Button TitleBtn(string glyph)
    {
        Button b = new Button();
        b.Text = glyph;
        b.Font = new Font("Segoe MDL2 Assets", 10f);
        b.Size = new Size(46, TitleH);
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.BackColor = Ui.BgDark;
        b.ForeColor = Ui.Text;
        b.TabStop = false;
        b.MouseEnter += delegate { if (b != btnClose) b.BackColor = Ui.Border; };
        b.MouseLeave += delegate { if (b != btnClose) b.BackColor = Ui.BgDark; };
        return b;
    }
    Button ToolBtn(string text)
    {
        Button b = new Button();
        b.Text = text;
        b.Font = Ui.Make(13, FontStyle.Regular);
        b.Height = 30;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.BackColor = Ui.Panel;
        b.ForeColor = Ui.Text;
        b.TabStop = false;
        b.MouseEnter += delegate { b.BackColor = Ui.PanelHi; };
        b.MouseLeave += delegate { b.BackColor = Ui.Panel; };
        return b;
    }

    void LayoutChildren()
    {
        int w = ClientSize.Width, h = ClientSize.Height;
        btnClose.Location = new Point(w - 46, 0);
        btnMax.Location = new Point(w - 92, 0);
        btnMin.Location = new Point(w - 138, 0);
        sidePanel.Bounds = new Rectangle(0, TitleH, SideW, h - TitleH);
        tgSingle.Location = new Point(SideW - 62, 22);
        tgMulti.Location = new Point(SideW - 62, 66);
        tgOnly.Location = new Point(SideW - 62, 110);
        tgPin.Location = new Point(SideW - 62, 154);
        tgSample.Location = new Point(SideW - 62, 198);
        btnCfg.Bounds = new Rectangle(16, h - TitleH - 60, SideW - 32, 36);
        btnFont.Location = new Point(w - 108, TitleH + 9); btnFont.Width = 96;
        cmbLang.Location = new Point(w - 212, TitleH + 9);
        logPanel.Bounds = new Rectangle(SideW, TitleH + ToolH, w - SideW, h - TitleH - ToolH - BottomH);
        bottomPanel.Bounds = new Rectangle(SideW, h - BottomH, w - SideW, BottomH);
        txtInput.Bounds = new Rectangle(16, 12, w - SideW - 16 - 60 - 12, 34);
        btnSend.Bounds = new Rectangle(w - SideW - 60, 12, 48, 34);
    }

    void SidePaint(object s, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        string[] names = { Lang.T("单行 Overlay"), Lang.T("多行 Overlay"), Lang.T("只显示译文"), Lang.T("置顶窗口"), Lang.T("示例文本") };
        using (SolidBrush b = new SolidBrush(Ui.Text))
            for (int i = 0; i < 5; i++) g.DrawString(names[i], fUi, b, 16, 26 + i * 44);
        using (Pen p = new Pen(Ui.Border, 1f))
        {
            g.DrawLine(p, 0, 240, SideW, 240);
            g.DrawLine(p, SideW - 1, 0, SideW - 1, sidePanel.Height);
        }
        using (SolidBrush b = new SolidBrush(Ui.Muted))
        {
            g.DrawString("VRCT 附属 · v1.0", fTime, b, 16, sidePanel.Height - 26);
            string st = vrReady ? Lang.T("VR 已连接") : Lang.T("VR 未连接");
            g.DrawString(st, fTime, b, 16, 254);
        }
    }

    void RefreshToggles()
    {
        tgSingle.On = cfgs[0].Enabled;
        tgMulti.On = cfgs[1].Enabled;
        tgOnly.On = onlyTrans;
        tgPin.On = TopMost;
        tgSample.On = sampleTimer.Enabled;
    }

    void RebuildFonts()
    {
        if (fTag != null) { fTag.Dispose(); fOrig.Dispose(); fTrans.Dispose(); fTime.Dispose(); fTitle.Dispose(); fIcon.Dispose(); fUi.Dispose(); }
        fTag = Ui.MakeMsg(12f, FontStyle.Regular);
        fOrig = Ui.MakeMsg(13f, FontStyle.Regular);
        fTrans = Ui.MakeMsg(msgPx, FontStyle.Bold);
        fTime = Ui.Make(12f, FontStyle.Regular);
        fTitle = Ui.Make(15f, FontStyle.Regular);
        fIcon = new Font("Segoe MDL2 Assets", 15f, FontStyle.Regular, GraphicsUnit.Pixel);
        fUi = Ui.Make(14f, FontStyle.Regular);
    }

    void ShowFontPopup()
    {
        if (fontPopup == null || fontPopup.IsDisposed)
        {
            fontPopup = new FontPopup((int)Math.Round(msgPx / 17f * 100), cfgFont);
            fontPopup.Apply = delegate (int pct)
            {
                msgPx = Math.Max(11, Math.Min(34, 17f * pct / 100f));
                RebuildFonts();
                logPanel.Invalidate();
                SaveCfg();
            };
            fontPopup.ApplyFont = delegate (string name)
            {
                cfgFont = name;
                Ui.MsgFontName = name;
                RebuildFonts();
                logPanel.Invalidate();
                contentVer++;
                SaveCfg();
            };
            fontPopup.FormClosed += delegate { SaveCfg(); };
            fontPopup.Show(this);
        }
        else fontPopup.Activate();
    }

    void ShowSettings()
    {
        if (settings == null || settings.IsDisposed)
        {
            settings = new SettingsForm(cfgs, onlyTrans, delegate { return onlyTrans; },
                delegate (bool v) { onlyTrans = v; RefreshToggles(); }, cfgHost, cfgPort, cfgToken);
            settings.Changed += delegate
            {
                string h = settings.Host.Text.Trim(), p = settings.Port.Text.Trim(), t = settings.Token.Text.Trim();
                int pn;
                if (h.Length > 0 && int.TryParse(p, out pn) && pn >= 1 && pn <= 65535)
                {
                    bool wsChanged = h != cfgHost || p != cfgPort || t != cfgToken;
                    cfgHost = h; cfgPort = p; cfgToken = t;
                    if (wsChanged) { wsUrl = BuildWs(); AbortWs(); }
                }
                tDirty[0] = tDirty[1] = true;
                contentVer++;
                RefreshToggles();
                SaveCfg();
            };
            settings.BtnSample.Click += delegate { SendSample(); };
            settings.BtnResetAll.Click += delegate
            {
                cfgs[0] = new VrCfg(); cfgs[0].Tracker = 0; cfgs[0].PY = -0.35f; cfgs[0].PZ = -0.9f; cfgs[0].Opacity = 85; cfgs[0].Display = 8; cfgs[0].Fade = 1;
                cfgs[1] = new VrCfg(); cfgs[1].Tracker = 1; cfgs[1].PX = -0.092f; cfgs[1].PY = -0.065f; cfgs[1].PZ = 0.309f;
                cfgs[1].RX = 111.5f; cfgs[1].RY = 15f; cfgs[1].RZ = -64.7f;
                cfgs[1].Opacity = 100; cfgs[1].Display = 24; cfgs[1].Scale = 88; cfgs[1].Fade = 0;
                settings.LoadToggles(); settings.LoadOverlay();
                tDirty[0] = tDirty[1] = true; contentVer++; RefreshToggles(); SaveCfg();
            };
            settings.FormClosed += delegate { SaveCfg(); RefreshToggles(); };
            settings.Show(this);
        }
        else settings.Activate();
    }

    void SendSample()
    {
        AddMsg(Lang.Sample, Lang.Sample, false);
    }

    string BuildWs()
    {
        string u = "ws://" + cfgHost + ":" + cfgPort + "/";
        if (cfgToken.Length > 0) u += "?token=" + cfgToken;
        return u;
    }

    void LoadCfg()
    {
        int x = 60, y = 60;
        try
        {
            string[] l = File.ReadAllLines(cfgPath);
            if (l.Length >= 3) { x = int.Parse(l[0]); y = int.Parse(l[1]); msgPx = Math.Max(11, Math.Min(34, float.Parse(l[2]))); }
            if (l.Length >= 6) { if (l[3].Trim().Length > 0) cfgHost = l[3].Trim(); if (l[4].Trim().Length > 0) cfgPort = l[4].Trim(); cfgToken = l[5].Trim(); }
            if (l.Length >= 9)
            {
                onlyTrans = l[6].Trim() == "1";
                cfgs[0] = VrCfg.Parse(l[7], cfgs[0]);
                cfgs[1] = VrCfg.Parse(l[8], cfgs[1]);
            }
            if (l.Length >= 10 && l[9].Trim().Length > 0) cfgFont = l[9].Trim();
            if (l.Length >= 11) { int li; if (int.TryParse(l[10].Trim(), out li)) Lang.Idx = Math.Max(0, Math.Min(2, li)); }
            Ui.MsgFontName = cfgFont;
        }
        catch { }
        Rectangle scr = Screen.PrimaryScreen.WorkingArea;
        if (x < scr.Left - 200 || x > scr.Right - 80 || y < scr.Top - 20 || y > scr.Bottom - 80) { x = 60; y = 60; }
        Location = new Point(x, y);
    }
    void SaveCfg()
    {
        Rectangle b = WindowState == FormWindowState.Maximized ? RestoreBounds : Bounds;
        try
        {
            File.WriteAllLines(cfgPath, new string[] {
                b.X.ToString(), b.Y.ToString(), msgPx.ToString("0.#"),
                cfgHost, cfgPort, cfgToken, onlyTrans ? "1" : "0",
                cfgs[0].Serialize(), cfgs[1].Serialize(), cfgFont, Lang.Idx.ToString() });
        }
        catch { }
    }

    async void ConnectLoop()
    {
        byte[] buf = new byte[16384];
        while (!closing)
        {
            try
            {
                ws = new ClientWebSocket();
                await ws.ConnectAsync(new Uri(wsUrl), System.Threading.CancellationToken.None);
                SetStatus(1);
                while (ws.State == WebSocketState.Open && !closing)
                {
                    MemoryStream ms = new MemoryStream();
                    WebSocketReceiveResult res;
                    do
                    {
                        res = await ws.ReceiveAsync(new ArraySegment<byte>(buf), System.Threading.CancellationToken.None);
                        if (res.MessageType == WebSocketMessageType.Close) break;
                        ms.Write(buf, 0, res.Count);
                    } while (!res.EndOfMessage);
                    if (res.MessageType == WebSocketMessageType.Close) break;
                    HandleMessage(Encoding.UTF8.GetString(ms.ToArray()));
                }
            }
            catch { }
            if (closing) break;
            SetStatus(2);
            await Task.Delay(3000);
        }
    }
    void AbortWs() { try { if (ws != null) ws.Abort(); } catch { } }
    void SetStatus(int m) { wsMode = m; connected = m == 1; statusText = m == 1 ? Lang.T("已连接") + " · " + cfgHost : m == 2 ? Lang.T("已断开 · 3 秒后重连") : Lang.T("连接中…"); bottomPanel.Invalidate(); }

    void RefreshLang()
    {
        Text = Lang.T("VRCT 附属字幕");
        btnCfg.Text = Lang.T("配置");
        btnFont.Text = Lang.T("字体字号");
        if (menu != null && menu.Items.Count >= 4)
        {
            menu.Items[0].Text = Lang.T("清屏");
            menu.Items[1].Text = Lang.T("立即重连");
            menu.Items[3].Text = Lang.T("配置…");
        }
        try { SendMessage(txtInput.Handle, 0x1501, (IntPtr)1, Lang.T("输入消息（回车本地测试，不会发进 VRChat）")); } catch { }
        SetStatus(wsMode);
        sidePanel.Invalidate(); logPanel.Invalidate(); bottomPanel.Invalidate(); Invalidate();
    }

    void HandleMessage(string json)
    {
        Dictionary<string, object> d;
        try { d = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>; }
        catch { return; }
        if (d == null) return;
        string type = Str(d, "type");
        if (type != "CHAT" && type != "SENT" && type != "RECEIVED") return;
        string orig = Str(d, "message").Trim();
        string trans = PickZh(d);
        if (orig.Length == 0 && trans.Length == 0) return;
        AddMsg(orig, trans, type == "SENT");
    }
    void AddMsg(string orig, string trans, bool sent)
    {
        Msg m = new Msg();
        m.Orig = orig; m.Trans = trans; m.Sent = sent;
        m.Time = DateTime.Now.ToString("HH:mm");
        msgs.Add(m);
        while (msgs.Count > MaxMsgs) msgs.RemoveAt(0);
        total++;
        lastMsgTick = Environment.TickCount;
        contentVer++;
        if (autoScroll) scrollOffset = int.MaxValue;
        logPanel.Invalidate();
    }
    static string Str(Dictionary<string, object> d, string k)
    {
        object v; return d.TryGetValue(k, out v) && v != null ? v.ToString() : "";
    }
    string PickZh(Dictionary<string, object> d)
    {
        object tv;
        object[] list = d.TryGetValue("translation", out tv) ? tv as object[] : null;
        if (list == null || list.Length == 0) return "";
        int zh = -1, zhTw = -1;
        object dv;
        Dictionary<string, object> dst = d.TryGetValue("dst_languages", out dv) ? dv as Dictionary<string, object> : null;
        if (dst != null)
        {
            List<int> keys = new List<int>();
            foreach (string k in dst.Keys) { int n; if (int.TryParse(k, out n)) keys.Add(n); }
            keys.Sort();
            for (int i = 0; i < keys.Count; i++)
            {
                Dictionary<string, object> info = dst[keys[i].ToString()] as Dictionary<string, object>;
                string lang = info != null ? Str(info, "language") : "";
                if (lang.IndexOf("chinese", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (lang.IndexOf("simplified", StringComparison.OrdinalIgnoreCase) >= 0) { if (zh < 0) zh = i; }
                    else if (zhTw < 0) zhTw = i;
                }
            }
        }
        int idx = zh >= 0 ? zh : (zhTw >= 0 ? zhTw : 0);
        if (idx >= list.Length) idx = 0;
        return list[idx] == null ? "" : list[idx].ToString().Trim();
    }

    // ===== 日志：仿 VRCT（接收/发送标签+时间 → 原文灰小 → 译文白粗大）=====
    void LogPaint(object s, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        int w = logPanel.Width, h = logPanel.Height;
        float pad = 18;
        float mw = w - pad * 2 - 8;
        if (mw < 80) mw = 80;

        int n = msgs.Count;
        float[] tagH = new float[n], oh = new float[n], th = new float[n], fh = new float[n];
        float contentH = 0;
        for (int i = 0; i < n; i++)
        {
            Msg m = msgs[i];
            tagH[i] = 18;
            oh[i] = (!onlyTrans && m.Orig.Length > 0) ? g.MeasureString(m.Orig, fOrig, (int)mw).Height + 3 : 0;
            string tr = m.Trans.Length > 0 ? m.Trans : m.Orig;
            th[i] = g.MeasureString(tr, fTrans, (int)mw).Height + 4;
            fh[i] = tagH[i] + oh[i] + th[i] + 16;
            contentH += fh[i];
        }
        maxOffset = Math.Max(0, (int)(contentH - h));
        if (autoScroll) scrollOffset = maxOffset;
        else scrollOffset = Math.Max(0, Math.Min(scrollOffset, maxOffset));

        if (n == 0)
        {
            using (SolidBrush b = new SolidBrush(Ui.Muted))
                g.DrawString(Lang.T("等待语音输入…  可在下方输入框或配置页发送测试文本"), fOrig, b, pad, pad);
            return;
        }
        float y = -scrollOffset;
        for (int i = 0; i < n; i++)
        {
            Msg m = msgs[i];
            float hh = fh[i];
            if (y + hh >= 0 && y <= h)
            {
                float ty = y + 8;
                string tag = m.Sent ? Lang.T("发送") : Lang.T("接收");
                using (SolidBrush b = new SolidBrush(m.Sent ? Ui.Accent : Ui.TagRecv)) g.DrawString(tag, fTag, b, pad, ty);
                SizeF tgs = g.MeasureString(tag, fTag);
                using (SolidBrush b = new SolidBrush(Ui.Muted)) g.DrawString(m.Time, fTime, b, pad + tgs.Width + 8, ty);
                ty += tagH[i];
                if (oh[i] > 0)
                {
                    using (SolidBrush b = new SolidBrush(Ui.OrigText))
                        g.DrawString(m.Orig, fOrig, b, new RectangleF(pad, ty, mw, oh[i]));
                    ty += oh[i];
                }
                string tr2 = m.Trans.Length > 0 ? m.Trans : m.Orig;
                using (SolidBrush b = new SolidBrush(Ui.TransText))
                    g.DrawString(tr2, fTrans, b, new RectangleF(pad, ty, mw, th[i]));
                using (Pen p = new Pen(Color.FromArgb(70, Ui.Border), 1f))
                    g.DrawLine(p, pad, y + hh - 1, w - pad, y + hh - 1);
            }
            y += hh;
        }
        if (contentH > h)
        {
            float thumbH = Math.Max(28, h * (float)h / contentH);
            float thumbY = (h - thumbH) * (maxOffset == 0 ? 0 : (float)scrollOffset / maxOffset);
            using (SolidBrush b = new SolidBrush(Ui.PanelHi))
            using (GraphicsPath p = RoundRect(new RectangleF(w - 9, thumbY, 5, thumbH), 2)) g.FillPath(b, p);
        }
    }
    void LogWheel(object s, MouseEventArgs e)
    {
        scrollOffset = Math.Max(0, Math.Min(maxOffset, scrollOffset - e.Delta / 2));
        autoScroll = scrollOffset >= maxOffset - 4;
        logPanel.Invalidate();
    }

    void BottomPaint(object s, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        int w = bottomPanel.Width;
        Color dot = connected ? Ui.Accent : Ui.Danger;
        using (SolidBrush b = new SolidBrush(dot)) g.FillEllipse(b, 18, BottomH - 24, 8, 8);
        using (SolidBrush b = new SolidBrush(Ui.Muted)) g.DrawString(statusText, fTime, b, 32, BottomH - 26);
        string right = Lang.Count(total);
        SizeF rs = g.MeasureString(right, fTime);
        using (SolidBrush b = new SolidBrush(Ui.Muted)) g.DrawString(right, fTime, b, w - 18 - rs.Width, BottomH - 26);
        using (Pen p = new Pen(Ui.Border, 1f)) g.DrawLine(p, 0, 0, w, 0);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        using (SolidBrush b = new SolidBrush(Ui.BgDark)) g.FillRectangle(b, 0, 0, Width, TitleH);
        using (SolidBrush b = new SolidBrush(Ui.Accent))
        using (GraphicsPath p = RoundRect(new RectangleF(14, 12, 16, 16), 4)) g.FillPath(b, p);
        using (SolidBrush b = new SolidBrush(Ui.Text)) g.DrawString(Lang.T("VRCT 附属字幕"), fTitle, b, 38, 10);
        using (SolidBrush b = new SolidBrush(Ui.Muted)) g.DrawString(Lang.T("转录与翻译日志"), fTime, b, SideW + 18, TitleH + 16);
        using (Pen p = new Pen(Ui.Border, 1f)) g.DrawLine(p, SideW, TitleH + ToolH - 1, Width, TitleH + ToolH - 1);
    }

    static GraphicsPath RoundRect(RectangleF r, float rad)
    {
        GraphicsPath p = new GraphicsPath();
        float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // ===== 矩阵工具 =====
    static float[] RotX(float deg)
    {
        float r = deg * (float)Math.PI / 180f, c = (float)Math.Cos(r), s = (float)Math.Sin(r);
        return new float[] { 1, 0, 0, 0, 0, c, -s, 0, 0, s, c, 0 };
    }
    static float[] RotY(float deg)
    {
        float r = deg * (float)Math.PI / 180f, c = (float)Math.Cos(r), s = (float)Math.Sin(r);
        return new float[] { c, 0, s, 0, 0, 1, 0, 0, -s, 0, c, 0 };
    }
    static float[] RotZ(float deg)
    {
        float r = deg * (float)Math.PI / 180f, c = (float)Math.Cos(r), s = (float)Math.Sin(r);
        return new float[] { c, -s, 0, 0, s, c, 0, 0, 0, 0, 1, 0 };
    }
    static float[] Mul(float[] a, float[] b)
    {
        float[] r = new float[12];
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
            {
                float v = 0;
                for (int k = 0; k < 3; k++) v += a[i * 4 + k] * b[k * 4 + j];
                r[i * 4 + j] = v;
            }
        for (int i = 0; i < 3; i++)
            r[i * 4 + 3] = a[i * 4 + 0] * b[3] + a[i * 4 + 1] * b[7] + a[i * 4 + 2] * b[11] + a[i * 4 + 3];
        return r;
    }
    static float[] Trans(float x, float y, float z)
    {
        return new float[] { 1, 0, 0, x, 0, 1, 0, y, 0, 0, 1, z };
    }
    static HmdMatrix34_t ToHmd(float[] m)
    {
        HmdMatrix34_t h = new HmdMatrix34_t();
        h.m0 = m[0]; h.m1 = m[1]; h.m2 = m[2]; h.m3 = m[3];
        h.m4 = m[4]; h.m5 = m[5]; h.m6 = m[6]; h.m7 = m[7];
        h.m8 = m[8]; h.m9 = m[9]; h.m10 = m[10]; h.m11 = m[11];
        return h;
    }
    float[] OverlayMatrix(int i)
    {
        VrCfg c = cfgs[i];
        float[] baseR = new float[] { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0 };
        float[] baseT = Trans(0, 0, 0);
        float[] user = Mul(Mul(RotZ(c.RZ), RotY(c.RY)), RotX(c.RX));
        return Mul(Mul(Trans(baseT[3] + c.PX, baseT[7] + c.PY, baseT[11] + c.PZ), baseR), user);
    }

    // ===== SteamVR 主循环 =====
    void VrTick()
    {
        if (closing) return;
        if (!vrReady)
        {
            if (++vrAttempt < 50) return;
            vrAttempt = 0;
            try
            {
                EVRInitError err = EVRInitError.None;
                OpenVR.Init(ref err, EVRApplicationType.VRApplication_Background);
                if (err != EVRInitError.None) return;
                vrReady = true;
                ov[0] = GetOrCreate("vrct.comp.single", Lang.T("VRCT 附属 · 单行"));
                ov[1] = GetOrCreate("vrct.comp.multi", Lang.T("VRCT 附属 · 多行"));
                if (ov[0] != 0) { OpenVR.Overlay.SetOverlayWidthInMeters(ov[0], 0.5f); OpenVR.Overlay.SetOverlayInputMethod(ov[0], VROverlayInputMethod.None); }
                if (ov[1] != 0) { OpenVR.Overlay.SetOverlayWidthInMeters(ov[1], 0.33f); OpenVR.Overlay.SetOverlayInputMethod(ov[1], VROverlayInputMethod.None); }
                lastIdx[0] = lastIdx[1] = 0xFFFFFFFF;
                tDirty[0] = tDirty[1] = true;
                renderedVer[0] = renderedVer[1] = -1;
                sidePanel.Invalidate();
            }
            catch { vrReady = false; }
            return;
        }
        try
        {
            VREvent_t ev = new VREvent_t();
            uint evSize = (uint)Marshal.SizeOf(typeof(VREvent_t));
            while (OpenVR.System.PollNextEvent(ref ev, evSize))
            {
                if (ev.eventType == (uint)EVREventType.VREvent_Quit || ev.eventType == (uint)EVREventType.VREvent_ProcessQuit)
                { TeardownVr(); return; }
            }
            TrackedDevicePose_t[] poses = new TrackedDevicePose_t[16];
            OpenVR.System.GetDeviceToAbsoluteTrackingPose(ETrackingUniverseOrigin.TrackingUniverseStanding, 0f, poses);
            uint left = OpenVR.System.GetTrackedDeviceIndexForControllerRole(ETrackedControllerRole.LeftHand);
            uint right = OpenVR.System.GetTrackedDeviceIndexForControllerRole(ETrackedControllerRole.RightHand);
            int now = Environment.TickCount;

            for (int i = 0; i < 2; i++)
            {
                VrCfg c = cfgs[i];
                ulong h = ov[i];
                if (h == 0) continue;
                if (!c.Enabled) { if (shown[i]) { OpenVR.Overlay.HideOverlay(h); shown[i] = false; } continue; }
                if (i == 1 && msgs.Count == 0) { if (shown[i]) { OpenVR.Overlay.HideOverlay(h); shown[i] = false; } continue; }
                uint idx = c.Tracker == 0 ? 0u : (c.Tracker == 1 ? left : right);
                if (idx == 0xFFFFFFFF || idx >= 16 || !poses[idx].bPoseIsValid)
                { if (shown[i]) { OpenVR.Overlay.HideOverlay(h); shown[i] = false; } continue; }
                if (idx != lastIdx[i] || tDirty[i])
                {
                    HmdMatrix34_t m = ToHmd(OverlayMatrix(i));
                    OpenVR.Overlay.SetOverlayTransformTrackedDeviceRelative(h, idx, ref m);
                    lastIdx[i] = idx; tDirty[i] = false;
                }
                // 腕表策略(仿 VRCT)：摇杆朝下(根部朝上)=翻腕→显示；摇杆朝上=正手→隐藏；
                // 滞回 + 0.05s/0.3s 持续 debounce + 0.25s alpha 渐变，避免闪烁
                if (c.Tracker != 0)
                {
                    float upY = poses[idx].mDeviceToAbsoluteTracking.m5;
                    bool raw;
                    if (IsHand(idx))
                    {
                        // 手势追踪：首个有效姿态按"掌心朝下=正手"自校准掌法线轴/符号；之后掌心朝上=翻腕→显示，与手柄同逻辑
                        float[] cal;
                        if (!handCal.TryGetValue(idx, out cal))
                        {
                            float az = poses[idx].mDeviceToAbsoluteTracking.m10;
                            if (Math.Abs(upY) >= Math.Abs(az)) cal = new float[] { 5, upY > 0 ? -1f : 1f };
                            else cal = new float[] { 10, az > 0 ? -1f : 1f };
                            handCal[idx] = cal;
                        }
                        float s = (cal[0] == 5 ? upY : poses[idx].mDeviceToAbsoluteTracking.m10) * cal[1];
                        raw = wristFacing[i] ? s > 0.05f : s >= 0.25f;
                    }
                    else raw = wristFacing[i] ? upY < -0.05f : upY <= -0.25f;
                    if (raw != wristFacing[i])
                    {
                        if (wristChange[i] == 0) wristChange[i] = now;
                        else if (now - wristChange[i] >= (raw ? 50 : 300)) { wristFacing[i] = raw; wristChange[i] = 0; }
                    }
                    else wristChange[i] = 0;
                    float tgt = wristFacing[i] ? 1f : 0f;
                    if (tgt == 0f) wristAlpha[i] = 0f; // 隐藏瞬间消失，无渐隐动画
                    else wristAlpha[i] = 1f; // 显示也瞬间出现，无淡入动画
                    if (wristAlpha[i] <= 0.01f)
                    { if (shown[i]) { OpenVR.Overlay.HideOverlay(h); shown[i] = false; } continue; }
                }
                if (grabOverlay == -1 && !c.Locked && c.Tracker != 0)
                {
                    for (int ci = 0; ci < 2; ci++)
                    {
                        uint ctrl = ci == 0 ? left : right;
                        if (ctrl == 0xFFFFFFFF || ctrl >= 16 || !poses[ctrl].bPoseIsValid) continue;
                        VRControllerState_t st = new VRControllerState_t();
                        if (!OpenVR.System.GetControllerState(ctrl, ref st, (uint)Marshal.SizeOf(typeof(VRControllerState_t)))) continue;
                        ulong mask = (1ul << (int)EVRButtonId.k_EButton_SteamVR_Trigger) | (1ul << (int)EVRButtonId.k_EButton_Grip);
                        if ((st.ulButtonPressed & mask) == 0) continue;
                        HmdMatrix34_t cp = poses[ctrl].mDeviceToAbsoluteTracking;
                        VROverlayIntersectionParams_t pr = new VROverlayIntersectionParams_t();
                        pr.eOrigin = ETrackingUniverseOrigin.TrackingUniverseStanding;
                        pr.vSource = new HmdVector3_t(); pr.vSource.v0 = cp.m3; pr.vSource.v1 = cp.m7; pr.vSource.v2 = cp.m11;
                        pr.vDirection = new HmdVector3_t(); pr.vDirection.v0 = -cp.m2; pr.vDirection.v1 = -cp.m6; pr.vDirection.v2 = -cp.m10;
                        VROverlayIntersectionResults_t rs = new VROverlayIntersectionResults_t();
                        if (OpenVR.Overlay.ComputeOverlayIntersection(h, ref pr, ref rs))
                        {
                            grabOverlay = i; grabCtrl = ctrl;
                            grabStartPos = new float[] { cp.m3, cp.m7, cp.m11 };
                            grabStartP = new float[] { c.PX, c.PY, c.PZ };
                            break;
                        }
                    }
                }
                if (grabOverlay == i)
                {
                    VRControllerState_t st = new VRControllerState_t();
                    bool held = false;
                    if (grabCtrl < 16 && OpenVR.System.GetControllerState(grabCtrl, ref st, (uint)Marshal.SizeOf(typeof(VRControllerState_t))))
                    {
                        ulong mask = (1ul << (int)EVRButtonId.k_EButton_SteamVR_Trigger) | (1ul << (int)EVRButtonId.k_EButton_Grip);
                        held = (st.ulButtonPressed & mask) != 0;
                    }
                    if (!held || grabCtrl >= 16 || !poses[grabCtrl].bPoseIsValid)
                    { grabOverlay = -1; SaveCfg(); if (settings != null && !settings.IsDisposed) settings.LoadOverlay(); }
                    else
                    {
                        HmdMatrix34_t cp = poses[grabCtrl].mDeviceToAbsoluteTracking;
                        HmdMatrix34_t tp = poses[idx].mDeviceToAbsoluteTracking;
                        float dx = cp.m3 - grabStartPos[0], dy = cp.m7 - grabStartPos[1], dz = cp.m11 - grabStartPos[2];
                        float lx = tp.m0 * dx + tp.m4 * dy + tp.m8 * dz;
                        float ly = tp.m1 * dx + tp.m5 * dy + tp.m9 * dz;
                        float lz = tp.m2 * dx + tp.m6 * dy + tp.m10 * dz;
                        c.PX = Math.Max(-1.5f, Math.Min(1.5f, grabStartP[0] + lx));
                        c.PY = Math.Max(-1.5f, Math.Min(1.5f, grabStartP[1] + ly));
                        c.PZ = Math.Max(-1.5f, Math.Min(1.5f, grabStartP[2] + lz));
                        tDirty[i] = true;
                    }
                }
                float age = (now - lastMsgTick) / 1000f;
                float f = 1f;
                if (c.Display > 0 && age > c.Display)
                {
                    float fd = c.Fade > 0 ? c.Fade : 0.001f;
                    f = Math.Max(0f, 1f - (age - c.Display) / fd);
                }
                float alpha = c.Opacity / 100f * f * (i == 1 ? wristAlpha[i] : 1f);
                if (alpha <= 0.01f)
                {
                    if (shown[i]) { OpenVR.Overlay.HideOverlay(h); shown[i] = false; }
                }
                else
                {
                    if (!shown[i]) { OpenVR.Overlay.ShowOverlay(h); shown[i] = true; }
                    if (renderedVer[i] != contentVer)
                    {
                        using (Bitmap b = RenderVrImage(i)) SavePng(b, pngPath[i]);
                        OpenVR.Overlay.SetOverlayFromFile(h, pngPath[i]);
                        renderedVer[i] = contentVer;
                        lastAlpha[i] = -1;
                    }
                    if (Math.Abs(alpha - lastAlpha[i]) > 0.02f)
                    {
                        OpenVR.Overlay.SetOverlayAlpha(h, alpha);
                        lastAlpha[i] = alpha;
                    }
                }
            }
        }
        catch { TeardownVr(); }
    }

    ulong GetOrCreate(string key, string name)
    {
        ulong h = 0;
        if (OpenVR.Overlay.FindOverlay(key, ref h) == EVROverlayError.None && h != 0) return h;
        if (OpenVR.Overlay.CreateOverlay(key, name, ref h) == EVROverlayError.None) return h;
        return 0;
    }
    void TeardownVr()
    {
        if (!vrReady) return;
        try
        {
            for (int i = 0; i < 2; i++) if (ov[i] != 0) OpenVR.Overlay.DestroyOverlay(ov[i]);
            OpenVR.Shutdown();
        }
        catch { }
        vrReady = false; ov[0] = ov[1] = 0; shown[0] = shown[1] = false; grabOverlay = -1;
        handDev.Clear(); handCal.Clear();
        sidePanel.Invalidate();
    }
    static void SavePng(Bitmap b, string path)
    {
        if (File.Exists(path)) File.Delete(path);
        b.Save(path, ImageFormat.Png);
    }

    Bitmap RenderVrImage(int i)
    {
        bool single = i == 0;
        int w = (single ? 800 : 640) * 2; // 2x 超采样：字体边缘锐利无模糊
        float sc = cfgs[i].Scale / 100f;
        float ts = (single ? 36f : 16f) * 2 * sc;
        float pad = 40, mw = w - pad * 2;
        List<Msg> take = new List<Msg>();
        if (single)
        {
            for (int k = msgs.Count - 1; k >= 0; k--) if (!msgs[k].Sent) { take.Add(msgs[k]); break; }
        }
        else
        {
            for (int k = Math.Max(0, msgs.Count - 6); k < msgs.Count; k++) take.Add(msgs[k]);
        }
        // 先按换行后实际行数测量总高，再定贴图高度：长文本自动加高面板，保证全部文字入框不叠字
        float[] oh = new float[take.Count], th = new float[take.Count];
        float totalH = 0;
        using (Bitmap tmp = new Bitmap(1, 1))
        using (Graphics gm = Graphics.FromImage(tmp))
        using (Font ftm = Ui.MakeMsg(ts, FontStyle.Bold))
        using (Font fom = Ui.MakeMsg(ts * 0.72f, FontStyle.Regular))
        {
            gm.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            for (int k = 0; k < take.Count; k++)
            {
                Msg m = take[k];
                oh[k] = (!onlyTrans && m.Orig.Length > 0) ? gm.MeasureString(m.Orig, fom, (int)mw).Height + 8 : 0;
                th[k] = gm.MeasureString(m.Trans.Length > 0 ? m.Trans : m.Orig, ftm, (int)mw).Height + 8;
                totalH += oh[k] + th[k] + 24;
            }
        }
        int h = take.Count == 0 ? (single ? 340 : 240) : (int)Math.Ceiling(totalH + pad * 2 - 24);
        h = Math.Max(single ? 340 : 240, Math.Min(h, 8192));
        Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (GraphicsPath p = RoundRect(new RectangleF(1, 1, w - 3, h - 3), 24))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(235, Ui.Bg))) g.FillPath(b, p);
                using (Pen edge = new Pen(Ui.Border, 4f)) g.DrawPath(edge, p);
            }
            using (Font ft = Ui.MakeMsg(ts, FontStyle.Bold))
            using (Font fo = Ui.MakeMsg(ts * 0.72f, FontStyle.Regular))
            {
                if (take.Count == 0)
                {
                    using (SolidBrush b = new SolidBrush(Ui.Muted)) g.DrawString(Lang.T("等待语音输入…"), fo, b, pad, pad);
                    return bmp;
                }
                float y = pad;
                for (int k = 0; k < take.Count; k++)
                {
                    Msg m = take[k];
                    if (oh[k] > 0)
                    {
                        using (SolidBrush b = new SolidBrush(Ui.OrigText)) g.DrawString(m.Orig, fo, b, new RectangleF(pad, y, mw, oh[k]));
                        y += oh[k];
                    }
                    string tr = m.Trans.Length > 0 ? m.Trans : m.Orig;
                    using (SolidBrush b = new SolidBrush(Ui.TransText)) g.DrawString(tr, ft, b, new RectangleF(pad, y, mw, th[k]));
                    y += th[k] + 24;
                }
            }
        }
        return bmp;
    }
}