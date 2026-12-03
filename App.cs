// Windows 側: Raw Input、低レベルフック、再送、アクション、早見表、トレイ、電池
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

static class Native {
  [StructLayout(LayoutKind.Sequential)] public struct RID { public ushort page, usage; public uint flags; public IntPtr hwnd; }
  [StructLayout(LayoutKind.Sequential)] public struct KBD { public uint vk, scan, flags, time; public IntPtr extra; }
  [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
  [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public int x, y; public uint data, flags, time; public IntPtr extra; }
  [StructLayout(LayoutKind.Explicit)] public struct U { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
  [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint type; public U u; }
  public delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
  [DllImport("user32", SetLastError = true)] public static extern bool RegisterRawInputDevices(RID[] d, uint n, uint size);
  [DllImport("user32")] public static extern uint GetRawInputData(IntPtr h, uint cmd, byte[] data, ref uint size, uint hdr);
  [DllImport("user32", CharSet = CharSet.Unicode)] public static extern uint GetRawInputDeviceInfoW(IntPtr dev, uint cmd, StringBuilder s, ref uint size);
  [DllImport("user32", SetLastError = true)] public static extern IntPtr SetWindowsHookExW(int id, HookProc p, IntPtr mod, uint thread);
  [DllImport("user32")] public static extern bool UnhookWindowsHookEx(IntPtr h);
  [DllImport("user32")] public static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
  [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandleW(string n);
  [DllImport("user32")] public static extern uint SendInput(uint n, INPUT[] i, int size);
  [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [StructLayout(LayoutKind.Sequential)] public struct PROPKEY { public Guid g; public uint pid; }
  [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] public static extern int CM_Get_Device_ID_List_SizeW(out uint len, string filter, uint flags);
  [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] public static extern int CM_Get_Device_ID_ListW(string filter, char[] buf, uint len, uint flags);
  [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] public static extern int CM_Locate_DevNodeW(out uint node, string id, uint flags);
  [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] public static extern int CM_Get_DevNode_PropertyW(uint node, ref PROPKEY key, out uint type, byte[] buf, ref uint size, uint flags);

  static byte[] Prop(uint node, string guid, uint pid) {
    var k = new PROPKEY { g = new Guid(guid), pid = pid }; uint type, size = 512; var b = new byte[512];
    if (CM_Get_DevNode_PropertyW(node, ref k, out type, b, ref size, 0) != 0) return null;
    Array.Resize(ref b, (int)size); return b;
  }
  static string Str(byte[] b) { return b == null ? null : Encoding.Unicode.GetString(b).TrimEnd('\0'); }
  static string[] Ids(string filter) {
    uint len; if (CM_Get_Device_ID_List_SizeW(out len, filter, 1) != 0) return new string[0];
    var buf = new char[len]; if (CM_Get_Device_ID_ListW(filter, buf, len, 1) != 0) return new string[0];
    return new string(buf).Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
  }
  const string Bt = "2bd67d8b-8beb-48d5-87e0-6cda3428040a";
  // Windows が持っているパッドの状態（電池・接続・詳細）
  public static PadState Pad() {
    var s = new PadState();
    foreach (var id in Ids("BTHLE")) {
      uint node; if (CM_Locate_DevNodeW(out node, id, 0) != 0) continue;
      string name = Str(Prop(node, "a45c254e-df1c-4efd-8020-67d146a850e0", 14));
      if (name == null || !name.Contains("Microsoft Number Pad")) continue;
      s.Found = true;
      var bat = Prop(node, "104ea319-6ee2-4701-bd47-8ddbf425bbe5", 2);
      if (bat != null && bat.Length > 0) s.Battery = bat[0];
      var con = Prop(node, "83da6326-97a6-4088-9453-a1923f573b29", 15); // BLE の接続中フラグ
      s.Connected = con != null && con.Length > 0 && con[0] != 0;
      string addr = (Str(Prop(node, Bt, 1)) ?? "").ToUpperInvariant();
      var last = Prop(node, Bt, 11); var box = Prop(node, "8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c", 2);
      s.Info.Add(new[] { "名前", name });
      s.Info.Add(new[] { "状態", s.Connected ? "接続中" : "未接続" });
      s.Info.Add(new[] { "電池残量", s.Battery < 0 ? "不明" : s.Battery + "%" });
      s.Info.Add(new[] { "メーカー", Str(Prop(node, "a45c254e-df1c-4efd-8020-67d146a850e0", 13)) ?? "不明" });
      s.Info.Add(new[] { "Bluetooth アドレス", addr.Length == 12 ? System.Text.RegularExpressions.Regex.Replace(addr, "(..)(?!$)", "$1:") : "不明" });
      foreach (var c in Ids("BTHLEDEVICE")) { // 子ノードの ID に VID/PID/版が入っている
        var m = System.Text.RegularExpressions.Regex.Match(c, @"VID&02(\w{4})_PID&(\w{4})_REV&(\w{4})_" + addr, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (!m.Success) continue;
        s.Info.Add(new[] { "VID / PID", m.Groups[1].Value.ToUpperInvariant() + " / " + m.Groups[2].Value.ToUpperInvariant() });
        s.Info.Add(new[] { "製品バージョン", m.Groups[3].Value.ToUpperInvariant() });
        break;
      }
      if (last != null && last.Length >= 8) s.Info.Add(new[] { "最後に接続した日時", DateTime.FromFileTime(BitConverter.ToInt64(last, 0)).ToString("yyyy/MM/dd HH:mm") });
      if (box != null && box.Length >= 16) s.Info.Add(new[] { "コンテナ ID", new Guid(box).ToString("B").ToUpperInvariant() });
      s.Info.Add(new[] { "インスタンス ID", id });
      break;
    }
    return s;
  }
}

// サインイン時の自動起動（HKCU の Run に --tray 付きで登録）
static class AutoStart {
  const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "NumberPad";
  static string Cmd { get { return "\"" + Application.ExecutablePath + "\" --tray"; } }
  public static bool On {
    get { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Key)) return k != null && Cmd.Equals(k.GetValue(Name) as string, StringComparison.OrdinalIgnoreCase); }
    set { using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Key)) { if (value) k.SetValue(Name, Cmd); else k.DeleteValue(Name, false); } }
  }
}

class PadState { public bool Found, Connected; public int Battery = -1; public List<string[]> Info = new List<string[]>(); }

class Sheet : Form {
  List<string> lines = new List<string>();
  public Sheet() {
    FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
    BackColor = Theme.Bg; DoubleBuffered = true;
  }
  protected override bool ShowWithoutActivation { get { return true; } }
  protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80 | 0x8; p.ClassStyle |= 0x20000; return p; } }
  protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Theme.RoundCorners(Handle); }
  public void Display(List<string> l) {
    lines = l; float w = 0, h = 0;
    using (var g = CreateGraphics()) using (var f = Theme.F(12))
      foreach (var s in lines) { w = Math.Max(w, Theme.Measure(g, s, f).Width); h += f.GetHeight(g) * 1.6f; }
    var area = Screen.FromHandle(Native.GetForegroundWindow()).WorkingArea;
    Size = new Size((int)w + Theme.S(56), (int)h + Theme.S(32));
    Location = new Point(area.Right - Width - Theme.S(24), area.Bottom - Height - Theme.S(24));
    Invalidate(); Show();
  }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics;
    using (var p = new Pen(Theme.Border)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
    using (var f = Theme.F(12)) {
      float y = Theme.S(16), lh = f.GetHeight(g) * 1.6f;
      foreach (var s in lines) { Theme.Draw(g, s, f, Theme.Text, new RectangleF(Theme.S(28), y, Width, lh)); y += lh; }
    }
  }
}

static class BatteryIcon {
  [DllImport("user32")] static extern bool DestroyIcon(IntPtr h);
  public static readonly Color Green = Color.FromArgb(52, 199, 89), Red = Color.FromArgb(255, 59, 48), Gray = Color.FromArgb(142, 142, 147);
  // タスクバーが明るい配色か（文字と下地のリングの色を合わせる）
  public static bool LightTaskbar() {
    var o = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0);
    return o is int && (int)o == 1;
  }
  public static Bitmap Draw(int n, int v, bool on, bool light) {
    var ink = light ? Color.Black : Color.White;
    var arc = !on || v < 0 ? Gray : v <= 20 ? Red : Green;
    float w = Math.Max(2f, n / 7.5f); var r = new RectangleF(w / 2, w / 2, n - w, n - w);
    var bmp = new Bitmap(n, n);
    using (var g = Graphics.FromImage(bmp))
    using (var track = new Pen(Color.FromArgb(light ? 38 : 64, ink), w))
    using (var b = new SolidBrush(on ? ink : Color.FromArgb(130, ink))) {
      g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
      g.DrawEllipse(track, r);
      if (v > 0) using (var p = new Pen(arc, w) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
        g.DrawArc(p, r, -90, 360f * Math.Min(v, 100) / 100);
      // 数字の代わりに中央へテンキーの 3×3 の点（残量はリングとツールチップで見る）
      g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
      int d = Math.Max(2, n / 12), gap = Math.Max(1, n / 24), s = 3 * d + 2 * gap, o = (n - s) / 2;
      for (int i = 0; i < 9; i++) g.FillRectangle(b, o + i % 3 * (d + gap), o + i / 3 * (d + gap), d, d);
    }
    return bmp;
  }
  public static Icon Make(int v, bool on) {
    using (var bmp = Draw(Math.Max(16, Theme.S(16)), v, on, LightTaskbar())) {
      IntPtr h = bmp.GetHicon();
      using (var temp = Icon.FromHandle(h)) { var icon = (Icon)temp.Clone(); DestroyIcon(h); return icon; }
    }
  }
}

class App : Form, IOut {
  static readonly IntPtr Mine = (IntPtr)0x4E504144; // 自分が送った入力の目印
  readonly Engine engine; readonly string cfgPath, logPath; readonly bool logging;
  readonly Stopwatch clock = Stopwatch.StartNew();
  readonly Timer pump = new Timer { Interval = 10 }, battery = new Timer { Interval = 5000 }; // 接続の変化を早めに拾う
  readonly NotifyIcon tray = new NotifyIcon();
  readonly ToolStripMenuItem level = new ToolStripMenuItem { Enabled = false };
  readonly Icon appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  SettingsForm settings;
  readonly Sheet sheet = new Sheet();
  readonly Native.HookProc proc; IntPtr hook; bool warned; string shown; PadState dev = new PadState();

  public App(string dir, bool log) {
    cfgPath = Path.Combine(dir, "config.ini"); logPath = Path.Combine(dir, "numpad.log"); logging = log;
    if (logging) File.Delete(logPath);
    string example = Path.Combine(dir, "config.example.ini"); // 初回はサンプルから作る
    if (!File.Exists(cfgPath) && File.Exists(example)) File.Copy(example, cfgPath);
    engine = new Engine(new Config(), this);
    var menu = Theme.Menu();
    var open = menu.Items.Add("設定を開く", null, delegate { OpenSettings(); });
    open.Font = new Font(open.Font, FontStyle.Bold);
    menu.Items.Add(level);
    menu.Items.Add(new ToolStripSeparator());
    menu.Items.Add("設定ファイルをメモ帳で開く", null, delegate { Process.Start("notepad.exe", "\"" + cfgPath + "\""); });
    menu.Items.Add("設定を再読み込み", null, delegate { Reload(); });
    var auto = new ToolStripMenuItem("Windows 起動時に開始", null, delegate { AutoStart.On = !AutoStart.On; });
    menu.Items.Add(auto);
    menu.Items.Add(new ToolStripSeparator());
    menu.Items.Add("終了", null, delegate { Close(); });
    menu.Opening += delegate { Battery(); auto.Checked = AutoStart.On; };
    tray.ContextMenuStrip = menu;
    tray.DoubleClick += delegate { OpenSettings(); };
    proc = OnKey;
    pump.Tick += delegate { engine.Pump(clock.ElapsedMilliseconds); };
    battery.Tick += delegate { Battery(); };
    CreateHandle();
    var u = new ushort[,] { { 0xFF00, 0xFF37 } }; // このパッド専用の COL05
    var d = new[] { new Native.RID { page = u[0, 0], usage = u[0, 1], flags = 0x100, hwnd = Handle } };
    if (!Native.RegisterRawInputDevices(d, 1, (uint)Marshal.SizeOf(typeof(Native.RID)))) throw new Exception("Raw Input の登録に失敗 " + Marshal.GetLastWin32Error());
    hook = Native.SetWindowsHookExW(13, proc, Native.GetModuleHandleW(null), 0);
    if (hook == IntPtr.Zero) throw new Exception("キーボードフックの登録に失敗 " + Marshal.GetLastWin32Error());
    Battery(); tray.Visible = true; Reload(); pump.Start(); battery.Start();
  }

  protected override void SetVisibleCore(bool value) { base.SetVisibleCore(false); }
  protected override void OnFormClosed(FormClosedEventArgs e) { Native.UnhookWindowsHookEx(hook); tray.Dispose(); base.OnFormClosed(e); Application.ExitThread(); }

  public bool DemoMode;
  public void OpenSettings() {
    if (settings == null || settings.IsDisposed) {
      settings = new SettingsForm(cfgPath, Reload); settings.Icon = appIcon; settings.SetDevice(dev);
      if (DemoMode) { // 録画用: 位置を書き出し、録画の開始を待ってから台本どおりに動かす
        settings.Demo();
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(cfgPath), "demo-rect.txt"), settings.Left + " " + settings.Top + " " + settings.Width + " " + settings.Height);
        var s = settings; // 録画範囲に後ろの画面が映らないよう白い幕を先に出す
        var curtain = new Form { FormBorderStyle = FormBorderStyle.None, BackColor = Theme.Bg, StartPosition = FormStartPosition.Manual, Bounds = s.Bounds, TopMost = true, ShowInTaskbar = false };
        curtain.Show();
        var wait = new Timer { Interval = 2500 };
        wait.Tick += delegate { wait.Dispose(); new Splash(s) { TopMost = true }.Show(); curtain.Close(); }; wait.Start(); return;
      }
      new Splash(settings).Show(); return; // アニメーションの最後に設定画面を出す
    }
    settings.Show(); settings.WindowState = FormWindowState.Normal; settings.Activate();
  }

  void Reload() {
    try {
      var c = Config.Parse(File.ReadAllLines(cfgPath, Encoding.UTF8)); engine.Cfg = c;
      if (c.Errors.Count > 0) Warn("config.ini を読めない行があります\n" + string.Join("\n", c.Errors.ToArray()));
    } catch (IOException ex) { Warn(ex.Message); }
  }
  void Warn(string s) { Log(s); tray.ShowBalloonTip(8000, "NumberPad", s, ToolTipIcon.Warning); }

  void Battery() {
    dev = Native.Pad(); int v = dev.Battery;
    level.Text = (v < 0 ? "電池残量: 不明" : "電池残量: " + v + "%") + (dev.Connected ? "" : "（未接続）");
    tray.Text = "NumberPad  " + level.Text;
    if (settings != null && !settings.IsDisposed) settings.SetDevice(dev);
    string key = v + "|" + dev.Connected + "|" + BatteryIcon.LightTaskbar();
    if (key != shown) {
      var old = tray.Icon; tray.Icon = BatteryIcon.Make(v, dev.Connected); shown = key;
      if (old != null) old.Dispose();
    }
    if (dev.Connected && v >= 0 && v <= 20 && !warned) { warned = true; Warn("電池残量 " + v + "%"); }
    if (v > 30) warned = false;
  }

  IntPtr OnKey(int code, IntPtr w, IntPtr l) {
    if (code >= 0) {
      var k = (Native.KBD)Marshal.PtrToStructure(l, typeof(Native.KBD));
      bool injected = (k.flags & 0x10) != 0, calc = k.vk == 0xB7;
      if (k.extra != Mine && (!injected || calc)) {
        int id = calc ? Keys.Calc : (int)k.scan | ((k.flags & 1) != 0 ? 0x100 : 0);
        if (engine.Hook(id, (k.flags & 0x80) == 0, clock.ElapsedMilliseconds)) return (IntPtr)1;
      }
    }
    return Native.CallNextHookEx(hook, code, w, l);
  }

  protected override void WndProc(ref Message m) {
    if (m.Msg == 0xFF) {
      uint hdr = (uint)(8 + 2 * IntPtr.Size), size = 0;
      Native.GetRawInputData(m.LParam, 0x10000003, null, ref size, hdr);
      var b = new byte[size]; Native.GetRawInputData(m.LParam, 0x10000003, b, ref size, hdr);
      if (b.Length >= hdr + 8 + 4 && BitConverter.ToInt32(b, 0) == 2) {
        uint n = 512; var name = new StringBuilder(512);
        Native.GetRawInputDeviceInfoW((IntPtr.Size == 8 ? (IntPtr)BitConverter.ToInt64(b, 8) : (IntPtr)BitConverter.ToInt32(b, 8)), 0x20000007, name, ref n);
        int p = (int)hdr + 8; // 04 <key> <1|0>
        if (name.ToString().ToUpperInvariant().Contains("PID&0836") && b[p] == 0x04) {
          engine.PadReport(b[p + 1], b[p + 2] != 0, clock.ElapsedMilliseconds);
          string key = Keys.OfPad(b[p + 1]);
          if (key != null && settings != null && !settings.IsDisposed) settings.PadKey(key, b[p + 2] != 0);
          engine.Pump(clock.ElapsedMilliseconds);
        }
      }
    }
    base.WndProc(ref m);
  }

  static void Send(params Native.INPUT[] i) { Native.SendInput((uint)i.Length, i, Marshal.SizeOf(typeof(Native.INPUT))); }
  static Native.INPUT Input(int vk, int scan, uint flags) {
    var i = new Native.INPUT { type = 1 };
    i.u.ki = new Native.KEYBDINPUT { vk = (ushort)vk, scan = (ushort)scan, flags = flags, extra = Mine };
    return i;
  }

  public void Replay(int id, bool down) {
    uint f = down ? 0u : 2u;
    if (id == Keys.Calc) Send(Input(0xB7, 0, f | 1));
    else Send(Input(0, id & 0xFF, f | 8 | ((id & 0x100) != 0 ? 1u : 0u)));
  }

  // フックや Raw Input の処理を詰まらせないよう、実行は後回しにする
  public void Run(Binding b) { Log("action " + b.Kind + " " + b.Arg); BeginInvoke((Action)delegate { Execute(b); }); }

  void Execute(Binding b) {
    try {
      if (b.Kind == "run") {
        string a = b.Arg, file = a, args = "";
        if (a.StartsWith("\"")) { int end = a.IndexOf('"', 1); file = a.Substring(1, end - 1); args = a.Substring(end + 1).Trim(); }
        else if (!File.Exists(a) && !Directory.Exists(a) && a.IndexOf(' ') > 0) { file = a.Substring(0, a.IndexOf(' ')); args = a.Substring(file.Length + 1); }
        Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true });
      } else SendCombo(b.Arg);
    } catch (Exception ex) { Warn(b.Arg + "\n" + ex.Message); }
  }

  static void SendCombo(string combo) {
    var keys = new List<int>();
    foreach (var raw in combo.Split('+')) {
      string t = raw.Trim().ToLowerInvariant();
      if (t == "ctrl") keys.Add(0x11); else if (t == "shift") keys.Add(0x10); else if (t == "alt") keys.Add(0x12); else if (t == "win") keys.Add(0x5B);
      else if (t.Length == 1 && char.IsDigit(t[0])) keys.Add(t[0]);
      else keys.Add((int)(System.Windows.Forms.Keys)Enum.Parse(typeof(System.Windows.Forms.Keys), t, true));
    }
    var list = new List<Native.INPUT>();
    foreach (int k in keys) list.Add(Input(k, 0, Extended(k)));
    for (int i = keys.Count - 1; i >= 0; i--) list.Add(Input(keys[i], 0, Extended(keys[i]) | 2));
    Send(list.ToArray());
  }
  static uint Extended(int vk) { return (vk >= 0x21 && vk <= 0x2E) || vk == 0x5B ? 1u : 0u; }

  string IOut.App() {
    uint pid; Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out pid);
    try { using (var p = Process.GetProcessById((int)pid)) return p.ProcessName + ".exe"; }
    catch (ArgumentException) { return null; }
    catch (InvalidOperationException) { return null; }
  }
  public void ShowSheet(List<string> lines) { sheet.Display(lines); }
  public void HideSheet() { sheet.Hide(); }
  public void Log(string s) { if (logging) File.AppendAllText(logPath, DateTime.Now.ToString("HH:mm:ss.fff ") + s + "\r\n", Encoding.UTF8); }

  [DllImport("user32")] static extern bool SetProcessDPIAware();

  [STAThread]
  static int Main(string[] args) {
    if (Array.IndexOf(args, "--test") >= 0) return Test.Run();
    bool first, tray = Array.IndexOf(args, "--tray") >= 0;
    using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, "NumberPadTool.Show"))
    using (new Mutex(true, "NumberPadTool", out first)) {
      if (!first) { if (!tray) show.Set(); return 0; } // 起動中なら設定画面を出してもらう
      SetProcessDPIAware(); Application.EnableVisualStyles();
      ToolStripManager.Renderer = new LightRenderer();
      try {
        var app = new App(AppDomain.CurrentDomain.BaseDirectory, Array.IndexOf(args, "--log") >= 0) { DemoMode = Array.IndexOf(args, "--demo") >= 0 };
        ThreadPool.RegisterWaitForSingleObject(show, delegate { app.BeginInvoke((Action)app.OpenSettings); }, null, -1, false);
        if (!tray) app.BeginInvoke((Action)app.OpenSettings);
        Application.Run();
      }
      catch (Exception ex) { Dialog.Info(null, ex.Message); return 1; }
    }
    return 0;
  }
}
