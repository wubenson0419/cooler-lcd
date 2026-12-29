using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;

// 從 GitHub 的發行版更新。只問公開的 API，不登入、不送任何資料
// 規則：標籤是 v1.2.3，附件叫 CoolerLCD.exe。改成自己的分支時，換掉 Repo 就好
public static class Online {
  public const string Repo = "wubenson0419/cooler-lcd", FileName = "CoolerLCD.exe";
  public static string Api = "https://api.github.com/repos/" + Repo + "/releases/latest", Files = "https://github.com/" + Repo + "/releases/download/";
  const int Max = 100 * 1024 * 1024;
  static readonly object gate = new object();
  static string url = "", hash = ""; static Version found;
  static DateTime next = DateTime.MinValue; static bool busy;
  public static volatile string State = ""; // "" 還沒檢查 / check 檢查中 / ok 檢查過 / none 沒有發行版 / fail 連不上

  public static volatile string When = ""; // 上次檢查完的時間

  // 每隔幾秒會被叫一次，不能卡住；真的要連網時另外開執行緒
  public static string Poll(bool auto, Version mine) {
    lock (gate) { if (auto && !busy && DateTime.UtcNow >= next) Begin(); return found != null && found > mine ? found.ToString(3) : ""; }
  }
  public static void Check() { lock (gate) if (!busy) Begin(); }
  static void Begin() { busy = true; State = "check"; Thread t = new Thread(Ask); t.IsBackground = true; t.Start(); }
  static void Ask() {
    string s = "fail"; int wait = 30;
    try {
      string u, h; Version v = Parse(System.Text.Encoding.UTF8.GetString(Get(Api, 4 * 1024 * 1024)), out u, out h);
      lock (gate) { found = v; url = u; hash = h; } s = v == null ? "none" : "ok"; wait = 360;
    } catch (WebException e) {
      HttpWebResponse r = e.Response as HttpWebResponse;
      if (r == null || r.StatusCode != HttpStatusCode.NotFound) Log.Add(L.T("檢查更新出錯：") + e.Message); else { s = "none"; wait = 360; lock (gate) found = null; }
    } catch (Exception e) { Log.Add(L.T("檢查更新出錯：") + e.Message); }
    lock (gate) { When = DateTime.Now.ToString("HH:mm"); State = s; busy = false; next = DateTime.UtcNow.AddMinutes(wait); }
  }
  // 沒有核對碼、網址不是這個儲存庫的，一律當作沒有
  public static Version Parse(string json, out string u, out string h) {
    u = h = ""; Dictionary<string, object> d = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 }.DeserializeObject(json) as Dictionary<string, object>; if (d == null) return null;
    Version v; string tag = Text(d, "tag_name"); if (!tag.StartsWith("v") || !Version.TryParse(tag.Substring(1), out v) || v.Build < 0) return null;
    object list; if (!d.TryGetValue("assets", out list) || !(list is IEnumerable)) return null;
    foreach (object o in (IEnumerable)list) {
      Dictionary<string, object> a = o as Dictionary<string, object>; if (a == null || Text(a, "name") != FileName) continue;
      string link = Text(a, "browser_download_url"), digest = Text(a, "digest");
      if (!link.StartsWith(Files, StringComparison.Ordinal) || !digest.StartsWith("sha256:") || digest.Length != 71) return null;
      u = link; h = digest.Substring(7).ToLowerInvariant(); return v;
    }
    return null;
  }
  static string Text(Dictionary<string, object> d, string k) { object o; return d.TryGetValue(k, out o) ? o as string ?? "" : ""; }
  static byte[] Get(string from, int max) {
    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12; // 舊的 SSL 和 TLS 1.0 不用
    HttpWebRequest q = (HttpWebRequest)WebRequest.Create(from); q.UserAgent = "CoolerLCD"; q.Timeout = q.ReadWriteTimeout = 30000;
    using (WebResponse r = q.GetResponse()) using (Stream i = r.GetResponseStream()) using (MemoryStream m = new MemoryStream()) {
      byte[] b = new byte[65536]; int n; while ((n = i.Read(b, 0, b.Length)) > 0) { if (m.Length + n > max) throw new IOException("too large"); m.Write(b, 0, n); }
      return m.ToArray();
    }
  }
  // 下載、核對，存到 dir，回傳檔案位置
  public static string Download(string dir) {
    string u, h; Version v; lock (gate) { u = url; h = hash; v = found; }
    if (v == null || u == "") throw new IOException(L.T("GitHub 上找不到新版"));
    byte[] b = Get(u, Max); string got; using (SHA256 s = SHA256.Create()) got = BitConverter.ToString(s.ComputeHash(b)).Replace("-", "").ToLowerInvariant();
    if (got != h) throw new IOException(L.T("下載的檔案和 GitHub 上的核對碼不一樣，沒有安裝"));
    Directory.CreateDirectory(dir); string f = Path.Combine(dir, FileName); File.WriteAllBytes(f, b); return f;
  }
}
