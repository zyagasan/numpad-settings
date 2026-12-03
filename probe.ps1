# Number Pad (PID 0836) の入力だけを記録する診断ツール。他のキーボードの入力は残さない。
param([int]$AutoCloseSec = 0)
Add-Type -AssemblyName System.Windows.Forms
Add-Type -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition @'
using System; using System.IO; using System.Text; using System.Runtime.InteropServices; using System.Windows.Forms;
public class Probe : Form {
  [StructLayout(LayoutKind.Sequential)] struct RID { public ushort page, usage; public uint flags; public IntPtr hwnd; }
  [DllImport("user32", SetLastError=true)] static extern bool RegisterRawInputDevices(RID[] d, uint n, uint size);
  [DllImport("user32")] static extern uint GetRawInputData(IntPtr h, uint cmd, byte[] data, ref uint size, uint hdr);
  [DllImport("user32", CharSet=CharSet.Unicode)] static extern uint GetRawInputDeviceInfoW(IntPtr dev, uint cmd, StringBuilder s, ref uint size);
  TextBox box = new TextBox { Multiline = true, Dock = DockStyle.Fill, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
  string log;
  public Probe(string logPath) {
    log = logPath; Text = "NumberPad probe"; Width = 700; Height = 500; Controls.Add(box);
    Add("テンキーの全キーを左上から順に1回ずつ押してください。最後に 0 を押しながら 1。終わったら閉じてください。");
  }
  protected override void OnHandleCreated(EventArgs e) {
    base.OnHandleCreated(e);
    ushort[,] u = { {1,6}, {1,2}, {0x0C,1}, {0xFF00,0xFF37}, {0xFF00,0xFF39}, {0xFF07,0x212}, {0xFF0B,0x101} };
    var d = new RID[u.GetLength(0)];
    for (int i = 0; i < d.Length; i++) d[i] = new RID { page = u[i,0], usage = u[i,1], flags = 0x100, hwnd = Handle };
    if (!RegisterRawInputDevices(d, (uint)d.Length, (uint)Marshal.SizeOf(typeof(RID)))) Add("登録失敗 " + Marshal.GetLastWin32Error());
    else Add("登録OK");
  }
  void Add(string s) { box.AppendText(s + "\r\n"); File.AppendAllText(log, s + "\r\n", Encoding.UTF8); }
  protected override void WndProc(ref Message m) {
    if (m.Msg == 0xFF) {
      int hdr = 8 + 2 * IntPtr.Size; uint size = 0;
      GetRawInputData(m.LParam, 0x10000003, null, ref size, (uint)hdr);
      var b = new byte[size]; GetRawInputData(m.LParam, 0x10000003, b, ref size, (uint)hdr);
      var dev = (IntPtr)BitConverter.ToInt64(b, 8);
      uint n = 512; var name = new StringBuilder(512); GetRawInputDeviceInfoW(dev, 0x20000007, name, ref n);
      string path = name.ToString().ToUpperInvariant();
      if (path.Contains("PID&0836")) {
        int type = BitConverter.ToInt32(b, 0), p = hdr;
        string col = path.Substring(path.IndexOf("&COL") + 1, 5);
        string t = DateTime.Now.ToString("HH:mm:ss.fff") + " " + col + " ";
        if (type == 1) Add(t + string.Format("KEY scan=0x{0:X2} flags={1} vk=0x{2:X2} ({3})", BitConverter.ToUInt16(b,p), BitConverter.ToUInt16(b,p+2), BitConverter.ToUInt16(b,p+6), (Keys)BitConverter.ToUInt16(b,p+6)));
        else if (type == 2) Add(t + "HID " + BitConverter.ToString(b, p + 8));
        else Add(t + "MOUSE " + BitConverter.ToString(b, p));
      }
    }
    base.WndProc(ref m);
  }
}
'@
$log = Join-Path $PSScriptRoot 'probe.log'
Remove-Item $log -ErrorAction SilentlyContinue
$f = New-Object Probe $log
if ($AutoCloseSec) { $t = New-Object System.Windows.Forms.Timer; $t.Interval = 1000 * $AutoCloseSec; $t.add_Tick({ $f.Close() }); $t.Start() }
[System.Windows.Forms.Application]::Run($f)
