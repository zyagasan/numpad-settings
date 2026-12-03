// numpad.exe --test
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

public static class Test {
  class Fake : IOut {
    public StringBuilder S = new StringBuilder(); public string Front;
    public void Replay(int id, bool down) { S.Append(Keys.OfScan(id) ?? id.ToString("X")).Append(down ? "v " : "^ "); }
    public void Run(Binding b) { S.Append("run:" + b.Arg + " "); }
    public string App() { return Front; }
    public void ShowSheet(List<string> l) { S.Append("sheet "); }
    public void HideSheet() { S.Append("hide "); }
    public void Log(string s) { }
  }
  static Fake f; static Engine g; static long t; static int fails; static StringBuilder report = new StringBuilder();
  static readonly Dictionary<string, int[]> K = new Dictionary<string, int[]> {
    {"0",new[]{0x52,0x2D}},{"1",new[]{0x4F,0x24}},{"5",new[]{0x4C,0x28}},{"bs",new[]{0x0E,0x2F}},{"calc",new[]{0x200,0x16}}};

  static void New() {
    f = new Fake(); t = 10000;
    g = new Engine(Config.Parse(new[] { "[default]", "calc = run note", "0+1 = run one", "bs = run del", "[x.exe]", "0+1 = run X" }), f);
  }
  static void Wait(int ms) { for (int i = 0; i < ms; i += 5) { t += 5; g.Pump(t); } }
  static void PadKey(string k, bool down) { // COL05 が少し遅れる実測どおりの順
    g.Hook(K[k][0], down, t); g.Pump(t); Wait(10); g.PadReport(K[k][1], down, t); g.Pump(t); Wait(10);
  }
  static void Other(string k, bool down) { if (!g.Hook(K[k][0], down, t)) f.Replay(K[k][0], down); g.Pump(t); }
  static void Eq(string name, string want) {
    string got = f.S.ToString().Trim();
    if (got != want) { fails++; report.AppendLine("FAIL " + name + ": want [" + want + "] got [" + got + "]"); }
    else report.AppendLine("ok " + name);
  }

  public static int Run() {
    New(); PadKey("0", true); Wait(100); PadKey("0", false); Wait(100); Eq("zero tap", "0v 0^");
    New(); PadKey("0", true); Wait(200); PadKey("1", true); PadKey("1", false); PadKey("0", false); Wait(100); Eq("chord", "run:one");
    New(); f.Front = "X.EXE"; PadKey("0", true); Wait(200); PadKey("1", true); PadKey("1", false); PadKey("0", false); Eq("app override", "run:X");
    New(); PadKey("0", true); Wait(30); PadKey("1", true); PadKey("0", false); PadKey("1", false); Wait(100); Eq("fast typing 01", "0v 1v 0^ 1^");
    New(); PadKey("0", true); Wait(200); PadKey("5", true); PadKey("5", false); PadKey("0", false); Wait(100); Eq("unbound chord", "0v 5v 5^ 0^");
    New(); PadKey("0", true); Wait(800); PadKey("0", false); Wait(100); Eq("sheet peek types nothing", "sheet hide");
    New(); Other("1", true); Wait(100); Other("1", false); Wait(10); Eq("other numpad replayed", "1v 1^");
    New(); Other("bs", true); Wait(10); if (!g.Hook(0x1E, true, t)) f.Replay(0x1E, true); Wait(100); Eq("order kept", "bsv 1Ev");
    New(); PadKey("bs", true); PadKey("bs", false); Wait(100); Eq("plain binding", "run:del");
    New(); g.PadReport(0x16, true, t); g.Hook(0x200, true, t); g.Pump(t); g.PadReport(0x16, false, t); g.Hook(0x200, false, t); Wait(100); Eq("calc once", "run:note");
    New(); Other("calc", true); Wait(100); Other("calc", false); Wait(10); Eq("other calc key", "calcv calc^");
    New(); PadKey("bs", true); Wait(3000); Other("bs", true); Wait(100); Other("bs", false); Wait(10); // 前の離した信号が欠落
    Eq("lost release", "run:del bsv bs^");
    New(); PadKey("bs", true); Wait(3000); PadKey("bs", true); PadKey("bs", false); Wait(100); Eq("press after lost release", "run:del run:del");
    New(); var c = Config.Parse(new[] { "0+z = run a", "0+1 = launch a", "0+2 = keys ctrl+c | copy" });
    if (c.Errors.Count != 2 || c.Find(null, "0+2").Label != "copy") { fails++; report.AppendLine("FAIL config"); } else report.AppendLine("ok config");
    var c2 = Config.Parse(Config.Parse(new[] { "0+1 = run http://a/?q=x|y | a|b", "[z.exe]", "bs = keys ctrl+z" }).Serialize().Split('\n'));
    var r = c2.Find("z.exe", "0+1");
    if (c2.Errors.Count != 0 || r == null || r.Arg != "http://a/?q=x|y | a" || r.Label != "b" || c2.Find("z.exe", "bs").Arg != "ctrl+z") { fails++; report.AppendLine("FAIL roundtrip"); } else report.AppendLine("ok roundtrip");
    File.WriteAllText("test-result.txt", report.ToString(), Encoding.UTF8);
    return fails;
  }
}
