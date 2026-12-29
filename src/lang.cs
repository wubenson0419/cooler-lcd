using System.Collections.Generic;
using System.Globalization;

// 多語言。原始碼裡直接寫中文，中文本身就是翻譯的鍵；翻譯在 lang/*.json，編譯時做成 lang.g.cs
// 找不到翻譯就顯示中文
public static partial class L {
  public static volatile string Lang = Guess();
  static string Guess() {
    string n = CultureInfo.CurrentUICulture.Name;
    if (n == "zh-TW" || n == "zh-HK" || n == "zh-MO" || n.StartsWith("zh-Hant")) return "zh-TW";
    if (n.StartsWith("zh")) return "zh-CN";
    return n.StartsWith("ja") ? "ja" : "en";
  }
  public static void Use(string l) { if (l == "zh-TW" || Words.ContainsKey(l)) Lang = l; }
  public static string T(string s, params object[] a) {
    Dictionary<string, string> d; string v;
    if (Words.TryGetValue(Lang, out d) && d.TryGetValue(s, out v)) s = v;
    return a.Length == 0 ? s : string.Format(s, a);
  }
}
