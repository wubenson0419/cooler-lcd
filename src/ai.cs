using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

// 讓 AI 幫忙設計（MCP）。預設關閉，使用者自己在設定裡打開
// AI 軟體執行「CoolerLCD.exe /mcp」（下面的 Mcp），它再連到正在跑的軟體（Engine 這一段）。只走本機，而且要有每次啟動都換的密碼
// 規則：AI 只能開新樣式，或改它自己做的樣式；使用者動手改過就算使用者的，AI 不能再蓋掉。副螢幕的畫面不會傳出去
class AiError : Exception { public AiError(string t) : base(t) { } }

public partial class Engine {
  volatile int ai; volatile bool aiMade; readonly object aiGate = new object(); TcpListener aiEar; int aiBusy;
  string AiFile { get { return Path.Combine(home, "ai.txt"); } }
  void AiSwitch() {
    lock (aiGate) {
      if (ai == 1 && aiEar == null) try {
        byte[] r = new byte[32]; using (RandomNumberGenerator g = RandomNumberGenerator.Create()) g.GetBytes(r); string key = BitConverter.ToString(r).Replace("-", "");
        TcpListener l = new TcpListener(IPAddress.Loopback, 0); l.ExclusiveAddressUse = true; l.Start(); Put(AiFile, ((IPEndPoint)l.LocalEndpoint).Port + "\n" + key); aiEar = l;
        Thread t = new Thread(() => AiListen(l, key)); t.IsBackground = true; t.Start();
      } catch (Exception ex) { ai = 0; Say(L.T("AI 設計打不開：") + ex.Message); }
      else if (ai == 0) AiClose();
    }
  }
  void AiClose() { lock (aiGate) { if (aiEar != null) aiEar.Stop(); aiEar = null; try { File.Delete(AiFile); } catch (IOException) { } catch (UnauthorizedAccessException) { } } }
  void AiListen(TcpListener l, string key) {
    while (true) {
      TcpClient c; try { c = l.AcceptTcpClient(); } catch (SocketException) { return; } catch (ObjectDisposedException) { return; } catch (InvalidOperationException) { return; }
      if (Interlocked.Increment(ref aiBusy) > 8) { Interlocked.Decrement(ref aiBusy); c.Close(); continue; }
      Thread t = new Thread(() => { try { using (c) AiServe(c, key); } catch (Exception) { } finally { Interlocked.Decrement(ref aiBusy); } }); t.IsBackground = true; t.Start(); // 連一半就斷，不用管
    }
  }
  void AiServe(TcpClient c, string key) {
    c.ReceiveTimeout = c.SendTimeout = 10000; NetworkStream s = c.GetStream();
    string k = Mcp.Line(s, 200); if (k == null || k.Length != key.Length) return; int diff = 0; for (int i = 0; i < key.Length; i++) diff |= key[i] ^ k[i]; if (diff != 0) return;
    string q = Mcp.Line(s, 512 * 1024); if (q == null) return; byte[] o = Encoding.UTF8.GetBytes(AiCall(q) + "\n"); s.Write(o, 0, o.Length);
  }
  // 和視窗的指令排同一條隊，兩邊才不會同時改
  public string AiCall(string json) {
    Dictionary<string, object> r = new Dictionary<string, object>(); ManualResetEvent done = new ManualResetEvent(false); int state = 0; // 0 排隊中 1 在做 2 不等了
    Action go = () => {
      if (Interlocked.CompareExchange(ref state, 1, 0) != 0) return;
      try { if (ai != 1) throw new AiError("AI design was just turned off by the user."); Dictionary<string, object> q = Mcp.Json.Deserialize<Dictionary<string, object>>(json); AiDo(q["tool"] as string, q["args"] as Dictionary<string, object> ?? new Dictionary<string, object>(), r); }
      catch (AiError ex) { r["error"] = ex.Message; } catch (Exception ex) { Log.Add(L.T("AI 設計出錯：") + ex); r["error"] = "Cooler LCD could not do that: " + ex.Message; }
      done.Set();
    };
    try { todo.Add(go); } catch (InvalidOperationException) { return "{\"error\":\"Cooler LCD is closing.\"}"; }
    if (!done.WaitOne(30000) && Interlocked.CompareExchange(ref state, 2, 0) == 0) return "{\"error\":\"Cooler LCD is busy. Nothing was changed. Try again in a moment.\"}";
    done.WaitOne(); return Mcp.Json.Serialize(r);
  }
  void AiDo(string tool, Dictionary<string, object> a, Dictionary<string, object> r) {
    lock (saving) {
      if (tool == "list_styles") r["text"] = Mcp.Json.Serialize(AiList(Yes(a, "fonts", false)));
      else if (tool == "read_style") {
        string n = AiName(a); if (n == slot) { dirty = true; SaveScene(); } string text = File.ReadAllText(SlotFile(n)); r["text"] = Mcp.Json.Serialize(AiDescribe(n, text));
        if (IsScreen(Field(text, "media"))) { r["text"] += "\nNo picture: this style mirrors one of the user's monitors, which is private."; return; }
        string j = Path.Combine(Slots, n + ".jpg"); if (File.Exists(j)) r["image"] = Convert.ToBase64String(File.ReadAllBytes(j));
      }
      else if (tool == "create_style") { string want = Text(a, "name", 30); if (want.Trim() == "") throw new AiError("name is required."); if (Names().Length >= 200) throw new AiError("There are already 200 styles. Ask the user to remove some."); if (!a.ContainsKey("elements")) throw new AiError("elements is required."); AiSave(NewName(want), "", a, r); }
      else if (tool == "edit_style") {
        string n = AiName(a); if (n == slot) { dirty = true; SaveScene(); } string text = File.ReadAllText(SlotFile(n));
        if (Field(text, "ai") != "1") throw new AiError("\"" + n + "\" belongs to the user (they made it, or changed it by hand), so it can't be edited. Use read_style to copy what you need, then create_style to make a new one.");
        AiSave(n, text, a, r);
      }
      else if (tool == "show_style") { string n = AiName(a); if (n != slot) { dirty = true; SaveScene(); Use(n); Reload(); } r["text"] = "Now showing \"" + n + "\"."; }
      else if (tool == "make_background") AiPaint(a, r);
      else throw new AiError("Unknown tool: " + tool);
    }
  }

  // ---- 讀參數。看不懂的要講清楚哪裡錯，AI 才改得對 ----
  static double Num(Dictionary<string, object> a, string k, double d, double lo, double hi) {
    object v; if (!a.TryGetValue(k, out v) || v == null) return d; if (!(v is int || v is long || v is decimal || v is double)) throw new AiError(k + " must be a number.");
    double n = Convert.ToDouble(v, CultureInfo.InvariantCulture); if (double.IsNaN(n) || n < lo || n > hi) throw new AiError(k + " must be from " + lo + " to " + hi + "."); return n;
  }
  static string Text(Dictionary<string, object> a, string k, int max) { object v; if (!a.TryGetValue(k, out v) || v == null) return ""; string s = v as string; if (s == null) throw new AiError(k + " must be text."); if (s.Length > max) throw new AiError(k + " can have at most " + max + " characters."); if (s.Any(char.IsControl)) throw new AiError(k + " can't contain line breaks or control characters."); return s; }
  static bool Yes(Dictionary<string, object> a, string k, bool d) { object v; if (!a.TryGetValue(k, out v) || v == null) return d; if (!(v is bool)) throw new AiError(k + " must be true or false."); return (bool)v; }
  static List<Dictionary<string, object>> Many(Dictionary<string, object> a, string k, int max) {
    object v; if (!a.TryGetValue(k, out v) || v == null) return new List<Dictionary<string, object>>(); IList l = v as IList; if (l == null) throw new AiError(k + " must be a list."); if (l.Count > max) throw new AiError(k + " can have at most " + max + " items.");
    List<Dictionary<string, object>> r = new List<Dictionary<string, object>>(); foreach (object x in l) { Dictionary<string, object> d = x as Dictionary<string, object>; if (d == null) throw new AiError(k + " must be a list of objects."); r.Add(d); } return r;
  }
  static int Rgb(string s, string k) { if (!Regex.IsMatch(s, "^#[0-9A-Fa-f]{6}$")) throw new AiError(k + " must look like #RRGGBB."); return int.Parse(s.Substring(1), NumberStyles.HexNumber); }
  static string Field(string text, string k) { foreach (string l in text.Split('\n')) if (l.StartsWith(k + "=")) return l.Substring(k.Length + 1).Trim(); return ""; }
  string AiName(Dictionary<string, object> a) { string n = Text(a, "name", 60), hit = Names().FirstOrDefault(x => x == n) ?? Names().FirstOrDefault(x => x.Equals(n, StringComparison.OrdinalIgnoreCase)); if (hit == null) throw new AiError("There is no style called \"" + n + "\". Use list_styles to see the names."); return hit; }

  // ---- 樣式和 AI 看得懂的格式互換 ----
  static readonly string[] AiKinds = { "clock", "date", "text", "picture", "cpu_temp", "cpu_load", "gpu_temp", "gpu_load", "pump_rpm", "pump_pct" }, AiAligns = { "left", "center", "right" };
  string[] AiFiles() { return Directory.GetFiles(assets).Select(Path.GetFileName).ToArray(); }
  Dictionary<string, object> AiList(bool fonts) {
    Dictionary<string, object> r = new Dictionary<string, object>(), v = new Dictionary<string, object>(); Stats s = st;
    r["now_showing"] = slot; r["styles"] = Names().Select(n => { string t = n == slot ? (aiMade ? "ai=1" : "") : File.ReadAllText(SlotFile(n)); return new Dictionary<string, object> { { "name", n }, { "you_can_edit", Field(t, "ai") == "1" } }; }).ToArray();
    r["backgrounds"] = new[] { new Dictionary<string, object> { { "file", "" }, { "type", "built-in aurora animation" } } }.Concat(AiFiles().Select(f => new Dictionary<string, object> { { "file", f }, { "type", f.EndsWith(".bin") ? "video" : f.EndsWith(".gif", StringComparison.OrdinalIgnoreCase) ? "animation" : "picture" } })).ToArray();
    foreach (KeyValuePair<string, int> x in new Dictionary<string, int> { { "cpu_temp", s.CpuTemp }, { "cpu_load", s.CpuLoad }, { "gpu_temp", s.GpuTemp }, { "gpu_load", s.GpuLoad }, { "pump_rpm", s.Pump } }) v[x.Key] = !Reading(x.Key) ? (object)"turned off by the user, so it is hidden on the screen" : x.Value < 0 ? "not available on this computer right now, shows --" : (object)x.Value;
    r["readings"] = v; if (fonts) r["fonts"] = FontFamily.Families.Select(f => f.Name).ToArray(); return r;
  }
  Dictionary<string, object> AiDescribe(string n, string text) {
    Scene s = Scene.Parse(text); string m = Field(text, "media");
    return new Dictionary<string, object> { { "name", n }, { "you_can_edit", Field(text, "ai") == "1" }, { "background", IsScreen(m) ? "(a monitor of the user)" : m }, { "brightness", s.Bright }, { "shade_top", s.Top }, { "shade_bottom", s.Bottom }, { "clock_12h", Field(text, "h12") == "1" }, { "seconds", Field(text, "sec") == "1" }, { "elements", s.E.Select(e => {
      Dictionary<string, object> d = new Dictionary<string, object> { { "type", e.Kind == "image" ? "picture" : e.Kind }, { "x", e.X }, { "y", e.Y }, { "size", e.Size } }; if (!e.Show) d["visible"] = false;
      if (e.Kind == "image") { d["file"] = e.Text; return d; } d["color"] = "#" + e.Rgb.ToString("X6"); if (e.Font != "") d["font"] = e.Font; if (e.Kind == "text") d["text"] = e.Text; if (!e.IsValue) d["align"] = AiAligns[e.Align]; else if (e.IsTemp) d["warn_color"] = e.Warn; return d; }).ToArray() } };
  }
  El AiElement(Dictionary<string, object> d, int i, string[] files, HashSet<string> fonts) {
    try {
      El e = new El(); string k = Text(d, "type", 20), al = Text(d, "align", 10), c = Text(d, "color", 9); if (!AiKinds.Contains(k)) throw new AiError("type must be one of: " + string.Join(", ", AiKinds) + "."); if (!d.ContainsKey("x") || !d.ContainsKey("y") || !d.ContainsKey("size")) throw new AiError("x, y and size are required.");
      e.Kind = k == "picture" ? "image" : k; e.X = (float)Num(d, "x", 160, -60, 380); e.Y = (float)Num(d, "y", 160, -60, 380); e.Size = (float)Num(d, "size", 24, 8, 320); if (c != "") e.Rgb = Rgb(c, "color"); if (al != "") { e.Align = Array.IndexOf(AiAligns, al); if (e.Align < 0) throw new AiError("align must be left, center or right."); }
      e.Show = Yes(d, "visible", true); e.Warn = Yes(d, "warn_color", true); if (e.IsValue) e.Align = 2;
      if (k == "text") { e.Text = Text(d, "text", 60); if (e.Text == "") throw new AiError("text is required."); }
      if (k == "picture") { e.Text = Text(d, "file", 200); if (!files.Contains(e.Text) || e.Text.EndsWith(".bin")) throw new AiError("file must be one of the pictures in list_styles → backgrounds."); }
      e.Font = Text(d, "font", 80); if (e.Font != "" && !fonts.Contains(e.Font)) throw new AiError("the font \"" + e.Font + "\" is not installed. Leave it out, or call list_styles with fonts: true."); return e;
    } catch (AiError x) { throw new AiError("elements[" + i + "]: " + x.Message); }
  }
  void AiSave(string n, string old, Dictionary<string, object> a, Dictionary<string, object> r) {
    Scene s = old == "" ? new Scene { Bright = 100, Top = 40, Bottom = 40 } : Scene.Parse(old); string[] files = AiFiles(); string m = Field(old, "media");
    if (a.ContainsKey("background")) { m = Text(a, "background", 200); if (m != "" && !files.Contains(m)) throw new AiError("background must be \"\" or a file from list_styles → backgrounds."); }
    s.Bright = (int)Num(a, "brightness", s.Bright, 50, 250); s.Top = (int)Num(a, "shade_top", s.Top, 0, 100); s.Bottom = (int)Num(a, "shade_bottom", s.Bottom, 0, 100); bool h = Yes(a, "clock_12h", Field(old, "h12") == "1"), sc = Yes(a, "seconds", Field(old, "sec") == "1");
    if (a.ContainsKey("elements")) { HashSet<string> fonts = new HashSet<string>(FontFamily.Families.Select(f => f.Name)); s.E = Many(a, "elements", 40).Select((d, i) => AiElement(d, i, files, fonts)).ToList(); if (s.E.Count == 0) throw new AiError("elements can't be empty."); }
    if (n != slot) { dirty = true; SaveScene(); } // 換走之前，先把使用者現在的存好
    Directory.CreateDirectory(Slots); Put(SlotFile(n), "media=" + m + "\nh12=" + Bit(h) + "\nsec=" + Bit(sc) + "\nai=1\n" + s.ToString()); Use(n); WriteSlot(n); Reload();
    string say = old == "" ? L.T("AI 做了一個新樣式「{0}」", n) : L.T("AI 改了它做的「{0}」", n); Log.Add(say); Send("ai " + say);
    r["text"] = (old == "" ? "Created \"" : "Updated \"") + n + "\". It is on the screen now; the user's other styles are untouched.\n" + AiReview();
    using (Bitmap b = Render.Compose(clip.Frames[0], DateTime.Now, lay, AiSample(st), null)) r["image"] = Convert.ToBase64String(Render.Encode(b, 88, 90000));
  }
  Stats AiSample(Stats s) { return new Stats { CpuTemp = s.CpuTemp < 0 ? 62 : s.CpuTemp, CpuLoad = s.CpuLoad < 0 ? 17 : s.CpuLoad, GpuTemp = s.GpuTemp < 0 ? 48 : s.GpuTemp, GpuLoad = s.GpuLoad < 0 ? 9 : s.GpuLoad, Pump = s.Pump < 0 ? 2205 : s.Pump, PumpMax = pumpMax }; }
  // 用最長的數字量一次，看有沒有疊在一起或跑出去
  string AiReview() {
    List<RectangleF> b = new List<RectangleF>(); Scene s = lay; Stats w = new Stats { CpuTemp = 100, CpuLoad = 100, GpuTemp = 100, GpuLoad = 100, Pump = 2900, PumpMax = 2900 }; using (Render.Compose(clip.Frames[0], new DateTime(2000, 12, 28, 20, 8, 8), s, w, b)) { }
    StringBuilder o = new StringBuilder("Boxes, measured with the widest values (left,top - right,bottom):\n"), bad = new StringBuilder(); Func<int, string> id = i => "[" + i + "] " + (s.E[i].Kind == "text" ? "text \"" + s.E[i].Text + "\"" : s.E[i].Kind);
    for (int i = 0; i < b.Count; i++) {
      if (!s.E[i].Show || b[i].IsEmpty) continue; RectangleF q = b[i]; o.Append(id(i) + ": " + (int)q.Left + "," + (int)q.Top + " - " + (int)Math.Ceiling(q.Right) + "," + (int)Math.Ceiling(q.Bottom) + "\n"); if (s.E[i].Kind == "image") continue;
      if (q.Left < 0 || q.Top < 0 || q.Right > 320 || q.Bottom > 320) bad.Append("- " + id(i) + " runs off the 320x320 screen.\n"); if (s.E[i].Size < 14) bad.Append("- " + id(i) + " is very small; under 14 is hard to read on the real 3-inch screen.\n"); if (s.E[i].IsValue && !Reading(s.E[i].Kind)) bad.Append("- " + id(i) + " is not being read (the user turned it off), so it will not show.\n");
      for (int j = 0; j < i; j++) if (s.E[j].Show && s.E[j].Kind != "image" && !b[j].IsEmpty) { RectangleF x = RectangleF.Intersect(q, b[j]); if (x.Width > 1 && x.Height > 1) bad.Append("- " + id(i) + " overlaps " + id(j) + ".\n"); }
    }
    return o + (bad.Length == 0 ? "No overlaps, nothing off screen." : "Fix these with edit_style:\n" + bad);
  }
  // 畫一張漸層背景：底色、光暈、簡單的形狀
  void AiPaint(Dictionary<string, object> a, Dictionary<string, object> r) {
    object cv; IList cl = a.TryGetValue("colors", out cv) ? cv as IList : null; if (cl == null || cl.Count < 1 || cl.Count > 6) throw new AiError("colors must be a list of 1 to 6 colors."); Color[] c = cl.Cast<object>().Select(x => Color.FromArgb(255, Color.FromArgb(Rgb(x as string ?? "", "colors")))).ToArray(); if (c.Length == 1) c = new[] { c[0], c[0] };
    string name = Text(a, "name", 40); if (name.Trim() == "") throw new AiError("name is required."); float ang = (float)Num(a, "angle", 90, 0, 360); if (AiFiles().Length >= 500) throw new AiError("There are too many backgrounds already. Ask the user to remove some.");
    using (Bitmap b = new Bitmap(640, 640, PixelFormat.Format24bppRgb)) {
      using (Graphics g = Graphics.FromImage(b)) {
        g.SmoothingMode = SmoothingMode.AntiAlias; using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(-1, -1, 642, 642), c[0], c[c.Length - 1], ang)) { br.InterpolationColors = new ColorBlend { Colors = c, Positions = c.Select((x, i) => i == c.Length - 1 ? 1f : i / (float)(c.Length - 1)).ToArray() }; g.FillRectangle(br, 0, 0, 640, 640); }
        g.ScaleTransform(2, 2);
        foreach (Dictionary<string, object> d in Many(a, "glows", 12)) {
          float x = (float)Num(d, "x", 160, -200, 520), y = (float)Num(d, "y", 160, -200, 520), q = (float)Num(d, "radius", 120, 4, 500); int p = (int)(Num(d, "opacity", 0.6, 0, 1) * 255); Color k = Color.FromArgb(Rgb(Text(d, "color", 9), "glows color"));
          using (GraphicsPath e = new GraphicsPath()) { e.AddEllipse(x - q, y - q, q * 2, q * 2); using (PathGradientBrush br = new PathGradientBrush(e)) { float[] at = { 0, 0.15f, 0.3f, 0.45f, 0.6f, 0.75f, 0.9f, 1 }; br.InterpolationColors = new ColorBlend { Positions = at, Colors = at.Select(t => Color.FromArgb((int)(p * t * t * (3 - 2 * t)), k)).ToArray() }; g.FillPath(br, e); } }
        }
        foreach (Dictionary<string, object> d in Many(a, "shapes", 60)) {
          string t = Text(d, "type", 10); float x = (float)Num(d, "x", 0, -200, 520), y = (float)Num(d, "y", 0, -200, 520), w = (float)Num(d, "width", 100, 0, 640), h = (float)Num(d, "height", 100, 0, 640), q = (float)Num(d, "radius", 0, 0, 500), z = (float)Num(d, "line", 0, 0, 100); Color k = Color.FromArgb((int)(Num(d, "opacity", 1, 0, 1) * 255), Color.FromArgb(Rgb(Text(d, "color", 9), "shapes color")));
          using (GraphicsPath e = new GraphicsPath()) {
            if (t == "circle") e.AddEllipse(x - q, y - q, q * 2, q * 2); else if (t == "line") { e.AddLine(x, y, (float)Num(d, "x2", x, -200, 520), (float)Num(d, "y2", y, -200, 520)); if (z <= 0) z = 2; }
            else if (t == "rect") { q = Math.Min(q, Math.Min(w, h) / 2); if (q < 0.5f) e.AddRectangle(new RectangleF(x, y, w, h)); else { e.AddArc(x, y, q * 2, q * 2, 180, 90); e.AddArc(x + w - q * 2, y, q * 2, q * 2, 270, 90); e.AddArc(x + w - q * 2, y + h - q * 2, q * 2, q * 2, 0, 90); e.AddArc(x, y + h - q * 2, q * 2, q * 2, 90, 90); e.CloseFigure(); } }
            else throw new AiError("shapes type must be circle, rect or line.");
            if (z > 0) using (Pen n = new Pen(k, z)) g.DrawPath(n, e); else using (SolidBrush n = new SolidBrush(k)) g.FillPath(n, e);
          }
        }
      }
      string f = Free(name + ".jpg"); File.WriteAllBytes(Path.Combine(assets, f), Render.Encode(b, 93, 1000000)); Render.PicsChanged(); State();
      r["text"] = "Saved as \"" + f + "\". Use that as background in create_style or edit_style."; r["image"] = Convert.ToBase64String(Render.Encode(b, 80, 90000));
    }
  }

  // ---- 接到 AI 軟體 ----
  public string Exe = ""; public Action<string> Copy = t => { };
  public static string AiConfig(string exe) { return "{\n  \"mcpServers\": {\n    \"cooler-lcd\": {\n      \"command\": " + Mcp.Json.Serialize(exe) + ",\n      \"args\": [\"/mcp\"]\n    }\n  }\n}"; }
  // Claude 桌面版的擴充功能檔：一個 zip，裡面寫著要執行哪個程式
  public static byte[] AiBundle(string exe, string version) {
    Dictionary<string, object> m = new Dictionary<string, object> { { "manifest_version", "0.3" }, { "name", "cooler-lcd" }, { "display_name", "Cooler LCD" }, { "version", version }, { "description", L.T("用說的設計水冷螢幕的畫面。") }, { "author", new Dictionary<string, object> { { "name", "wubenson0419" } } }, { "homepage", "https://github.com/" + Online.Repo }, { "license", "MIT" },
      { "server", new Dictionary<string, object> { { "type", "binary" }, { "entry_point", "server/README.txt" }, { "mcp_config", new Dictionary<string, object> { { "command", exe }, { "args", new[] { "/mcp" } }, { "env", new Dictionary<string, object>() } } } } }, { "compatibility", new Dictionary<string, object> { { "platforms", new[] { "win32" } } } }, { "tools", Mcp.Tools().Select(t => new Dictionary<string, object> { { "name", t["name"] }, { "description", ((string)t["description"]).Split('\n')[0] } }).ToArray() } };
    using (MemoryStream o = new MemoryStream()) {
      using (ZipArchive z = new ZipArchive(o, ZipArchiveMode.Create, true)) foreach (KeyValuePair<string, string> f in new Dictionary<string, string> { { "manifest.json", Mcp.Json.Serialize(m) }, { "server/README.txt", "This extension runs the installed Cooler LCD app: CoolerLCD.exe /mcp\n" } }) using (StreamWriter w = new StreamWriter(z.CreateEntry(f.Key).Open(), new UTF8Encoding(false))) w.Write(f.Value);
      return o.ToArray();
    }
  }
  void AiConnect(string how) {
    try {
      if (how == "copy") { Copy(AiConfig(Exe)); Send("ai " + L.T("設定複製好了，貼到 AI 軟體的 MCP 設定檔裡")); return; }
      string f = Path.Combine(home, "cooler-lcd.mcpb"); File.WriteAllBytes(f, AiBundle(Exe, Version)); using (Process.Start(new ProcessStartInfo(f) { UseShellExecute = true })) { }
    } catch (System.ComponentModel.Win32Exception) { Say(L.T("這台電腦打不開 Claude 的擴充功能檔。先裝 Claude 桌面版，或改按「複製設定」。")); } catch (Exception ex) { Say(L.T("沒有成功：") + ex.Message); }
  }
}

// AI 軟體叫起來的那一頭：從標準輸入讀 JSON-RPC，一行一個，結果寫到標準輸出
public static class Mcp {
  public static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 64 * 1024 * 1024 };
  static readonly string[] Known = { "2024-11-05", "2025-03-26", "2025-06-18", "2025-11-25" };
  public static string Line(Stream s, int max) { // 讀一行；太長或斷線就回 null
    using (MemoryStream m = new MemoryStream()) { byte[] one = new byte[1]; while (true) { if (s.Read(one, 0, 1) <= 0) return null; if (one[0] == 10) break; if (m.Length >= max) return null; m.WriteByte(one[0]); } return Encoding.UTF8.GetString(m.ToArray()).TrimEnd('\r'); }
  }
  public static void Run(Stream input, Stream output, string home, string version) {
    using (StreamReader r = new StreamReader(input, new UTF8Encoding(false))) {
      string l; while ((l = r.ReadLine()) != null) { if (l.Trim() == "") continue; string o = Answer(l, home, version); if (o == null) continue; byte[] b = Encoding.UTF8.GetBytes(o + "\n"); output.Write(b, 0, b.Length); output.Flush(); }
    }
  }
  static string Reply(object id, string key, object v) { return Json.Serialize(new Dictionary<string, object> { { "jsonrpc", "2.0" }, { "id", id }, { key, v } }); }
  static string Fail(object id, int code, string t) { return Reply(id, "error", new Dictionary<string, object> { { "code", code }, { "message", t } }); }
  public static string Answer(string line, string home, string version) {
    Dictionary<string, object> q; try { q = Json.DeserializeObject(line) as Dictionary<string, object>; } catch (ArgumentException) { return Fail(null, -32700, "Parse error"); } catch (InvalidOperationException) { return Fail(null, -32700, "Parse error"); }
    object id = null, p; if (q == null) return Fail(null, -32600, "Invalid request"); if (!q.TryGetValue("id", out id)) return null; // 沒有 id 的是通知，不用回
    string m = q.ContainsKey("method") ? q["method"] as string : null; if (m == null) return null; Dictionary<string, object> a = q.TryGetValue("params", out p) ? p as Dictionary<string, object> : null; if (a == null) a = new Dictionary<string, object>();
    if (m == "initialize") { string v = a.ContainsKey("protocolVersion") ? a["protocolVersion"] as string : null; return Reply(id, "result", new Dictionary<string, object> { { "protocolVersion", Known.Contains(v) ? v : Known[Known.Length - 1] }, { "capabilities", new Dictionary<string, object> { { "tools", new Dictionary<string, object>() } } }, { "serverInfo", new Dictionary<string, object> { { "name", "cooler-lcd" }, { "title", "Cooler LCD" }, { "version", version } } }, { "instructions", Guide } }); }
    if (m == "ping") return Reply(id, "result", new Dictionary<string, object>());
    if (m == "tools/list") return Reply(id, "result", new Dictionary<string, object> { { "tools", Tools() } });
    if (m != "tools/call") return Fail(id, -32601, "Method not found");
    string tool = a.ContainsKey("name") ? a["name"] as string : null; if (!Tools().Any(t => (string)t["name"] == tool)) return Fail(id, -32602, "Unknown tool");
    Dictionary<string, object> r = Ask(home, Json.Serialize(new Dictionary<string, object> { { "tool", tool }, { "args", a.ContainsKey("arguments") ? a["arguments"] : null } })); bool bad = r.ContainsKey("error"); List<object> c = new List<object>();
    if (r.ContainsKey("image")) c.Add(new Dictionary<string, object> { { "type", "image" }, { "data", r["image"] }, { "mimeType", "image/jpeg" } }); c.Add(new Dictionary<string, object> { { "type", "text" }, { "text", bad ? r["error"] : r["text"] } });
    return Reply(id, "result", new Dictionary<string, object> { { "content", c }, { "isError", bad } });
  }
  static Dictionary<string, object> Ask(string home, string json) {
    const string Off = "Cooler LCD is not reachable. Ask the user to open Cooler LCD, go to Settings (設定), and turn on \"Let AI design for you\" (讓 AI 幫你設計). Then try again.";
    try {
      string[] f = File.ReadAllLines(Path.Combine(home, "ai.txt"));
      using (TcpClient t = new TcpClient()) { t.Connect(IPAddress.Loopback, int.Parse(f[0])); t.ReceiveTimeout = 60000; NetworkStream s = t.GetStream(); byte[] b = Encoding.UTF8.GetBytes(f[1] + "\n" + json + "\n"); s.Write(b, 0, b.Length); string l = Line(s, 32 * 1024 * 1024); if (l != null) return Json.Deserialize<Dictionary<string, object>>(l); }
      return new Dictionary<string, object> { { "error", "Cooler LCD closed the connection. It may have been restarted; use list_styles to see what is there now, then try again." } };
    } catch (IOException) { } catch (UnauthorizedAccessException) { } catch (SocketException) { } catch (FormatException) { } catch (IndexOutOfRangeException) { }
    return new Dictionary<string, object> { { "error", Off } };
  }

  const string Guide = "Cooler LCD draws the small square screen on an ASUS TUF Gaming LC III ARGB LCD water cooler. You design \"styles\" for it. Start with list_styles. For anything the user asks for, make a NEW style with create_style, then look at the picture you get back and refine that same style with edit_style until it is clean. You can never change a style the user made. "
    + "Design advice: the screen is about 3 inches and seen from a metre away, so use few elements, large type and strong contrast; one thing should clearly be biggest. Line things up on shared x and y values. Keep about 16 px of margin. Use brightness and shades to keep text readable over a background. Write any text on the screen in the user's language.";
  static Dictionary<string, object> P(string type, string text) { return new Dictionary<string, object> { { "type", type }, { "description", text } }; }
  static Dictionary<string, object> Obj(Dictionary<string, object> props, params string[] need) { return new Dictionary<string, object> { { "type", "object" }, { "properties", props }, { "required", need }, { "additionalProperties", false } }; }
  static Dictionary<string, object> Arr(object item, string text) { return new Dictionary<string, object> { { "type", "array" }, { "items", item }, { "description", text } }; }
  static Dictionary<string, object> Pick(string text, params string[] o) { Dictionary<string, object> d = P("string", text); d["enum"] = o; return d; }
  static Dictionary<string, object> Tool(string name, string title, bool read, string text, Dictionary<string, object> input) { return new Dictionary<string, object> { { "name", name }, { "title", title }, { "description", text }, { "inputSchema", input }, { "annotations", new Dictionary<string, object> { { "title", title }, { "readOnlyHint", read }, { "destructiveHint", name == "edit_style" }, { "openWorldHint", false } } } }; }
  static Dictionary<string, object> Style(string name, bool all) {
    Dictionary<string, object> e = Obj(new Dictionary<string, object> {
      { "type", Pick("clock is HH:MM; date is MM/DD plus weekday; pump_pct is pump speed in percent.", "clock", "date", "text", "picture", "cpu_temp", "cpu_load", "gpu_temp", "gpu_load", "pump_rpm", "pump_pct") },
      { "x", P("number", "0-320. clock: the colon. date and text: the left edge, center or right edge, by align. Readings (cpu_temp and so on): the RIGHT edge of the number; the unit is drawn after it, about 0.8 x size wide (2 x size for RPM). picture: center.") }, { "y", P("number", "0-320, vertical middle of the element.") },
      { "size", P("number", "8-320. Type size; digits are about 0.7 x size tall and 0.55 x size wide, so a clock is about 2.4 x size wide. For picture: its width in pixels.") }, { "color", P("string", "#RRGGBB, default #FFFFFF.") }, { "align", Pick("For clock, date and text. Default center.", "left", "center", "right") },
      { "text", P("string", "For text only, up to 60 characters.") }, { "file", P("string", "For picture only: a picture file from list_styles.") }, { "font", P("string", "Installed font name. Leave out for the default (Bahnschrift, a clean condensed face).") }, { "warn_color", P("boolean", "Readings turn yellow or red when hot. Default true.") }, { "visible", P("boolean", "Default true.") } }, "type", "x", "y", "size");
    return Obj(new Dictionary<string, object> { { "name", P("string", name) }, { "background", P("string", "A file from list_styles → backgrounds or from make_background. \"\" is the built-in aurora animation.") }, { "brightness", P("number", "Background brightness in percent, 50-250. Default 100.") }, { "shade_top", P("number", "Dark fade at the top, 0-100. Default 40.") }, { "shade_bottom", P("number", "Dark fade at the bottom, 0-100. Default 40.") }, { "clock_12h", P("boolean", "12-hour clock. Default false.") }, { "seconds", P("boolean", "Show seconds; the clock is drawn at 66% size to fit. Default false.") }, { "elements", Arr(e, "Drawn in order, later ones on top. This is the complete list.") } }, all ? new[] { "name", "elements" } : new[] { "name" });
  }
  static Dictionary<string, object>[] tools;
  public static Dictionary<string, object>[] Tools() {
    if (tools != null) return tools; Dictionary<string, object> name = new Dictionary<string, object> { { "name", P("string", "Style name from list_styles.") } };
    return tools = new[] {
      Tool("list_styles", "List styles", true, "List all styles, which one is showing, the backgrounds you can use and the live readings.", Obj(new Dictionary<string, object> { { "fonts", P("boolean", "Also list the installed fonts. Long; only when a special font is wanted.") } })),
      Tool("read_style", "Read a style", true, "Read one style in full, with a picture of it. Use it to see what the user has before designing something similar.", Obj(name, "name")),
      Tool("create_style", "Create a style", false, "Make a new style and show it on the cooler. Returns a picture and a list of overlaps to fix.\nThe style the user had before is kept and they can switch back to it.", Style("Short name for the new style, in the user's language.", true)),
      Tool("edit_style", "Edit a style you made", false, "Change a style that you made (you_can_edit is true). Anything you leave out stays the same; elements replaces the whole list.\nReturns a new picture. The user's own styles can't be edited.", Style("Name of the style to change.", false)),
      Tool("show_style", "Show a style", false, "Switch the cooler to an existing style without changing it.", Obj(name, "name")),
      Tool("make_background", "Paint a background", false, "Paint a simple 320x320 background: a gradient, soft glows and basic shapes. Returns its file name for use as background.", Obj(new Dictionary<string, object> { { "name", P("string", "Short name, in the user's language.") }, { "colors", Arr(P("string", "#RRGGBB"), "1 to 6 gradient colors.") }, { "angle", P("number", "0 is left to right, 90 is top to bottom. Default 90.") },
        { "glows", Arr(Obj(new Dictionary<string, object> { { "x", P("number", "Center, 0-320.") }, { "y", P("number", "Center, 0-320.") }, { "radius", P("number", "4-500.") }, { "color", P("string", "#RRGGBB") }, { "opacity", P("number", "0-1, default 0.6.") } }, "x", "y", "radius", "color"), "Soft round lights, up to 12.") },
        { "shapes", Arr(Obj(new Dictionary<string, object> { { "type", Pick("circle uses x, y as center and radius; rect uses x, y as top left with width, height and corner radius; line goes from x, y to x2, y2.", "circle", "rect", "line") }, { "x", P("number", "") }, { "y", P("number", "") }, { "x2", P("number", "") }, { "y2", P("number", "") }, { "width", P("number", "") }, { "height", P("number", "") }, { "radius", P("number", "") }, { "line", P("number", "Outline width; 0 fills the shape.") }, { "color", P("string", "#RRGGBB") }, { "opacity", P("number", "0-1, default 1.") } }, "type", "x", "y", "color"), "Up to 60, drawn on top in order.") } }, "name", "colors")) };
  }
}
