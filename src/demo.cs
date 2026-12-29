using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

// 內建動畫：程式自己畫的，沒有用任何別人的素材。三圈弧線轉完剛好接回開頭
public static class Demo {
  public static Stream Open() {
    const int N = 120, Fps = 30;
    MemoryStream m = new MemoryStream(); BinaryWriter w = new BinaryWriter(m); w.Write(N); w.Write(Fps);
    using (Bitmap b = new Bitmap(320, 320)) using (Graphics g = Graphics.FromImage(b)) {
      g.SmoothingMode = SmoothingMode.AntiAlias;
      for (int i = 0; i < N; i++) {
        float t = 360f * i / N;
        g.Clear(Color.FromArgb(14, 18, 26));
        Ring(g, 138, t, 100, Color.FromArgb(70, 150, 255));
        Ring(g, 112, -t * 2 + 120, 70, Color.FromArgb(120, 90, 230));
        Ring(g, 86, t * 3 + 240, 50, Color.FromArgb(60, 210, 190));
        byte[] j = Render.Encode(b, 85, 9000); w.Write(j.Length); w.Write(j);
      }
    }
    w.Flush(); m.Position = 0; return m;
  }
  static void Ring(Graphics g, int r, float from, float len, Color c) {
    using (Pen p = new Pen(c, 10)) { p.StartCap = p.EndCap = LineCap.Round; for (int k = 0; k < 2; k++) g.DrawArc(p, 160 - r, 160 - r, r * 2, r * 2, from + 180 * k, len); }
  }
}
