// Windows API に依存しない判定ロジック
using System;
using System.Collections.Generic;

public class Binding { public string Kind, Arg, Label; }

public class Config {
  public Dictionary<string, Dictionary<string, Binding>> Apps =
    new Dictionary<string, Dictionary<string, Binding>>(StringComparer.OrdinalIgnoreCase);
  public List<string> Errors = new List<string>();

  public static Config Parse(string[] lines) {
    var c = new Config(); string section = "default";
    for (int i = 0; i < lines.Length; i++) {
      string s = lines[i].Trim();
      if (s.Length == 0 || s[0] == ';' || s[0] == '#') continue;
      if (s[0] == '[' && s[s.Length - 1] == ']') { section = s.Substring(1, s.Length - 2).Trim(); continue; }
      int eq = s.IndexOf('=');
      string key = eq < 0 ? "" : s.Substring(0, eq).Trim().ToLowerInvariant();
      string val = eq < 0 ? "" : s.Substring(eq + 1).Trim(), label = null;
      int bar = val.LastIndexOf('|');
      if (bar >= 0) { label = val.Substring(bar + 1).Trim(); val = val.Substring(0, bar).Trim(); }
      int sp = val.IndexOf(' ');
      string kind = sp < 0 ? "" : val.Substring(0, sp).ToLowerInvariant();
      string name = key.StartsWith("0+") ? key.Substring(2) : key;
      if (!Keys.IsName(name) || key == "0" || key == "0+0" || (kind != "run" && kind != "keys")) { c.Errors.Add((i + 1) + "行目: " + s); continue; }
      string arg = val.Substring(sp + 1).Trim();
      Dictionary<string, Binding> d;
      if (!c.Apps.TryGetValue(section, out d)) c.Apps[section] = d = new Dictionary<string, Binding>();
      d[key] = new Binding { Kind = kind, Arg = arg, Label = string.IsNullOrEmpty(label) ? arg : label };
    }
    return c;
  }

  public string Serialize() {
    var s = new System.Text.StringBuilder();
    s.AppendLine("# キー: calc bs / * - + enter . 0-9 、\"0+キー\" は 0 を押しながら");
    s.AppendLine("# 動作: run <アプリ・ファイル・URL> [引数]   /   keys <ctrl|shift|alt|win|キー名を + でつなぐ>  | 表示名");
    var names = new List<string>(Apps.Keys);
    names.Sort((a, b) => a == "default" ? -1 : b == "default" ? 1 : string.CompareOrdinal(a, b));
    foreach (var n in names) {
      s.AppendLine().AppendLine("[" + n + "]");
      foreach (var p in new SortedDictionary<string, Binding>(Apps[n], StringComparer.Ordinal))
        s.AppendLine(p.Key + " = " + p.Value.Kind + " " + p.Value.Arg + " | " + p.Value.Label.Replace('|', '/'));
    }
    return s.ToString();
  }

  public Binding Find(string app, string key) {
    Dictionary<string, Binding> d; Binding b;
    if (app != null && Apps.TryGetValue(app, out d) && d.TryGetValue(key, out b)) return b;
    if (Apps.TryGetValue("default", out d) && d.TryGetValue(key, out b)) return b;
    return null;
  }

  // どれかのアプリで割り当てがあるキーだけを横取りする
  public bool Uses(string name) {
    foreach (var d in Apps.Values)
      foreach (var k in d.Keys)
        if (k == name || k == "0+" + name || (name == "0" && k.StartsWith("0+"))) return true;
    return false;
  }

  public List<string> Sheet(string app) {
    var seen = new SortedDictionary<string, string>(StringComparer.Ordinal);
    foreach (var section in new[] { "default", app }) {
      Dictionary<string, Binding> d;
      if (section != null && Apps.TryGetValue(section, out d))
        foreach (var p in d) if (p.Key.StartsWith("0+")) seen[p.Key] = p.Value.Label;
    }
    var list = new List<string>();
    foreach (var p in seen) list.Add("0 + " + p.Key.Substring(2) + "    " + p.Value);
    return list;
  }
}

public static class Keys {
  // scan | (extended ? 0x100 : 0)。電卓は仮想キーで届くので 0x200
  public const int Calc = 0x200;
  static readonly Dictionary<int, string> ByScan = new Dictionary<int, string> {
    {0x0E,"bs"},{0x135,"/"},{0x37,"*"},{0x4A,"-"},{0x4E,"+"},{0x11C,"enter"},{0x53,"."},{0x52,"0"},
    {0x4F,"1"},{0x50,"2"},{0x51,"3"},{0x4B,"4"},{0x4C,"5"},{0x4D,"6"},{0x47,"7"},{0x48,"8"},{0x49,"9"},{Calc,"calc"}};
  // COL05 レポートのキー番号。1F と 20 は並びからの推定
  static readonly Dictionary<int, string> ByPad = new Dictionary<int, string> {
    {0x16,"calc"},{0x1F,"/"},{0x20,"*"},{0x21,"-"},{0x22,"+"},{0x23,"enter"},{0x24,"1"},{0x25,"2"},{0x26,"3"},
    {0x27,"4"},{0x28,"5"},{0x29,"6"},{0x2A,"7"},{0x2B,"8"},{0x2C,"9"},{0x2D,"0"},{0x2E,"."},{0x2F,"bs"}};
  public static string OfScan(int id) { string s; return ByScan.TryGetValue(id, out s) ? s : null; }
  public static string OfPad(int code) { string s; return ByPad.TryGetValue(code, out s) ? s : null; }
  public static bool IsName(string n) { return ByScan.ContainsValue(n); }
}

public interface IOut {
  void Replay(int id, bool down);
  void Run(Binding b);
  string App();
  void ShowSheet(List<string> lines);
  void HideSheet();
  void Log(string s);
}

public class Engine {
  public const int WaitMs = 60, CreditMs = 1000, ChordMs = 150, SheetMs = 600, RepeatGraceMs = 200, RepeatLimitMs = 1100;
  class Ev { public int Id; public bool Down; public long T; }
  class Pad { public bool Held, Fresh; public long DownAt, SeenAt, UpAt = -100000; }

  public Config Cfg;
  readonly IOut o;
  readonly Queue<Ev> q = new Queue<Ev>();
  readonly Dictionary<string, Pad> pad = new Dictionary<string, Pad>();
  readonly Dictionary<string, bool> owner = new Dictionary<string, bool>(); // 押下中キーの持ち主 true=パッド
  readonly HashSet<string> eaten = new HashSet<string>();
  bool zero, used, sheet; long zeroAt;

  public Engine(Config cfg, IOut output) { Cfg = cfg; o = output; }

  Pad P(string k) { Pad p; if (!pad.TryGetValue(k, out p)) pad[k] = p = new Pad(); return p; }

  // フックから呼ぶ。true なら元の入力を止める
  public bool Hook(int id, bool down, long now) {
    string k = Keys.OfScan(id);
    bool take = q.Count > 0 || zero || (k != null && (Cfg.Uses(k) || owner.ContainsKey(k)));
    if (take) q.Enqueue(new Ev { Id = id, Down = down, T = now });
    return take;
  }

  public void PadReport(int code, bool down, long now) {
    string k = Keys.OfPad(code);
    if (k == null) { o.Log("unknown pad code " + code.ToString("X2")); return; }
    o.Log("pad " + k + (down ? " down" : " up"));
    var p = P(k);
    if (down) {
      p.Held = p.Fresh = true; p.DownAt = now;
      if (k == "calc") { // 電卓はフックに来ない環境でも動くようにここで実行
        var b = Cfg.Find(o.App(), zero ? "0+calc" : "calc");
        if (b != null) { if (zero) { used = true; HideSheet(); } o.Run(b); }
      }
    } else { p.Held = false; p.UpAt = now; }
  }

  public void Pump(long now) {
    while (q.Count > 0) {
      var e = q.Peek();
      string k = Keys.OfScan(e.Id);
      bool isPad = false, repeat = false;
      if (k != null) {
        var p = P(k); bool own, has = owner.TryGetValue(k, out own);
        // 離した信号が欠けても固定されないよう、リピートが途切れたら別の押下とみなす
        bool live = has && e.T - p.SeenAt < RepeatLimitMs;
        if (!e.Down) isPad = has && own;
        else if (p.Fresh && now - p.DownAt <= CreditMs) isPad = true;
        else if (live && own && (p.Held || e.T - p.UpAt < RepeatGraceMs)) isPad = repeat = true;
        else if (live && !own) isPad = false;
        else if (now - e.T < WaitMs) break;
        if (e.Down) { owner[k] = isPad; p.SeenAt = e.T; if (isPad) p.Fresh = false; } else owner.Remove(k);
      }
      q.Dequeue();
      if (isPad) PadKey(e, k, repeat);
      else { if (zero && e.Down) CommitZero(); o.Replay(e.Id, e.Down); }
    }
    if (zero && !used && !sheet && q.Count == 0 && now - zeroAt >= SheetMs) {
      var lines = Cfg.Sheet(o.App());
      if (lines.Count > 0) { sheet = true; o.ShowSheet(lines); }
    }
  }

  void HideSheet() { if (sheet) o.HideSheet(); sheet = false; }

  // 0 を普通の入力として確定する（離した信号はそのまま通る）
  void CommitZero() { zero = false; HideSheet(); o.Replay(0x52, true); }

  void PadKey(Ev e, string k, bool repeat) {
    if (k == "calc") { // 実行は PadReport 側。割り当てがなければ元の動作を通す
      if (Cfg.Find(o.App(), zero ? "0+calc" : "calc") == null) o.Replay(e.Id, e.Down);
      return;
    }
    if (!e.Down) {
      if (eaten.Remove(k)) return;
      if (k == "0" && zero) {
        if (!used && !sheet) { o.Replay(e.Id, true); o.Replay(e.Id, false); }
        zero = false; HideSheet(); return;
      }
      o.Replay(e.Id, false); return;
    }
    if (repeat && eaten.Contains(k)) return; // 実行済みキーのリピート
    eaten.Remove(k);
    if (k == "0") {
      if (zero) return;
      if (Cfg.Uses("0")) { zero = true; used = false; zeroAt = e.T; return; }
    }
    string app = o.App();
    if (zero) {
      var c = used || e.T - zeroAt >= ChordMs ? Cfg.Find(app, "0+" + k) : null;
      if (c != null) { used = true; HideSheet(); eaten.Add(k); o.Run(c); return; }
      if (!used) CommitZero();
    }
    var b = Cfg.Find(app, k);
    if (b != null) { eaten.Add(k); o.Run(b); return; }
    o.Replay(e.Id, true);
  }
}
