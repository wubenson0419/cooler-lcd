using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Linq;
using System.Text;

// 主引擎：送畫面、讀溫度、存設定。介面只用文字指令跟它講話（Handle 收、Send 送）
public partial class Engine {
  readonly string home, assets, cfg, scene; public Action<string> Send = t => { }; public Func<bool> GetAuto = () => false; public Action<bool> SetAuto = v => { }; public Action RunUpdate = () => { }; public Func<string> NewVersion = () => ""; public string Version = "0";
  volatile bool run = true, paused, hub, watch; volatile int rot, fps = 10, pumpMax = 2900, bytes, light = 100, kb = 10, quality = 88, warm = 75, hot = 85, every = 1500, h12, sec, data = 1, real; volatile bool reopen;
  [System.Runtime.InteropServices.DllImport("winmm.dll")] static extern int timeBeginPeriod(int ms);
  [System.Runtime.InteropServices.DllImport("winmm.dll")] static extern int timeEndPeriod(int ms);
  public volatile bool Quits; volatile string media = "", why = ""; volatile int how = 1; // how：0 正常 1 還在找 2 出錯
  volatile Scene lay = Scene.Default(); volatile Clip clip; volatile Stats st = new Stats(); volatile bool dirty; DateTime dirtyAt; readonly AutoResetEvent redraw = new AutoResetEvent(false); readonly object saving = new object();
  FileStream up; BinaryWriter pack; string upKind, upName; int frames; List<Thread> threads = new List<Thread>(); string update = "";

  volatile string slot = ""; volatile string shown = ""; int gen; // slot：現在是哪一個存檔；shown：背景實際載到哪一個
  string Slots { get { return Path.Combine(home, "saves"); } }
  public Engine(string home) { this.home = home; assets = Path.Combine(home, "assets"); cfg = Path.Combine(home, "settings.txt"); scene = Path.Combine(home, "layout.txt"); Directory.CreateDirectory(assets); Render.Assets = assets; Sensors.Folder = home; Log.File_ = Path.Combine(home, "log.txt"); }
  public string Home { get { return home; } }
  static void Put(string f, string text) { string t = f + ".new"; File.WriteAllText(t, text, new UTF8Encoding(false)); if (File.Exists(f)) File.Replace(t, f, null); else File.Move(t, f); } // 先寫旁邊再換過去，寫到一半當機也不會壞

  public void Start() {
    try { if (File.Exists(cfg)) foreach (string l in File.ReadAllLines(cfg)) { int i = l.IndexOf('='), n; if (i < 0) continue; string k = l.Substring(0, i), v = l.Substring(i + 1); bool num = int.TryParse(v, out n);
      if (k == "slot") { if (Safe(v)) slot = v; } else if (k == "quit") Quits = v == "1"; else if (k == "media") { if (ValidMedia(v)) media = v; } else if (k == "lang") L.Use(v); else if (k == "samples") sampled = v == "1"; else if (num) Set(k, n);} } catch (Exception ex) { Log.Add(L.T("設定讀不了：") + ex.Message); }
    try { if (File.Exists(scene)) { Scene s = Scene.Parse(File.ReadAllText(scene)); if (s.E.Count > 0) lay = s; } } catch (Exception ex) { Log.Add(L.T("版面讀不了，改用預設：") + ex.Message); }
    Log.Add(L.T("==== 啟動 {0}（每秒 {1} 張）====", Version, fps));
    try { clip = LoadClip(media); } catch (Exception ex) { Log.Add(L.T("背景讀不了，改用預設：") + ex.Message); media = ""; clip = LoadClip(""); }
    shown = media; if (Names().Length == 0 && !File.Exists(scene)) { Samples(); Use(Names().Contains(L.T("極光")) ? L.T("極光") : ""); } FirstSlot(); if (!sampled) Samples();
    worker = new Thread(Work); worker.IsBackground = true; worker.Start(); AiSwitch();
    Busy(); foreach (ThreadStart t in new ThreadStart[] { SensorLoop, Loop, Preview, Watchdog }) { Thread h = new Thread(t); h.IsBackground = true; h.Start(); threads.Add(h); }
  }
  // 可以調的數值：超出範圍的一律拉回範圍內
  static int In(int v, int lo, int hi) { return Math.Max(lo, Math.Min(hi, v)); }
  bool Set(string k, int n) {
    if (k == "fps") fps = In(n, 1, 60); else if (k == "rot") rot = (n / 90 * 90 % 360 + 360) % 360; else if (k == "pumpmax") pumpMax = In(n, 500, 10000);
    else if (k == "light") { n = In(n, 10, 100); if (n != light) reopen = true; light = n; } else if (k == "kb") kb = In(n, 5, 39); else if (k == "quality") quality = In(n, 30, 95);
    else if (k == "warm") warm = In(n, 30, 110); else if (k == "hot") hot = In(n, 30, 110); else if (k == "every") every = In(n, 500, 10000); else if (k == "data") data = In(n, 0, 1); else if (k == "net") net = In(n, 0, 1); else if (k == "r_ct") rCt = n != 0; else if (k == "r_cl") rCl = n != 0; else if (k == "r_gt") rGt = n != 0; else if (k == "r_gl") rGl = n != 0; else if (k == "r_pump") rPump = n != 0; else if (k == "hubkill") { hubkill = In(n, 0, 1); kills = 0; hubfail = false; }
    else if (k == "ai") ai = In(n, 0, 1); else if (k == "h12") h12 = n == 1 ? 1 : 0; else if (k == "sec") sec = n == 1 ? 1 : 0; else return false;
    Lcd.Light = light; Render.MaxBytes = kb * 1020; Render.Quality = quality; Render.Warm = warm; Render.Hot = hot; Render.Hour12 = h12 == 1; Render.Seconds = sec == 1; return true;
  }
  string Values() { return "fps=" + fps + "\nrot=" + rot + "\npumpmax=" + pumpMax + "\nlight=" + light + "\nkb=" + kb + "\nquality=" + quality + "\nwarm=" + warm + "\nhot=" + hot + "\nevery=" + every + "\nh12=" + h12 + "\nsec=" + sec + "\ndata=" + data + "\nnet=" + net + "\nhubkill=" + hubkill + "\nai=" + ai + "\nr_ct=" + Bit(rCt) + "\nr_cl=" + Bit(rCl) + "\nr_gt=" + Bit(rGt) + "\nr_gl=" + Bit(rGl) + "\nr_pump=" + Bit(rPump) + "\n"; }
  static int Bit(bool b) { return b ? 1 : 0; }
  // 每一項資料各自要不要讀；data 是總開關
  volatile bool rCt = true, rCl = true, rGt = true, rGl = true, rPump = true;
  bool Reading(string kind) { return data == 1 && (kind == "cpu_temp" ? rCt : kind == "cpu_load" ? rCl : kind == "gpu_temp" ? rGt : kind == "gpu_load" ? rGl : rPump); }
  volatile int net = 1; public bool Net { get { return net == 1; } } // 自動到 GitHub 看有沒有新版
  public void Stop() { if (!run) return; AiClose(); todo.CompleteAdding(); worker.Join(3000); run = false; redraw.Set(); threads[1].Join(3000); SaveScene(); Log.Add(L.T("==== 結束 ====")); }
  void SaveCfg() { lock (saving) try { Put(cfg, Values() + "slot=" + slot + "\nquit=" + (Quits ? 1 : 0) + "\nmedia=" + media + "\nlang=" + L.Lang + "\nsamples=" + (sampled ? 1 : 0) + "\n"); } catch (Exception ex) { Say(L.T("設定存不起來：") + ex.Message); } }
  void SaveScene() { if (!dirty) return; dirty = false; lock (saving) try { Put(scene, lay.ToString()); WriteSlot(slot); } catch (Exception ex) { Say(L.T("版面存不起來：") + ex.Message); } }
  void Say(string t) { Log.Add(t); Send("say " + t); }

  // ---- 存檔：一個存檔 = 版面 + 背景 + 時間格式。改東西會自動存進現在這一個 ----
  string SlotFile(string n) { return Path.Combine(Slots, n + ".txt"); }
  void WriteSlot(string n) {
    if (n == "") return; Directory.CreateDirectory(Slots); Put(SlotFile(n), "media=" + media + "\nh12=" + h12 + "\nsec=" + sec + (aiMade ? "\nai=1" : "") + "\n" + lay.ToString());
    Clip c = clip; if (shown == media && c != null) using (Bitmap b = Render.Compose(c.Frames[0], DateTime.Now, lay, st, null)) File.WriteAllBytes(Path.Combine(Slots, n + ".jpg"), Render.Encode(b, 85, 60000)); // 縮圖
    SendSlots();
  }
  string[] Names() { try { return Directory.Exists(Slots) ? Directory.GetFiles(Slots, "*.txt").OrderBy(f => File.GetCreationTimeUtc(f)).ThenBy(f => f).Select(Path.GetFileNameWithoutExtension).ToArray() : new string[0]; } catch (IOException) { return new string[0]; } }
  void SendSlots() {
    Send("slots {\"now\":" + J(slot) + ",\"list\":[" + string.Join(",", Names().Select(n => { string j = Path.Combine(Slots, n + ".jpg"), d = ""; try { if (File.Exists(j)) d = Convert.ToBase64String(File.ReadAllBytes(j)); } catch (IOException) { } return "{\"n\":" + J(n) + ",\"pic\":" + J(d) + "}"; })) + "]}");
  }
  string NewName(string want) {
    string n = want.Trim(); foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_'); n = n.TrimEnd('.', ' '); if (n.Length > 30) n = n.Substring(0, 30);
    if (n == "") n = L.T("樣式"); string r = n; for (int i = 2; File.Exists(SlotFile(r)); i++) r = n + " " + i; return r;
  }
  string Numbered() { for (int i = 1; ; i++) { string n = L.T("樣式 {0}", i); if (!File.Exists(SlotFile(n))) return n; } }
  // 範例存檔：只放一次，使用者刪掉就不會再出現，也不會動到現在用的那個
  bool sampled;
  void Samples() {
    sampled = true;
    try {
      Sample(L.T("極光"), "", Scene.Default());
      Sample(L.T("日落"), "sunset", Scene.Parse("bg|100|30|0\nclock|160|66|104|FFFFFF|1|1|0||\ndate|160|128|26|FFFFFF|1|1|0||"));
      Sample(L.T("星空"), "stars", Scene.Parse(string.Format("bg|110|0|0\ntext|160|52|24|8FD3FF|1|1|0||{0}\ncpu_temp|160|108|84|FFFFFF|1|1|0||\ntext|90|192|20|FFC83C|1|1|0||{1}\ngpu_temp|90|228|40|FFFFFF|1|1|0||\ntext|230|192|20|FFC83C|1|1|0||{2}\npump_pct|230|228|40|FFFFFF|1|1|0||\nclock|160|286|26|FFFFFF|1|1|0||", Uri.EscapeDataString(L.T("處理器")), Uri.EscapeDataString(L.T("顯卡")), Uri.EscapeDataString(L.T("水泵")))));
    } catch (Exception ex) { Log.Add(L.T("範例放不進來：") + ex.Message); }
    SaveCfg();
  }
  void Sample(string name, string pic, Scene s) {
    string n = NewName(name), m = "";
    if (pic != "") using (Stream i = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("sample-" + pic)) { if (i == null) return; m = Free(name + ".jpg"); using (FileStream o = File.Create(Path.Combine(assets, m))) i.CopyTo(o); }
    Stats d = new Stats(); d.CpuTemp = 62; d.CpuLoad = 17; d.GpuTemp = 48; d.GpuLoad = 9; d.Pump = 2205; d.PumpMax = pumpMax; // 縮圖用的假數字
    Directory.CreateDirectory(Slots); Put(SlotFile(n), "media=" + m + "\nh12=0\nsec=0\n" + s.ToString());
    using (Bitmap b = Render.Compose(LoadClip(m).Frames[0], DateTime.Now, s, d, null)) File.WriteAllBytes(Path.Combine(Slots, n + ".jpg"), Render.Encode(b, 85, 60000));
  }
  void FirstSlot() {
    try { if (slot != "" && File.Exists(SlotFile(slot))) return; string[] all = Names(); if (all.Length > 0) { Use(all[0]); return; } slot = Numbered(); WriteSlot(slot); SaveCfg(); }
    catch (Exception ex) { Log.Add(L.T("存檔讀不了：") + ex.Message); }
  }
  void Use(string n) {
    if (!Safe(n) || !File.Exists(SlotFile(n))) return;
    string text = File.ReadAllText(SlotFile(n)); bool made = Field(text, "ai") == "1"; Scene s = Scene.Parse(text); if (s.E.Count == 0) s = Scene.Default(); string m = "";
    foreach (string raw in text.Split('\n')) { string l = raw.Trim(); int v; if (l.StartsWith("media=")) m = l.Substring(6); else if (l.StartsWith("h12=") && int.TryParse(l.Substring(4), out v)) Set("h12", v); else if (l.StartsWith("sec=") && int.TryParse(l.Substring(4), out v)) Set("sec", v); }
    if (!ValidMedia(m)) m = "";
    if (m != "" && !IsScreen(m)) Back(m); foreach (El e in s.E) if (e.Kind == "image" && Safe(e.Text)) Back(e.Text);
    Clip c; try { c = LoadClip(m); } catch (Exception ex) { Say(L.T("這個存檔的背景用不了，先用預設：") + ex.Message); m = ""; c = LoadClip(""); }
    lock (saving) { gen++; slot = n; aiMade = made; lay = s; media = m; shown = m; clip = c; }
    lock (saving) Put(scene, lay.ToString()); SaveCfg(); redraw.Set();
  }
  void Reload() { Send("load " + Hello()); SendSlots(); State(); }
  void Slot(string cmd, string arg) { lock (saving) SlotDo(cmd, arg); } // 自動儲存也用這把鎖：不然改名或刪除的當下，舊檔可能又被寫回來
  void SlotDo(string cmd, string arg) {
    try {
      dirty = true; SaveScene(); // 換走之前，先把現在的存好
      if (cmd == "use") Use(arg);
      else if (cmd == "copy") { aiMade = false; slot = NewName(Numbered()); WriteSlot(slot); SaveCfg(); }
      else if (cmd == "new") { string n = Numbered(); Directory.CreateDirectory(Slots); Put(SlotFile(n), "media=\nh12=0\nsec=0\n" + Scene.Default().ToString()); Use(n); WriteSlot(n); }
      else if (cmd == "name") { string n = arg.Trim(); if (n != "" && n != slot) { if (!n.Equals(slot, StringComparison.OrdinalIgnoreCase)) n = NewName(n); else if (!Safe(n)) return; foreach (string x in new[] { ".txt", ".jpg" }) if (File.Exists(Path.Combine(Slots, slot + x))) File.Move(Path.Combine(Slots, slot + x), Path.Combine(Slots, n + x)); slot = n; SaveCfg(); } }
      else if (cmd == "drop") { // 不真的刪，移到「待刪除」
        if (Names().Length < 2 || !File.Exists(SlotFile(arg))) return; string bin = Path.Combine(Slots, "trash"); Directory.CreateDirectory(bin); string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff ");
        foreach (string x in new[] { ".txt", ".jpg" }) if (File.Exists(Path.Combine(Slots, arg + x))) File.Move(Path.Combine(Slots, arg + x), Path.Combine(bin, stamp + arg + x));
        if (arg == slot) Use(Names()[0]); Send("dropped " + arg);
      }
      else if (cmd == "back") { string bin = Path.Combine(Slots, "trash"); if (!Directory.Exists(bin)) return; string f = Directory.GetFiles(bin, "* " + arg + ".txt").Where(x => Path.GetFileNameWithoutExtension(x).Substring(20) == arg).OrderBy(x => x).LastOrDefault(); if (f == null) return; string n = NewName(arg); File.Move(f, SlotFile(n)); string j = Path.ChangeExtension(f, ".jpg"); if (File.Exists(j) && !File.Exists(Path.Combine(Slots, n + ".jpg"))) File.Move(j, Path.Combine(Slots, n + ".jpg")); }
      Reload();
    } catch (Exception ex) { Say(L.T("存檔沒有成功：") + ex.Message); Reload(); }
  }

  // ---- 背景和素材 ----
  static bool Safe(string n) { return n == Path.GetFileName(n) && n.IndexOfAny(Path.GetInvalidFileNameChars()) < 0; }
  static bool IsScreen(string n) { return System.Text.RegularExpressions.Regex.IsMatch(n, "^screen:[A-Za-z0-9]+$"); }
  static bool ValidMedia(string n) { return IsScreen(n) || Safe(n); }
  static readonly Lazy<Clip> demo = new Lazy<Clip>(() => Render.LoadPack(Demo.Open())); // 要算一兩秒，只算一次
  Clip LoadClip(string n) { if (n == "") return demo.Value; if (IsScreen(n)) { Clip s = new Clip(); s.Screen = n.Substring(7); s.Frames.Add(Grab.Shot(s.Screen)); s.Delays.Add(33); return s; } string f = Path.Combine(assets, n); return n.EndsWith(".bin") ? Render.LoadPack(f) : Render.LoadImage(f); }
  void Media(string n) {
    if (!ValidMedia(n)) return;
    int at = gen; Thread t = new Thread(() => { Send(L.T("job 正在換背景")); try { Clip c = LoadClip(n); lock (saving) { if (at != gen) return; clip = c; media = n; shown = n; } SaveCfg(); dirtyAt = DateTime.UtcNow; dirty = true; redraw.Set(); } catch (Exception ex) { Say(L.T("這個背景用不了：") + ex.Message); } Send("job "); State(); }); t.IsBackground = true; t.Start();
  }
  string Free(string n) { foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_'); n = n.Replace("|", "_").Trim(); string b = Path.GetFileNameWithoutExtension(n), e = Path.GetExtension(n); if (b.Length > 60) b = b.Substring(0, 60); if (b == "") b = L.T("素材"); string r = b + e; for (int i = 2; File.Exists(Path.Combine(assets, r)); i++) r = b + " " + i + e; return r; }
  void EndUp() { if (pack != null) pack.Dispose(); pack = null; if (up != null) up.Dispose(); up = null; }
  int VideoFps { get { return In(fps, 20, 30); } } // 影片取幾張：跟著流暢度，介於 20 到 30
  void Upload(string cmd, string arg) {
    string tmp = Path.Combine(home, "upload.tmp");
    try {
      if (cmd == "up") { EndUp(); int i = arg.IndexOf(' '); upKind = arg.Substring(0, i); upName = arg.Substring(i + 1); up = new FileStream(tmp, FileMode.Create); frames = 0; if (upKind == "vid") { pack = new BinaryWriter(up); pack.Write(0); pack.Write(VideoFps); } }
      else if (cmd == "stop") EndUp();
      else if (up == null) return;
      else if (cmd == "part") { byte[] b = Convert.FromBase64String(arg); if (pack != null) { pack.Write(b.Length); pack.Write(b); frames++; } else up.Write(b, 0, b.Length); if (up.Length > 400L << 20) throw new Exception(L.T("檔案太大，最多 400 MB")); }
      else if (cmd == "done") {
        if (pack != null) { if (frames == 0) throw new Exception(L.T("影片裡沒有畫面")); pack.Flush(); up.Position = 0; pack.Write(frames); pack.Flush(); }
        EndUp(); string n = Free(upKind == "vid" ? Path.GetFileNameWithoutExtension(upName) + ".bin" : upName);
        if (upKind != "vid") { if (n.EndsWith(".bin", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException(); using (Image im = Image.FromFile(tmp)) { } }
        File.Move(tmp, Path.Combine(assets, n)); Render.PicsChanged(); if (upKind == "img") Send("img " + n); else Send("bg " + n);
      }
    } catch (Exception ex) { EndUp(); Send("job "); Say(ex is OutOfMemoryException || ex is ArgumentException ? L.T("這個檔案不是能用的圖片。") : L.T("檔案放不進來：") + ex.Message); }
  }

  // 拿掉匯入的素材：不真的刪，移到「素材\待刪除」，可以復原
  void Remove(string n) {
    string f = Path.Combine(assets, n), bin = Path.Combine(assets, "trash"); if (!Safe(n) || n == "" || !File.Exists(f)) return;
    try {
      gen++; if (media == n) { lock (saving) { clip = LoadClip(""); media = ""; shown = ""; } SaveCfg(); dirtyAt = DateTime.UtcNow; dirty = true; redraw.Set(); Send("load " + Hello()); }
      Directory.CreateDirectory(bin); string to = Path.Combine(bin, n); if (File.Exists(to)) File.Move(to, Path.Combine(bin, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff ") + n));
      File.Move(f, to); Render.PicsChanged(); Send("removed " + n); State();
    } catch (Exception ex) { Say(L.T("拿不掉：") + ex.Message); }
  }
  // 別的存檔還要用的素材被拿掉了：從待刪除放回來，存檔才不會變成預設背景
  void Back(string n) {
    string from = Path.Combine(assets, "trash", n), to = Path.Combine(assets, n); if (File.Exists(to) || !File.Exists(from)) return;
    try { File.Move(from, to); Render.PicsChanged(); } catch (IOException ex) { Log.Add(L.T("復原不了：") + ex.Message); } catch (UnauthorizedAccessException ex) { Log.Add(L.T("復原不了：") + ex.Message); }
  }
  void Restore(string n) {
    string from = Path.Combine(assets, "trash", n), to = Path.Combine(assets, n); if (!Safe(n) || !File.Exists(from) || File.Exists(to)) return;
    try { File.Move(from, to); Render.PicsChanged(); State(); } catch (Exception ex) { Say(L.T("復原不了：") + ex.Message); }
  }

  // ---- 介面 ----
  volatile bool updating;
  // 視窗送來的指令照順序在背景做，換到很大的動畫時視窗才不會卡住。排太多時會等一下，避免整支影片都塞在記憶體
  readonly System.Collections.Concurrent.BlockingCollection<Action> todo = new System.Collections.Concurrent.BlockingCollection<Action>(64); Thread worker;
  public void Do(string m) { try { todo.Add(() => Handle(m)); } catch (InvalidOperationException) { } } // 已經在結束了
  void Work() { foreach (Action go in todo.GetConsumingEnumerable()) try { go(); } catch (Exception ex) { Say(L.T("程式出錯：") + ex.Message); } }
  public void Handle(string m) {
    int i = m.IndexOf(' '), n; string c = i < 0 ? m : m.Substring(0, i), a = i < 0 ? "" : m.Substring(i + 1);
    if (c == "hello") { Send("hello " + Hello()); State(); dirty = true; SaveScene(); SendSlots(); }
    else if (c == "use" || c == "copy" || c == "new" || c == "name" || c == "drop" || c == "back") Slot(c, a);
    else if (c == "layout") { try { if (a.StartsWith("in|") && Uri.UnescapeDataString(a.Substring(3, a.IndexOf('\n') - 3)) != slot) return; /* 視窗改的是上一個樣式，中間已經換走了 */ Scene s = Scene.Parse(a); lock (saving) { lay = s; aiMade = false; } dirtyAt = DateTime.UtcNow; dirty = true; redraw.Set(); } catch (Exception ex) { Say(L.T("版面內容不對：") + ex.Message); } }
    else if (c == "watch") { watch = a == "1"; redraw.Set(); }
    else if (c == "pause") { paused = a == "1"; State(); }
    else if (c == "media") { aiMade = false; Media(a); }
    else if (c == "ai") AiConnect(a);
    else if (c == "remove") Remove(a);
    else if (c == "restore") Restore(a);
    else if (c == "up" || c == "part" || c == "done" || c == "stop") Upload(c, a);
    else if (c == "set") { int j = a.IndexOf(' '); if (j > 0 && int.TryParse(a.Substring(j + 1), out n) && Set(a.Substring(0, j), n)) { if (a.StartsWith("ai ")) AiSwitch(); SaveCfg(); if (a.StartsWith("h12 ") || a.StartsWith("sec ")) { aiMade = false; dirtyAt = DateTime.UtcNow; dirty = true; } redraw.Set(); State(); } }
    else if (c == "lang") { L.Use(a); SaveCfg(); Send("lang " + L.Lang); }
    else if (c == "defaults") { foreach (string l in "fps=10 pumpmax=2900 light=100 kb=10 quality=88 warm=75 hot=85 every=1500 h12=0 sec=0 data=1 r_ct=1 r_cl=1 r_gt=1 r_gl=1 r_pump=1".Split(' ')) { string[] p = l.Split('='); Set(p[0], int.Parse(p[1])); } SaveCfg(); redraw.Set(); State(); }
    else if (c == "quit") { Quits = a == "1"; SaveCfg(); State(); }
    else if (c == "auto") { try { SetAuto(a == "1"); } catch (Exception ex) { Say(L.T("開機自動執行改不了：") + ex.Message); } State(); }
    else if (c == "log") try { using (Process.Start(new ProcessStartInfo(Log.File_) { UseShellExecute = true })) { } } catch (Exception ex) { Say(L.T("紀錄打不開：") + ex.Message); }
    else if (c == "guide") try { using (Process.Start(new ProcessStartInfo("https://github.com/" + Online.Repo + "/blob/main/GUIDE" + (L.Lang == "zh-TW" ? "" : "." + L.Lang) + ".md") { UseShellExecute = true })) { } } catch (Exception ex) { Say(L.T("教學打不開：") + ex.Message); }
    else if (c == "check") { Online.Check(); State(); }
    else if (c == "update") { if (updating) return; updating = true; Thread t = new Thread(() => { Send(L.T("job 正在下載更新")); try { RunUpdate(); } catch (Exception ex) { Say(L.T("更新沒有成功，還是原本的版本：") + ex.Message); } finally { updating = false; Send("job "); } }); t.IsBackground = true; t.Start(); }
  }
  static string J(string s) { StringBuilder b = new StringBuilder("\""); foreach (char c in s) if (c < 32 || c == '"' || c == '\\' || c == '<') b.Append("\\u" + ((int)c).ToString("x4")); else b.Append(c); return b.Append('"').ToString(); }
  string Hello() { return "{\"layout\":" + J(lay.ToString()) + ",\"preset\":" + J(Scene.Default().ToString()) + ",\"fonts\":[" + string.Join(",", FontFamily.Families.Select(f => J(f.Name))) + "],\"version\":" + J(Version) + "}"; }
  public void State() {
    Stats s = st; string[] list = new string[0]; try { list = Directory.GetFiles(assets).Select(Path.GetFileName).ToArray(); } catch (IOException) { }
    string mode = hub ? "hub" : paused ? "paused" : how == 0 ? "on" : how == 1 ? "find" : "off";
    Send("state {\"mode\":" + J(mode) + ",\"why\":" + J(why) + ",\"real\":" + real + "," + string.Join(",", Values().Trim().Split('\n').Select(l => "\"" + l.Replace("=", "\":"))) + ",\"lang\":" + J(L.Lang) + ",\"upd\":" + J(Online.State) + ",\"updat\":" + J(Online.When) + ",\"hubfail\":" + (hubfail ? 1 : 0) + ",\"size\":" + (bytes / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + ",\"quit\":" + (Quits ? 1 : 0) + ",\"auto\":" + (GetAuto() ? 1 : 0) + ",\"media\":" + J(media) + ",\"files\":[" + string.Join(",", list.Select(J)) + "],\"screens\":[" + string.Join(",", System.Windows.Forms.Screen.AllScreens.Select(x => "{\"n\":" + J("screen:" + Grab.Name(x)) + ",\"w\":" + x.Bounds.Width + ",\"h\":" + x.Bounds.Height + ",\"main\":" + (x.Primary ? 1 : 0) + "}")) + "],\"update\":" + J(update)
      + ",\"ct\":" + s.CpuTemp + ",\"cl\":" + s.CpuLoad + ",\"gt\":" + s.GpuTemp + ",\"gl\":" + s.GpuLoad + ",\"pump\":" + s.Pump + ",\"pumpmax\":" + s.PumpMax + ",\"tfrom\":" + J(Sensors.TempFrom) + ",\"pfrom\":" + J(Sensors.PumpFrom) + "}");
  }
  public string Tip { get { return hub ? L.T("先讓給 InfoHub") : paused ? L.T("暫停中") : how == 0 ? L.T("正在播放") : L.T("找不到水冷螢幕"); } }

  // ---- 背景工作 ----
  static bool HubRunning() { foreach (Process p in Process.GetProcesses()) using (p) try { if (p.ProcessName.IndexOf("InfoHub", StringComparison.OrdinalIgnoreCase) >= 0) return true; } catch (InvalidOperationException) { } return false; }
  // 原廠軟體開著：預設讓給它；使用者選了「自動關掉」才會關。關不掉（例如它是用系統管理員開的）就還是讓給它
  volatile int hubkill, kills; volatile bool hubfail; DateTime killFrom = DateTime.MinValue;
  void Busy() {
    bool h = HubRunning();
    if (h && hubkill == 1 && !paused) {
      if ((DateTime.UtcNow - killFrom).TotalMinutes > 10) { killFrom = DateTime.UtcNow; kills = 0; hubfail = false; }
      if (kills < 5) { // 一直被別的程式叫回來的話，不要沒完沒了地關
        kills++; CloseHub(); for (int i = 0; i < 15 && (h = HubRunning()); i++) Thread.Sleep(100); hubfail = h;
        if (!h) { Log.Add(L.T("InfoHub 自己開了，已經把它關掉")); reopen = true; redraw.Set(); } // 它可能改過螢幕設定，重接一次
      } else hubfail = true;
    }
    if (!h) hubfail = false;
    if (h != hub) Log.Add(h ? L.T("InfoHub 開著，先讓給它") : L.T("InfoHub 關了，接著播")); hub = h;
  }
  static void CloseHub() {
    foreach (Process p in Process.GetProcesses()) using (p) try { if (p.ProcessName.IndexOf("InfoHub", StringComparison.OrdinalIgnoreCase) < 0) continue; p.Kill(); p.WaitForExit(2000); }
      catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception ex) { Log.Add(L.T("InfoHub 關不掉：") + ex.Message); }
  }
  void Watchdog() { int k = 0; string seen = ""; while (run) { for (int i = 0; i < 10 && run; i++) { Thread.Sleep(100); if (dirty && (DateTime.UtcNow - dirtyAt).TotalMilliseconds > 400) SaveScene(); } try { if (++k % 3 == 0) Busy(); if (k % 5 == 1 || Online.State != seen) { string was = seen + update; seen = Online.State; update = NewVersion(); if (was != seen + update) State(); } if (watch) State(); } catch (Exception ex) { Log.Add(L.T("檢查時出錯：") + ex.Message); } } }
  string Wanted() { return data + "" + Bit(rCt) + Bit(rCl) + Bit(rGt) + Bit(rGl) + Bit(rPump); }
  void SensorLoop() {
    string src = "";
    while (run) {
      string want = Wanted();
      if (data == 0) st = new Stats(); // 關掉就完全不讀
      else try {
        Stats n = new Stats(); n.PumpMax = pumpMax; Gpu.Read(n, rGt, rGl); if (rCl) n.CpuLoad = Sensors.CpuLoad(); Sensors.Read(n, rCt, rPump); st = n;
        string now = L.T("來源：溫度={0} 水泵={1}", Sensors.TempFrom, Sensors.PumpFrom); if (now != src) { src = now; Log.Add(now); }
      } catch (Exception ex) { if (src != ex.Message) { src = ex.Message; Log.Add(L.T("讀溫度出錯：") + ex.Message); } }
      for (int k = 0; k < every / 100 && run && want == Wanted(); k++) Thread.Sleep(100); // 開關一改就馬上重讀
    }
  }
  // 視窗裡的預覽。跟螢幕畫的是同一段程式，所以看起來一樣
  public volatile bool Asleep; // 視窗縮到最小
  void Preview() {
    Stopwatch sw = Stopwatch.StartNew(); Clip cur = null; int i = 0; double due = 0;
    while (run) {
      if (!watch || Asleep) { redraw.WaitOne(500); continue; }
      try {
        Clip c = clip; if (c != cur) { cur = c; i = 0; due = sw.Elapsed.TotalMilliseconds; } double t = sw.Elapsed.TotalMilliseconds; if (t - due > 3000) due = t; while (due < t) { due += cur.Delays[i]; i = (i + 1) % cur.Frames.Count; }
        if (cur.Screen != null) { i = 0; cur.Frames[0] = Grab.Shot(cur.Screen); }
        Scene s = Render.Bare(Render.Hide(lay, Reading), cur); List<RectangleF> box = new List<RectangleF>(); byte[] j; using (Bitmap b = Render.Compose(cur.Frames[i], DateTime.Now, s, st, box)) j = Render.Encode(b, 88, int.MaxValue);
        Send("frame " + string.Join(";", box.Select((r, n) => string.Format(CultureInfo.InvariantCulture, "{0:0.#},{1:0.#},{2:0.#},{3:0.#},{4:0.#},{5:0.#}", r.X, r.Y, r.Width, r.Height, s.E[n].X, s.E[n].Y))) + "|" + Convert.ToBase64String(j));
        Thread.Sleep(30); redraw.WaitOne(60);
      } catch (Exception ex) { Log.Add(L.T("預覽出錯：") + ex.Message); Thread.Sleep(1000); }
    }
  }
  // 送畫面照「流暢度」的節奏，影片照自己原本的速度走；兩邊分開，調流暢度不會讓影片變快變慢
  void Loop() {
    Stopwatch sw = Stopwatch.StartNew(); double next = 0, last = -1, due = 0, mark = 0; int i = 0, fails = 0, sent = 0; Clip cur = null; string bad = "";
    try { timeBeginPeriod(1); } catch (DllNotFoundException) { } // 不加這行，Windows 的計時最細只有 15 毫秒，張數會不準
    while (run) {
      try {
        if (paused || hub) { Lcd.Close(); real = 0; Thread.Sleep(200); next = sw.Elapsed.TotalMilliseconds; last = -1; continue; }
        if (reopen) { reopen = false; Lcd.Close(); last = -1; } // 亮度是接上時設定的，改了就重接一次
        if (!Lcd.IsOpen) {
          if (!Lcd.Open()) { int er = Lcd.LastError; Lcd.Close(); real = 0; if (fails++ % 60 == 0) Log.Add(L.T("找不到水冷螢幕（第 {0} 次，代碼 {1}）", fails, er)); how = fails < 5 ? how : 2; why = ""; Thread.Sleep(fails < 5 ? 100 : 1000); next = sw.Elapsed.TotalMilliseconds; continue; }
          if (fails > 0) Log.Add(L.T("接上了")); fails = 0;
        }
        double t0 = sw.Elapsed.TotalMilliseconds;
        if (cur != clip) { cur = clip; i = 0; due = t0 + cur.Delays[0]; }
        if (t0 - due > 3000) due = t0;
        while (t0 + 5 >= due) { i = (i + 1) % cur.Frames.Count; due += cur.Delays[i]; }
        if (cur.Screen != null) { i = 0; cur.Frames[0] = Grab.Shot(cur.Screen); }
        byte[] j = Render.Frame(cur.Frames[i], DateTime.Now, Render.Bare(Render.Hide(lay, Reading), cur), st, rot); double t1 = sw.Elapsed.TotalMilliseconds; bytes = j.Length;
        if (!Lcd.SendJpeg(j)) { Log.Add(L.T("傳送失敗，代碼 {0}，馬上重連", Lcd.LastError)); Lcd.Close(); fails++; Thread.Sleep(20); next = sw.Elapsed.TotalMilliseconds; continue; }
        double t2 = sw.Elapsed.TotalMilliseconds; if (last >= 0 && t2 - last > 700 + 1000.0 / fps) Log.Add(L.T("畫面停頓 {0} 毫秒（畫圖 {1}、傳送 {2}）", (int)(t2 - last), (int)(t1 - t0), (int)(t2 - t1))); last = t2; how = 0; bad = "";
        sent++; if (t2 - mark >= 2000) { real = (int)Math.Round(sent * 1000.0 / (t2 - mark)); sent = 0; mark = t2; }
        next += 1000.0 / fps;
        while (run && !reopen) { double w = next - sw.Elapsed.TotalMilliseconds; if (w <= 0) { if (w < -500) next = sw.Elapsed.TotalMilliseconds; break; } Thread.Sleep((int)Math.Max(1, Math.Min(w, 500))); if (next - sw.Elapsed.TotalMilliseconds > 1 && sw.Elapsed.TotalMilliseconds - last >= 500) { if (!Lcd.SendJpeg(j)) break; last = sw.Elapsed.TotalMilliseconds; } } // 張數很低時也至少每 0.5 秒重送一次，不然螢幕會跳回內建動畫
      } catch (Exception ex) { if (bad != ex.Message) { bad = ex.Message; Log.Add(L.T("畫面出錯：") + ex.GetType().Name + " " + ex.Message); } how = 2; why = ex.Message; Thread.Sleep(500); next = sw.Elapsed.TotalMilliseconds; }
    }
    try { timeEndPeriod(1); } catch (DllNotFoundException) { } Lcd.Close();
  }
}
