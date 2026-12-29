using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;


[assembly: AssemblyTitle("Cooler LCD")]
[assembly: AssemblyProduct("CoolerLCD")]
[assembly: AssemblyVersion("1.4.0.0")]                 // 每次給人新的檔案都要加，軟體才知道有新版
[assembly: AssemblyInformationalVersion("1.4.0")]

static class Native {
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr w);
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr w);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr w, int what, ref int v, int size);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int what);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr w, IntPtr after, int x, int y, int cx, int cy, uint flags);
    public static int Build { get { using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) { int n; return k != null && int.TryParse(k.GetValue("CurrentBuildNumber") as string, out n) ? n : 0; } } }   // Windows 11 是 22000 以上。Environment.OSVersion 在這裡會說謊
    [DllImport("user32.dll")] public static extern bool ValidateRect(IntPtr w, IntPtr rect);
    [StructLayout(LayoutKind.Sequential)] public struct TrackMouse { public int Size, Flags; public IntPtr Window; public int Hover; }
    [DllImport("user32.dll")] public static extern bool TrackMouseEvent(ref TrackMouse t);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int RegisterWindowMessage(string name);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr w, int msg, IntPtr a, IntPtr b);
    [DllImport("user32.dll")] public static extern uint SendInput(uint n, byte[] inputs, int size);
}

static class Com {
    public static T Sta<T>(Func<T> f) {                // 檔案總管的元件和選檔案視窗都要在這種執行緒裡用
        T r = default(T); Exception bad = null;
        var t = new Thread(() => { try { r = f(); } catch (Exception e) { bad = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e; } });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); t.Join();
        if (bad != null) throw bad; return r;
    }
}

static class Look {                                    // 和 Window 分開：讀 Window 要先有視窗元件，而元件是從這裡拿出來的
    public static byte[] Part(string name) { using (var r = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) { if (r == null) return null; using (var z = new GZipStream(r, CompressionMode.Decompress)) using (var m = new MemoryStream()) { z.CopyTo(m); return m.ToArray(); } } }
    public const int Bg = 0x121417, Strip = 0x17191C, Panel = 0x1E2125, Hover = 0x2F343A, Press = 0x191C1F, Ink = 0xF5F4F0, Soft = 0xB4B9C1, Off = 0x666C75, Line = 0x3A4048, Edge = 0x7D8590, Accent = 0xDAD3C5, AccentHover = 0xDDD7CA, AccentPress = 0xC7C0B4, On = 0x17191C;   // 顏色要和 page.html 最前面那一段一樣，只做深色
    public static Color Rgb(int v) { return Color.FromArgb(255, Color.FromArgb(v)); }
    static int Bgr(int v) { return (v & 0xFF) << 16 | v & 0xFF00 | v >> 16; }
    public static void Dark(Form f, int bar) {         // 標題列和裡面同一個顏色
        try { foreach (var a in new[] { new[] { 20, 1 }, new[] { 35, Bgr(bar) }, new[] { 36, Bgr(Ink) } }) { int v = a[1]; Native.DwmSetWindowAttribute(f.Handle, a[0], ref v, 4); } } catch (DllNotFoundException) { }   // 35、36 是 Windows 11 才有，10 會自己略過
    }
}

class MaxSpot : NativeWindow {                         // Windows 11：滑鼠移到放大鈕時才蓋上去的一小塊，告訴 Windows「這裡是放大鈕」，才會出現貼邊排列的選單
    readonly Action click; bool over, down, leaving; int w, h; Bitmap icon;   // 整塊自己畫滿。不能什麼都不畫：放到最大之後會露出一塊白的
    public MaxSpot(IntPtr parent, Action click) { this.click = click; CreateHandle(new CreateParams { Parent = parent, Style = 0x40000000 | 0x04000000 }); }   // 子視窗、先藏著、不互相蓋到
    public void Show(int x, int y, int w, int h, Bitmap icon) { if (this.icon != null) this.icon.Dispose(); this.icon = icon; this.w = w; this.h = h; over = true; down = leaving = false; Native.SetWindowPos(Handle, IntPtr.Zero, x, y, w, h, 0x50); Paint(); }   // 放在最上層、不搶焦點
    public void Hide() { over = down = false; Native.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x93); }
    public void Draw(Graphics to) {                    // 圖示是面板畫好送來的，和按鈕一樣大，一點一點照放。以前自己再畫一次，差了半點，移上去會看到圖示動一下
        using (var b = new Bitmap(w, h)) {
            using (var g = Graphics.FromImage(b)) { g.Clear(Look.Rgb(down ? Look.Press : over ? Look.Hover : Look.Strip)); Put(g, icon); }
            Put(to, b);
        }
    }
    void Put(Graphics g, Bitmap b) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half; g.DrawImage(b, new Rectangle(0, 0, w, h), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel); }   // 照點數放，不看圖檔的 DPI
    void Paint() { if (w > 0 && h > 0) using (var g = Graphics.FromHwnd(Handle)) Draw(g); }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x84) { m.Result = (IntPtr)9; return; }                          // 問這裡是什麼：放大鈕
        if (m.Msg == 0x14) { m.Result = (IntPtr)1; return; }                          // 不塗底色，下面會整塊畫滿
        if (m.Msg == 0xF) { Native.ValidateRect(Handle, IntPtr.Zero); Paint(); m.Result = IntPtr.Zero; return; }
        if (m.Msg == 0xA0) { if (!leaving) { leaving = true; var t = new Native.TrackMouse { Size = Marshal.SizeOf(typeof(Native.TrackMouse)), Flags = 0x12, Window = Handle }; Native.TrackMouseEvent(ref t); } if (!over) { over = true; Paint(); } }
        if (m.Msg == 0x2A2) { leaving = over = down = false; Paint(); }               // 滑鼠走了：變回平常的樣子。先不收掉，因為可能是移到排列的選單上；回到面板時面板會說
        if (m.Msg == 0xA1 || m.Msg == 0xA3) { down = true; Paint(); m.Result = IntPtr.Zero; return; }   // 按下去先不理，放開才算
        if (m.Msg == 0xA2) { m.Result = IntPtr.Zero; bool did = down; Hide(); if (did) click(); return; }
        base.WndProc(ref m);
    }
}


class Window : Form {
    static Window now; new const string Site = "https://lcd.example/";
    readonly WebView2 web = new WebView2 { Dock = DockStyle.Fill }; readonly Engine engine; MaxSpot spot; bool bare = true; static bool ready;
    static void Loader(string home) {                  // 每次執行只能說一次放在哪裡
        if (ready) return; var cpu = IntPtr.Size == 4 ? "x86" : Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE") == "ARM64" ? "arm64" : "x64"; var b = Look.Part("loader-" + cpu);
        var dir = Path.Combine(home, "runtime", cpu + "-" + b.Length); Directory.CreateDirectory(dir); var f = Path.Combine(dir, "WebView2Loader.dll");
        if (!File.Exists(f) || new FileInfo(f).Length != b.Length) File.WriteAllBytes(f, b);
        CoreWebView2Environment.SetLoaderDllFolderPath(dir); ready = true;
    }
    public static void Open(Engine e) {
        if (now != null) { if (now.WindowState == FormWindowState.Minimized) now.WindowState = FormWindowState.Normal; now.Activate(); Front(now.Handle); return; }
        now = new Window(e); now.Show(); now.Activate(); Front(now.Handle); now.Begin(0);
    }
    static void Front(IntPtr w) { Native.SendInput(1, new byte[IntPtr.Size == 8 ? 40 : 28], IntPtr.Size == 8 ? 40 : 28); Native.SetForegroundWindow(w); }   // Windows 不讓背景程式把視窗叫到前面；先送一個空的輸入
    Window(Engine e) {
        engine = e; Text = L.T("水冷螢幕"); Icon = Program.Icon; StartPosition = FormStartPosition.CenterScreen;
        float k; using (var g = CreateGraphics()) k = g.DpiX / 96; var room = Screen.PrimaryScreen.WorkingArea;
        Size = new Size(Math.Min((int)(1240 * k), room.Width - 40), Math.Min((int)(860 * k), room.Height - 40)); MinimumSize = new Size((int)(420 * k), (int)(480 * k)); Controls.Add(web);
        Look.Dark(this, Look.Strip); BackColor = web.DefaultBackgroundColor = Look.Rgb(Look.Strip);
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x37); }
    void Post(string t) { if (!IsDisposed && web.CoreWebView2 != null) web.CoreWebView2.PostWebMessageAsString(t); }
    void Tell() { if (WindowState != FormWindowState.Minimized) Post(WindowState == FormWindowState.Maximized ? "max" : "normal"); }
    protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); if (spot != null) spot.Hide(); if (engine != null) engine.Asleep = WindowState == FormWindowState.Minimized; if (web != null) Tell(); }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x83 && m.WParam != IntPtr.Zero && bare) {   // 只拿掉上面的標題列，左右下的邊框、陰影、圓角、貼齊螢幕都留著
            int top = Marshal.ReadInt32(m.LParam, 4); base.WndProc(ref m); if (m.Result != IntPtr.Zero) return;
            Marshal.WriteInt32(m.LParam, 4, top + (Native.IsZoomed(Handle) ? Native.GetSystemMetrics(33) + Native.GetSystemMetrics(92) : 0)); return;
        }
        base.WndProc(ref m);
    }
    void Big() { WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; }
    void Spot(string[] p) {
        if (!bare || Native.Build < 22000 || p.Length != 5) return;
        if (spot == null) spot = new MaxSpot(Handle, () => BeginInvoke((Action)Big));
        var r = p.Take(4).Select(int.Parse).ToArray(); spot.Show(r[0], r[1], r[2], r[3], new Bitmap(new MemoryStream(Convert.FromBase64String(p[4]))));
    }
    async void Begin(int tries) {
        string bad = null; bool none = false;
        try {
            Loader(engine.Home); var face = Path.Combine(engine.Home, "ui"); Directory.CreateDirectory(face); File.WriteAllBytes(Path.Combine(face, "index.html"), Look.Part("page"));
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(engine.Home, "webview")); await web.EnsureCoreWebView2Async(env); if (IsDisposed) return;
            var c = web.CoreWebView2; c.Settings.AreDevToolsEnabled = c.Settings.IsStatusBarEnabled = c.Settings.IsZoomControlEnabled = c.Settings.AreBrowserAcceleratorKeysEnabled = false;
            c.SetVirtualHostNameToFolderMapping("lcd.example", face, CoreWebView2HostResourceAccessKind.DenyCors);
            c.NavigationStarting += (s, e) => { if (!e.Uri.StartsWith(Site)) e.Cancel = true; };   // 這個視窗只顯示自己的介面
            c.NewWindowRequested += (s, e) => { e.Handled = true; };
            c.ProcessFailed += (s, e) => { Log.Add(L.T("介面當掉了：") + e.ProcessFailedKind); if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited) BeginInvoke((Action)Close); };
            try { c.Settings.IsNonClientRegionSupportEnabled = true; } catch (Exception) { bare = false; Native.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x37); }
            engine.Send = t => { try { if (!IsDisposed && IsHandleCreated) BeginInvoke((Action)(() => Post(t))); } catch (InvalidOperationException) { } };
            c.WebMessageReceived += (s, e) => {
                if (!e.Source.StartsWith(Site)) return; var m = e.TryGetWebMessageAsString(); if (m == null) return;
                if (m == "min") WindowState = FormWindowState.Minimized; else if (m == "max") Big(); else if (m == "close") BeginInvoke((Action)Close); else if (m == "spot off") { if (spot != null) spot.Hide(); } else if (m.StartsWith("spot ")) Spot(m.Split(' ').Skip(1).ToArray());
                else { if (m == "hello") Tell(); engine.Do(m); }
            };
            c.Navigate(Site + "index.html?v=" + Program.Mine + "#" + (bare ? "own" : "") + "/" + L.Lang); return;
        } catch (WebView2RuntimeNotFoundException) { none = true; } catch (Exception e) { bad = e.Message; Log.Add(L.T("視窗打不開：") + e); }
        if (IsDisposed) return;
        if (!none && tries < 2) { await Task.Delay(700); if (IsDisposed) return; Close(); now = new Window(engine); now.Show(); now.Begin(tries + 1); return; }   // 上一個視窗的元件可能還在收，等一下再開一次
        Close(); MessageBox.Show(none ? L.T("這台電腦少了微軟的 WebView2，設定視窗打不開。\n到微軟網站裝好「WebView2 Runtime」再打開一次。水冷螢幕照樣會播。") : L.T("設定視窗打不開：{0}\n水冷螢幕照樣會播。", bad), L.T("水冷螢幕"));
    }
    protected override void OnFormClosed(FormClosedEventArgs e) { base.OnFormClosed(e); if (now == this) now = null; engine.Send = t => { }; engine.Do("watch 0"); engine.Asleep = false; if (engine.Quits && e.CloseReason == CloseReason.UserClosing && web.CoreWebView2 != null) Application.Exit(); }
}

static class AutoStart {
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "CoolerLCD";
    public static void Forget() {                      // 移除時用：連工作管理員記的「啟用／停用」也拿掉
        foreach (var at in new[] { Key, @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run" }) using (var k = Registry.CurrentUser.OpenSubKey(at, true)) if (k != null) k.DeleteValue(Name, false);
    }
    public static bool On {
        get { using (var k = Registry.CurrentUser.OpenSubKey(Key)) return k != null && k.GetValue(Name) != null; }
        set { using (var k = Registry.CurrentUser.CreateSubKey(Key)) if (value) k.SetValue(Name, "\"" + Setup.Exe + "\" /hide"); else k.DeleteValue(Name, false); }
    }
}

// ---------- 裝進電腦：不用系統管理員。同一個檔案就是安裝檔，也是軟體 ----------
static partial class Setup {
    static partial void BeforeFirstRun();   // 給分支版本掛自己的安裝步驟用
    public static readonly string Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CoolerLCD"), Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "CoolerLCD"), Exe = Path.Combine(Home, "CoolerLCD.exe");
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\OpenCoolerLCD";
    static readonly string Desk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Cooler LCD.lnk"), Menu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Cooler LCD.lnk");
    public static bool Here { get { return Application.ExecutablePath.Equals(Exe, StringComparison.OrdinalIgnoreCase); } }
    static Version VersionOf(string f) { Version v; if (!File.Exists(f)) return null; var i = FileVersionInfo.GetVersionInfo(f); return i.ProductName == "CoolerLCD" && Version.TryParse(i.FileVersion, out v) ? v : null; }
    static void EndAll() {                             // 換檔案前，正在跑的先關掉。版面改了就會馬上存，不會丟
        int me = Process.GetCurrentProcess().Id;
        foreach (var p in Process.GetProcessesByName("CoolerLCD")) using (p) try { if (p.Id == me || p.MainModule.FileVersionInfo.ProductName != "CoolerLCD") continue; p.Kill(); p.WaitForExit(3000); } catch (System.ComponentModel.Win32Exception) { } catch (InvalidOperationException) { }
    }
    // 新版從 GitHub 的發行版來。使用者按了更新才會下載和安裝
    public static void Update() {
        string f = Online.Download(Path.Combine(Data, "update")); var v = VersionOf(f);
        if (v == null || v <= Assembly.GetExecutingAssembly().GetName().Version) throw new IOException(L.T("GitHub 上找不到新版"));
        using (Process.Start(new ProcessStartInfo(f, "/update") { UseShellExecute = false })) { }
    }
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IShellLink {   // 順序不能改，沒用到的也要列
        void GetPath(IntPtr a, int b, IntPtr c, uint d); void GetIDList(out IntPtr a); void SetIDList(IntPtr a); void GetDescription(IntPtr a, int b); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string a);
        void GetWorkingDirectory(IntPtr a, int b); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string a); void GetArguments(IntPtr a, int b); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string a);
        void GetHotkey(out short a); void SetHotkey(short a); void GetShowCmd(out int a); void SetShowCmd(int a); void GetIconLocation(IntPtr a, int b, out int c); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string a, int b);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string a, uint b); void Resolve(IntPtr a, uint b); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string a);
    }
    [ComImport, Guid("0000010b-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IPersistFile {
        void GetClassID(out Guid a); [PreserveSig] int IsDirty(); void Load([MarshalAs(UnmanagedType.LPWStr)] string a, uint b); void Save([MarshalAs(UnmanagedType.LPWStr)] string a, [MarshalAs(UnmanagedType.Bool)] bool b); void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string a); void GetCurFile(out IntPtr a);
    }
    // 圖示另外存成檔案，檔名跟著內容換：Windows 會記住舊圖，換檔名才會重新讀
    static string IconFile() {
        byte[] b; using (var r = Assembly.GetExecutingAssembly().GetManifestResourceStream("icon")) using (var m = new MemoryStream()) { r.CopyTo(m); b = m.ToArray(); } /* 圖示沒有壓縮，不能用 Look.Part */ uint h = 2166136261; foreach (byte x in b) h = unchecked((h ^ x) * 16777619);
        var f = Path.Combine(Home, "icon-" + h.ToString("x8") + ".ico"); if (!File.Exists(f)) File.WriteAllBytes(f, b); return f;
    }
    [DllImport("shell32.dll")] static extern void SHChangeNotify(int id, uint flags, IntPtr a, IntPtr b);
    static readonly string Pinned = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft", "Internet Explorer", "Quick Launch", "User Pinned", "TaskBar", "Cooler LCD.lnk");
    static void Link(string at) { Com.Sta(() => { Directory.CreateDirectory(Path.GetDirectoryName(at)); var l = (IShellLink)new ShellLink(); l.SetPath(Exe); l.SetWorkingDirectory(Home); try { l.SetIconLocation(IconFile(), 0); } catch (Exception e) { Log.Add(L.T("圖示換不了：") + e.Message); } l.SetDescription(L.T("編輯水冷螢幕")); ((IPersistFile)l).Save(at, true); return 0; }); }
    static void Note() {                               // 「設定 > 應用程式」裡看得到、可以解除安裝
        using (var k = Registry.CurrentUser.CreateSubKey(Key)) {
            foreach (var x in new[] { new[] { "DisplayName", "Cooler LCD" }, new[] { "DisplayVersion", Program.Mine }, new[] { "Publisher", "CoolerLCD" }, new[] { "DisplayIcon", Exe }, new[] { "InstallLocation", Home }, new[] { "UninstallString", "\"" + Exe + "\" /uninstall" } }) k.SetValue(x[0], x[1]);
            k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); k.SetValue("EstimatedSize", (int)(new FileInfo(Exe).Length / 1024));
        }
    }
    static void Install(bool desk, bool? auto) {
        var me = Application.ExecutablePath; EndAll(); Directory.CreateDirectory(Home); Directory.CreateDirectory(Data); BeforeFirstRun(); string tmp = Exe + ".new", old = Exe + ".old";
        File.WriteAllBytes(tmp, File.ReadAllBytes(me)); if (File.Exists(Exe)) { File.Delete(old); File.Move(Exe, old); }
        try { File.Move(tmp, Exe); } catch (Exception) { if (File.Exists(old)) File.Move(old, Exe); throw; }
        Link(Menu); if (desk) Link(Desk); if (File.Exists(Pinned)) Link(Pinned); SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); if (auto != null) AutoStart.On = auto.Value; Note();
        using (Process.Start(new ProcessStartInfo(Exe) { UseShellExecute = true, WorkingDirectory = Home })) { }
    }
    public static void Quiet() {
        try { Install(File.Exists(Desk), null); }
        catch (Exception) { if (File.Exists(Exe)) using (Process.Start(new ProcessStartInfo(Exe, "/hide") { UseShellExecute = true, WorkingDirectory = Home })) { } throw; }   // 換不成就把原本的開回來，水冷螢幕才不會空著
    }   // 從軟體裡按更新
    public static void Clean() { new Thread(() => { Thread.Sleep(5000); try { File.Delete(Exe + ".old"); } catch (Exception) { } }) { IsBackground = true }.Start(); }
    public static void Remove() {
        using (var f = Box(L.T("移除水冷螢幕"), 340)) {
            Top(f, L.T("移除水冷螢幕"), L.T("下面這些會全部從電腦刪掉，沒辦法復原："));
            f.Controls.Add(new Label { Text = L.T("• 軟體，還有桌面和開始選單的圖示\n• 排好的畫面、放進來的圖片和影片\n• 開機自動執行"), Bounds = new Rectangle(74, 200, 350, 70) });
            var yes = Btn(f, L.T("全部移除"), 40, 276, 260, 0); var no = Btn(f, L.T("取消"), 312, 276, 108, 1); yes.DialogResult = DialogResult.OK; no.DialogResult = DialogResult.Cancel; f.CancelButton = no; f.ActiveControl = no; if (f.ShowDialog() != DialogResult.OK) return;
        }
        string left = Erase();
        MessageBox.Show(left == "" ? L.T("移除好了。") : L.T("大部分移除好了，下面這個還有程式在用，重新開機後可以自己刪掉：") + "\n" + left, L.T("水冷螢幕"));
        if (!Here) return;
        // 執行中的程式刪不掉自己：等這裡結束後，請 Windows 刪掉剩下的自己和空資料夾。rd 不加 /s，裡面有別的東西就不會刪
        string once = "ping -n 2 127.0.0.1 >nul & del /f /q \"%LCD_HOME%\\CoolerLCD.exe*\" \"%LCD_HOME%\\icon-*.ico\" 2>nul & rd \"%LCD_HOME%\" 2>nul & (if not exist \"%LCD_HOME%\" exit)";
        var go = new ProcessStartInfo("cmd.exe", "/c " + string.Join(" & ", Enumerable.Repeat(once, 15))) { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() }; go.EnvironmentVariables["LCD_HOME"] = Home; using (Process.Start(go)) { }
    }
    // 只動自己的東西：兩個自己的資料夾、三個指到自己的捷徑、自己名字的登錄資料。回傳刪不掉的資料夾
    static string Erase() {
        EndAll(); AutoStart.Forget(); foreach (var l in new[] { Menu, Desk, Pinned }) if (Ours(l)) try { File.Delete(l); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        Registry.CurrentUser.DeleteSubKeyTree(Key, false);
        string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); if (root == "" || !Path.IsPathRooted(root)) return "";   // 不知道位置就什麼都不刪
        for (int i = 0; i < 20 && Directory.Exists(Data); i++) { if (i > 0) Thread.Sleep(500); Wipe(Data, null); }   // 視窗元件要幾秒才會完全結束
        for (int i = 0; i < 6 && !Wipe(Home, Here ? Exe : null); i++) Thread.Sleep(500);
        SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); return Directory.Exists(Data) ? Data : "";
    }
    static bool Ours(string link) {                    // 同名但指到別的程式的捷徑不是我們的
        try { if (!File.Exists(link)) return false; byte[] b = File.ReadAllBytes(link); return Has(b, System.Text.Encoding.Unicode.GetBytes("CoolerLCD.exe")) || Has(b, System.Text.Encoding.ASCII.GetBytes("CoolerLCD.exe")); } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
    }
    static bool Has(byte[] b, byte[] x) { for (int i = 0; i + x.Length <= b.Length; i++) { int k = 0; while (k < x.Length && b[i + k] == x[k]) k++; if (k == x.Length) return true; } return false; }
    // 整個資料夾刪掉。碰到連到別處的捷徑資料夾只拆掉連結，不進去刪裡面。except：正在執行的自己，先留著
    static bool Wipe(string dir, string except) {
        bool all = true; if (!Directory.Exists(dir)) return true;
        try {
            if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) { Directory.Delete(dir, false); return true; }
            foreach (var d in Directory.GetDirectories(dir)) all &= Wipe(d, except);
            foreach (var f in Directory.GetFiles(dir)) { if (f.Equals(except, StringComparison.OrdinalIgnoreCase)) continue; try { if ((File.GetAttributes(f) & FileAttributes.ReparsePoint) == 0) File.SetAttributes(f, FileAttributes.Normal); File.Delete(f); } catch (IOException) { all = false; } catch (UnauthorizedAccessException) { all = false; } }
            if (all && (except == null || !File.Exists(except) || !Path.GetDirectoryName(except).Equals(dir, StringComparison.OrdinalIgnoreCase))) Directory.Delete(dir, false);
        } catch (IOException) { all = false; } catch (UnauthorizedAccessException) { all = false; }
        return all;
    }
    static Form Box(string title, int high) {          // 安裝和移除共用的小視窗
        var f = new Form { Text = title, Icon = Program.Icon, FormBorderStyle = FormBorderStyle.FixedSingle, MaximizeBox = false, StartPosition = FormStartPosition.CenterScreen, AutoScaleDimensions = new SizeF(96, 96), AutoScaleMode = AutoScaleMode.Dpi, ClientSize = new Size(460, high), Font = new Font("Microsoft JhengHei UI", 10.5f) };
        Look.Dark(f, Look.Panel); f.BackColor = Look.Rgb(Look.Panel); f.ForeColor = Look.Rgb(Look.Ink); return f;
    }
    static void Top(Form f, string title, string text) {
        var art = new Icon(Program.Icon, 256, 256).ToBitmap(); var pic = new Panel { Bounds = new Rectangle(186, 28, 88, 88) }; pic.Paint += (s, a) => { a.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; a.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality; a.Graphics.DrawImage(art, pic.ClientRectangle); }; f.Controls.Add(pic);
        f.Controls.Add(new Label { Text = title, Font = new Font(f.Font.FontFamily, 16f), TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(20, 126, 420, 38) });
        f.Controls.Add(new Label { Text = text, ForeColor = Look.Rgb(Look.Soft), TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(20, 164, 420, 28) });
    }
    static Button Btn(Form f, string text, int x, int y, int w, int main) {
        var b = new Button { Text = text, Bounds = new Rectangle(x, y, w, 44), FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false, BackColor = main == 1 ? Look.Rgb(Look.Accent) : f.BackColor, ForeColor = main == 1 ? Look.Rgb(Look.On) : f.ForeColor };
        b.FlatAppearance.BorderColor = main == 1 ? b.BackColor : Look.Rgb(Look.Edge); b.FlatAppearance.MouseOverBackColor = Look.Rgb(main == 1 ? Look.AccentHover : Look.Hover); b.FlatAppearance.MouseDownBackColor = Look.Rgb(main == 1 ? Look.AccentPress : Look.Press); f.Controls.Add(b); return b;
    }
    public static void Ask() {                         // 直接點開安裝檔
        var v = VersionOf(Exe); var mine = Assembly.GetExecutingAssembly().GetName().Version;
        if (v != null && v >= mine) { using (Process.Start(new ProcessStartInfo(Exe) { UseShellExecute = true, WorkingDirectory = Home })) { } return; }   // 已經裝好了：直接打開
        using (var f = Box(L.T("安裝水冷螢幕"), 372)) {
            Top(f, L.T("水冷螢幕") + " " + Program.Mine, v != null ? L.T("電腦裡是 {0} 版，會換成新版，排好的畫面會留著。", v.ToString(3)) : L.T("會裝進這台電腦，不用系統管理員。"));
            var desk = new CheckBox { Text = L.T("在桌面放一個圖示"), Checked = v == null || File.Exists(Desk), AutoSize = true, Location = new Point(154, 206) }; var auto = new CheckBox { Text = L.T("開機自動執行"), Checked = v == null || AutoStart.On, AutoSize = true, Location = new Point(154, 238) }; f.Controls.Add(desk); f.Controls.Add(auto);
            var yes = Btn(f, v != null ? L.T("更新") : L.T("安裝"), 40, 296, 260, 1); var no = Btn(f, L.T("取消"), 312, 296, 108, 0); no.DialogResult = DialogResult.Cancel; f.AcceptButton = yes; f.CancelButton = no;
            yes.Click += (s, e) => { yes.Enabled = no.Enabled = desk.Enabled = auto.Enabled = false; yes.Text = L.T("正在安裝"); yes.Update(); try { Install(desk.Checked, auto.Checked); f.DialogResult = DialogResult.OK; } catch (Exception x) { MessageBox.Show(f, L.T("沒有裝成功：{0}", x.Message), L.T("水冷螢幕")); yes.Enabled = no.Enabled = desk.Enabled = auto.Enabled = true; yes.Text = L.T("再試一次"); } };
            f.ShowDialog();
        }
    }
}

class Listener : NativeWindow {                        // 看不見的視窗：再點一次圖示時，會通知這裡把設定打開
    readonly Action show; public Listener(Action show) { this.show = show; CreateHandle(new CreateParams()); }
    protected override void WndProc(ref Message m) { if (m.Msg == Program.ShowMessage) show(); base.WndProc(ref m); }
}

static class Program {
    public static int ShowMessage; public static Icon Icon; public static readonly string Mine = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
    [STAThread] static void Main(string[] args) {
        if (args.Contains("/mcp")) { Mcp.Run(Console.OpenStandardInput(), Console.OpenStandardOutput(), Setup.Data, Mine); return; }   // AI 軟體叫起來的，沒有畫面
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { var b = Look.Part(new AssemblyName(e.Name).Name); return b == null ? null : Assembly.Load(b); };
        try { Run(args); } catch (Exception e) { Log.Add(L.T("程式出錯：") + e); MessageBox.Show(L.T("水冷螢幕出錯了：") + e.Message, L.T("水冷螢幕")); }
    }
    static void Run(string[] args) {
        ShowMessage = Native.RegisterWindowMessage("OpenCoolerLCDShow"); bool first;
        Native.SetProcessDPIAware(); Application.EnableVisualStyles(); Icon = new Icon(Assembly.GetExecutingAssembly().GetManifestResourceStream("icon"));
        if (args.Contains("/uninstall")) { Setup.Remove(); return; }
        if (args.Contains("/update")) { Setup.Quiet(); return; }
        if (!Setup.Here) { Setup.Ask(); return; }
        using (var one = new Mutex(true, "OpenCoolerLCDApp", out first)) {
            if (!first) { if (!args.Contains("/hide")) Native.PostMessage((IntPtr)0xFFFF, ShowMessage, IntPtr.Zero, IntPtr.Zero); return; }   // 已經在跑：叫它把設定打開
            var engine = new Engine(Setup.Data) { Version = Mine, GetAuto = () => AutoStart.On, SetAuto = v => AutoStart.On = v, RunUpdate = Setup.Update, Exe = Setup.Exe, Copy = t => Com.Sta(() => { Clipboard.SetText(t); return 0; }) }; engine.NewVersion = () => Online.Poll(engine.Net, Assembly.GetExecutingAssembly().GetName().Version); engine.Start(); Setup.Clean();
            try { using (var p = Process.GetCurrentProcess()) p.PriorityClass = ProcessPriorityClass.AboveNormal; } catch (Exception) { }   // 處理器很忙時，畫面也不要斷
            using (var tray = new NotifyIcon { Icon = new Icon(Icon, SystemInformation.SmallIconSize), Text = L.T("水冷螢幕"), ContextMenuStrip = new ContextMenuStrip() }) {
                Action show = () => { try { Window.Open(engine); } catch (Exception e) { Log.Add(L.T("視窗打不開：") + e); MessageBox.Show(L.T("設定視窗打不開：") + e.Message, L.T("水冷螢幕")); } }; var ear = new Listener(show);
                var stop = new ToolStripMenuItem(L.T("暫停")); bool off = false; stop.Click += (s, e) => { engine.Do(off ? "pause 0" : "pause 1"); };
                tray.ContextMenuStrip.Items.Add(L.T("打開設定"), null, (s, e) => show()); tray.ContextMenuStrip.Items.Add(stop); tray.ContextMenuStrip.Items.Add(L.T("結束"), null, (s, e) => Application.Exit());
                tray.ContextMenuStrip.Opening += (s, e) => { off = engine.Tip == L.T("暫停中"); stop.Text = off ? L.T("繼續") : L.T("暫停"); tray.ContextMenuStrip.Items[0].Text = L.T("打開設定"); tray.ContextMenuStrip.Items[2].Text = L.T("結束"); };
                tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) show(); }; tray.Visible = true;
                var tick = new System.Windows.Forms.Timer { Interval = 2000 }; tick.Tick += (s, e) => { var t = L.T("水冷螢幕") + ": " + engine.Tip; if (tray.Text != t) tray.Text = t; }; tick.Start();
                if (!args.Contains("/hide")) show();
                Application.Run(); tray.Visible = false; engine.Stop(); GC.KeepAlive(ear);
            }
        }
    }
}
