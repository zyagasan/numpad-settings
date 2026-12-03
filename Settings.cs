// 割り当て編集画面（ライトテーマ）と起動アニメーション
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using WK = System.Windows.Forms.Keys;
using Timer = System.Windows.Forms.Timer;

static class Theme {
  // 指定の rgba を白地に合成した色
  public static readonly Color Text = Color.Black, Bg = Color.White, Muted = Color.FromArgb(115, 115, 115),
    Border = Color.FromArgb(219, 219, 219), Strong = Color.FromArgb(38, 38, 38), Hover = Color.FromArgb(242, 242, 242);
  static readonly string[] DisplayStack = { "Neue Haas Grotesk Display Pro", "Neue Haas Grotesk Display", "Noto Sans JP Variable", "Noto Sans JP",
    "Hiragino Kaku Gothic ProN", "Hiragino Sans", "Yu Gothic Medium", "Meiryo", "Arial" };
  static readonly string[] BodyStack = { "Neue Haas Grotesk Display Pro", "Neue Haas Grotesk Display", "Solid Kana", "Noto Sans JP Variable", "Noto Sans JP",
    "Hiragino Kaku Gothic ProN", "Hiragino Sans", "Yu Gothic Medium", "Meiryo", "Arial" };
  public static readonly string DisplayFamily = Pick(DisplayStack), BodyFamily = Pick(BodyStack);
  public static readonly float K;
  static Theme() { using (var g = Graphics.FromHwnd(IntPtr.Zero)) K = g.DpiX / 96f; }

  static string Pick(string[] stack) {
    using (var fonts = new InstalledFontCollection()) {
      var installed = new HashSet<string>(fonts.Families.Select(f => f.Name), StringComparer.OrdinalIgnoreCase);
      foreach (var n in stack) if (installed.Contains(n)) return n;
    }
    return "Arial";
  }
  public static int S(float v) { return (int)Math.Round(v * K); }
  public static Font F(float pt, FontStyle s = FontStyle.Regular) { return new Font(BodyFamily, pt, s); }
  public static Font H(float pt, FontStyle s = FontStyle.Bold) { return new Font(DisplayFamily, pt, s); }

  // 文字は GDI+ のアンチエイリアスで描く（GDI だと Noto Sans JP の輪郭がギザつく）
  static StringFormat Format(StringAlignment h, StringAlignment v, bool wrap) {
    var f = new StringFormat(StringFormat.GenericTypographic) { Alignment = h, LineAlignment = v, Trimming = StringTrimming.EllipsisCharacter };
    f.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
    if (!wrap) f.FormatFlags |= StringFormatFlags.NoWrap;
    return f;
  }
  public static void Draw(Graphics g, string s, Font f, Color c, RectangleF r,
      StringAlignment h = StringAlignment.Near, StringAlignment v = StringAlignment.Center, bool wrap = false) {
    g.TextRenderingHint = TextRenderingHint.AntiAlias;
    using (var sf = Format(h, v, wrap)) using (var b = new SolidBrush(c)) g.DrawString(s ?? "", f, b, r, sf);
  }
  public static SizeF Measure(Graphics g, string s, Font f, float width) {
    g.TextRenderingHint = TextRenderingHint.AntiAlias;
    using (var sf = Format(StringAlignment.Near, StringAlignment.Near, true)) return g.MeasureString(s ?? "", f, new SizeF(width, 10000), sf);
  }
  public static SizeF Measure(Graphics g, string s, Font f) {
    g.TextRenderingHint = TextRenderingHint.AntiAlias;
    using (var sf = Format(StringAlignment.Near, StringAlignment.Near, false)) return g.MeasureString(s ?? "", f, PointF.Empty, sf);
  }

  public static GraphicsPath Round(RectangleF r, float rad) {
    var p = new GraphicsPath(); float d = Math.Max(1, rad * 2);
    p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
    p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
    p.CloseFigure(); return p;
  }

  // ロゴ: 角丸タイルに 3x3 と 0・. のキー（make-icon.ps1 と同じ 32 格子）
  static readonly int[][] MarkKeys = { new[] { 8, 5, 4 }, new[] { 14, 5, 4 }, new[] { 20, 5, 4 }, new[] { 8, 11, 4 }, new[] { 14, 11, 4 }, new[] { 20, 11, 4 },
    new[] { 8, 17, 4 }, new[] { 14, 17, 4 }, new[] { 20, 17, 4 }, new[] { 8, 23, 10 }, new[] { 20, 23, 4 } };
  public static void Mark(Graphics g, RectangleF r, Color tile, Color key) {
    float u = r.Width / 32f; g.SmoothingMode = SmoothingMode.AntiAlias;
    using (var p = Round(r, 7 * u)) using (var b = new SolidBrush(tile)) g.FillPath(b, p);
    using (var b = new SolidBrush(key))
      foreach (var k in MarkKeys) using (var p = Round(new RectangleF(r.X + k[0] * u, r.Y + k[1] * u, k[2] * u, 4 * u), u)) g.FillPath(b, p);
  }

  public static Color Mix(Color a, Color b, float u) {
    return Color.FromArgb((int)(a.A + (b.A - a.A) * u), (int)(a.R + (b.R - a.R) * u), (int)(a.G + (b.G - a.G) * u), (int)(a.B + (b.B - a.B) * u));
  }
  public static RectangleF Mix(RectangleF a, RectangleF b, float u) {
    return new RectangleF(a.X + (b.X - a.X) * u, a.Y + (b.Y - a.Y) * u, a.Width + (b.Width - a.Width) * u, a.Height + (b.Height - a.Height) * u);
  }
  public static ContextMenuStrip Menu() { return new ContextMenuStrip { Font = F(9.5f), ShowImageMargin = false }; }

  [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
  public static void RoundCorners(IntPtr h) { int v = 2; DwmSetWindowAttribute(h, 33, ref v, 4); } // Windows 11 の角丸。10 では無視される
}

// 0→1 を ease-out で進める小さなアニメーション
class Tween {
  readonly Timer timer = new Timer { Interval = 15 }; readonly Stopwatch clock = new Stopwatch(); readonly int ms; readonly Action<float> step;
  public Tween(int duration, Action<float> onStep) {
    ms = duration; step = onStep;
    timer.Tick += delegate { float u = Math.Min(1, clock.ElapsedMilliseconds / (float)ms); step(1 - (float)Math.Pow(1 - u, 3)); if (u >= 1) timer.Stop(); };
  }
  public void Start() { clock.Restart(); step(0); timer.Start(); }
}

class LightColors : ProfessionalColorTable {
  public override Color ToolStripDropDownBackground { get { return Theme.Bg; } }
  public override Color MenuBorder { get { return Theme.Border; } }
  public override Color MenuItemBorder { get { return Theme.Hover; } }
  public override Color MenuItemSelected { get { return Theme.Hover; } }
  public override Color MenuItemSelectedGradientBegin { get { return Theme.Hover; } }
  public override Color MenuItemSelectedGradientEnd { get { return Theme.Hover; } }
  public override Color MenuItemPressedGradientBegin { get { return Theme.Hover; } }
  public override Color MenuItemPressedGradientEnd { get { return Theme.Hover; } }
  public override Color ImageMarginGradientBegin { get { return Theme.Bg; } }
  public override Color ImageMarginGradientMiddle { get { return Theme.Bg; } }
  public override Color ImageMarginGradientEnd { get { return Theme.Bg; } }
  public override Color SeparatorDark { get { return Theme.Border; } }
  public override Color SeparatorLight { get { return Theme.Bg; } }
}

class LightRenderer : ToolStripProfessionalRenderer {
  public LightRenderer() : base(new LightColors()) { RoundedEdges = false; }
  protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
    Theme.Draw(e.Graphics, e.Text, e.TextFont, e.Item.Enabled ? Theme.Text : Theme.Muted, e.TextRectangle);
  }
}

// 文字だけの部品
class Txt : Control {
  public bool Fit = true, Wrap; float shown = 1; readonly Tween tween;
  public Txt(string text, Color color, Font font) {
    tween = new Tween(260, u => { shown = u; Invalidate(); });
    DoubleBuffered = true; BackColor = Theme.Bg; ForeColor = color; Font = font ?? Theme.F(9.5f); Text = text; Refit();
  }
  void Refit() {
    if (!Fit) return;
    using (var g = CreateGraphics()) {
      var s = Theme.Measure(g, Text, Font);
      Size = new Size((int)Math.Ceiling(s.Width) + 2, (int)Math.Ceiling(Math.Max(s.Height, Font.GetHeight(g))) + 2);
    }
  }
  protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Refit(); Invalidate(); }
  protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); Refit(); Invalidate(); }
  public void Reveal() { tween.Start(); }
  protected override void OnPaint(PaintEventArgs e) {
    var r = new RectangleF(0, (1 - shown) * Theme.S(8), Width, Height);
    Theme.Draw(e.Graphics, Text, Font, Theme.Mix(BackColor, ForeColor, shown), r, StringAlignment.Near, StringAlignment.Near, Wrap);
  }
}

// 角丸のボタン
class Btn : Control {
  bool primary, hover, down;
  float hv, hvFrom, hvTo, pv, pvFrom, pvTo; readonly Tween hoverT, primaryT;
  public Btn(string text) {
    hoverT = new Tween(160, u => { hv = hvFrom + (hvTo - hvFrom) * u; Invalidate(); });
    primaryT = new Tween(320, u => { pv = pvFrom + (pvTo - pvFrom) * u; Invalidate(); });
    Text = text; DoubleBuffered = true; ResizeRedraw = true; Cursor = Cursors.Hand; TabStop = true;
    SetStyle(ControlStyles.Selectable, true); Font = Theme.F(9.5f); BackColor = Theme.Bg; AccessibleRole = AccessibleRole.PushButton; AccessibleName = text;
  }
  public bool Primary {
    get { return primary; }
    set { if (value == primary) return; primary = value; pvFrom = pv; pvTo = value ? 1 : 0; primaryT.Start(); }
  }
  public void SetPrimaryNow(bool on) { primary = on; pv = on ? 1 : 0; Invalidate(); }
  void Hover(bool on) { hover = on; hvFrom = hv; hvTo = on ? 1 : 0; hoverT.Start(); }
  protected override void OnMouseEnter(EventArgs e) { Hover(true); base.OnMouseEnter(e); }
  protected override void OnMouseLeave(EventArgs e) { down = false; Hover(false); base.OnMouseLeave(e); }
  protected override void OnMouseDown(MouseEventArgs e) { down = true; Focus(); Invalidate(); base.OnMouseDown(e); }
  protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
  protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == WK.Enter || e.KeyCode == WK.Space) OnClick(EventArgs.Empty); base.OnKeyDown(e); }
  protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
  protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Theme.Bg);
    var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
    using (var p = Theme.Round(r, Theme.S(4))) {
      Color normal = down ? Theme.Border : Theme.Mix(Theme.Bg, Theme.Hover, hv), strong = Theme.Mix(Theme.Text, Theme.Strong, down ? 1 : hv);
      Color fill = Theme.Mix(normal, strong, pv);
      using (var b = new SolidBrush(fill)) g.FillPath(b, p);
      using (var pen = new Pen(Theme.Mix(Focused ? Theme.Strong : Theme.Border, fill, pv))) g.DrawPath(pen, p);
    }
    Theme.Draw(g, Text, Font, Theme.Mix(Theme.Text, Theme.Bg, pv), ClientRectangle, StringAlignment.Center);
  }
}

// 区切りボタン（Off / On のような切り替え）
class Seg : Control {
  readonly string[] items; int sel, from; float v = 1; readonly Tween tween;
  public event Action Changed;
  public Seg(params string[] labels) {
    tween = new Tween(280, u => { v = u; Invalidate(); });
    items = labels; DoubleBuffered = true; ResizeRedraw = true; TabStop = true; Cursor = Cursors.Hand;
    SetStyle(ControlStyles.Selectable, true); Font = Theme.F(9.5f); BackColor = Theme.Bg;
  }
  public int Selected { get { return sel; } set { if (value == sel) return; from = sel; sel = value; if (IsHandleCreated && Visible) tween.Start(); else { v = 1; Invalidate(); } } }
  public void Fit() { Size = new Size(Widths().Sum() + 1, Theme.S(34)); }
  int[] Widths() { using (var g = CreateGraphics()) return items.Select(s => (int)Math.Ceiling(Theme.Measure(g, s, Font).Width) + Theme.S(28)).ToArray(); }
  int[] Edges() {
    var w = Widths(); float k = (float)(Width - 1) / w.Sum(), acc = 0; var x = new int[w.Length + 1];
    for (int i = 0; i < w.Length; i++) { acc += w[i] * k; x[i + 1] = (int)Math.Round(acc); }
    return x;
  }
  void Pick(int i) { if (i == sel || i < 0 || i >= items.Length) return; from = sel; sel = i; tween.Start(); if (Changed != null) Changed(); }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.Clear(Theme.Bg); g.SmoothingMode = SmoothingMode.AntiAlias; var x = Edges();
    using (var outline = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Theme.S(4))) {
      g.SetClip(outline);
      var pill = Theme.Mix(new RectangleF(x[from], 0, x[from + 1] - x[from], Height), new RectangleF(x[sel], 0, x[sel + 1] - x[sel], Height), v);
      using (var p = new Pen(Theme.Border))
        for (int i = 1; i < items.Length; i++) if (x[i] < pill.Left - 1 || x[i] > pill.Right + 1) g.DrawLine(p, x[i] + 0.5f, Theme.S(9), x[i] + 0.5f, Height - Theme.S(9));
      for (int i = 0; i < items.Length; i++) Theme.Draw(g, items[i], Font, Theme.Text, new Rectangle(x[i], 0, x[i + 1] - x[i], Height), StringAlignment.Center);
      using (var b = new SolidBrush(Theme.Text)) g.FillRectangle(b, pill);
      g.SetClip(pill, CombineMode.Intersect); // 黒い背景の上だけ白い文字で描き直す
      for (int i = 0; i < items.Length; i++) Theme.Draw(g, items[i], Font, Theme.Bg, new Rectangle(x[i], 0, x[i + 1] - x[i], Height), StringAlignment.Center);
      g.ResetClip();
      using (var p = new Pen(Focused ? Theme.Strong : Theme.Border)) g.DrawPath(p, outline);
    }
  }
  protected override void OnMouseDown(MouseEventArgs e) {
    Focus(); var x = Edges();
    for (int i = 0; i < items.Length; i++) if (e.X < x[i + 1]) { Pick(i); return; }
  }
  protected override bool IsInputKey(WK k) { return k == WK.Left || k == WK.Right || base.IsInputKey(k); }
  protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == WK.Left) Pick(sel - 1); if (e.KeyCode == WK.Right) Pick(sel + 1); }
  protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
  protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
}

// 角丸の枠の入力欄
class Field : Panel {
  public readonly TextBox Box = new TextBox { BorderStyle = BorderStyle.None, BackColor = Theme.Bg, ForeColor = Theme.Text };
  public Field() {
    BackColor = Theme.Bg; ResizeRedraw = true; DoubleBuffered = true; Box.Font = Theme.F(10); Controls.Add(Box); Cursor = Cursors.IBeam;
    Box.GotFocus += delegate { Invalidate(); }; Box.LostFocus += delegate { Invalidate(); };
    Click += delegate { Box.Focus(); };
  }
  protected override void OnLayout(LayoutEventArgs e) {
    Box.SetBounds(Theme.S(12), (Height - Box.Height) / 2, Width - Theme.S(24), Box.Height); base.OnLayout(e);
  }
  protected override void OnPaint(PaintEventArgs e) {
    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
    using (var path = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Theme.S(4)))
    using (var p = new Pen(Box.Focused ? Theme.Strong : Theme.Border)) e.Graphics.DrawPath(p, path);
  }
}

class Header : Control {
  public string Status = "";
  public Header() { DoubleBuffered = true; ResizeRedraw = true; BackColor = Theme.Bg; }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; float x = Theme.S(28);
    using (var f = Theme.H(13)) {
      float w = Theme.Measure(g, "NumberPad", f).Width;
      Theme.Draw(g, "NumberPad", f, Theme.Text, new RectangleF(x, 0, w + 4, Height)); x += w + Theme.S(7);
    }
    using (var f = Theme.F(13)) Theme.Draw(g, "Settings", f, Theme.Muted, new RectangleF(x, 0, Theme.S(120), Height));
    using (var f = Theme.F(9.5f)) {
      float sw = Theme.Measure(g, Status, f).Width;
      Theme.Draw(g, Status, f, Theme.Muted, new RectangleF(Width - Theme.S(28) - sw, 0, sw + 4, Height));
    }
  }
}

// 左の黒い縦バー（ロゴと、保存・デバイス・ウィンドウ操作のボタン）
class Rail : Control {
  public Rail() { DoubleBuffered = true; ResizeRedraw = true; BackColor = Theme.Text; }
  protected override void OnPaint(PaintEventArgs e) {
    float m = Theme.S(30);
    Theme.Mark(e.Graphics, new RectangleF((Width - m) / 2f, Theme.S(16), m, m), Theme.Bg, Theme.Text);
  }
}

class RailBtn : Control {
  public Action<Graphics, RectangleF, Color> Glyph; bool lit; float hv, hvFrom, hvTo, lv, lvFrom, lvTo; readonly Tween hoverT, litT;
  static readonly Color Label = Color.FromArgb(150, 150, 150), HoverFill = Color.FromArgb(40, 40, 40);
  public RailBtn(string text) {
    hoverT = new Tween(160, u => { hv = hvFrom + (hvTo - hvFrom) * u; Invalidate(); });
    litT = new Tween(320, u => { lv = lvFrom + (lvTo - lvFrom) * u; Invalidate(); });
    Text = text; DoubleBuffered = true; ResizeRedraw = true; Cursor = Cursors.Hand; BackColor = Theme.Text; Font = Theme.F(7.5f);
    AccessibleRole = AccessibleRole.PushButton; AccessibleName = text;
  }
  // 白く反転して目立たせる（未保存のときの保存ボタン）
  public bool Lit { get { return lit; } set { if (value == lit) return; lit = value; lvFrom = lv; lvTo = value ? 1 : 0; litT.Start(); } }
  void Hover(bool on) { hvFrom = hv; hvTo = on ? 1 : 0; hoverT.Start(); }
  protected override void OnMouseEnter(EventArgs e) { Hover(true); base.OnMouseEnter(e); }
  protected override void OnMouseLeave(EventArgs e) { Hover(false); base.OnMouseLeave(e); }
  protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.Clear(Theme.Text); g.SmoothingMode = SmoothingMode.AntiAlias;
    var box = new RectangleF(Theme.S(10), Theme.S(2), Width - Theme.S(20), Height - Theme.S(4));
    using (var p = Theme.Round(box, Theme.S(6))) using (var b = new SolidBrush(Theme.Mix(Theme.Mix(Theme.Text, HoverFill, hv), Theme.Bg, lv))) g.FillPath(b, p);
    var ink = Theme.Mix(Theme.Bg, Theme.Text, lv);
    if (Glyph != null) Glyph(g, new RectangleF(box.X, box.Y + Theme.S(7), box.Width, Theme.S(24)), ink);
    Theme.Draw(g, Text, Font, Theme.Mix(Theme.Mix(Label, Theme.Bg, hv), Theme.Text, lv), new RectangleF(box.X - Theme.S(6), box.Y + Theme.S(34), box.Width + Theme.S(12), Theme.S(18)), StringAlignment.Center);
  }

  // 線で描くアイコン（24 四方の中心基準）
  public static void SaveGlyph(Graphics g, RectangleF r, Color c) {
    float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, u = Theme.K;
    using (var p = new Pen(c, 1.6f * u) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) {
      g.DrawLine(p, cx, cy - 8 * u, cx, cy + 2 * u);
      g.DrawLines(p, new[] { new PointF(cx - 4 * u, cy - 2 * u), new PointF(cx, cy + 2 * u), new PointF(cx + 4 * u, cy - 2 * u) });
      g.DrawLines(p, new[] { new PointF(cx - 8 * u, cy + 1 * u), new PointF(cx - 8 * u, cy + 7 * u), new PointF(cx + 8 * u, cy + 7 * u), new PointF(cx + 8 * u, cy + 1 * u) });
    }
  }
  public static void MinGlyph(Graphics g, RectangleF r, Color c) {
    float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, u = Theme.K;
    using (var p = new Pen(c, 1.6f * u) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, cx - 7 * u, cy, cx + 7 * u, cy);
  }
  public static void CloseGlyph(Graphics g, RectangleF r, Color c) {
    float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, h = 6 * Theme.K;
    using (var p = new Pen(c, 1.6f * Theme.K) { StartCap = LineCap.Round, EndCap = LineCap.Round }) {
      g.DrawLine(p, cx - h, cy - h, cx + h, cy + h); g.DrawLine(p, cx - h, cy + h, cx + h, cy - h);
    }
  }
}

// 実機と同じ配置で描くテンキー（座標は Keyboard Center の機種データから）
class PadView : Control {
  static readonly object[][] KeyLayout = {
    K("calc","電卓",0,0,1,1), K("bs","BS",0,1,1,1), K("/","/",1,1,1,1), K("*","*",2,1,1,1), K("-","-",3,1,1,1),
    K("7","7",0,2,1,1), K("8","8",1,2,1,1), K("9","9",2,2,1,1), K("+","+",3,2,1,2),
    K("4","4",0,3,1,1), K("5","5",1,3,1,1), K("6","6",2,3,1,1),
    K("1","1",0,4,1,1), K("2","2",1,4,1,1), K("3","3",2,4,1,1), K("enter","Enter",3,4,1,2),
    K("0","0",0,5,2,1), K(".",".",2,5,1,1) };
  static object[] K(params object[] a) { return a; }
  static readonly float[] ColX = { 28.5f, 145.8f, 263f, 380.3f };
  static readonly float[,] RowY = { { 28.8f, 83.3f }, { 104.5f, 198.3f }, { 218.2f, 312f }, { 332.9f, 426.7f }, { 446.7f, 540.5f }, { 560.7f, 654.5f } };
  public const float KeyW = 96.8f, BodyW = 506f, BodyH = 683f, BodyR = 24f;
  public static string Legend(string k) { return (string)KeyLayout.First(p => (string)p[0] == k)[1]; }
  public static IEnumerable<string> Names() { return KeyLayout.Select(p => (string)p[0]); }
  public static RectangleF KeyRect(string name) { return Rect(KeyLayout.First(p => (string)p[0] == name), 1, PointF.Empty); }

  string selected = "calc", hoverKey; bool chord;
  float ringV = 1, labelV = 1, hoverV;
  readonly Tween ringT, labelT, hoverT;
  readonly Dictionary<string, float> lit = new Dictionary<string, float>(); // 実機で押したキーの濃さ 1→0
  readonly HashSet<string> held = new HashSet<string>();
  readonly Timer fade = new Timer { Interval = 15 };
  public Func<string, Binding> Own, Effective;
  public event Action<string> Picked;
  readonly ToolTip tip = new ToolTip(); string tipKey;

  public string Selected { get { return selected; } set { if (value == selected) return; selected = value; ringT.Start(); } }
  public bool Chord { get { return chord; } set { if (value == chord) return; chord = value; labelT.Start(); } }

  // 実機のキーが押された・離された
  public void Press(string name, bool down) {
    if (down) { held.Add(name); lit[name] = 1; } else held.Remove(name);
    fade.Start(); Invalidate();
  }

  public PadView() {
    ringT = new Tween(140, u => { ringV = u; Invalidate(); });
    labelT = new Tween(320, u => { labelV = u; Invalidate(); });
    hoverT = new Tween(160, u => { hoverV = u; Invalidate(); });
    fade.Tick += delegate {
      foreach (var k in lit.Keys.ToList()) if (!held.Contains(k)) { lit[k] -= 0.06f; if (lit[k] <= 0) lit.Remove(k); }
      if (lit.Count == 0) fade.Stop(); Invalidate();
    };
    DoubleBuffered = true; ResizeRedraw = true; BackColor = Theme.Bg; Cursor = Cursors.Hand; TabStop = true;
    SetStyle(ControlStyles.Selectable, true); AccessibleName = "テンキー";
  }

  float Geometry(out PointF o) {
    float s = Math.Min((Width - Theme.S(16)) / BodyW, (Height - Theme.S(56)) / BodyH);
    o = new PointF((Width - BodyW * s) / 2, (Height - BodyH * s - Theme.S(48)) / 2); return s;
  }
  static RectangleF Rect(object[] k, float s, PointF o) {
    int c = (int)k[2], r = (int)k[3], w = (int)k[4], h = (int)k[5];
    float x0 = ColX[c], x1 = ColX[c + w - 1] + KeyW, y0 = RowY[r, 0], y1 = RowY[r + h - 1, 1];
    return new RectangleF(o.X + x0 * s, o.Y + y0 * s, (x1 - x0) * s, (y1 - y0) * s);
  }
  object[] Hit(Point p) { PointF o; float s = Geometry(out o); return KeyLayout.FirstOrDefault(k => Rect(k, s, o).Contains(p)); }

  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Theme.Bg);
    PointF o; float s = Geometry(out o);
    using (var body = Theme.Round(new RectangleF(o.X, o.Y, BodyW * s, BodyH * s), BodyR * s)) using (var pen = new Pen(Theme.Strong, 1.5f)) g.DrawPath(pen, body);
    foreach (var k in KeyLayout) DrawKey(g, k, Rect(k, s, o), s);
    var ring = Rect(KeyLayout.First(k => (string)k[0] == selected), s, o);
    float pad = 4 * s + 2 + (1 - ringV) * Theme.S(5);
    using (var path = Theme.Round(RectangleF.Inflate(ring, pad, pad), 9 * s + pad)) using (var pen = new Pen(Theme.Strong, Focused ? 2.5f : 2f)) g.DrawPath(pen, path);
    using (var f = Theme.H(10.5f))
      Theme.Draw(g, "Microsoft Number Pad", f, Theme.Text, new RectangleF(0, o.Y + BodyH * s, Width, Theme.S(48)), StringAlignment.Center);
  }

  Binding Label(string name) {
    if (name == "0") return null;
    string slot = Chord ? "0+" + name : name; return Own(slot) ?? Effective(slot);
  }

  void DrawKey(Graphics g, object[] k, RectangleF r, float s) {
    string name = (string)k[0], slot = Chord ? "0+" + name : name;
    bool zero = name == "0";
    Binding own = zero ? null : Own(slot), eff = Label(name);
    bool dark = own != null;
    float press; lit.TryGetValue(name, out press);
    Color baseFill = dark ? Theme.Text : name == hoverKey ? Theme.Mix(Theme.Bg, Theme.Hover, hoverV) : Theme.Bg;
    if (press > 0) dark = true;
    using (var path = Theme.Round(r, 9 * s)) {
      using (var fill = new SolidBrush(Theme.Mix(baseFill, Theme.Text, press))) g.FillPath(fill, path);
      using (var pen = new Pen(dark ? Theme.Text : eff != null || (zero && Chord) ? Theme.Strong : Theme.Border, 1.2f)) {
        if (!dark && eff != null) pen.DashPattern = new float[] { 3, 2 }; // 共通の割り当てを引き継いでいる
        g.DrawPath(pen, path);
      }
    }
    var inner = RectangleF.Inflate(r, -Theme.S(9), -Theme.S(8));
    using (var f = Theme.H(name.Length > 1 ? 9.5f : 13))
      Theme.Draw(g, (string)k[1], f, dark ? Theme.Bg : Theme.Text, inner, StringAlignment.Near, StringAlignment.Near);
    string text = zero ? (Chord ? "押したまま" : "修飾キー") : eff == null ? "" : eff.Label;
    using (var f = Theme.F(8))
      Theme.Draw(g, text, f, Theme.Mix(dark ? Theme.Text : Theme.Bg, dark ? Theme.Bg : Theme.Muted, labelV), new RectangleF(inner.X, inner.Y + (1 - labelV) * Theme.S(6), inner.Width, inner.Height), StringAlignment.Near, StringAlignment.Far);
  }

  void Pick(string name) { Selected = name; Invalidate(); if (Picked != null) Picked(name); }
  protected override void OnMouseDown(MouseEventArgs e) { Focus(); var k = Hit(e.Location); if (k != null) Pick((string)k[0]); }
  protected override void OnMouseMove(MouseEventArgs e) {
    var k = Hit(e.Location); string name = k == null ? null : (string)k[0];
    if (name != hoverKey) { hoverKey = name; hoverT.Start(); }
    if (name == tipKey) return;
    tipKey = name; var b = name == null ? null : Label(name);
    tip.SetToolTip(this, b == null ? "" : b.Label + "\n" + b.Arg);
  }
  protected override void OnMouseLeave(EventArgs e) { hoverKey = null; Invalidate(); base.OnMouseLeave(e); }
  protected override bool IsInputKey(WK k) { return k == WK.Left || k == WK.Right || k == WK.Up || k == WK.Down || base.IsInputKey(k); }
  protected override void OnKeyDown(KeyEventArgs e) {
    int i = Array.FindIndex(KeyLayout, p => (string)p[0] == Selected), d = e.KeyCode == WK.Left || e.KeyCode == WK.Up ? -1 : e.KeyCode == WK.Right || e.KeyCode == WK.Down ? 1 : 0;
    if (d != 0) Pick((string)KeyLayout[(i + d + KeyLayout.Length) % KeyLayout.Length][0]);
  }
  protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
  protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
}

// 今のアプリで効いている割り当ての一覧
class BindList : Control {
  public List<string[]> Rows = new List<string[]>(); // slot, キー, 表示名, 動作, 共通
  public string Current; public event Action<string> Picked; int scroll;
  float fromY = -1, v = 1; readonly Tween tween;
  public BindList() {
    tween = new Tween(260, u => { v = u; Invalidate(); }); DoubleBuffered = true; ResizeRedraw = true; BackColor = Theme.Bg; Font = Theme.F(9.5f); Cursor = Cursors.Hand; }
  int RowH { get { return Theme.S(34); } }
  public void Set(List<string[]> rows, string current) {
    int old = Rows.FindIndex(r => r[0] == Current), now = rows.FindIndex(r => r[0] == current);
    if (current != Current && old >= 0 && now >= 0) { fromY = old * RowH; tween.Start(); } else v = 1;
    Rows = rows; Current = current; scroll = Math.Max(0, Math.Min(scroll, Rows.Count * RowH - Height)); Invalidate();
  }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.Clear(Theme.Bg);
    if (Rows.Count == 0) { Theme.Draw(g, "まだ割り当てがありません", Font, Theme.Muted, new RectangleF(Theme.S(12), 0, Width, RowH)); return; }
    int cur = Rows.FindIndex(r => r[0] == Current);
    if (cur >= 0) using (var b = new SolidBrush(Theme.Hover)) g.FillRectangle(b, 0, fromY + (cur * RowH - fromY) * (fromY < 0 ? 1 : v) - scroll, Width, RowH);
    using (var bold = Theme.H(9.5f)) using (var line = new Pen(Theme.Border))
      for (int i = 0; i < Rows.Count; i++) {
        float y = i * RowH - scroll; if (y + RowH < 0 || y > Height) continue;
        var row = Rows[i]; bool inherited = row[4] != "";
        Theme.Draw(g, row[1], bold, Theme.Text, new RectangleF(Theme.S(12), y, Theme.S(96), RowH));
        Theme.Draw(g, row[2], Font, inherited ? Theme.Muted : Theme.Text, new RectangleF(Theme.S(120), y, Width - Theme.S(280), RowH));
        Theme.Draw(g, row[3] + (inherited ? "・共通" : ""), Font, Theme.Muted, new RectangleF(Width - Theme.S(160), y, Theme.S(148), RowH), StringAlignment.Far);
        g.DrawLine(line, 0, y + RowH - 1, Width, y + RowH - 1);
      }
  }
  protected override void OnMouseWheel(MouseEventArgs e) {
    scroll = Math.Max(0, Math.Min(scroll - e.Delta / 120 * RowH, Rows.Count * RowH - Height)); Invalidate();
  }
  protected override void OnMouseDown(MouseEventArgs e) {
    Focus(); int i = (e.Y + scroll) / RowH;
    if (i < Rows.Count && Picked != null) Picked(Rows[i][0]);
  }
}

// 起動アニメーション: 実機の輪郭が線で描かれ、塗りで完成し、5 のキーへ入り込んで画面に切り替わる
class Splash : Form {
  const int TraceEnd = 1700, FillEnd = 2100, ZoomEnd = 2900, FadeEnd = 3300;
  readonly Stopwatch clock = new Stopwatch(); readonly Timer timer = new Timer { Interval = 15 };
  readonly SettingsForm target; bool revealed; long bias;
  readonly List<GraphicsPath> shapes = new List<GraphicsPath>();
  readonly List<PointF[]> lines = new List<PointF[]>(); readonly List<float[]> lengths = new List<float[]>();
  readonly RectangleF focusKey = PadView.KeyRect("5");

  public Splash(SettingsForm form) {
    target = form; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
    Bounds = form.Bounds; BackColor = Theme.Bg; DoubleBuffered = true; Opacity = 0.999; Owner = form; Text = form.Text;
    shapes.Add(Theme.Round(new RectangleF(0, 0, PadView.BodyW, PadView.BodyH), PadView.BodyR));
    foreach (var n in PadView.Names()) shapes.Add(Theme.Round(PadView.KeyRect(n), 9));
    foreach (var s in shapes)
      using (var flat = (GraphicsPath)s.Clone()) {
        flat.Flatten(null, 0.2f); var p = flat.PathPoints.Concat(new[] { flat.PathPoints[0] }).ToArray(); var c = new float[p.Length];
        for (int i = 1; i < p.Length; i++) c[i] = c[i - 1] + (float)Math.Sqrt((p[i].X - p[i - 1].X) * (p[i].X - p[i - 1].X) + (p[i].Y - p[i - 1].Y) * (p[i].Y - p[i - 1].Y));
        lines.Add(p); lengths.Add(c);
      }
    timer.Tick += delegate { Tick(); };
    Click += delegate { Skip(); };
  }
  protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ClassStyle |= 0x20000; return p; } }
  protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Theme.RoundCorners(Handle); }
  protected override void OnShown(EventArgs e) { base.OnShown(e); clock.Start(); timer.Start(); }
  protected override bool ProcessCmdKey(ref Message m, WK k) { Skip(); return true; }
  protected override void OnFormClosed(FormClosedEventArgs e) { timer.Dispose(); foreach (var s in shapes) s.Dispose(); base.OnFormClosed(e); }
  void Skip() { long t = clock.ElapsedMilliseconds + bias; if (t < ZoomEnd) bias += ZoomEnd - t; }
  long T { get { return clock.ElapsedMilliseconds + bias; } }

  void Tick() {
    long t = T;
    if (t < ZoomEnd) { Invalidate(); return; }
    if (!revealed) { revealed = true; target.Show(); target.Activate(); }
    Opacity = Math.Max(0, 1 - (t - ZoomEnd) / (double)(FadeEnd - ZoomEnd));
    if (t >= FadeEnd) { timer.Stop(); Close(); }
  }

  static float Clamp(float x) { return x < 0 ? 0 : x > 1 ? 1 : x; }
  static float InOut(float x) { return x < 0.5f ? 4 * x * x * x : 1 - (float)Math.Pow(-2 * x + 2, 3) / 2; }
  static PointF Lerp(PointF a, PointF b, float u) { return new PointF(a.X + (b.X - a.X) * u, a.Y + (b.Y - a.Y) * u); }

  // 輪郭の a〜b（長さの割合）の部分
  PointF[] Part(int i, float a, float b) {
    var p = lines[i]; var c = lengths[i]; float total = c[c.Length - 1], la = a * total, lb = b * total;
    var list = new List<PointF>();
    for (int j = 1; j < p.Length; j++) {
      if (c[j] < la) continue; if (c[j - 1] > lb) break;
      float seg = c[j] - c[j - 1];
      if (list.Count == 0) list.Add(Lerp(p[j - 1], p[j], seg <= 0 ? 0 : Clamp((la - c[j - 1]) / seg)));
      list.Add(Lerp(p[j - 1], p[j], seg <= 0 ? 1 : Clamp((lb - c[j - 1]) / seg)));
    }
    return list.ToArray();
  }

  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.Clear(Theme.Bg); g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
    float t = T, w = ClientSize.Width, h = ClientSize.Height;
    float s0 = h * 0.52f / PadView.BodyH;
    var mid = new PointF(w / 2, h / 2);
    var origin = new PointF(mid.X - PadView.BodyW * s0 / 2, mid.Y - PadView.BodyH * s0 / 2 - Theme.S(20));
    var focus = new PointF(focusKey.X + focusKey.Width / 2, focusKey.Y + focusKey.Height / 2);
    float zu = Clamp((t - FillEnd) / (ZoomEnd - FillEnd));
    float zmax = Math.Max(w, h) * 1.6f / (Math.Min(focusKey.Width, focusKey.Height) * s0);
    float z = (float)Math.Pow(zmax, zu * zu), fill = Clamp((t - TraceEnd) / (FillEnd - TraceEnd));
    var c = Lerp(new PointF(origin.X + focus.X * s0, origin.Y + focus.Y * s0), mid, InOut(zu));
    using (var m = new Matrix()) {
      m.Translate(c.X, c.Y); m.Scale(s0 * z, s0 * z); m.Translate(-focus.X, -focus.Y);
      if (fill > 0) {
        using (var body = (GraphicsPath)shapes[0].Clone()) using (var b = new SolidBrush(Color.FromArgb((int)(255 * fill), Theme.Text))) { body.Transform(m); g.FillPath(b, body); }
        using (var b = new SolidBrush(Theme.Bg))
          for (int i = 1; i < shapes.Count; i++) using (var key = (GraphicsPath)shapes[i].Clone()) { key.Transform(m); g.FillPath(b, key); }
      }
      int alpha = (int)(255 * (1 - fill));
      if (alpha > 0)
        using (var pen = new Pen(Color.FromArgb(alpha, Theme.Strong), 1.4f)) using (var head = new Pen(Color.FromArgb(alpha, Theme.Text), 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
          for (int i = 0; i < shapes.Count; i++) {
            float start = i == 0 ? 0 : 250 + (i - 1) * 40, dur = i == 0 ? 1100 : 700, p = InOut(Clamp((t - start) / dur));
            if (p <= 0) continue;
            var line = Part(i, 0, p); if (line.Length < 2) continue;
            m.TransformPoints(line); g.DrawLines(pen, line);
            if (p < 1) { var tip = Part(i, Math.Max(0, p - 0.08f), p); if (tip.Length >= 2) { m.TransformPoints(tip); g.DrawLines(head, tip); } }
          }
    }
    int word = (int)(255 * Clamp((t - 800) / 600f) * (1 - Clamp(zu / 0.25f)));
    if (word > 0)
      using (var f = Theme.H(14))
        Theme.Draw(g, "NUMBER PAD", f, Color.FromArgb(word, Theme.Text), new RectangleF(0, origin.Y + PadView.BodyH * s0 + Theme.S(24), w, Theme.S(40)), StringAlignment.Center);
  }
}

// 画面と同じ見た目の確認ダイアログ（MessageBox の代わり）
class Dialog : Form {
  readonly DialogResult[] results; readonly Tween tween; int top;
  [DllImport("user32")] static extern bool ReleaseCapture();
  [DllImport("user32")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

  // body は幅と高さを決めた状態で渡す（null なら message を折り返して表示）
  Dialog(string title, string message, Control body, string[] labels, DialogResult[] res) {
    results = res; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
    AutoScaleMode = AutoScaleMode.None; BackColor = Theme.Bg; Font = Theme.F(9.5f); Text = title; KeyPreview = true; Opacity = 0;
    int pad = Theme.S(28), w = Math.Max(Theme.S(420), body == null ? 0 : body.Width + 2 * pad), y = Theme.S(24);
    var head = new Txt(title, Theme.Text, Theme.H(11)) { Location = new Point(pad, y) }; Controls.Add(head); y = head.Bottom + Theme.S(10);
    if (body == null) {
      var font = Theme.F(10.5f); int mh;
      using (var g = CreateGraphics()) mh = (int)Math.Ceiling(Theme.Measure(g, message, font, w - 2 * pad).Height) + 4;
      body = new Txt(message, Theme.Text, font) { Fit = false, Wrap = true }; body.Size = new Size(w - 2 * pad, mh);
    }
    body.Location = new Point(pad, y); Controls.Add(body);
    y = body.Bottom + Theme.S(28); int x = w - pad;
    for (int i = labels.Length - 1; i >= 0; i--) {
      var b = new Btn(labels[i]); int bw;
      using (var g = CreateGraphics()) bw = Math.Max(Theme.S(88), (int)Theme.Measure(g, labels[i], b.Font).Width + Theme.S(36));
      x -= bw; b.SetBounds(x, y, bw, Theme.S(34)); x -= Theme.S(8);
      if (i == 0) b.SetPrimaryNow(true);
      var r = res[i]; b.Click += delegate { DialogResult = r; Close(); };
      Controls.Add(b);
    }
    ClientSize = new Size(w, y + Theme.S(34) + Theme.S(24));
    tween = new Tween(200, u => { Opacity = u; Top = top + (int)((1 - u) * Theme.S(10)); });
    MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); } };
  }
  protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ClassStyle |= 0x20000; return p; } }
  protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Theme.RoundCorners(Handle); }
  protected override void OnShown(EventArgs e) { base.OnShown(e); top = Top; tween.Start(); }
  protected override void OnPaint(PaintEventArgs e) { using (var p = new Pen(Theme.Border)) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1); }
  protected override bool ProcessCmdKey(ref Message m, WK k) {
    if (k == WK.Escape) { DialogResult = results[results.Length - 1]; Close(); return true; }
    if (k == WK.Enter && !(ActiveControl is Btn)) { DialogResult = results[0]; Close(); return true; }
    return base.ProcessCmdKey(ref m, k);
  }

  public static DialogResult Ask(Form owner, string message, string[] labels, DialogResult[] res) { return Open(owner, new Dialog("NumberPad", message, null, labels, res)); }
  public static DialogResult Table(Form owner, string title, Control body, string[] labels, DialogResult[] res) { return Open(owner, new Dialog(title, null, body, labels, res)); }
  static DialogResult Open(Form owner, Dialog dialog) {
    using (var d = dialog) {
      if (owner != null && owner.TopMost) d.TopMost = true; // 最前面の窓（デモ録画時）の裏に隠れないように
      var area = owner != null && owner.Visible ? owner.Bounds : Screen.FromPoint(Cursor.Position).WorkingArea;
      d.Location = new Point(area.X + (area.Width - d.Width) / 2, area.Y + (area.Height - d.Height) / 2);
      return owner != null && owner.Visible ? d.ShowDialog(owner) : d.ShowDialog();
    }
  }
  public static void Info(Form owner, string message) { Ask(owner, message, new[] { "OK" }, new[] { DialogResult.OK }); }
}

// 項目名と値の2列の表（デバイスの詳細用）
class Rows : Control {
  readonly List<string[]> rows; readonly int lw, rh = Theme.S(36);
  public Rows(List<string[]> r) {
    rows = r; DoubleBuffered = true; BackColor = Theme.Bg; Font = Theme.F(9.5f);
    float a = 0, b = 0;
    using (var g = Graphics.FromHwnd(IntPtr.Zero)) foreach (var x in r) { a = Math.Max(a, Theme.Measure(g, x[0], Font).Width); b = Math.Max(b, Theme.Measure(g, x[1], Font).Width); }
    lw = (int)a + Theme.S(28); Size = new Size(lw + (int)b + Theme.S(8), r.Count * rh);
  }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics;
    using (var p = new Pen(Theme.Border))
      for (int i = 0; i < rows.Count; i++) {
        int y = i * rh;
        if (i > 0) g.DrawLine(p, 0, y, Width, y);
        Theme.Draw(g, rows[i][0], Font, Theme.Muted, new RectangleF(0, y, lw, rh));
        Theme.Draw(g, rows[i][1], Font, Theme.Text, new RectangleF(lw, y, Width - lw, rh));
      }
  }
}

class SettingsForm : Form {
  const int W = 1160, H = 780, RW = W - 2, RH = H - 2, RailW = 72; // RW/RH は 1px の枠の内側。左に縦バー RailW
  static readonly string[] Presets = { "win+shift+s", "win+d", "win+e", "ctrl+shift+Escape", "VolumeUp", "VolumeDown", "VolumeMute", "MediaPlayPause", "MediaNextTrack", "MediaPreviousTrack" };
  [DllImport("user32")] static extern bool ReleaseCapture();
  [DllImport("user32")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

  readonly string path; readonly Action saved;
  Config cfg; bool dirty, loading; string key = "calc", app = "default";
  List<string> appNames = new List<string>();
  readonly Panel root = new Panel { BackColor = Theme.Bg };
  readonly Header header = new Header();
  readonly Btn more = new Btn("…");
  readonly Rail rail = new Rail();
  readonly RailBtn save = new RailBtn("保存") { Glyph = RailBtn.SaveGlyph }, device = new RailBtn("デバイス"),
    minimize = new RailBtn("最小化") { Glyph = RailBtn.MinGlyph }, close = new RailBtn("閉じる") { Glyph = RailBtn.CloseGlyph };
  PadState dev = new PadState();
  readonly Seg mode = new Seg("単押し", "0 を押しながら"), kind = new Seg("なし", "アプリ・URL を開く", "キーを送る");
  Seg apps;
  readonly Panel appBox = new Panel { BackColor = Theme.Bg };
  readonly PadView pad = new PadView();
  readonly BindList list = new BindList();
  readonly Txt title = new Txt("", Theme.Text, Theme.H(20)), sub = new Txt("", Theme.Muted, null),
    kindLabel = new Txt("動作", Theme.Text, null), targetLabel = new Txt("内容", Theme.Text, null), nameLabel = new Txt("表示名", Theme.Text, null),
    note = new Txt("0 の長押しで出る早見表に表示されます", Theme.Muted, Theme.F(8.5f)),
    pick = new Txt("参照…", Theme.Text, Theme.F(9.5f, FontStyle.Underline)),
    hint = new Txt("", Theme.Muted, null) { Fit = false, Wrap = true };
  readonly Field target = new Field(), label = new Field();

  public SettingsForm(string cfgPath, Action onSaved) {
    path = cfgPath; saved = onSaved;
    SuspendLayout();
    AutoScaleMode = AutoScaleMode.None; // 座標は Theme.S で自前に拡大する
    FormBorderStyle = FormBorderStyle.None; Text = "NumberPad Settings"; BackColor = Theme.Border; ForeColor = Theme.Text; Font = Theme.F(9.5f);
    int cw = Theme.S(W + RailW), ch = Theme.S(H);
    ClientSize = new Size(cw, ch);
    var area = Screen.FromPoint(Cursor.Position).WorkingArea;
    StartPosition = FormStartPosition.Manual; Location = new Point(area.X + (area.Width - cw) / 2, area.Y + (area.Height - ch) / 2);
    rail.SetBounds(0, 0, Theme.S(RailW) + 1, ch); Controls.Add(rail); // 縦バーは左の枠線の上まで塗る
    root.SetBounds(Theme.S(RailW) + 1, 1, cw - Theme.S(RailW) - 2, ch - 2); Controls.Add(root);
    int bh = 60, y0 = 72;
    foreach (var b in new[] { save, device }) { b.SetBounds(0, Theme.S(y0), rail.Width, Theme.S(bh)); rail.Controls.Add(b); y0 += bh + 6; }
    y0 = H - 16 - 2 * bh - 6;
    foreach (var b in new[] { minimize, close }) { b.SetBounds(0, Theme.S(y0), rail.Width, Theme.S(bh)); rail.Controls.Add(b); y0 += bh + 6; }
    device.Glyph = (g, r, c) => {
      int n = Theme.S(22);
      using (var bmp = BatteryIcon.Draw(n, dev.Battery, dev.Connected, false)) g.DrawImage(bmp, r.X + (r.Width - n) / 2f, r.Y + (r.Height - n) / 2f, n, n);
      float d = Theme.S(6); // 接続中の印
      if (dev.Connected) using (var b = new SolidBrush(BatteryIcon.Green)) g.FillEllipse(b, r.X + r.Width / 2f + n / 2f - d / 2, r.Y + (r.Height - n) / 2f - d / 3, d, d);
    };

    Add(header, 0, 0, RW, 56);
    Line(0, 56, RW, 1); Line(460, 57, 1, RH - 57); Line(461, 112, RW - 461, 1); Line(461, 482, RW - 461, 1);

    mode.Fit(); Add(mode, 24, 72);
    Add(pad, 16, 120, 428, RH - 128);
    Add(new Txt("アプリ", Theme.Muted, null), 484, 76);
    Add(appBox, 540, 67, RW - 540 - 96, 34);
    Add(more, RW - 84, 67, 60, 34);

    Add(title, 506, 128); Add(sub, 510, 176);
    Add(kindLabel, 508, 238); kind.Fit(); Add(kind, 660, 230);
    Add(targetLabel, 508, 296); Add(target, 660, 288, 360, 34); Add(pick, 1034, 296);
    Add(nameLabel, 508, 354); Add(label, 660, 346, 360, 34); Add(note, 660, 388);
    Add(hint, 508, 432, 600, 44);
    Add(new Txt("割り当て一覧", Theme.Text, Theme.H(10.5f)), 508, 500);
    Add(list, 496, 532, RW - 496 - 24, RH - 532 - 12);
    pick.Cursor = Cursors.Hand;

    MouseEventHandler drag = (s, e) => { if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); } };
    header.MouseDown += drag; rail.MouseDown += drag;
    minimize.Click += delegate { WindowState = FormWindowState.Minimized; };
    close.Click += delegate { Close(); };
    mode.Changed += delegate { pad.Chord = mode.Selected == 1; ShowKey(); };
    kind.Changed += delegate { loading = true; target.Box.Text = ""; label.Box.Text = ""; loading = false; Apply(); Arrange(); };
    target.Box.TextChanged += delegate { Apply(); };
    label.Box.TextChanged += delegate { Apply(); };
    target.Box.PreviewKeyDown += (s, e) => { if (kind.Selected == 2) e.IsInputKey = true; };
    target.Box.KeyDown += Record;
    pick.Click += delegate { if (kind.Selected == 2) PresetMenu().Show(pick, new Point(0, pick.Height)); else Browse(); };
    pad.Own = Own; pad.Effective = s => cfg.Find(app, s);
    pad.Picked += k => { key = k; ShowKey(); };
    list.Picked += slot => {
      mode.Selected = slot.StartsWith("0+") ? 1 : 0; pad.Chord = mode.Selected == 1;
      key = slot.StartsWith("0+") ? slot.Substring(2) : slot; ShowKey();
    };
    more.Click += delegate { More().Show(more, new Point(more.Width - Theme.S(240), more.Height + Theme.S(4))); };
    save.Click += delegate { Save(); };
    device.Click += delegate { ShowDevice(); };
    ResumeLayout(false);
    Load_();
  }

  void ShowDevice() {
    var info = dev.Info;
    if (info.Count == 0) { Dialog.Info(this, "Number Pad が Windows に登録されていません。Bluetooth の設定でペアリングを確認してください。"); return; }
    if (Dialog.Table(this, "デバイスの詳細", new Rows(info), new[] { "コピー", "閉じる" }, new[] { DialogResult.Yes, DialogResult.Cancel }) == DialogResult.Yes)
      Clipboard.SetText(string.Join("\r\n", info.Select(r => r[0] + "\t" + r[1]).ToArray()));
  }

  // デモ録画用の台本（--demo）。実機のキー入力の代わりに、押した表示や画面の切り替えを順に再生する
  public void Demo() {
    TopMost = true;
    var steps = new List<KeyValuePair<long, Action>>(); long t = 900;
    Action<int, Action> at = (wait, a) => { t += wait; steps.Add(new KeyValuePair<long, Action>(t, a)); };
    Action<string, int> tap = (k, hold) => { at(0, () => pad.Press(k, true)); at(hold, () => pad.Press(k, false)); };
    foreach (var k in new[] { "7", "8", "9", "4", "5", "6", "1", "2", "3", "enter" }) { tap(k, 120); t += 130; }
    at(900, () => { key = "calc"; ShowKey(); });
    at(1600, () => { mode.Selected = 1; pad.Chord = true; key = "1"; ShowKey(); });
    at(1500, () => { key = "3"; ShowKey(); });
    at(1200, () => pad.Press("0", true)); tap("3", 220); at(250, () => pad.Press("0", false));
    if (appNames.Count > 1) {
      at(1300, () => { apps.Selected = 1; app = appNames[1]; key = "4"; ShowKey(); });
      at(1800, () => { apps.Selected = 0; app = appNames[0]; ShowKey(); });
    }
    at(1300, () => { mode.Selected = 0; pad.Chord = false; key = "calc"; ShowKey(); });
    at(1000, () => BeginInvoke((Action)ShowDevice));
    at(3200, () => { foreach (var f in Application.OpenForms.OfType<Dialog>().ToList()) f.Close(); });
    at(1200, () => { });
    var clock = new Stopwatch(); var timer = new Timer { Interval = 10 }; int next = 0;
    timer.Tick += delegate {
      while (next < steps.Count && steps[next].Key <= clock.ElapsedMilliseconds) steps[next++].Value();
      if (next >= steps.Count) timer.Stop();
    };
    Shown += delegate { clock.Start(); timer.Start(); };
  }

  protected override CreateParams CreateParams {
    get { var p = base.CreateParams; p.Style |= 0x20000 | 0x80000; p.ClassStyle |= 0x20000; return p; } // 最小化・タスクバー操作と影
  }
  [DllImport("user32")] static extern int GetWindowLong(IntPtr h, int i);
  [DllImport("user32")] static extern int SetWindowLong(IntPtr h, int i, int v);
  [DllImport("user32")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint f);
  // WS_CAPTION があると Windows の最小化・復元・閉じるアニメーションが付く。
  // WinForms に知らせると枠の分だけ窓を大きくするので、作成後に直接付け、見た目の枠は WM_NCCALCSIZE で消す
  void AddCaptionStyle() {
    SetWindowLong(Handle, -16, GetWindowLong(Handle, -16) | 0xC00000);
    SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x27); // NOSIZE|NOMOVE|NOZORDER|FRAMECHANGED
  }
  protected override void WndProc(ref Message m) {
    if (m.Msg == 0x83 && m.WParam != IntPtr.Zero) { m.Result = IntPtr.Zero; return; } // 窓全体を中身にする
    base.WndProc(ref m);
  }
  protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Theme.RoundCorners(Handle); AddCaptionStyle(); }

  void Add(Control c, int x, int y) { c.Location = new Point(Theme.S(x), Theme.S(y)); root.Controls.Add(c); }
  void Add(Control c, int x, int y, int w, int h) { c.SetBounds(Theme.S(x), Theme.S(y), Theme.S(w), Theme.S(h)); root.Controls.Add(c); }
  void Line(int x, int y, int w, int h) { var p = new Panel { BackColor = Theme.Border }; p.SetBounds(Theme.S(x), Theme.S(y), Math.Max(1, Theme.S(w)), Math.Max(1, Theme.S(h))); root.Controls.Add(p); }
  string Slot { get { return mode.Selected == 1 ? "0+" + key : key; } }
  static string Short(string a) { return a == "default" ? "共通" : a.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? a.Substring(0, a.Length - 4) : a; }
  Binding Own(string slot) { Dictionary<string, Binding> d; Binding b; return cfg.Apps.TryGetValue(app, out d) && d.TryGetValue(slot, out b) ? b : null; }

  public void PadKey(string name, bool down) { pad.Press(name, down); }
  public void SetDevice(PadState d) {
    dev = d; device.Text = !d.Found ? "なし" : !d.Connected ? "未接続" : d.Battery >= 0 ? d.Battery + "%" : "デバイス"; device.Invalidate();
  }
  void SetStatus(string s) { header.Status = s; header.Invalidate(); save.Lit = dirty; }

  void Load_() {
    cfg = File.Exists(path) ? Config.Parse(File.ReadAllLines(path, Encoding.UTF8)) : new Config();
    ListApps("default");
    if (cfg.Errors.Count > 0) SetStatus("読めない行があります（保存すると config.ini.bak に退避）");
  }

  void ListApps(string select) {
    appNames = new List<string> { "default" };
    appNames.AddRange(cfg.Apps.Keys.Where(a => !a.Equals("default", StringComparison.OrdinalIgnoreCase)).OrderBy(a => a, StringComparer.OrdinalIgnoreCase));
    int i = Math.Max(0, appNames.FindIndex(a => a.Equals(select, StringComparison.OrdinalIgnoreCase)));
    if (apps != null) { appBox.Controls.Remove(apps); apps.Dispose(); }
    apps = new Seg(appNames.Select(Short).ToArray()); apps.Fit(); apps.Selected = i;
    apps.Changed += delegate { app = appNames[apps.Selected]; ShowKey(); };
    appBox.Controls.Add(apps); app = appNames[i]; ShowKey();
  }

  ContextMenuStrip More() {
    var m = Theme.Menu();
    var add = new ToolStripMenuItem("アプリを追加");
    var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase); int self = Process.GetCurrentProcess().Id;
    foreach (var p in Process.GetProcesses()) using (p) if (p.Id != self && p.MainWindowHandle != IntPtr.Zero) names.Add(p.ProcessName + ".exe");
    foreach (var n in names) { string name = n; add.DropDownItems.Add(name, null, delegate { AddApp(name); }); }
    add.DropDownItems.Add(new ToolStripSeparator());
    add.DropDownItems.Add("exe ファイルから選ぶ…", null, delegate {
      using (var d = new OpenFileDialog { Filter = "アプリ|*.exe" }) if (d.ShowDialog(this) == DialogResult.OK) AddApp(Path.GetFileName(d.FileName));
    });
    ((ToolStripDropDownMenu)add.DropDown).ShowImageMargin = false;
    m.Items.Add(add);
    var del = new ToolStripMenuItem("「" + Short(app) + "」の割り当てを削除", null, delegate {
      if (Dialog.Ask(this, Short(app) + " の割り当てをすべて削除しますか？", new[] { "削除", "キャンセル" }, new[] { DialogResult.Yes, DialogResult.No }) != DialogResult.Yes) return;
      cfg.Apps.Remove(app); dirty = true; SetStatus("未保存の変更があります"); ListApps("default");
    }) { Enabled = app != "default" };
    m.Items.Add(del);
    m.Items.Add(new ToolStripSeparator());
    m.Items.Add("設定ファイルをメモ帳で開く", null, delegate { Process.Start("notepad.exe", "\"" + path + "\""); });
    return m;
  }
  void AddApp(string name) { if (!cfg.Apps.ContainsKey(name)) cfg.Apps[name] = new Dictionary<string, Binding>(); ListApps(name); }

  ContextMenuStrip PresetMenu() {
    var m = Theme.Menu();
    foreach (var p in Presets) { string combo = p; m.Items.Add(combo, null, delegate { target.Box.Text = combo; }); }
    return m;
  }
  void Browse() {
    using (var d = new OpenFileDialog { Filter = "すべてのファイル|*.*" })
      if (d.ShowDialog(this) == DialogResult.OK) {
        target.Box.Text = "\"" + d.FileName + "\"";
        if (label.Box.Text == "" || label.Box.Text == target.Box.Text) label.Box.Text = Path.GetFileNameWithoutExtension(d.FileName);
      }
  }

  void ShowKey() {
    loading = true;
    var b = key == "0" ? null : Own(Slot);
    var inherited = b == null && key != "0" && app != "default" ? cfg.Find(app, Slot) : null;
    string head = (mode.Selected == 1 ? "0 + " : "") + PadView.Legend(key);
    if (head != title.Text) { title.Reveal(); sub.Reveal(); }
    title.Text = head;
    sub.Text = key == "0" ? "" : b != null ? Short(app) + " の割り当て" : inherited != null ? "共通の割り当てを使用中：" + inherited.Label : "未割り当て";
    kind.Selected = b == null ? 0 : b.Kind == "run" ? 1 : 2;
    target.Box.Text = b == null ? "" : b.Arg; label.Box.Text = b == null ? "" : b.Label;
    loading = false; Arrange(); pad.Selected = key; pad.Invalidate(); RefreshList();
  }

  void RefreshList() {
    var rows = new List<string[]>();
    foreach (var layer in new[] { "", "0+" })
      foreach (var n in PadView.Names()) {
        if (n == "0") continue;
        var b = cfg.Find(app, layer + n); if (b == null) continue;
        rows.Add(new[] { layer + n, (layer == "" ? "" : "0 + ") + PadView.Legend(n), b.Label, b.Kind == "run" ? "開く" : "キー送信", Own(layer + n) == null ? "共通" : "" });
      }
    list.Set(rows, key == "0" ? null : Slot);
  }

  void Arrange() {
    bool blocked = key == "0", on = !blocked && kind.Selected > 0, keys = kind.Selected == 2;
    kindLabel.Visible = kind.Visible = !blocked;
    foreach (Control c in new Control[] { targetLabel, target, pick, nameLabel, label, note }) c.Visible = on;
    pick.Text = keys ? "一覧から選ぶ" : "参照…"; target.Box.ReadOnly = keys;
    hint.Text = blocked ? "0 は「0 を押しながら」に使う修飾キーなので、割り当てできません。"
      : keys ? "「内容」の欄をクリックして、送りたいキーを押すと記録されます。Windows キーを含むものは「一覧から選ぶ」から選んでください。"
      : kind.Selected == 1 ? "アプリは「参照…」で選べます。URL やフォルダのパスも入力できます。"
      : app == "default" ? "割り当てのないキーは、普段どおりの入力になります。" : "「なし」にしたキーは、共通の割り当てが使われます。";
    hint.Top = Theme.S(blocked ? 238 : 432);
  }

  void Record(object sender, KeyEventArgs e) {
    if (kind.Selected != 2) return;
    e.SuppressKeyPress = true; e.Handled = true;
    if (e.KeyCode == WK.ControlKey || e.KeyCode == WK.ShiftKey || e.KeyCode == WK.Menu) return;
    target.Box.Text = (e.Control ? "ctrl+" : "") + (e.Shift ? "shift+" : "") + (e.Alt ? "alt+" : "") + e.KeyCode;
  }

  // 入力欄の内容をメモリ上の設定へ反映する
  void Apply() {
    if (loading || key == "0") return;
    Dictionary<string, Binding> d;
    if (!cfg.Apps.TryGetValue(app, out d)) cfg.Apps[app] = d = new Dictionary<string, Binding>();
    string arg = target.Box.Text.Trim(), name = label.Box.Text.Trim();
    if (kind.Selected == 0 || arg == "") d.Remove(Slot);
    else d[Slot] = new Binding { Kind = kind.Selected == 1 ? "run" : "keys", Arg = arg, Label = name == "" ? arg : name };
    dirty = true; SetStatus("未保存の変更があります"); pad.Invalidate(); RefreshList();
  }

  bool Save() {
    try {
      if (File.Exists(path)) File.Copy(path, path + ".bak", true);
      File.WriteAllText(path, cfg.Serialize(), Encoding.UTF8);
    } catch (Exception ex) {
      if (!(ex is IOException || ex is UnauthorizedAccessException)) throw;
      Dialog.Info(this, "保存できませんでした\n" + ex.Message); return false;
    }
    dirty = false; SetStatus("保存しました"); saved(); return true;
  }

  protected override void OnFormClosing(FormClosingEventArgs e) {
    if (dirty && e.CloseReason == CloseReason.UserClosing) {
      var r = Dialog.Ask(this, "変更を保存しますか？", new[] { "保存", "保存しない", "キャンセル" }, new[] { DialogResult.Yes, DialogResult.No, DialogResult.Cancel });
      if (r == DialogResult.Cancel || (r == DialogResult.Yes && !Save())) e.Cancel = true;
    }
    base.OnFormClosing(e);
  }
}
