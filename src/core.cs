using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// 水冷螢幕的 USB 傳輸：只送圖片和亮度
public static class Lcd {
  [StructLayout(LayoutKind.Sequential)] struct IFD { public int cb; public Guid g; public int flags; public IntPtr r; }
  [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
  [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(IntPtr h, out IntPtr p);
  [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
  [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p, [Out] byte[] caps);
  [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevsW(ref Guid g, IntPtr e, IntPtr w, int f);
  [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, int i, ref IFD o);
  [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetailW(IntPtr s, ref IFD d, IntPtr o, int n, out int need, IntPtr z);
  [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
  [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateFileW(string p, uint a, int s, IntPtr q, int c, int f, IntPtr t);
  [DllImport("kernel32.dll", SetLastError = true)] static extern bool WriteFile(IntPtr h, byte[] b, int n, out int w, IntPtr o);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
  static readonly IntPtr BAD = new IntPtr(-1);
  static IntPtr ctl = BAD, img = BAD;
  static int ctlLen, imgLen;
  public const int MaxJpeg = 39 * 1020; // 格式上限
  public const int SafeJpeg = 10 * 1020; // 官方軟體實際用的大小；圖太大又太快，螢幕會來不及處理而變黑
  public static volatile int Light = 100;
  public static bool IsOpen { get { return ctl != BAD && img != BAD; } }

  static List<string> Paths() {
    List<string> r = new List<string>();
    Guid g; HidD_GetHidGuid(out g);
    IntPtr s = SetupDiGetClassDevsW(ref g, IntPtr.Zero, IntPtr.Zero, 0x12);
    if (s == BAD) return r;
    for (int i = 0; ; i++) {
      IFD d = new IFD(); d.cb = Marshal.SizeOf(typeof(IFD));
      if (!SetupDiEnumDeviceInterfaces(s, IntPtr.Zero, ref g, i, ref d)) break;
      int need; SetupDiGetDeviceInterfaceDetailW(s, ref d, IntPtr.Zero, 0, out need, IntPtr.Zero);
      if (need <= 0) continue;
      IntPtr m = Marshal.AllocHGlobal(need);
      try {
        Marshal.WriteInt32(m, IntPtr.Size == 8 ? 8 : 6);
        int n2;
        if (SetupDiGetDeviceInterfaceDetailW(s, ref d, m, need, out n2, IntPtr.Zero)) {
          string p = Marshal.PtrToStringUni(new IntPtr(m.ToInt64() + 4));
          if (p.ToLowerInvariant().Contains("vid_0b05&pid_1c7b")) r.Add(p);
        }
      } finally { Marshal.FreeHGlobal(m); }
    }
    SetupDiDestroyDeviceInfoList(s);
    return r;
  }
  public static bool Open() {
    Close();
    foreach (string p in Paths()) {
      IntPtr h = CreateFileW(p, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
      if (h == BAD) continue;
      int len = 0; IntPtr pp;
      if (HidD_GetPreparsedData(h, out pp)) {
        byte[] c = new byte[64];
        if (HidP_GetCaps(pp, c) == 0x110000) len = BitConverter.ToUInt16(c, 6);
        HidD_FreePreparsedData(pp);
      }
      if ((len == 440 || len == 441) && ctl == BAD) { ctl = h; ctlLen = len; }
      else if ((len == 1024 || len == 1025) && img == BAD) { img = h; imgLen = len; }
      else CloseHandle(h);
    }
    if (!IsOpen) { Close(); return false; }
    byte[] b = new byte[440]; b[0] = 0x12; b[1] = 1; b[3] = 0x80; b[4] = (byte)Light; // 螢幕亮度
    return Write(ctl, Wrap(b, 440, ctlLen));
  }
  public static void Close() {
    if (ctl != BAD) CloseHandle(ctl);
    if (img != BAD) CloseHandle(img);
    ctl = BAD; img = BAD;
  }
  public static int LastError;
  static bool Write(IntPtr h, byte[] b) { int w; bool ok = WriteFile(h, b, b.Length, out w, IntPtr.Zero) && w == b.Length; if (!ok) LastError = Marshal.GetLastWin32Error(); return ok; }
  static byte[] Wrap(byte[] d, int size, int outLen) { byte[] b = new byte[outLen]; Array.Copy(d, 0, b, outLen - size, d.Length); return b; }
  public static byte[][] Split(byte[] j) {
    int n = (j.Length + 1019) / 1020;
    byte[][] r = new byte[n][];
    for (int i = 0; i < n; i++) {
      byte[] b = new byte[1024];
      b[0] = 8; b[1] = (byte)(i == 0 ? n : i); b[3] = (byte)(i == 0 ? 0x80 : 0);
      Array.Copy(j, i * 1020, b, 4, Math.Min(1020, j.Length - i * 1020));
      r[i] = b;
    }
    return r;
  }
  public static bool SendJpeg(byte[] j) {
    if (!IsOpen || j.Length > MaxJpeg) return false;
    foreach (byte[] b in Split(j)) if (!Write(img, Wrap(b, 1024, imgLen))) return false;
    return true;
  }
}

// 顯卡溫度和使用率：用 NVIDIA 驅動內建的 nvml.dll，只讀取
public static class Gpu {
  [DllImport("nvml.dll")] static extern int nvmlInit_v2();
  [DllImport("nvml.dll")] static extern int nvmlShutdown();
  [DllImport("nvml.dll")] static extern int nvmlDeviceGetHandleByIndex_v2(uint i, out IntPtr d);
  [DllImport("nvml.dll")] static extern int nvmlDeviceGetTemperature(IntPtr d, int s, out uint t);
  [DllImport("nvml.dll")] static extern int nvmlDeviceGetUtilizationRates(IntPtr d, out Rates r);
  [StructLayout(LayoutKind.Sequential)] struct Rates { public uint gpu, mem; }
  const int NotSupported = 3;
  static IntPtr dev; static bool ready, none; static DateTime next = DateTime.MinValue;
  // 開機時驅動可能還沒好、更新驅動後連線會斷：15 秒後重來，不要一次失敗就整天讀不到
  public static void Read(Stats s, bool temp, bool load) {
    if (none || (!temp && !load) || DateTime.UtcNow < next) return;
    try {
      if (!ready) { if (nvmlInit_v2() != 0) { Later(); return; } if (nvmlDeviceGetHandleByIndex_v2(0, out dev) != 0) { nvmlShutdown(); Later(); return; } ready = true; }
      int bad = 0, e; uint t; Rates r;
      if (temp) { e = nvmlDeviceGetTemperature(dev, 0, out t); if (e == 0) s.GpuTemp = (int)t; else if (e != NotSupported) bad = e; }
      if (load) { e = nvmlDeviceGetUtilizationRates(dev, out r); if (e == 0) s.GpuLoad = (int)r.gpu; else if (e != NotSupported) bad = e; }
      if (bad != 0) { ready = false; nvmlShutdown(); Later(); }
    } catch (DllNotFoundException) { none = true; } catch (EntryPointNotFoundException) { none = true; } // 沒有 NVIDIA 驅動
  }
  static void Later() { next = DateTime.UtcNow.AddSeconds(15); }
}

public class Stats { public int CpuLoad = -1, CpuTemp = -1, GpuTemp = -1, GpuLoad = -1, Pump = -1, PumpMax = 2900; } // -1：沒有讀或讀不到

// 處理器使用率（Windows）、溫度（HWiNFO 或 Core Temp）、水泵轉速（HWiNFO）。全部只讀取
public static class Sensors {
  [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
  static long pi, pk, pu; static bool primed;
  public static volatile string TempFrom = "-", PumpFrom = "-";
  public static int CpuLoad() {
    long i, k, u; if (!GetSystemTimes(out i, out k, out u)) return -1;
    long di = i - pi, total = (k - pk) + (u - pu); bool ok = primed && total > 0; pi = i; pk = k; pu = u; primed = true;
    return ok ? (int)Math.Max(0, Math.Min(100, Math.Round(100.0 * (total - di) / total))) : -1;
  }
  static byte[] Map(string name, int max) {
    foreach (string n in new string[] { "Global\\" + name, name }) try {
      using (MemoryMappedFile m = MemoryMappedFile.OpenExisting(n, MemoryMappedFileRights.Read)) using (MemoryMappedViewStream v = m.CreateViewStream(0, 0, MemoryMappedFileAccess.Read)) {
        byte[] b = new byte[(int)Math.Min(v.Length, max)]; int o = 0, r; while (o < b.Length && (r = v.Read(b, o, b.Length - o)) > 0) o += r; return b; }
    } catch (IOException) { } catch (UnauthorizedAccessException) { }
    return null;
  }
  // HWiNFO 寫資料時會鎖住，照它的規矩等一下再讀，才不會讀到一半新一半舊
  static byte[] Hwinfo() {
    System.Threading.Mutex m = null; bool got = false;
    try { if (System.Threading.Mutex.TryOpenExisting("Global\\HWiNFO_SM2_MUTEX", System.Security.AccessControl.MutexRights.Synchronize | System.Security.AccessControl.MutexRights.Modify, out m)) try { got = m.WaitOne(300); } catch (System.Threading.AbandonedMutexException) { got = true; } }
    catch (IOException) { } catch (UnauthorizedAccessException) { }
    try { return Map("HWiNFO_SENS_SM2", 16000000); } finally { if (got) m.ReleaseMutex(); if (m != null) m.Dispose(); }
  }
  public static readonly List<string> fans = new List<string>(); public static string Folder; static bool listed;
  static string Utf(byte[] b, int o, int n) { int e = o; while (e < o + n && b[e] != 0) e++; return System.Text.Encoding.UTF8.GetString(b, o, e - o); }
  static string Str(byte[] b, int o, int n) { int e = o; while (e < o + n && b[e] != 0) e++; return System.Text.Encoding.ASCII.GetString(b, o, e - o); }
  // 找 CPU Package 溫度，和名稱裡有 pump 的風扇轉速
  public static bool ParseHwinfo(byte[] b, out int temp, out int pump) {
    temp = -1; pump = -1; fans.Clear(); if (b == null || b.Length < 44 || BitConverter.ToUInt32(b, 0) != 0x53695748) return false;
    long off = BitConverter.ToUInt32(b, 32), size = BitConverter.ToUInt32(b, 36), num = BitConverter.ToUInt32(b, 40); int rank = 0;
    if (size < 316 || size > 4096 || num > 20000) return false;
    for (long k = 0; k < num; k++) {
      long q = off + k * size; if (q + 316 > b.Length) break; int p = (int)q;
      int type = BitConverter.ToInt32(b, p); if (type != 1 && type != 3) continue;
      string l = Str(b, p + 12, 128).ToLowerInvariant(), u = size >= 444 && p + 444 <= b.Length ? Utf(b, p + 316, 128).ToLowerInvariant() : ""; double v = BitConverter.ToDouble(b, p + 284); if (double.IsNaN(v) || v < 0 || v > 20000) continue;
      if (type == 1) { int rk = l == "cpu package" || u == "cpu package" ? 3 : l.StartsWith("cpu package") || (u.StartsWith("cpu") && u.Contains("封裝")) ? 2 : l == "cpu" ? 1 : 0; if (rk > rank && v > 0 && v < 150) { rank = rk; temp = (int)Math.Round(v); if (Str(b, p + 268, 16).EndsWith("F")) temp = (int)Math.Round((v - 32) / 1.8); } }
      else { fans.Add((u != "" ? u : l) + " = " + Math.Round(v) + " RPM"); if ((l.Contains("pump") || u.Contains("pump") || u.Contains("泵") || u.Contains("幫浦")) && v > pump) pump = (int)Math.Round(v); }
    }
    return true;
  }
  public static int ParseCoreTemp(byte[] b) {
    if (b == null || b.Length < 2686) return -1;
    int cores = BitConverter.ToInt32(b, 1536), cpus = Math.Max(1, BitConverter.ToInt32(b, 1540)); if (cores < 1 || cores > 256) return -1;
    double best = -1; bool delta = b[2685] != 0, f = b[2684] != 0;
    for (int i = 0; i < Math.Min(256, cores * cpus); i++) { double t = BitConverter.ToSingle(b, 1544 + i * 4); if (delta) t = BitConverter.ToUInt32(b, 1024) - t; if (f) t = (t - 32) / 1.8; if (t > best && t < 150) best = t; }
    return best > 0 ? (int)Math.Round(best) : -1;
  }
  public static void Read(Stats s, bool temp, bool pump) {
    if (!temp) TempFrom = "-"; if (!pump) PumpFrom = "-"; if (!temp && !pump) return;
    int t, p; bool hw = ParseHwinfo(Hwinfo(), out t, out p);
    if (temp) { if (t > 0) TempFrom = "HWiNFO"; else { t = ParseCoreTemp(Map("CoreTempMappingObjectEx", 4096)); if (t <= 0) t = ParseCoreTemp(Map("CoreTempMappingObject", 4096)); TempFrom = t > 0 ? "Core Temp" : "-"; } s.CpuTemp = t; }
    if (pump) { PumpFrom = p >= 0 ? "HWiNFO" : "-"; s.Pump = p; }
    // 把 HWiNFO 的風扇名稱記一次到檔案，方便對照
    if (hw && !listed && Folder != null) { listed = true; try { File.WriteAllLines(Path.Combine(Folder, "lcd_fans.txt"), fans.ToArray()); } catch (Exception) { } }
  }
}

public class Clip { public List<byte[]> Frames = new List<byte[]>(); public List<int> Delays = new List<int>(); public string Screen; }

// 把一個螢幕即時擷取下來當背景（副螢幕用）
public static class Grab {
  [StructLayout(LayoutKind.Sequential)] struct Info { public int cb, flags; public IntPtr cursor; public int x, y; }
  [DllImport("user32.dll")] static extern bool GetCursorInfo(ref Info i);
  [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int w, int h, int step, IntPtr brush, int flags);
  [ThreadStatic] static Bitmap full;
  public static string Name(Screen s) { return System.Text.RegularExpressions.Regex.Replace(s.DeviceName, "[^A-Za-z0-9]", ""); }
  public static byte[] Shot(string name) {
    Screen sc = null; foreach (Screen s in Screen.AllScreens) if (Name(s) == name) sc = s;
    using (Bitmap b = new Bitmap(320, 320, PixelFormat.Format24bppRgb)) {
      using (Graphics g = Graphics.FromImage(b)) {
        g.Clear(Color.Black);
        try {
          if (sc == null) throw new Exception(L.T("找不到那個螢幕"));
          Rectangle r = sc.Bounds;
          if (full == null || full.Width != r.Width || full.Height != r.Height) { if (full != null) full.Dispose(); full = new Bitmap(r.Width, r.Height, PixelFormat.Format24bppRgb); }
          using (Graphics f = Graphics.FromImage(full)) { f.CopyFromScreen(r.Location, Point.Empty, r.Size); Cursor(f, r); }
          float k = Math.Min(320f / r.Width, 320f / r.Height), w = r.Width * k, h = r.Height * k; // 整個螢幕都看得到，比例不變
          g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(full, (320 - w) / 2, (320 - h) / 2, w, h);
        } catch (Exception) { using (Font ft = new Font("Microsoft JhengHei UI", 18)) using (StringFormat sf = new StringFormat()) { sf.Alignment = sf.LineAlignment = StringAlignment.Center; g.DrawString(sc == null ? L.T("找不到那個螢幕") : L.T("畫面擷取不到"), ft, Brushes.White, new RectangleF(0, 0, 320, 320), sf); } }
      }
      return Render.Encode(b, 92, 200000);
    }
  }
  static void Cursor(Graphics g, Rectangle r) { // 沒有游標就沒辦法在上面操作
    try { Info i = new Info(); i.cb = Marshal.SizeOf(typeof(Info)); if (!GetCursorInfo(ref i) || i.flags != 1 || !r.Contains(i.x, i.y)) return; IntPtr dc = g.GetHdc(); try { DrawIconEx(dc, i.x - r.X, i.y - r.Y, i.cursor, 0, 0, 0, IntPtr.Zero, 3); } finally { g.ReleaseHdc(dc); } } catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { }
  }
}

// 畫面上的一個元件
public class El {
  public string Kind = "text", Text = "", Font = ""; public float X = 160, Y = 160, Size = 24; public int Rgb = 0xFFFFFF, Align = 1; public bool Show = true, Warn = true;
  public El Clone() { return (El)MemberwiseClone(); }
  public bool IsValue { get { return Kind.IndexOf('_') > 0; } }
  public bool IsTemp { get { return Kind.EndsWith("_temp"); } }
}

// 整個版面。存成一般文字檔，一行一個元件
public class Scene {
  public List<El> E = new List<El>(); public int Bright = 130, Top = 85, Bottom = 85, Over; // Over：背景是螢幕時要不要疊時間和數據
  public Scene Clone() { return Parse(ToString()); }
  static El Mk(string k, float x, float y, float s, int rgb, int a, string t) { El e = new El(); e.Kind = k; e.X = x; e.Y = y; e.Size = s; e.Rgb = rgb; e.Align = a; e.Text = t; return e; }
  public static Scene Default() {
    Scene l = new Scene(); int w = 0xFFFFFF, y = 0xFFC83C;
    l.E.Add(Mk("clock", 160, 48, 80, w, 1, "")); l.E.Add(Mk("date", 160, 101, 22, w, 1, ""));
    l.E.Add(Mk("text", 20, 226, 19, y, 0, L.T("處理器"))); l.E.Add(Mk("cpu_temp", 175, 226, 29, w, 2, "")); l.E.Add(Mk("cpu_load", 279, 226, 29, w, 2, ""));
    l.E.Add(Mk("text", 20, 258, 19, y, 0, L.T("顯卡"))); l.E.Add(Mk("gpu_temp", 175, 258, 29, w, 2, "")); l.E.Add(Mk("gpu_load", 279, 258, 29, w, 2, ""));
    l.E.Add(Mk("text", 20, 290, 19, y, 0, L.T("水泵"))); l.E.Add(Mk("pump_rpm", 175, 290, 29, w, 2, "")); l.E.Add(Mk("pump_pct", 279, 290, 29, w, 2, ""));
    return l;
  }
  static string N(float f) { return f.ToString("0.#", CultureInfo.InvariantCulture); }
  public override string ToString() {
    System.Text.StringBuilder b = new System.Text.StringBuilder("bg|" + Bright + "|" + Top + "|" + Bottom + "|" + Over + "\n");
    foreach (El e in E) b.Append(e.Kind + "|" + N(e.X) + "|" + N(e.Y) + "|" + N(e.Size) + "|" + e.Rgb.ToString("X6") + "|" + e.Align + "|" + (e.Show ? 1 : 0) + "|" + (e.Warn ? 1 : 0) + "|" + Uri.EscapeDataString(e.Font) + "|" + Uri.EscapeDataString(e.Text) + "\n");
    return b.ToString();
  }
  static float F(string s, float lo, float hi) { float v = float.Parse(s, CultureInfo.InvariantCulture); if (float.IsNaN(v)) throw new FormatException(); return Math.Max(lo, Math.Min(hi, v)); }
  public static Scene Parse(string s) {
    Scene l = new Scene();
    foreach (string raw in s.Split('\n')) {
      string[] p = raw.Trim().Split('|');
      try { // 壞掉的一行跳過就好，其他的照用
      if (p[0] == "bg" && p.Length >= 4) { l.Bright = (int)F(p[1], 50, 250); l.Top = (int)F(p[2], 0, 100); l.Bottom = (int)F(p[3], 0, 100); if (p.Length >= 5) l.Over = (int)F(p[4], 0, 1); }
      else if (p.Length >= 10) { El e = Mk(p[0], F(p[1], -100, 420), F(p[2], -100, 420), F(p[3], 8, 320), int.Parse(p[4], NumberStyles.HexNumber), (int)F(p[5], 0, 2), Uri.UnescapeDataString(p[9])); e.Show = p[6] == "1"; e.Warn = p[7] == "1"; e.Font = Uri.UnescapeDataString(p[8]); l.E.Add(e); }
      } catch (FormatException) { } catch (OverflowException) { }
    }
    return l;
  }
}

public static class Render {
  static readonly ImageCodecInfo codec = Find();
  static ImageCodecInfo Find() { foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders()) if (c.FormatID == ImageFormat.Jpeg.Guid) return c; throw new Exception("no jpeg encoder"); }
  public static byte[] Encode(Image im, int quality, int max) {
    for (int q = quality; ; q -= 10) {
      using (EncoderParameters ep = new EncoderParameters(1)) using (MemoryStream ms = new MemoryStream()) {
        ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)Math.Max(q, 10));
        im.Save(ms, codec, ep);
        if (ms.Length <= max || q <= 10) return ms.ToArray();
      }
    }
  }
  static int lastQ = 60;
  public static volatile int MaxBytes = Lcd.SafeJpeg, Quality = 88, Warm = 75, Hot = 85; public static volatile bool Hour12, Seconds;
  // 從上一格的品質開始找，通常試 1～2 次就能壓進大小上限
  static byte[] EncodeFit(Image im) {
    int max = MaxBytes, q = Math.Min(Quality, lastQ + 3); byte[] b;
    while (true) { b = Encode(im, q, int.MaxValue); if (b.Length <= max || q <= 12) break; q = Math.Max(12, q - (b.Length > max * 1.25 ? 12 : 4)); }
    lastQ = q; return b;
  }
  static readonly string[] Week = { "週日", "週一", "週二", "週三", "週四", "週五", "週六" };
  public static string Assets = "";
  public static string Latin = "Bahnschrift", Cjk = "Microsoft JhengHei UI";
  static readonly Color Yellow = Color.FromArgb(255, 200, 60), Red = Color.FromArgb(255, 90, 80), Dim = Color.FromArgb(205, 205, 210);
  class Ink { public GraphicsPath P; public RectangleF B; }
  class Piece { public Ink I; public float X, Y; public Color C; }
  // 編輯視窗和傳送各用各的暫存，不會互相干擾
  [ThreadStatic] static Dictionary<string, Ink> cache; [ThreadStatic] static Dictionary<string, FontFamily> fams; [ThreadStatic] static Dictionary<string, Bitmap> pics;
  static FontFamily Fam(string n) { if (fams == null) fams = new Dictionary<string, FontFamily>(); FontFamily f; if (!fams.TryGetValue(n, out f)) { f = new Font(n, 12).FontFamily; fams[n] = f; } return f; }
  // 字的外框，原點在基線上
  static Ink Get(string t, string fam, float px) {
    if (cache == null) cache = new Dictionary<string, Ink>();
    string k = fam + "|" + px + "|" + t; Ink i; if (cache.TryGetValue(k, out i)) return i;
    if (cache.Count > 400) cache.Clear(); // 不能馬上釋放，同一格可能還在用
    FontFamily f = Fam(fam); FontStyle st = f.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : f.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular : FontStyle.Italic;
    i = new Ink(); i.P = new GraphicsPath(FillMode.Winding); if (t.Length > 0) i.P.AddString(t, f, (int)st, px, new PointF(0, 0), StringFormat.GenericTypographic); // 重疊筆畫不挖空
    using (Matrix m = new Matrix()) { m.Translate(0, -px * f.GetCellAscent(st) / f.GetEmHeight(st)); i.P.Transform(m); }
    i.B = i.P.PointCount > 0 ? i.P.GetBounds() : new RectangleF(0, -px * 0.7f, px * 0.3f, px * 0.7f); cache[k] = i; return i;
  }
  // 等寬數字：每個數字佔一樣寬的格子，字置中在格子裡；1 和 8 切換時不會晃
  static Ink Mono(string t, string fam, float px) {
    string k = "mono|" + fam + "|" + px + "|" + t; Ink r; if (cache != null && cache.TryGetValue(k, out r)) return r;
    float w = 0; for (char c = '0'; c <= '9'; c++) w = Math.Max(w, Get(c.ToString(), fam, px).B.Width);
    float gap = px * 0.075f, x = 0; RectangleF z = Get("0", fam, px).B; r = new Ink(); r.P = new GraphicsPath(FillMode.Winding);
    foreach (char c in t) {
      Ink i = Get(c.ToString(), fam, px); float cell = c == '/' ? i.B.Width : w;
      using (GraphicsPath p = (GraphicsPath)i.P.Clone()) using (Matrix m = new Matrix()) { m.Translate(x + (cell - i.B.Width) / 2 - i.B.Left, 0); p.Transform(m); r.P.AddPath(p, false); }
      x += cell + gap;
    }
    r.B = new RectangleF(0, z.Top, x - gap, z.Height); cache[k] = r; return r;
  }
  static float Mid(RectangleF b) { return (b.Top + b.Bottom) / 2; }
  static bool HasCjk(string t) { foreach (char c in t) if (c > 0x2E80) return true; return false; }
  static string Num(int v) { return v < 0 ? "--" : v.ToString(CultureInfo.InvariantCulture); }
  static void Add(List<Piece> l, Ink i, float left, float baseY, Color c) { Piece p = new Piece(); p.I = i; p.X = left - i.B.Left; p.Y = baseY; p.C = c; l.Add(p); }
  static RectangleF Bounds(List<Piece> l) { RectangleF r = RectangleF.Empty; foreach (Piece p in l) { RectangleF b = p.I.B; b.Offset(p.X, p.Y); r = r.IsEmpty ? b : RectangleF.Union(r, b); } return r; }

  static List<Piece> Build(El e, DateTime n, Stats st) {
    List<Piece> l = new List<Piece>(); string la = e.Font != "" ? e.Font : Latin, cj = e.Font != "" ? e.Font : Cjk; float s = e.Kind == "clock" && Seconds ? e.Size * 0.66f : e.Size; /* 多了秒數就縮小一點，才放得下 */ Color c = Color.FromArgb(255, Color.FromArgb(e.Rgb));
    float by = e.Y - Mid(Get("0", la, s).B); // 讓數字的正中間落在 Y
    if (e.IsValue) {
      int v = -1; string u = "%"; int hot = Hot, warm = Warm;
      if (e.Kind == "cpu_temp") { v = st.CpuTemp; u = "°C"; } else if (e.Kind == "cpu_load") v = st.CpuLoad; else if (e.Kind == "gpu_temp") { v = st.GpuTemp; u = "°C"; } else if (e.Kind == "gpu_load") v = st.GpuLoad;
      else if (e.Kind == "pump_rpm") { v = st.Pump; u = "RPM"; } else if (e.Kind == "pump_pct") v = st.Pump < 0 ? -1 : (int)Math.Min(100, Math.Round(100.0 * st.Pump / st.PumpMax));
      if (e.Warn && e.IsTemp) c = v >= hot ? Red : v >= warm ? Yellow : c; if (e.Warn && e.Kind == "pump_rpm" && v == 0) c = Red;
      Ink a = Mono(Num(v), la, s), b = Get(u, la, s * 0.586f);
      Add(l, a, e.X - a.B.Width, by, c); Add(l, b, e.X + s * 0.17f, by, Dim); return l; // 數字靠右、單位靠左
    }
    if (e.Kind == "clock") { // 冒號固定在 X，時和分往兩邊排
      Ink h = Mono(n.ToString(Hour12 ? "%h" : "HH", CultureInfo.InvariantCulture), la, s), m = Mono(n.ToString("mm", CultureInfo.InvariantCulture), la, s), k = Get(":", la, s); float half = k.B.Width / 2, gap = s * 0.1125f, ky = by + Mid(Get("0", la, s).B) - Mid(k.B);
      Add(l, k, e.X - half, ky, c); Add(l, h, e.X - half - gap - h.B.Width, by, c); Add(l, m, e.X + half + gap, by, c);
      if (Seconds) { float x = e.X + half + gap * 2 + m.B.Width; Add(l, k, x, ky, c); Add(l, Mono(n.ToString("ss", CultureInfo.InvariantCulture), la, s), x + half * 2 + gap, by, c); }
    } else if (e.Kind == "date") {
      Ink d = Mono(n.ToString("MM'/'dd", CultureInfo.InvariantCulture), la, s), w = Get(L.T(Week[(int)n.DayOfWeek]), cj, s * 0.91f), r = Get(L.T(Week[1]), cj, s * 0.91f);
      Add(l, d, e.X, by, c); Add(l, w, e.X + d.B.Width + s * 0.45f, e.Y - Mid(r.B), c);
    } else {
      bool z = HasCjk(e.Text); string f = z ? cj : la; Add(l, Get(e.Text, f, s), e.X, e.Y - Mid(Get(z ? "處理器顯卡水泵" : "0", f, s).B), c);
    }
    if (e.Kind != "clock" || e.Align != 1 || Seconds) { RectangleF b = Bounds(l); float dx = e.X - (e.Align == 0 ? b.Left : e.Align == 2 ? b.Right : (b.Left + b.Right) / 2); foreach (Piece p in l) p.X += dx; }
    return l;
  }
  static int picsVer; [ThreadStatic] static int picsMine; public static void PicsChanged() { System.Threading.Interlocked.Increment(ref picsVer); } // 素材換過了，同名的也要重讀
  static Bitmap Pic(string path) {
    if (picsMine != picsVer) { picsMine = picsVer; pics = null; }
    if (pics == null) pics = new Dictionary<string, Bitmap>(); Bitmap b; if (pics.TryGetValue(path, out b)) return b;
    try { using (Image im = Image.FromFile(Path.IsPathRooted(path) ? path : Path.Combine(Assets, path))) { float k = Math.Min(1f, 640f / Math.Max(im.Width, im.Height)); b = new Bitmap(Math.Max(1, (int)(im.Width * k)), Math.Max(1, (int)(im.Height * k)), PixelFormat.Format32bppArgb); using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(im, new Rectangle(0, 0, b.Width, b.Height)); } } } catch (Exception) { b = null; }
    pics[path] = b; return b;
  }
  static void Shade(Graphics g, bool top, int pct) {
    if (pct <= 0) return; float k = pct / 100f; const int h = 140; Rectangle r = top ? new Rectangle(0, -1, 320, h + 2) : new Rectangle(0, 319 - h, 320, h + 2);
    using (LinearGradientBrush b = new LinearGradientBrush(r, Color.Black, Color.Black, 90f)) {
      ColorBlend cb = new ColorBlend(3); Color c0 = Color.FromArgb(0, 0, 0, 0), c1 = Color.FromArgb((int)(165 * k), 0, 0, 0), c2 = Color.FromArgb((int)(225 * k), 0, 0, 0);
      cb.Colors = top ? new Color[] { c2, c1, c0 } : new Color[] { c0, c1, c2 }; cb.Positions = top ? new float[] { 0f, 0.6f, 1f } : new float[] { 0f, 0.3f, 1f }; b.InterpolationColors = cb;
      g.FillRectangle(b, 0, top ? 0 : 320 - h, 320, h);
    }
  }
  // 畫出一格。boxes 會收到每個元件的範圍，給編輯視窗用
  public static Bitmap Compose(byte[] bg, DateTime now, Scene lay, Stats st, List<RectangleF> boxes) {
    Bitmap bmp = new Bitmap(320, 320, PixelFormat.Format24bppRgb);
    using (Graphics g = Graphics.FromImage(bmp)) {
      using (MemoryStream ms = new MemoryStream(bg)) using (Image im = Image.FromStream(ms)) {
        if (lay.Bright == 100) g.DrawImage(im, new Rectangle(0, 0, 320, 320));
        else using (ImageAttributes ia = new ImageAttributes()) { float k = lay.Bright / 100f; ColorMatrix cm = new ColorMatrix(); cm.Matrix00 = cm.Matrix11 = cm.Matrix22 = k; ia.SetColorMatrix(cm); g.DrawImage(im, new Rectangle(0, 0, 320, 320), 0, 0, im.Width, im.Height, GraphicsUnit.Pixel, ia); }
      }
      Shade(g, true, lay.Top); Shade(g, false, lay.Bottom); g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
      foreach (El e in lay.E) {
        RectangleF box = RectangleF.Empty;
        if (e.Show) try {
          if (e.Kind == "image") { Bitmap p = Pic(e.Text); float w = e.Size, h = p == null ? w : w * p.Height / p.Width; box = new RectangleF(e.X - w / 2, e.Y - h / 2, w, h); if (p != null) g.DrawImage(p, box); }
          else { List<Piece> l = Build(e, now, st); foreach (Piece p in l) Put(g, p); box = Bounds(l); }
        } catch (ArgumentException) { }
        if (boxes != null) boxes.Add(box);
      }
    }
    return bmp;
  }
  static void Put(Graphics g, Piece p) {
    GraphicsState s = g.Save(); g.TranslateTransform(p.X + 1.5f, p.Y + 1.5f); using (SolidBrush b = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) g.FillPath(b, p.I.P);
    g.TranslateTransform(-1.5f, -1.5f); using (SolidBrush b = new SolidBrush(p.C)) g.FillPath(b, p.I.P); g.Restore(s);
  }
  static bool IsData(El e) { return e.Kind.StartsWith("cpu_") || e.Kind.StartsWith("gpu_") || e.Kind.StartsWith("pump_"); }
  // 沒在讀的數字收起來；說明文字要等它那一排（或正下方）的數字全部沒在讀才收。複製一份來改，原本的排版不動；元件數量要一樣，視窗才對得上
  public static Scene Hide(Scene lay, Func<string, bool> reading) {
    if (!lay.E.Exists(e => IsData(e) && !reading(e.Kind))) return lay;
    Scene s = lay.Clone();
    foreach (El e in s.E) if (e.Kind == "text") {
      List<El> mine = lay.E.FindAll(d => IsData(d) && Math.Abs(d.Y - e.Y) < 16);
      if (mine.Count == 0) mine = lay.E.FindAll(d => IsData(d) && d.Y > e.Y && d.Y - e.Y < 64 && Math.Abs(d.X - e.X) < 40);
      if (mine.Count > 0 && !mine.Exists(d => reading(d.Kind))) e.Show = false;
    }
    foreach (El e in s.E) if (IsData(e) && !reading(e.Kind)) e.Show = false;
    return s;
  }
  // 背景是螢幕、又沒開「疊上時間和數據」時，原樣顯示：不調亮度、不加陰影、不畫字
  public static Scene Bare(Scene lay, Clip c) { if (c.Screen == null || lay.Over == 1) return lay; Scene s = new Scene(); s.Bright = 100; s.Top = s.Bottom = 0; return s; }
  public static byte[] Frame(byte[] bg, DateTime now, Scene lay, Stats st, int rot) {
    using (Bitmap bmp = Compose(bg, now, lay, st, null)) {
      if (rot == 90) bmp.RotateFlip(RotateFlipType.Rotate90FlipNone); else if (rot == 180) bmp.RotateFlip(RotateFlipType.Rotate180FlipNone); else if (rot == 270) bmp.RotateFlip(RotateFlipType.Rotate270FlipNone);
      return EncodeFit(bmp);
    }
  }
  public static Clip LoadPack(string path) { return LoadPack(File.OpenRead(path)); }
  public static Clip LoadPack(Stream from) {
    Clip c = new Clip();
    using (BinaryReader r = new BinaryReader(from)) {
      int n = r.ReadInt32(), fps = r.ReadInt32();
      if (n < 1 || n > 5000 || fps < 1 || fps > 60) throw new Exception(L.T("畫面檔格式不對"));
      for (int i = 0; i < n; i++) { int len = r.ReadInt32(); if (len < 1 || len > 4 << 20) throw new Exception(L.T("畫面檔格式不對")); byte[] b = r.ReadBytes(len); if (b.Length != len) throw new Exception(L.T("畫面檔格式不對")); c.Frames.Add(b); c.Delays.Add(1000 / fps); }
    }
    return c;
  }
  // 圖片或 GIF：取中間的正方形，縮成 320x320
  public static Clip LoadImage(string path) {
    Clip c = new Clip();
    using (Image im = Image.FromFile(path)) {
      FrameDimension fd = new FrameDimension(im.FrameDimensionsList[0]);
      int n = Math.Min(im.GetFrameCount(fd), 1200); byte[] dl = null;
      try { dl = im.GetPropertyItem(0x5100).Value; } catch (Exception) { }
      int side = Math.Min(im.Width, im.Height);
      Rectangle src = new Rectangle((im.Width - side) / 2, (im.Height - side) / 2, side, side);
      for (int i = 0; i < n; i++) {
        if (n > 1) im.SelectActiveFrame(fd, i);
        using (Bitmap b = new Bitmap(320, 320, PixelFormat.Format24bppRgb)) {
          using (Graphics g = Graphics.FromImage(b)) { g.Clear(Color.Black); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(im, new Rectangle(0, 0, 320, 320), src, GraphicsUnit.Pixel); }
          c.Frames.Add(Encode(b, 92, 200000));
        }
        int ms = (n > 1 && dl != null && dl.Length >= i * 4 + 4) ? BitConverter.ToInt32(dl, i * 4) * 10 : 100;
        c.Delays.Add(ms < 20 ? 100 : ms);
      }
    }
    return c;
  }
}

// 紀錄檔：只記中斷、錯誤和來源變化，超過 200 KB 就從頭寫
public static class Log {
  static readonly object gate = new object(); public static string File_;
  public static void Add(string t) { lock (gate) try { if (File_ == null) return; bool over = File.Exists(File_) && new FileInfo(File_).Length > 200000; string l = DateTime.Now.ToString("MM/dd HH:mm:ss.fff") + "  " + t + "\r\n"; if (over) File.WriteAllText(File_, l); else File.AppendAllText(File_, l); } catch (Exception) { } }
}

