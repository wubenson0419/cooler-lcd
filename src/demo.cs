using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

// 內建動畫：程式自己算出來的極光，沒有用任何別人的素材。轉一輪剛好接回開頭
// 檔案格式（影片素材 .bin 也一樣）：張數、每秒幾張，接著每張是「長度 + JPEG」，數字都是 32 位元
public static class Demo {
  const int N = 120, Fps = 20, S = 160;
  public static Stream Open() {
    MemoryStream m = new MemoryStream(); BinaryWriter w = new BinaryWriter(m); w.Write(N); w.Write(Fps);
    using (Bitmap small = new Bitmap(S, S, PixelFormat.Format24bppRgb)) using (Bitmap big = new Bitmap(320, 320)) using (Graphics g = Graphics.FromImage(big)) {
      g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
      for (int i = 0; i < N; i++) { Paint(small, i / (double)N); g.DrawImage(small, new Rectangle(0, 0, 320, 320)); byte[] j = Render.Encode(big, 88, 9000); w.Write(j.Length); w.Write(j); }
    }
    w.Flush(); m.Position = 0; return m;
  }
  static readonly double[][] Bands = { // 高度、起伏、頻率、每輪轉幾圈、起點、亮度、顏色
    new[] { 0.60, 0.07, 0.9, 1, 0.0, 0.95, 20, 225, 190 }, new[] { 0.52, 0.09, 1.3, -1, 0.3, 0.85, 60, 120, 255 }, new[] { 0.66, 0.05, 1.7, 2, 0.6, 0.6, 170, 70, 255 } };
  static void Paint(Bitmap b, double t) {
    const double P = Math.PI * 2; byte[] px = new byte[S * S * 3]; double[] sum = new double[S * 3];
    for (int x = 0; x < S; x++) {
      double u = x / (double)S; for (int y = 0; y < S; y++) { double v = y / (double)S; sum[y * 3] = 7 + 8 * v; sum[y * 3 + 1] = 9 + 12 * v; sum[y * 3 + 2] = 20 + 22 * v; }
      foreach (double[] k in Bands) {
        double c = k[0] + k[1] * Math.Sin(P * (u * k[2] + t * k[3] + k[4])) + 0.025 * Math.Sin(P * (u * 2.7 - t + k[4] * 2));
        double ray = 0.72 + 0.28 * Math.Sin(P * (u * 7 + t * k[3] + Math.Sin(P * (u * 1.5 + t)) * 0.35)), a = k[5] * ray * (0.75 + 0.25 * Math.Sin(P * (u + k[4] - t * k[3])));
        for (int y = 0; y < S; y++) { // 上面拖得長、下面收得快，像簾子
          double d = c - y / (double)S, e = d > 0 ? Math.Exp(-d * 6.5) : Math.Exp(-d * d * 900), h = a * e; if (h < 0.004) continue;
          sum[y * 3] += h * k[6]; sum[y * 3 + 1] += h * k[7]; sum[y * 3 + 2] += h * k[8];
        }
      }
      for (int y = 0; y < S; y++) for (int q = 0; q < 3; q++) px[(y * S + x) * 3 + 2 - q] = (byte)(255 * (1 - Math.Exp(-sum[y * 3 + q] / 190)));
    }
    BitmapData l = b.LockBits(new Rectangle(0, 0, S, S), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
    for (int y = 0; y < S; y++) Marshal.Copy(px, y * S * 3, new IntPtr(l.Scan0.ToInt64() + y * l.Stride), S * 3);
    b.UnlockBits(l);
  }
}
