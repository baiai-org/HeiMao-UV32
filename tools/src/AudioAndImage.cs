using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace HeiMaoUV32Tool
{
    public sealed class NoteDef
    {
        public ushort Hz;
        public ushort Ms;
        public NoteDef(ushort hz, ushort ms) { Hz = hz; Ms = ms; }
    }

    public sealed class RogerPreset
    {
        public int Id;
        public string Name;
        public string Desc;
        public NoteDef[] Notes;
        public RogerPreset(int id, string name, string desc, params ushort[] pairs)
        {
            Id = id; Name = name; Desc = desc;
            Notes = new NoteDef[pairs.Length / 2];
            for (int i = 0; i < Notes.Length; i++)
                Notes[i] = new NoteDef(pairs[i * 2], pairs[i * 2 + 1]);
        }
        public override string ToString() { return Name; }
    }

    public static class AudioAndImage
    {
        public static readonly string[] EqNames = { "标准", "人声", "高音", "柔和", "自定义" };
        public static readonly string[] EqBandLabels = { "200Hz", "400Hz", "800Hz", "1.5kHz", "2.5kHz", "3.5kHz" };
        public static readonly sbyte[][] EqPresetCurves = new sbyte[][] {
            new sbyte[] {  0,  0,  0,  0,  0,  0 },
            new sbyte[] { -6, -2,  2,  6,  5,  0 },
            new sbyte[] { -8, -6,  0,  4,  6,  6 },
            new sbyte[] {  2,  2,  0, -2, -6, -8 },
        };

        public static readonly RogerPreset[] RogerPresets = new RogerPreset[] {
            new RogerPreset(0,  "关闭",       "不发射尾音"),
            new RogerPreset(1,  "经典双音",   "标准下行双音 (1540→1310Hz)", 1540,80, 1310,80),
            new RogerPreset(2,  "MDC1200",    "硬件 FSK 1200/1800Hz PTT-ID 数字突发", 1200,45, 1800,45, 1200,45, 1800,45),
            new RogerPreset(3,  "摩托三连音", "Motorola TPT 经典集群许可音", 910,45, 1370,45, 1820,90),
            new RogerPreset(4,  "摩托双音",   "Motorola 经典上扬双音", 1200,65, 1800,85),
            new RogerPreset(5,  "建伍经典",   "Kenwood 经典下行双音", 1500,75, 1000,95),
            new RogerPreset(6,  "艾可慕",     "Icom 清脆短确认音", 1760,75),
            new RogerPreset(7,  "八重洲",     "Yaesu 经典上扬确认音", 880,65, 1320,85),
            new RogerPreset(8,  "海能达",     "Hytera 数字对讲确认音", 1046,55, 1568,85),
            new RogerPreset(9,  "宝峰经典",   "Baofeng 经典尾音", 1000,80, 750,90),
            new RogerPreset(10, "泉盛经典",   "Quansheng K5/K6 经典尾音", 1200,70, 900,90),
            new RogerPreset(11, "阿波罗",     "NASA 登月 Quindar 尾音 (2475Hz)", 2475,220),
            new RogerPreset(12, "马里奥",     "超级马里奥吃金币音", 988,70, 1319,180),
            new RogerPreset(13, "星际迷航",   "Star Trek 通讯器三音", 1400,50, 1900,55, 1500,85),
            new RogerPreset(14, "黑猫和弦",   "HeiMao A大调清亮四连和弦", 880,55, 1109,55, 1319,55, 1760,110),
            new RogerPreset(15, "自定义",     "播放外置 Flash 3声部自定义槽位 (0x1A7000)")
        };

        public static readonly Tuple<string, string>[] JinglePresets = new Tuple<string, string>[] {
            Tuple.Create("黑猫和弦 (推荐)", "523:85, 659:85, 784:95, 1047:170"),
            Tuple.Create("经典上扬三音",    "880:75, 1109:75, 1319:150"),
            Tuple.Create("诺基亚经典",      "1319:110, 1175:110, 740:200, 831:200, 1109:110, 988:110, 587:200, 659:200, 988:110, 880:110, 554:200, 659:200, 880:300"),
            Tuple.Create("马里奥开场",      "659:100, 0:35, 659:100, 0:95, 659:100, 0:95, 523:100, 659:140, 784:200"),
            Tuple.Create("摩托罗拉开机",    "910:55, 1370:55, 1820:130"),
            Tuple.Create("静默开机",        "0:40")
        };

        // ---- HMP2: Full Native 240x320 Adaptive 256-Color + PackBits RLE (Ultra-Sharp & Fast!) ----
        public static Bitmap RenderBootBitmap240(Image src, bool addBanner)
        {
            const int tw = 240, th = 320;
            Bitmap bmp = new Bitmap(tw, th, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.FromArgb(14, 14, 22));
                double sr = src.Width / (double)src.Height;
                double dr = tw / (double)th;
                int cx, cy, cw, ch;
                if (sr > dr)
                {
                    cw = (int)Math.Round(src.Height * dr); ch = src.Height;
                    cx = (src.Width - cw) / 2; cy = 0;
                }
                else
                {
                    cw = src.Width; ch = (int)Math.Round(src.Width / dr);
                    cx = 0; cy = (int)((src.Height - ch) * 0.25);
                }
                g.DrawImage(src, new Rectangle(0, 0, tw, th), new Rectangle(cx, cy, cw, ch), GraphicsUnit.Pixel);
                if (addBanner)
                {
                    using (var br = new LinearGradientBrush(new Point(0, 278), new Point(0, 320),
                        Color.FromArgb(182, 18, 14, 30), Color.FromArgb(242, 10, 8, 18)))
                        g.FillRectangle(br, 0, 282, tw, 38);
                    using (var pen = new Pen(Color.FromArgb(230, 178, 102, 255), 2f))
                        g.DrawLine(pen, 0, 282, tw, 282);
                    using (var fnt = new Font("Segoe UI", 16f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.DrawString("HeiMao-UV32", fnt, Brushes.Black, new RectangleF(1, 285, tw, 34), sf);
                        g.DrawString("HeiMao-UV32", fnt, Brushes.White, new RectangleF(0, 284, tw, 34), sf);
                    }
                }
            }
            return bmp;
        }

        public static byte[] BitmapToHmp2(Bitmap bmp240)
        {
            const int W = 240, H = 320;
            Bitmap src = (bmp240.Width == W && bmp240.Height == H && bmp240.PixelFormat == PixelFormat.Format24bppRgb)
                ? bmp240 : RenderBootBitmap240(bmp240, false);
            try
            {
                var bd = src.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                byte[] raw = new byte[bd.Stride * H];
                Marshal.Copy(bd.Scan0, raw, 0, raw.Length);
                src.UnlockBits(bd);

                int n = W * H;
                byte[] R = new byte[n], G = new byte[n], B = new byte[n];
                int[] idxs = new int[n];
                for (int y = 0; y < H; y++)
                {
                    int row = y * bd.Stride;
                    for (int x = 0; x < W; x++)
                    {
                        int p = y * W + x;
                        B[p] = raw[row + x * 3];
                        G[p] = raw[row + x * 3 + 1];
                        R[p] = raw[row + x * 3 + 2];
                        idxs[p] = p;
                    }
                }

                // Median-cut adaptive 256-color palette
                var boxes = new List<int[]> { new int[] { 0, n } };
                while (boxes.Count < 256)
                {
                    int best = -1, bestScore = -1, bestAxis = 0;
                    for (int i = 0; i < boxes.Count; i++)
                    {
                        int st = boxes[i][0], cnt = boxes[i][1];
                        if (cnt < 2) continue;
                        int rMin = 255, rMax = 0, gMin = 255, gMax = 0, bMin = 255, bMax = 0;
                        for (int k = 0; k < cnt; k++)
                        {
                            int p = idxs[st + k];
                            if (R[p] < rMin) rMin = R[p]; if (R[p] > rMax) rMax = R[p];
                            if (G[p] < gMin) gMin = G[p]; if (G[p] > gMax) gMax = G[p];
                            if (B[p] < bMin) bMin = B[p]; if (B[p] > bMax) bMax = B[p];
                        }
                        int dr = rMax - rMin, dg = gMax - gMin, db = bMax - bMin;
                        int span = Math.Max(dr, Math.Max(dg, db));
                        int score = span * (int)Math.Sqrt(cnt);
                        if (span > 0 && score > bestScore)
                        {
                            bestScore = score; best = i;
                            bestAxis = (dg >= dr && dg >= db) ? 1 : (dr >= db ? 0 : 2);
                        }
                    }
                    if (best < 0) break;
                    int s0 = boxes[best][0], c0 = boxes[best][1];
                    byte[] ch = bestAxis == 0 ? R : bestAxis == 1 ? G : B;
                    Array.Sort(idxs, s0, c0, Comparer<int>.Create((a, b) => ch[a].CompareTo(ch[b])));
                    int mid = c0 / 2;
                    boxes[best][1] = mid;
                    boxes.Add(new int[] { s0 + mid, c0 - mid });
                }

                byte[] pal = new byte[512];
                byte[] pix = new byte[n];
                for (int ci = 0; ci < boxes.Count; ci++)
                {
                    int st = boxes[ci][0], cnt = boxes[ci][1];
                    long sr = 0, sg = 0, sb = 0;
                    for (int k = 0; k < cnt; k++)
                    {
                        int p = idxs[st + k];
                        sr += R[p]; sg += G[p]; sb += B[p];
                        pix[p] = (byte)ci;
                    }
                    int rr = (int)(sr / Math.Max(1, cnt));
                    int gg = (int)(sg / Math.Max(1, cnt));
                    int bb = (int)(sb / Math.Max(1, cnt));
                    int v565 = ((rr & 0xF8) << 8) | ((gg & 0xFC) << 3) | (bb >> 3);
                    pal[ci * 2] = (byte)((v565 >> 8) & 0xFF);
                    pal[ci * 2 + 1] = (byte)(v565 & 0xFF);
                }

                // PackBits RLE encode pix[76800]
                var rle = new MemoryStream(n);
                int idx = 0;
                while (idx < n)
                {
                    int run = 1;
                    while (idx + run < n && run < 129 && pix[idx + run] == pix[idx]) run++;
                    if (run >= 3)
                    {
                        rle.WriteByte((byte)(128 + (run - 2)));
                        rle.WriteByte(pix[idx]);
                        idx += run;
                    }
                    else
                    {
                        int litStart = idx;
                        int litLen = 0;
                        while (idx < n && litLen < 128)
                        {
                            int r2 = 1;
                            while (idx + r2 < n && r2 < 3 && pix[idx + r2] == pix[idx]) r2++;
                            if (r2 >= 3 && litLen > 0) break;
                            idx++; litLen++;
                        }
                        rle.WriteByte((byte)(litLen - 1));
                        rle.Write(pix, litStart, litLen);
                    }
                }
                byte[] rleBytes = rle.ToArray();
                byte[] outBuf = new byte[12 + 512 + rleBytes.Length];
                outBuf[0] = (byte)'H'; outBuf[1] = (byte)'M'; outBuf[2] = (byte)'P'; outBuf[3] = (byte)'2';
                outBuf[4] = W & 0xFF; outBuf[5] = W >> 8;
                outBuf[6] = H & 0xFF; outBuf[7] = H >> 8;
                Buffer.BlockCopy(BitConverter.GetBytes((uint)rleBytes.Length), 0, outBuf, 8, 4);
                Buffer.BlockCopy(pal, 0, outBuf, 12, 512);
                Buffer.BlockCopy(rleBytes, 0, outBuf, 524, rleBytes.Length);
                return outBuf;
            }
            finally { if (src != bmp240) src.Dispose(); }
        }

        // Ultra-fast LockBits decoder (< 1ms!) for HMP2 (240x320 RLE), HMP1 (120x160), and legacy RGB565
        public static Bitmap BootBlobToBitmap(byte[] data)
        {
            Bitmap bmp = new Bitmap(240, 320, PixelFormat.Format24bppRgb);
            if (data == null || data.Length < 16) return bmp;
            var bd = bmp.LockBits(new Rectangle(0, 0, 240, 320), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            byte[] dst = new byte[bd.Stride * 320];

            if (data[0] == 'H' && data[1] == 'M' && data[2] == 'P' && data[3] == '2' && data.Length >= 524)
            {
                byte[] palR = new byte[256], palG = new byte[256], palB = new byte[256];
                for (int i = 0; i < 256; i++)
                {
                    int v = (data[12 + i * 2] << 8) | data[12 + i * 2 + 1];
                    int r = (v >> 8) & 0xF8; palR[i] = (byte)(r | (r >> 5));
                    int g = (v >> 3) & 0xFC; palG[i] = (byte)(g | (g >> 6));
                    int b = (v << 3) & 0xF8; palB[i] = (byte)(b | (b >> 5));
                }
                int pos = 524, outPx = 0;
                while (pos < data.Length && outPx < 76800)
                {
                    byte c = data[pos++];
                    if (c < 128)
                    {
                        int cnt = c + 1;
                        while (cnt-- > 0 && pos < data.Length && outPx < 76800)
                        {
                            byte ci = data[pos++];
                            int y = outPx / 240, x = outPx % 240;
                            int o = y * bd.Stride + x * 3;
                            dst[o] = palB[ci]; dst[o + 1] = palG[ci]; dst[o + 2] = palR[ci];
                            outPx++;
                        }
                    }
                    else if (pos < data.Length)
                    {
                        int cnt = (c - 128) + 2;
                        byte ci = data[pos++];
                        byte bb = palB[ci], gg = palG[ci], rr = palR[ci];
                        while (cnt-- > 0 && outPx < 76800)
                        {
                            int y = outPx / 240, x = outPx % 240;
                            int o = y * bd.Stride + x * 3;
                            dst[o] = bb; dst[o + 1] = gg; dst[o + 2] = rr;
                            outPx++;
                        }
                    }
                }
            }
            else if (data[0] == 'H' && data[1] == 'M' && data[2] == 'P' && data[3] == '1' && data.Length >= 520 + 19200)
            {
                byte[] palR = new byte[256], palG = new byte[256], palB = new byte[256];
                for (int i = 0; i < 256; i++)
                {
                    int v = (data[8 + i * 2] << 8) | data[8 + i * 2 + 1];
                    int r = (v >> 8) & 0xF8; palR[i] = (byte)(r | (r >> 5));
                    int g = (v >> 3) & 0xFC; palG[i] = (byte)(g | (g >> 6));
                    int b = (v << 3) & 0xF8; palB[i] = (byte)(b | (b >> 5));
                }
                for (int y = 0; y < 160; y++)
                {
                    int d0 = (y * 2) * bd.Stride, d1 = (y * 2 + 1) * bd.Stride, sr = 520 + y * 120;
                    for (int x = 0; x < 120; x++)
                    {
                        byte ci = data[sr + x]; byte b = palB[ci], g = palG[ci], r = palR[ci]; int dx = x * 6;
                        dst[d0 + dx] = b; dst[d0 + dx + 1] = g; dst[d0 + dx + 2] = r;
                        dst[d0 + dx + 3] = b; dst[d0 + dx + 4] = g; dst[d0 + dx + 5] = r;
                        dst[d1 + dx] = b; dst[d1 + dx + 1] = g; dst[d1 + dx + 2] = r;
                        dst[d1 + dx + 3] = b; dst[d1 + dx + 4] = g; dst[d1 + dx + 5] = r;
                    }
                }
            }
            else if (data.Length >= 240 * 320 * 2)
            {
                int idx = 0;
                for (int y = 0; y < 320; y++)
                {
                    int row = y * bd.Stride;
                    for (int x = 0; x < 240; x++)
                    {
                        int v = (data[idx] << 8) | data[idx + 1]; idx += 2;
                        int r = (v >> 8) & 0xF8; r |= r >> 5;
                        int g = (v >> 3) & 0xFC; g |= g >> 6;
                        int b = (v << 3) & 0xF8; b |= b >> 5;
                        dst[row + x * 3] = (byte)b; dst[row + x * 3 + 1] = (byte)g; dst[row + x * 3 + 2] = (byte)r;
                    }
                }
            }
            Marshal.Copy(dst, 0, bd.Scan0, dst.Length);
            bmp.UnlockBits(bd);
            return bmp;
        }

        public static Bitmap RenderFullScreenTextPreview(string line1, string line2)
        {
            Bitmap bmp = new Bitmap(240, 320, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(10, 14, 24));
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                using (var p = new Pen(Color.FromArgb(80, 175, 255), 2))
                {
                    g.DrawLine(p, 40, 108, 200, 108);
                    g.DrawLine(p, 40, 206, 200, 206);
                }
                bool two = !string.IsNullOrWhiteSpace(line2);
                using (var f1 = new Font("Microsoft YaHei UI", 18f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var f2 = new Font("Microsoft YaHei UI", 14f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(string.IsNullOrWhiteSpace(line1) ? "呼号未填" : line1.Trim(),
                        f1, Brushes.White, new RectangleF(6, two ? 124 : 142, 228, 30), sf);
                    if (two)
                        using (var br = new SolidBrush(Color.FromArgb(80, 195, 255)))
                            g.DrawString(line2.Trim(), f2, br, new RectangleF(6, 160, 228, 28), sf);
                }
            }
            return bmp;
        }

        // ---- WAV / MP3 Decoder -> Anti-Aliased Blackman-Sinc Mono Float (8kHz or 16kHz) ----
        public static float[] LoadAudioMono8k(string filePath) { return LoadAudioMono(filePath, 8000); }
        public static float[] LoadAudioMono16k(string filePath) { return LoadAudioMono(filePath, 16000); }

        private static float[] LoadAudioMono(string filePath, int targetRate)
        {
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (ext == ".wav") return DecodeWavToMono(File.ReadAllBytes(filePath), targetRate);
            return DecodeViaMediaFoundationToMono(filePath, targetRate);
        }

        private static float[] DecodeWavToMono(byte[] raw, int targetRate)
        {
            if (raw.Length < 44 || Encoding.ASCII.GetString(raw, 0, 4) != "RIFF" || Encoding.ASCII.GetString(raw, 8, 4) != "WAVE")
                throw new InvalidDataException("不是有效的 RIFF WAV 文件");
            int pos = 12; ushort fmtTag = 1, channels = 1, bits = 16; int sampleRate = 8000; byte[] pcm = null;
            while (pos + 8 <= raw.Length)
            {
                string id = Encoding.ASCII.GetString(raw, pos, 4);
                int sz = BitConverter.ToInt32(raw, pos + 4); pos += 8;
                if (sz < 0 || pos + sz > raw.Length) sz = Math.Max(0, raw.Length - pos);
                if (id == "fmt " && sz >= 16)
                {
                    fmtTag = BitConverter.ToUInt16(raw, pos); channels = BitConverter.ToUInt16(raw, pos + 2);
                    sampleRate = BitConverter.ToInt32(raw, pos + 4); bits = BitConverter.ToUInt16(raw, pos + 14);
                }
                else if (id == "data") { pcm = new byte[sz]; Buffer.BlockCopy(raw, pos, pcm, 0, sz); }
                pos += sz + (sz & 1);
            }
            if (pcm == null || pcm.Length == 0) throw new InvalidDataException("WAV 中未找到音频数据块");
            if (fmtTag != 1 && fmtTag != 3) throw new InvalidDataException("仅支持 PCM / Float WAV 或 MP3/M4A");
            int bps = bits / 8, fb = bps * channels, frames = pcm.Length / fb;
            float[] mono = new float[frames];
            for (int i = 0; i < frames; i++)
            {
                float sum = 0;
                for (int ch = 0; ch < channels; ch++)
                {
                    int o = i * fb + ch * bps; float s = 0;
                    if (fmtTag == 3 && bits == 32) s = BitConverter.ToSingle(pcm, o);
                    else if (bits == 8) s = (pcm[o] - 128) / 128f;
                    else if (bits == 16) s = BitConverter.ToInt16(pcm, o) / 32768f;
                    else if (bits == 24) { int v = pcm[o] | (pcm[o + 1] << 8) | (pcm[o + 2] << 16); if ((v & 0x800000) != 0) v |= unchecked((int)0xFF000000); s = v / 8388608f; }
                    else if (bits == 32) s = BitConverter.ToInt32(pcm, o) / 2147483648f;
                    sum += s;
                }
                mono[i] = sum / channels;
            }
            return ResampleFiltered(mono, sampleRate, targetRate);
        }

        // High-quality Blackman-Windowed Sinc Anti-Aliasing Resampler (eliminates 4-24 kHz Nyquist foldback noise!)
        private static float[] ResampleFiltered(float[] src, int srcRate, int dstRate)
        {
            if (srcRate <= 0) srcRate = dstRate;
            if (srcRate == dstRate) return src;
            int outLen = (int)Math.Max(1, Math.Round(src.Length * (double)dstRate / srcRate));
            float[] dst = new float[outLen];
            double ratio = (double)srcRate / dstRate;
            if (ratio <= 1.0)
            {
                for (int i = 0; i < outLen; i++)
                {
                    double idx = i * ratio; int i0 = (int)idx, i1 = Math.Min(src.Length - 1, i0 + 1);
                    float frac = (float)(idx - i0);
                    dst[i] = src[i0] * (1f - frac) + src[i1] * frac;
                }
                return dst;
            }
            // Anti-aliasing FIR low-pass cutoff at 0.44 * dstRate (Nyquist = 0.50 * dstRate)
            double fc = 0.44 / ratio;
            int half = Math.Min(64, Math.Max(8, (int)Math.Ceiling(6.0 * ratio)));
            double invHalf = 1.0 / half;
            for (int i = 0; i < outLen; i++)
            {
                double center = i * ratio;
                int c0 = (int)Math.Floor(center);
                int kMin = Math.Max(0, c0 - half);
                int kMax = Math.Min(src.Length - 1, c0 + half);
                double acc = 0.0, wsum = 0.0;
                for (int k = kMin; k <= kMax; k++)
                {
                    double dx = k - center;
                    double u = dx * invHalf; // -1..+1
                    double win = 0.42 + 0.50 * Math.Cos(Math.PI * u) + 0.08 * Math.Cos(2.0 * Math.PI * u);
                    double x = 2.0 * Math.PI * fc * dx;
                    double sinc = Math.Abs(x) < 1e-7 ? 1.0 : Math.Sin(x) / x;
                    double w = sinc * win;
                    acc += src[k] * w;
                    wsum += w;
                }
                dst[i] = wsum > 1e-9 ? (float)(acc / wsum) : 0f;
            }
            return dst;
        }

        [DllImport("mfplat.dll", ExactSpelling = true)] private static extern int MFStartup(int version, int dwFlags);
        [DllImport("mfplat.dll", ExactSpelling = true)] private static extern int MFShutdown();
        [DllImport("mfplat.dll", ExactSpelling = true)] private static extern int MFCreateMediaType(out IMFMediaType ppMFType);
        [DllImport("mfreadwrite.dll", ExactSpelling = true, CharSet = CharSet.Unicode)] private static extern int MFCreateSourceReaderFromURL(string pwszURL, IntPtr pAttributes, out IMFSourceReader ppSourceReader);

        private static readonly Guid MF_MT_MAJOR_TYPE = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        private static readonly Guid MF_MT_SUBTYPE = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        private static readonly Guid MF_MT_AUDIO_NUM_CHANNELS = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a");
        private static readonly Guid MF_MT_AUDIO_SAMPLES_PER_SECOND = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
        private static readonly Guid MF_MT_AUDIO_BITS_PER_SAMPLE = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");
        private static readonly Guid MFMediaType_Audio = new Guid("73647561-0000-0010-8000-00AA00389B71");
        private static readonly Guid MFAudioFormat_PCM = new Guid("00000001-0000-0010-8000-00AA00389B71");

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3")]
        private interface IMFAttributes
        {
            int GetItem(ref Guid guidKey, IntPtr pValue); int GetItemType(ref Guid guidKey, out int pType);
            int CompareItem(ref Guid guidKey, IntPtr value, out bool pbResult); int Compare(IMFAttributes pTheirs, int matchType, out bool pbResult);
            int GetUINT32(ref Guid guidKey, out uint punValue); int GetUINT64(ref Guid guidKey, out ulong punValue);
            int GetDouble(ref Guid guidKey, out double pfValue); int GetGUID(ref Guid guidKey, out Guid pguidValue);
            int GetStringLength(ref Guid guidKey, out uint pcchLength); int GetString(ref Guid guidKey, StringBuilder pwszValue, uint cchBufSize, out uint pcchLength);
            int GetAllocatedString(ref Guid guidKey, out IntPtr ppwszValue, out uint pcchLength); int GetBlobSize(ref Guid guidKey, out uint pcbBlobSize);
            int GetBlob(ref Guid guidKey, byte[] pBuf, uint cbBufSize, out uint pcbBlobSize); int GetAllocatedBlob(ref Guid guidKey, out IntPtr ppBuf, out uint pcbSize);
            int GetUnknown(ref Guid guidKey, ref Guid riid, out IntPtr ppv); int SetItem(ref Guid guidKey, IntPtr value);
            int DeleteItem(ref Guid guidKey); int DeleteAllItems();
            int SetUINT32(ref Guid guidKey, uint unValue); int SetUINT64(ref Guid guidKey, ulong unValue);
            int SetDouble(ref Guid guidKey, double fValue); int SetGUID(ref Guid guidKey, ref Guid guidValue);
        }
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555")]
        private interface IMFMediaType : IMFAttributes { }
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("045FA593-8799-42b8-BC8D-8968C6453507")]
        private interface IMFMediaBuffer
        {
            int Lock(out IntPtr ppbBuffer, out uint pcbMaxLength, out uint pcbCurrentLength);
            int Unlock(); int GetCurrentLength(out uint pcbCurrentLength);
            int SetCurrentLength(uint cbCurrentLength); int GetMaxLength(out uint pcbMaxLength);
        }
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4")]
        private interface IMFSample : IMFAttributes
        {
            new int GetItem(ref Guid guidKey, IntPtr pValue); new int GetItemType(ref Guid guidKey, out int pType);
            new int CompareItem(ref Guid guidKey, IntPtr value, out bool pbResult); new int Compare(IMFAttributes pTheirs, int matchType, out bool pbResult);
            new int GetUINT32(ref Guid guidKey, out uint punValue); new int GetUINT64(ref Guid guidKey, out ulong punValue);
            new int GetDouble(ref Guid guidKey, out double pfValue); new int GetGUID(ref Guid guidKey, out Guid pguidValue);
            new int GetStringLength(ref Guid guidKey, out uint pcchLength); new int GetString(ref Guid guidKey, StringBuilder pwszValue, uint cchBufSize, out uint pcchLength);
            new int GetAllocatedString(ref Guid guidKey, out IntPtr ppwszValue, out uint pcchLength); new int GetBlobSize(ref Guid guidKey, out uint pcbBlobSize);
            new int GetBlob(ref Guid guidKey, byte[] pBuf, uint cbBufSize, out uint pcbBlobSize); new int GetAllocatedBlob(ref Guid guidKey, out IntPtr ppBuf, out uint pcbSize);
            new int GetUnknown(ref Guid guidKey, ref Guid riid, out IntPtr ppv); new int SetItem(ref Guid guidKey, IntPtr value);
            new int DeleteItem(ref Guid guidKey); new int DeleteAllItems();
            new int SetUINT32(ref Guid guidKey, uint unValue); new int SetUINT64(ref Guid guidKey, ulong unValue);
            new int SetDouble(ref Guid guidKey, double fValue); new int SetGUID(ref Guid guidKey, ref Guid guidValue);
            int SetString(ref Guid guidKey, [MarshalAs(UnmanagedType.LPWStr)] string wszValue); int SetBlob(ref Guid guidKey, byte[] pBuf, uint cbBufSize);
            int SetUnknown(ref Guid guidKey, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown); int LockStore(); int UnlockStore();
            int GetCount(out uint pcItems); int GetItemByIndex(uint unIndex, out Guid pguidKey, IntPtr pValue); int CopyAllItems(IMFAttributes pDest);
            int GetSampleFlags(out uint pdwSampleFlags); int SetSampleFlags(uint dwSampleFlags);
            int GetSampleTime(out long phnsSampleTime); int SetSampleTime(long hnsSampleTime);
            int GetSampleDuration(out long phnsSampleDuration); int SetSampleDuration(long hnsSampleDuration);
            int GetBufferCount(out uint pdwBufferCount); int GetBufferByIndex(uint dwIndex, out IMFMediaBuffer ppBuffer);
            int ConvertToContiguousBuffer(out IMFMediaBuffer ppBuffer);
        }
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993")]
        private interface IMFSourceReader
        {
            int GetStreamSelection(uint dwStreamIndex, out bool pfSelected); int SetStreamSelection(uint dwStreamIndex, bool fSelected);
            int GetNativeMediaType(uint dwStreamIndex, uint dwMediaTypeIndex, out IMFMediaType ppMediaType);
            int GetCurrentMediaType(uint dwStreamIndex, out IMFMediaType ppMediaType);
            int SetCurrentMediaType(uint dwStreamIndex, IntPtr pdwReserved, IMFMediaType pMediaType);
            int SetCurrentPosition(ref Guid guidTimeFormat, IntPtr varPosition);
            int ReadSample(uint dwStreamIndex, uint dwControlFlags, out uint pdwActualStreamIndex, out uint pdwStreamFlags, out long pllTimestamp, out IMFSample ppSample);
        }

        private static float[] DecodeViaMediaFoundationToMono(string path, int targetRate)
        {
            if (MFStartup(0x00020070, 0) < 0) throw new IOException("无法初始化 Media Foundation");
            IMFSourceReader reader = null; IMFMediaType reqType = null; IMFMediaType curType = null;
            try
            {
                if (MFCreateSourceReaderFromURL(path, IntPtr.Zero, out reader) < 0 || reader == null)
                    throw new IOException("无法读取音频文件，请确认格式为 MP3 / WAV / M4A / WMA");
                const uint FIRST_AUDIO = 0xFFFFFFFD;
                reader.SetStreamSelection(0xFFFFFFFE, false); reader.SetStreamSelection(FIRST_AUDIO, true);
                MFCreateMediaType(out reqType);
                Guid major = MF_MT_MAJOR_TYPE, sub = MF_MT_SUBTYPE, aud = MFMediaType_Audio, pcm = MFAudioFormat_PCM, kBits = MF_MT_AUDIO_BITS_PER_SAMPLE;
                reqType.SetGUID(ref major, ref aud); reqType.SetGUID(ref sub, ref pcm); reqType.SetUINT32(ref kBits, 16);
                if (reader.SetCurrentMediaType(FIRST_AUDIO, IntPtr.Zero, reqType) < 0) throw new IOException("解码失败，请尝试转为 WAV");
                reader.GetCurrentMediaType(FIRST_AUDIO, out curType);
                Guid kCh = MF_MT_AUDIO_NUM_CHANNELS, kSr = MF_MT_AUDIO_SAMPLES_PER_SECOND;
                uint ch = 1, sr = 44100; curType.GetUINT32(ref kCh, out ch); curType.GetUINT32(ref kSr, out sr);
                if (ch < 1) ch = 1; if (sr < 4000) sr = 44100;
                var pcmBytes = new MemoryStream();
                int maxBytes = (int)(sr * ch * 2 * 25);
                while (pcmBytes.Length < maxBytes)
                {
                    uint act, flags; long ts; IMFSample sample;
                    if (reader.ReadSample(FIRST_AUDIO, 0, out act, out flags, out ts, out sample) < 0 || (flags & 2) != 0) break;
                    if (sample == null) continue;
                    try
                    {
                        IMFMediaBuffer buf; sample.ConvertToContiguousBuffer(out buf);
                        if (buf != null)
                        {
                            try
                            {
                                IntPtr ptr; uint maxL, curL;
                                if (buf.Lock(out ptr, out maxL, out curL) >= 0 && curL > 0)
                                {
                                    byte[] chunk = new byte[curL]; Marshal.Copy(ptr, chunk, 0, (int)curL);
                                    pcmBytes.Write(chunk, 0, chunk.Length); buf.Unlock();
                                }
                            }
                            finally { Marshal.ReleaseComObject(buf); }
                        }
                    }
                    finally { Marshal.ReleaseComObject(sample); }
                }
                byte[] raw = pcmBytes.ToArray();
                int frames = raw.Length / (int)(ch * 2);
                if (frames == 0) throw new InvalidDataException("音频解码为空");
                float[] mono = new float[frames];
                for (int i = 0; i < frames; i++)
                {
                    float s = 0;
                    for (int c = 0; c < ch; c++) s += BitConverter.ToInt16(raw, (i * (int)ch + c) * 2) / 32768f;
                    mono[i] = s / ch;
                }
                return ResampleFiltered(mono, (int)sr, targetRate);
            }
            finally
            {
                if (curType != null) Marshal.ReleaseComObject(curType);
                if (reqType != null) Marshal.ReleaseComObject(reqType);
                if (reader != null) Marshal.ReleaseComObject(reader);
                MFShutdown();
            }
        }

        // ---- HMR3: 3-Voice 166fps (6ms) McAulay-Quatieri Continuous Sinusoidal Tracking ----
        private static void Fft512(double[] re, double[] im)
        {
            const int N = 512; int j = 0;
            for (int i = 1; i < N; i++)
            {
                int bit = N >> 1; for (; (j & bit) != 0; bit >>= 1) j ^= bit; j ^= bit;
                if (i < j) { double tr = re[i]; re[i] = re[j]; re[j] = tr; double ti = im[i]; im[i] = im[j]; im[j] = ti; }
            }
            for (int len = 2; len <= N; len <<= 1)
            {
                double ang = -2.0 * Math.PI / len, wlenR = Math.Cos(ang), wlenI = Math.Sin(ang);
                for (int i = 0; i < N; i += len)
                {
                    double wR = 1.0, wI = 0.0; int half = len >> 1;
                    for (int k = 0; k < half; k++)
                    {
                        double uR = re[i + k], uI = im[i + k];
                        double vR = re[i + k + half] * wR - im[i + k + half] * wI;
                        double vI = re[i + k + half] * wI + im[i + k + half] * wR;
                        re[i + k] = uR + vR; im[i + k] = uI + vI;
                        re[i + k + half] = uR - vR; im[i + k + half] = uI - vI;
                        double nwR = wR * wlenR - wI * wlenI; wI = wR * wlenI + wI * wlenR; wR = nwR;
                    }
                }
            }
        }

        private static double InterpPeakHz512(double[] mag, int b)
        {
            double delta = 0.0;
            if (b > 1 && b + 1 < mag.Length)
            {
                double denom = mag[b - 1] - 2.0 * mag[b] + mag[b + 1];
                if (Math.Abs(denom) > 1e-9) delta = 0.5 * (mag[b - 1] - mag[b + 1]) / denom;
                if (delta < -0.5) delta = -0.5; if (delta > 0.5) delta = 0.5;
            }
            return (b + delta) * (8000.0 / 512.0);
        }

        private static double SnapSemitone(double hz)
        {
            if (hz < 65.0) return 0.0;
            double midi = Math.Round(69.0 + 12.0 * Math.Log(hz / 440.0) / Math.Log(2.0));
            return 440.0 * Math.Pow(2.0, (midi - 69.0) / 12.0);
        }

        private static double AWeight(double hz)
        {
            // Gentle perceptual curve boosting 400..2600 Hz melody/voice clarity
            if (hz < 180) return 0.65;
            if (hz < 400) return 0.85;
            if (hz <= 2600) return 1.15;
            return 0.72;
        }

        public static byte[] ConvertMono8kSliceToHmr3(float[] mono8k, double startSec, double endSec, bool snapNotes, out int frameCount, out int frameMs)
        {
            frameMs = 12; // 83.3 fps steady dual-sine tracking (zero 6ms warble, 0% SPI timing drift!)
            const int HOP = 96; // 12 ms @ 8000 Hz
            const int WIN = 512;
            const int MAX_FRAMES = 200; // 2.40 seconds

            int s0 = Math.Max(0, Math.Min(mono8k.Length - 1, (int)Math.Round(startSec * 8000.0)));
            int s1 = Math.Max(s0 + HOP, Math.Min(mono8k.Length - 1, (int)Math.Round(endSec * 8000.0)));
            float peak = 0f;
            for (int i = s0; i <= s1; i++) peak = Math.Max(peak, Math.Abs(mono8k[i]));
            if (peak < 1e-5f) throw new InvalidDataException("所选音频区间为静音，请拖动波形选区");
            float invPeak = 1f / peak;

            while (s0 < s1 && Math.Abs(mono8k[s0]) * invPeak < 0.03f) s0++;
            while (s1 > s0 && Math.Abs(mono8k[s1]) * invPeak < 0.03f) s1--;
            int len = Math.Min(s1 - s0 + 1, MAX_FRAMES * HOP);
            frameCount = Math.Max(1, Math.Min(MAX_FRAMES, (len + HOP - 1) / HOP));

            double[] re = new double[WIN], im = new double[WIN], mag = new double[WIN / 2];
            double[] hann = new double[384];
            for (int i = 0; i < 384; i++) hann[i] = 0.5 * (1.0 - Math.Cos(2.0 * Math.PI * i / 383.0));

            double[] tr1F = new double[frameCount], tr1M = new double[frameCount];
            double[] tr2F = new double[frameCount], tr2M = new double[frameCount];
            double maxM = 1e-9;
            double curF1 = 0, curF2 = 0;

            for (int f = 0; f < frameCount; f++)
            {
                int start = s0 + f * HOP - 192;
                for (int i = 0; i < WIN; i++)
                {
                    if (i < 384)
                    {
                        int idx = start + i;
                        re[i] = ((idx >= s0 && idx <= s1) ? (mono8k[idx] * invPeak) : 0.0) * hann[i];
                    }
                    else re[i] = 0.0;
                    im[i] = 0.0;
                }
                Fft512(re, im);
                for (int b = 0; b < WIN / 2; b++)
                    mag[b] = Math.Sqrt(re[b] * re[b] + im[b] * im[b]) * AWeight(b * 15.625);

                // Collect well-separated peaks in 280..3000 Hz (pure BK4819 passband)
                var peaks = new List<Tuple<double, double>>();
                for (int b = 18; b <= 192; b++)
                {
                    if (mag[b] > mag[b - 1] && mag[b] >= mag[b + 1])
                    {
                        // Mild Harmonic Product boost so fundamental wins over overtones
                        double hps = mag[b];
                        if (b * 2 < WIN / 2) hps += 0.30 * mag[b * 2];
                        peaks.Add(Tuple.Create(InterpPeakHz512(mag, b), hps));
                    }
                }
                peaks.Sort((a, b) => b.Item2.CompareTo(a.Item2));
                var top = new List<Tuple<double, double>>();
                foreach (var pk in peaks)
                {
                    bool far = true;
                    foreach (var ex in top) if (Math.Abs(ex.Item1 - pk.Item1) < 90.0) { far = false; break; }
                    if (far) top.Add(pk);
                    if (top.Count >= 2) break;
                }

                double nf1 = 0, nm1 = 0, nf2 = 0, nm2 = 0;
                if (top.Count >= 1)
                {
                    var p0 = top[0];
                    var p1 = top.Count >= 2 ? top[1] : Tuple.Create(0.0, 0.0);
                    if (curF1 > 0 && curF2 > 0 && p1.Item2 > p0.Item2 * 0.30)
                    {
                        double costKeep = Math.Abs(p0.Item1 - curF1) + Math.Abs(p1.Item1 - curF2);
                        double costSwap = Math.Abs(p0.Item1 - curF2) + Math.Abs(p1.Item1 - curF1);
                        if (costSwap < costKeep) { var tmp = p0; p0 = p1; p1 = tmp; }
                    }
                    if (p0.Item2 > 0) { nf1 = p0.Item1; nm1 = p0.Item2; }
                    if (p1.Item2 > nm1 * 0.32) { nf2 = p1.Item1; nm2 = p1.Item2; }
                }

                tr1F[f] = nf1; tr1M[f] = nm1;
                tr2F[f] = nf2; tr2M[f] = nm2;
                if (nm1 > maxM) maxM = nm1; if (nm2 > maxM) maxM = nm2;
                curF1 = nm1 > maxM * 0.12 ? nf1 : 0;
                curF2 = nm2 > maxM * 0.12 ? nf2 : 0;
            }

            // 3-frame median pitch smoothing to eliminate single-frame octave glitches
            double[] sm1F = new double[frameCount], sm2F = new double[frameCount];
            for (int f = 0; f < frameCount; f++)
            {
                double a = tr1F[Math.Max(0, f - 1)], b = tr1F[f], c = tr1F[Math.Min(frameCount - 1, f + 1)];
                double m1 = (a > 0 && b > 0 && c > 0) ? Math.Max(Math.Min(a, b), Math.Min(Math.Max(a, b), c)) : b;
                double a2 = tr2F[Math.Max(0, f - 1)], b2 = tr2F[f], c2 = tr2F[Math.Min(frameCount - 1, f + 1)];
                double m2 = (a2 > 0 && b2 > 0 && c2 > 0) ? Math.Max(Math.Min(a2, b2), Math.Min(Math.Max(a2, b2), c2)) : b2;
                sm1F[f] = snapNotes ? SnapSemitone(m1) : m1;
                sm2F[f] = snapNotes ? SnapSemitone(m2) : m2;
            }

            // Pack HMR3 (12 B header + frameCount * 8 B payload; strict FM linear gain cap a1+a2 <= 90!)
            byte[] buf = new byte[12 + frameCount * 8];
            buf[0] = (byte)'H'; buf[1] = (byte)'M'; buf[2] = (byte)'R'; buf[3] = (byte)'3';
            buf[4] = (byte)(frameCount & 0xFF); buf[5] = (byte)(frameCount >> 8);
            buf[6] = (byte)(frameMs & 0xFF); buf[7] = (byte)(frameMs >> 8);

            double smA1 = 0, smA2 = 0;
            for (int f = 0; f < frameCount; f++)
            {
                int o = 12 + f * 8;
                double r1 = tr1M[f] / maxM, r2 = tr2M[f] / maxM;
                double tA1 = r1 < 0.09 ? 0 : Math.Min(74, Math.Max(22, Math.Pow(r1, 0.65) * 74));
                double tA2 = r2 < 0.14 ? 0 : Math.Min(34, Math.Max(12, Math.Pow(r2, 0.70) * 34));
                smA1 = tA1 > smA1 ? smA1 * 0.25 + tA1 * 0.75 : smA1 * 0.50 + tA1 * 0.50;
                smA2 = tA2 > smA2 ? smA2 * 0.25 + tA2 * 0.75 : smA2 * 0.50 + tA2 * 0.50;

                int a1 = smA1 < 14 ? 0 : Math.Min(74, (int)Math.Round(smA1));
                int a2 = smA2 < 10 ? 0 : Math.Min(34, (int)Math.Round(smA2));
                if (a1 + a2 > 90) { int excess = a1 + a2 - 90; a2 = Math.Max(0, a2 - excess); }
                ushort reg1 = (a1 > 0 && sm1F[f] >= 260) ? (ushort)Math.Min(65535, Math.Round(sm1F[f] * 10.3244)) : (ushort)0;
                ushort reg2 = (a2 > 0 && sm2F[f] >= 260) ? (ushort)Math.Min(65535, Math.Round(sm2F[f] * 10.3244)) : (ushort)0;

                buf[o] = (byte)(reg1 & 0xFF); buf[o + 1] = (byte)(reg1 >> 8);
                buf[o + 2] = (byte)(reg2 & 0xFF); buf[o + 3] = (byte)(reg2 >> 8);
                buf[o + 4] = 0; buf[o + 5] = 0; // Leave Reg 0x07 CTCSS channel clean!
                buf[o + 6] = (byte)a1; buf[o + 7] = (byte)a2;
            }
            ushort crc = RadioProtocol.Crc16X(buf, 12, frameCount * 8);
            buf[10] = (byte)(crc & 0xFF); buf[11] = (byte)(crc >> 8);
            return buf;
        }

        // ---- Direct Standard MIDI (.mid) -> 3-Voice Studio-Pure HMR3 Converter ----
        public static byte[] LoadMidiToHmr3(string path, out int frameCount, out int frameMs)
        {
            frameMs = 6;
            byte[] d = File.ReadAllBytes(path);
            if (d.Length < 14 || Encoding.ASCII.GetString(d, 0, 4) != "MThd")
                throw new InvalidDataException("不是有效的标准 MIDI (.mid) 文件");
            int tracks = (d[10] << 8) | d[11];
            int division = (d[12] << 8) | d[13];
            if (division <= 0) division = 480;

            var events = new List<Tuple<long, int, int, bool>>(); // tick, note, vel, isOn
            double usPerQuarter = 500000.0;
            int pos = 14;
            for (int t = 0; t < tracks && pos + 8 <= d.Length; t++)
            {
                string id = Encoding.ASCII.GetString(d, pos, 4);
                int len = (d[pos + 4] << 24) | (d[pos + 5] << 16) | (d[pos + 6] << 8) | d[pos + 7];
                pos += 8;
                int end = Math.Min(d.Length, pos + len);
                if (id != "MTrk") { pos = end; continue; }
                long tick = 0; byte run = 0;
                while (pos < end)
                {
                    long delta = 0;
                    while (pos < end) { byte b = d[pos++]; delta = (delta << 7) | (uint)(b & 0x7F); if ((b & 0x80) == 0) break; }
                    tick += delta;
                    if (pos >= end) break;
                    byte st = d[pos];
                    if ((st & 0x80) != 0) { run = st; pos++; } else st = run;
                    int type = st & 0xF0;
                    int ch = st & 0x0F;
                    if (type == 0x90 || type == 0x80)
                    {
                        if (pos + 2 > end) break;
                        int note = d[pos++], vel = d[pos++];
                        if (ch != 9) // skip percussion channel 10
                            events.Add(Tuple.Create(tick, note, vel, type == 0x90 && vel > 0));
                    }
                    else if (type == 0xA0 || type == 0xB0 || type == 0xE0) pos += 2;
                    else if (type == 0xC0 || type == 0xD0) pos += 1;
                    else if (st == 0xFF && pos + 1 < end)
                    {
                        byte mtype = d[pos++];
                        int mlen = 0; while (pos < end) { byte b = d[pos++]; mlen = (mlen << 7) | (b & 0x7F); if ((b & 0x80) == 0) break; }
                        if (mtype == 0x51 && mlen == 3 && pos + 3 <= end)
                            usPerQuarter = (d[pos] << 16) | (d[pos + 1] << 8) | d[pos + 2];
                        pos += mlen;
                    }
                    else if (st == 0xF0 || st == 0xF7)
                    {
                        int slen = 0; while (pos < end) { byte b = d[pos++]; slen = (slen << 7) | (b & 0x7F); if ((b & 0x80) == 0) break; }
                        pos += slen;
                    }
                }
                pos = end;
            }
            if (events.Count == 0) throw new InvalidDataException("MIDI 中未找到音符轨");
            events.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            long firstTick = events[0].Item1;
            double msPerTick = (usPerQuarter / 1000.0) / division;
            double durMs = Math.Min(2400.0, Math.Max(300.0, (events[events.Count - 1].Item1 - firstTick) * msPerTick + 120.0));
            frameCount = Math.Max(1, Math.Min(400, (int)Math.Ceiling(durMs / frameMs)));

            byte[] buf = new byte[12 + frameCount * 8];
            buf[0] = (byte)'H'; buf[1] = (byte)'M'; buf[2] = (byte)'R'; buf[3] = (byte)'3';
            buf[4] = (byte)(frameCount & 0xFF); buf[5] = (byte)(frameCount >> 8);
            buf[6] = (byte)(frameMs & 0xFF); buf[7] = (byte)(frameMs >> 8);

            var active = new HashSet<int>();
            int ei = 0;
            for (int f = 0; f < frameCount; f++)
            {
                double curMs = f * frameMs;
                while (ei < events.Count && (events[ei].Item1 - firstTick) * msPerTick <= curMs)
                {
                    if (events[ei].Item4) active.Add(events[ei].Item2);
                    else active.Remove(events[ei].Item2);
                    ei++;
                }
                var sorted = new List<int>(active);
                sorted.Sort(); sorted.Reverse(); // highest melody note first!
                double hz1 = 0, hz2 = 0, hz3 = 0;
                foreach (int n in sorted)
                {
                    double hz = 440.0 * Math.Pow(2.0, (n - 69.0) / 12.0);
                    if (hz >= 250 && hz <= 3300)
                    {
                        if (hz1 == 0) hz1 = hz;
                        else if (hz2 == 0) hz2 = hz;
                    }
                    else if (hz >= 70 && hz <= 385 && hz3 == 0) hz3 = hz;
                }
                if (hz3 == 0 && sorted.Count >= 3)
                {
                    double lowHz = 440.0 * Math.Pow(2.0, (sorted[sorted.Count - 1] - 69.0) / 12.0);
                    if (lowHz >= 70 && lowHz <= 385) hz3 = lowHz;
                }
                int o = 12 + f * 8;
                ushort r1 = hz1 > 0 ? (ushort)Math.Min(65535, Math.Round(hz1 * 10.3244)) : (ushort)0;
                ushort r2 = hz2 > 0 ? (ushort)Math.Min(65535, Math.Round(hz2 * 10.3244)) : (ushort)0;
                ushort r3 = hz3 > 0 ? (ushort)Math.Min(8191, Math.Round(hz3 * 20.6488)) : (ushort)0;
                buf[o] = (byte)(r1 & 0xFF); buf[o + 1] = (byte)(r1 >> 8);
                buf[o + 2] = (byte)(r2 & 0xFF); buf[o + 3] = (byte)(r2 >> 8);
                buf[o + 4] = (byte)(r3 & 0xFF); buf[o + 5] = (byte)(r3 >> 8);
                buf[o + 6] = hz1 > 0 ? (byte)78 : (byte)0;
                buf[o + 7] = hz2 > 0 ? (byte)54 : (byte)0;
            }
            ushort crc = RadioProtocol.Crc16X(buf, 12, frameCount * 8);
            buf[10] = (byte)(crc & 0xFF); buf[11] = (byte)(crc >> 8);
            return buf;
        }

        public static byte[] NotesToHmr3(NoteDef[] notes, out int frameCount, out int frameMs)
        {
            frameMs = 6;
            var frames = new List<byte[]>();
            foreach (var n in notes)
            {
                int cnt = Math.Max(1, (int)Math.Round(n.Ms / 6.0));
                ushort reg = n.Hz >= 150 ? (ushort)Math.Min(65535, Math.Round(n.Hz * 10.3244)) : (ushort)0;
                byte amp = n.Hz >= 150 ? (byte)78 : (byte)0;
                for (int i = 0; i < cnt && frames.Count < 400; i++)
                    frames.Add(new byte[] { (byte)(reg & 0xFF), (byte)(reg >> 8), 0, 0, 0, 0, amp, 0 });
            }
            frameCount = Math.Max(1, frames.Count);
            byte[] buf = new byte[12 + frameCount * 8];
            buf[0] = (byte)'H'; buf[1] = (byte)'M'; buf[2] = (byte)'R'; buf[3] = (byte)'3';
            buf[4] = (byte)(frameCount & 0xFF); buf[5] = (byte)(frameCount >> 8);
            buf[6] = (byte)(frameMs & 0xFF); buf[7] = (byte)(frameMs >> 8);
            for (int i = 0; i < frames.Count; i++) Buffer.BlockCopy(frames[i], 0, buf, 12 + i * 8, 8);
            ushort crc = RadioProtocol.Crc16X(buf, 12, frameCount * 8);
            buf[10] = (byte)(crc & 0xFF); buf[11] = (byte)(crc >> 8);
            return buf;
        }

        // ---- 100% Non-Blocking Async PC Audio Preview (Supports HMR3 3-voice + HMRG + Notes) ----
        private static readonly object _playLock = new object();
        private static SoundPlayer _activePlayer;
        private static MemoryStream _activeStream;

        private static void PlayPcm16Async(short[] pcm, int sampleRate)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    var ms = new MemoryStream();
                    using (var bw = new BinaryWriter(ms, Encoding.ASCII, true))
                    {
                        int dataLen = pcm.Length * 2;
                        bw.Write(Encoding.ASCII.GetBytes("RIFF")); bw.Write(36 + dataLen);
                        bw.Write(Encoding.ASCII.GetBytes("WAVE")); bw.Write(Encoding.ASCII.GetBytes("fmt "));
                        bw.Write(16); bw.Write((short)1); bw.Write((short)1);
                        bw.Write(sampleRate); bw.Write(sampleRate * 2); bw.Write((short)2); bw.Write((short)16);
                        bw.Write(Encoding.ASCII.GetBytes("data")); bw.Write(dataLen);
                        for (int i = 0; i < pcm.Length; i++) bw.Write(pcm[i]);
                    }
                    ms.Position = 0;
                    lock (_playLock)
                    {
                        try { if (_activePlayer != null) { _activePlayer.Stop(); _activePlayer.Dispose(); } } catch { }
                        try { if (_activeStream != null) _activeStream.Dispose(); } catch { }
                        _activeStream = ms; _activePlayer = new SoundPlayer(ms); _activePlayer.Play();
                    }
                }
                catch { }
            });
        }

        public static void PlayNotesAsync(NoteDef[] notes)
        {
            if (notes == null || notes.Length == 0) return;
            const int sr = 16000;
            var samples = new List<short>();
            foreach (var n in notes)
            {
                int cnt = sr * Math.Max(10, Math.Min(600, (int)n.Ms)) / 1000;
                for (int i = 0; i < cnt; i++)
                {
                    double env = i < 40 ? i / 40.0 : (i > cnt - 40 ? (cnt - i) / 40.0 : 1.0);
                    double v = n.Hz > 0 ? Math.Sin(2.0 * Math.PI * n.Hz * i / sr) * 0.45 * env : 0.0;
                    samples.Add((short)(v * 32767));
                }
            }
            PlayPcm16Async(samples.ToArray(), sr);
        }

        public static void PlayHmrAsync(byte[] hmrg)
        {
            if (hmrg == null || hmrg.Length < 18) return;
            bool v3 = hmrg[0] == 'H' && hmrg[1] == 'M' && hmrg[2] == 'R' && hmrg[3] == '3';
            bool v2 = hmrg[0] == 'H' && hmrg[1] == 'M' && hmrg[2] == 'R' && hmrg[3] == 'G';
            if (!v3 && !v2) return;
            int nf = hmrg[4] | (hmrg[5] << 8), fms = hmrg[6] | (hmrg[7] << 8), stride = v3 ? 8 : 6;
            const int sr = 16000; int spf = sr * fms / 1000;
            short[] pcm = new short[nf * spf];
            double ph1 = 0, ph2 = 0, ph3 = 0, cA1 = 0, cA2 = 0, cA3 = 0;
            for (int f = 0; f < nf; f++)
            {
                int o = 12 + f * stride;
                if (o + stride > hmrg.Length) break;
                double hz1 = (hmrg[o] | (hmrg[o + 1] << 8)) / 10.3244;
                double hz2 = (hmrg[o + 2] | (hmrg[o + 3] << 8)) / 10.3244;
                double hz3 = v3 ? ((hmrg[o + 4] | (hmrg[o + 5] << 8)) / 20.6488) : 0;
                double tA1 = (hmrg[o + (v3 ? 6 : 4)] & 0x7F) / 127.0 * 0.45;
                double tA2 = (hmrg[o + (v3 ? 7 : 5)] & 0x7F) / 127.0 * 0.35;
                double tA3 = hz3 > 50 ? 0.24 : 0.0;
                double d1 = 2.0 * Math.PI * hz1 / sr, d2 = 2.0 * Math.PI * hz2 / sr, d3 = 2.0 * Math.PI * hz3 / sr;
                for (int i = 0; i < spf; i++)
                {
                    cA1 += (tA1 - cA1) * 0.12; cA2 += (tA2 - cA2) * 0.12; cA3 += (tA3 - cA3) * 0.12;
                    double s = (cA1 > 0.001 ? Math.Sin(ph1) * cA1 : 0) + (cA2 > 0.001 ? Math.Sin(ph2) * cA2 : 0) + (cA3 > 0.001 ? Math.Sin(ph3) * cA3 : 0);
                    ph1 += d1; ph2 += d2; ph3 += d3;
                    if (s > 0.95) s = 0.95; if (s < -0.95) s = -0.95;
                    pcm[f * spf + i] = (short)(s * 32767);
                }
            }
            PlayPcm16Async(pcm, sr);
        }

        public static void PlayFloatSliceAsync(float[] mono8k, double startSec, double endSec)
        {
            if (mono8k == null || mono8k.Length == 0) return;
            int s0 = Math.Max(0, Math.Min(mono8k.Length - 1, (int)(startSec * 8000.0)));
            int s1 = Math.Max(s0 + 1, Math.Min(mono8k.Length, (int)(endSec * 8000.0)));
            int n = Math.Min(s1 - s0, 8000 * 5);
            short[] pcm = new short[n];
            for (int i = 0; i < n; i++) pcm[i] = (short)(Math.Max(-0.95f, Math.Min(0.95f, mono8k[s0 + i])) * 32767);
            PlayPcm16Async(pcm, 8000);
        }

        // ---- HMBA v2: Exact UV-32 Hardware-Aligned 16 kHz 4-bit IMA-ADPCM Boot Audio (96 kHz PWM DAC!) ----
        private static readonly int[] ImaStep = { 7,8,9,10,11,12,13,14,16,17,19,21,23,25,28,31,34,37,41,45,50,55,60,66,73,80,88,97,107,118,130,143,157,173,190,209,230,253,279,307,337,371,408,449,494,544,598,658,724,796,876,963,1060,1166,1282,1411,1552,1707,1878,2066,2272,2499,2749,3024,3327,3660,4026,4428,4871,5358,5894,6484,7132,7845,8630,9493,10442,11487,12635,13899,15289,16818,18500,20350,22385,24623,27086,29794,32767 };
        private static readonly int[] ImaIdx = { -1, -1, -1, -1, 2, 4, 6, 8 };

        public static byte[] BuildHmbaBootAudio16k(float[] mono16k, double startSec, double endSec, out int sampleCount)
        {
            if (mono16k == null || mono16k.Length < 800) throw new InvalidDataException("音频太短或为空");
            int s0 = Math.Max(0, Math.Min(mono16k.Length - 1, (int)Math.Round(startSec * 16000.0)));
            int s1 = Math.Max(s0 + 800, Math.Min(mono16k.Length, (int)Math.Round(endSec * 16000.0)));
            int n = Math.Min(72000, s1 - s0); // Up to 4.50s @ 16 kHz = 36,000 bytes 4-bit ADPCM!
            if (n < 800) throw new InvalidDataException("截取片段至少需 0.1 秒");

            double dc = 0;
            for (int i = 0; i < n; i++) dc += mono16k[s0 + i];
            dc /= n;
            double peak = 0.001;
            for (int i = 0; i < n; i++)
            {
                double a = Math.Abs(mono16k[s0 + i] - dc);
                if (a > peak) peak = a;
            }
            double gain = 29000.0 / peak; // Clean 88% full-scale headroom -> loud, broadcast-clear, zero clipping

            int byteLen = (n + 1) / 2;
            byte[] blob = new byte[16 + byteLen];
            blob[0] = (byte)'H'; blob[1] = (byte)'M'; blob[2] = (byte)'B'; blob[3] = (byte)'A';
            blob[4] = 0x80; blob[5] = 0x3E; // 16000 Hz LE
            blob[6] = 4; blob[7] = 1;       // 4-bit IMA-ADPCM mono
            Buffer.BlockCopy(BitConverter.GetBytes((uint)n), 0, blob, 8, 4);

            int pred = 0, idx = 0;
            for (int i = 0; i < n; i++)
            {
                int target = (int)Math.Max(-32768, Math.Min(32767, Math.Round((mono16k[s0 + i] - dc) * gain)));
                int diff = target - pred;
                int code = 0;
                if (diff < 0) { code = 8; diff = -diff; }
                int step = ImaStep[idx];
                int dq = step >> 3;
                if (diff >= step) { code |= 4; diff -= step; dq += step; }
                step >>= 1;
                if (diff >= step) { code |= 2; diff -= step; dq += step; }
                step >>= 1;
                if (diff >= step) { code |= 1; dq += step; }
                pred += (code & 8) != 0 ? -dq : dq;
                if (pred > 32767) pred = 32767;
                if (pred < -32768) pred = -32768;
                idx += ImaIdx[code & 7];
                if (idx < 0) idx = 0;
                if (idx > 88) idx = 88;
                if ((i & 1) == 0) blob[16 + (i >> 1)] = (byte)(code & 15);
                else blob[16 + (i >> 1)] |= (byte)((code & 15) << 4);
            }
            sampleCount = n;
            return blob;
        }

        public static void PlayHmbaAsync(byte[] hmba)
        {
            if (hmba == null || hmba.Length < 20 || hmba[0] != 'H' || hmba[1] != 'M' || hmba[2] != 'B' || hmba[3] != 'A') return;
            int sr = hmba[4] | (hmba[5] << 8);
            if (sr < 4000 || sr > 16000) sr = 8000;
            int fmt = hmba[6];
            int n = (int)BitConverter.ToUInt32(hmba, 8);
            if (n <= 0) return;
            short[] pcm;
            if (fmt == 4)
            {
                n = Math.Min(n, (hmba.Length - 16) * 2);
                pcm = new short[n];
                int pred = 0, idx = 0;
                for (int i = 0; i < n; i++)
                {
                    int b = hmba[16 + (i >> 1)];
                    int code = (i & 1) != 0 ? (b >> 4) : (b & 15);
                    int step = ImaStep[idx];
                    int dq = step >> 3;
                    if ((code & 4) != 0) dq += step;
                    if ((code & 2) != 0) dq += step >> 1;
                    if ((code & 1) != 0) dq += step >> 2;
                    pred += (code & 8) != 0 ? -dq : dq;
                    if (pred > 32767) pred = 32767;
                    if (pred < -32768) pred = -32768;
                    idx += ImaIdx[code & 7];
                    if (idx < 0) idx = 0;
                    if (idx > 88) idx = 88;
                    pcm[i] = (short)pred;
                }
            }
            else
            {
                n = Math.Min(n, hmba.Length - 16);
                pcm = new short[n];
                for (int i = 0; i < n; i++) pcm[i] = (short)((hmba[16 + i] - 128) * 230);
            }
            PlayPcm16Async(pcm, sr);
        }

        public static NoteDef[] ParseNotesText(string text, int maxNotes)
        {
            var list = new List<NoteDef>();
            if (string.IsNullOrWhiteSpace(text)) return list.ToArray();
            foreach (var p in text.Split(new char[] { ',', ';', ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] kv = p.Split(':'); if (kv.Length != 2) continue;
                ushort hz, ms;
                if (ushort.TryParse(kv[0].Trim(), out hz) && ushort.TryParse(kv[1].Trim(), out ms))
                {
                    if (hz <= 4000 && ms >= 10 && ms <= 500) list.Add(new NoteDef(hz, ms));
                    if (list.Count >= maxNotes) break;
                }
            }
            return list.ToArray();
        }

        // ---- CHIRP CSV Import/Export ----
        public static Tuple<List<ChannelEntry>, string[]> ImportChirpCsv(string path)
        {
            byte[] raw = File.ReadAllBytes(path);
            string text;
            try { text = new UTF8Encoding(false, true).GetString(raw); if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1); }
            catch { text = RadioProtocol.GbEnc.GetString(raw); }
            string[] lines = text.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length < 2) throw new InvalidDataException("CSV 文件为空");
            string[] hdr = ParseCsvRow(lines[0]);
            var col = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < hdr.Length; i++) col[hdr[i].Trim()] = i;
            var list = new List<ChannelEntry>(); var zlist = new List<string>();
            for (int r = 1; r < lines.Length && list.Count < RadioProtocol.CHX_MAX; r++)
            {
                string[] row = ParseCsvRow(lines[r]); double mhz;
                if (!double.TryParse(GetCol(row, col, "Frequency"), NumberStyles.Float, CultureInfo.InvariantCulture, out mhz) || mhz < 18.0 || mhz > 1300.0) continue;
                var c = new ChannelEntry(); ushort num;
                c.Number = ushort.TryParse(GetCol(row, col, "Location"), out num) ? num : (ushort)(list.Count + 1);
                c.Name = GetCol(row, col, "Name"); if (string.IsNullOrWhiteSpace(c.Name)) c.Name = "CH" + c.Number;
                c.RxMhz = mhz; double off; double.TryParse(GetCol(row, col, "Offset"), NumberStyles.Float, CultureInfo.InvariantCulture, out off);
                string dup = GetCol(row, col, "Duplex").Trim();
                c.ShiftMhz = dup == "+" ? off : dup == "-" ? -off : 0.0;
                c.NoTx = dup.Equals("off", StringComparison.OrdinalIgnoreCase);
                string tm = GetCol(row, col, "Tone").Trim();
                string cross = GetCol(row, col, "CrossMode").Trim();
                string pol = (GetCol(row, col, "DtcsPolarity").Trim() + "NN").ToUpperInvariant();
                bool txInv = pol.Length >= 1 && pol[0] == 'R';
                bool rxInv = pol.Length >= 2 && pol[1] == 'R';
                double rtf, ctf;
                bool hasRt = double.TryParse(GetCol(row, col, "rToneFreq"), NumberStyles.Float, CultureInfo.InvariantCulture, out rtf);
                bool hasCt = double.TryParse(GetCol(row, col, "cToneFreq"), NumberStyles.Float, CultureInfo.InvariantCulture, out ctf);
                int txDcsIdx = 0, rxDcsIdx = 0;
                try { txDcsIdx = RadioProtocol.FindDcsIndex(Convert.ToUInt16(GetCol(row, col, "DtcsCode").Trim(), 8)); } catch { }
                string rxDcsStr = GetCol(row, col, "RxDtcsCode").Trim();
                try { rxDcsIdx = !string.IsNullOrEmpty(rxDcsStr) ? RadioProtocol.FindDcsIndex(Convert.ToUInt16(rxDcsStr, 8)) : txDcsIdx; } catch { rxDcsIdx = txDcsIdx; }

                if (tm.Equals("Tone", StringComparison.OrdinalIgnoreCase))
                {
                    int idx = hasRt ? RadioProtocol.FindCtcssIndex(rtf) : -1;
                    if (idx >= 0) { c.TxToneMode = SubToneMode.Ctcss; c.TxToneIdx = idx; }
                }
                else if (tm.Equals("TSQL", StringComparison.OrdinalIgnoreCase))
                {
                    int idx = hasCt ? RadioProtocol.FindCtcssIndex(ctf) : (hasRt ? RadioProtocol.FindCtcssIndex(rtf) : -1);
                    if (idx >= 0) { c.TxToneMode = SubToneMode.Ctcss; c.TxToneIdx = idx; c.RxToneMode = SubToneMode.Ctcss; c.RxToneIdx = idx; }
                }
                else if (tm.Equals("DTCS", StringComparison.OrdinalIgnoreCase))
                {
                    c.TxToneMode = txInv ? SubToneMode.DcsI : SubToneMode.DcsN; c.TxToneIdx = txDcsIdx;
                    c.RxToneMode = rxInv ? SubToneMode.DcsI : SubToneMode.DcsN; c.RxToneIdx = rxDcsIdx;
                }
                else if (tm.Equals("Cross", StringComparison.OrdinalIgnoreCase))
                {
                    string[] parts = cross.Split(new string[] { "->" }, StringSplitOptions.None);
                    string pTx = parts.Length > 0 ? parts[0].Trim() : "";
                    string pRx = parts.Length > 1 ? parts[1].Trim() : "";
                    if (pTx.Equals("Tone", StringComparison.OrdinalIgnoreCase) && hasRt) { int idx = RadioProtocol.FindCtcssIndex(rtf); if (idx >= 0) { c.TxToneMode = SubToneMode.Ctcss; c.TxToneIdx = idx; } }
                    else if (pTx.Equals("DTCS", StringComparison.OrdinalIgnoreCase)) { c.TxToneMode = txInv ? SubToneMode.DcsI : SubToneMode.DcsN; c.TxToneIdx = txDcsIdx; }
                    if (pRx.Equals("Tone", StringComparison.OrdinalIgnoreCase) && hasCt) { int idx = RadioProtocol.FindCtcssIndex(ctf); if (idx >= 0) { c.RxToneMode = SubToneMode.Ctcss; c.RxToneIdx = idx; } }
                    else if (pRx.Equals("DTCS", StringComparison.OrdinalIgnoreCase)) { c.RxToneMode = rxInv ? SubToneMode.DcsI : SubToneMode.DcsN; c.RxToneIdx = rxDcsIdx; }
                }
                c.Skip = GetCol(row, col, "Skip").Trim().Equals("S", StringComparison.OrdinalIgnoreCase);
                string mode = GetCol(row, col, "Mode").Trim().ToUpperInvariant();
                c.Mod = mode == "FM" ? (byte)1 : mode == "NFM" ? (byte)2 : mode == "AM" ? (byte)3 : mode == "USB" ? (byte)4 : (byte)0;
                string zname = GetCol(row, col, "Zone").Trim();
                if (!string.IsNullOrEmpty(zname))
                {
                    int zi = zlist.IndexOf(zname); if (zi < 0 && zlist.Count < 15) { zlist.Add(zname); zi = zlist.Count - 1; }
                    if (zi >= 0) c.Zone = (byte)(zi + 1);
                }
                list.Add(c);
            }
            string[] zones = new string[15]; for (int i = 0; i < 15; i++) zones[i] = i < zlist.Count ? zlist[i] : "";
            return Tuple.Create(list, zones);
        }

        public static void ExportChirpCsv(string path, List<ChannelEntry> channels, string[] zones)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Location,Name,Frequency,Duplex,Offset,Tone,rToneFreq,cToneFreq,DtcsCode,RxDtcsCode,DtcsPolarity,CrossMode,Mode,TStep,Skip,Zone");
            string[] mods = { "FM", "FM", "NFM", "AM", "USB" };
            foreach (var c in channels)
            {
                string dup = c.NoTx ? "off" : c.ShiftMhz > 0.0001 ? "+" : c.ShiftMhz < -0.0001 ? "-" : "";
                string toneMode = "", crossMode = "Tone->Tone";
                if (c.TxToneMode == SubToneMode.Off && c.RxToneMode == SubToneMode.Off) toneMode = "";
                else if (c.TxToneMode == SubToneMode.Ctcss && c.RxToneMode == SubToneMode.Off) toneMode = "Tone";
                else if (c.TxToneMode == SubToneMode.Ctcss && c.RxToneMode == SubToneMode.Ctcss && c.TxToneIdx == c.RxToneIdx) toneMode = "TSQL";
                else if ((c.TxToneMode == SubToneMode.DcsN || c.TxToneMode == SubToneMode.DcsI) && c.RxToneMode == c.TxToneMode && c.TxToneIdx == c.RxToneIdx) toneMode = "DTCS";
                else
                {
                    toneMode = "Cross";
                    string txK = c.TxToneMode == SubToneMode.Ctcss ? "Tone" : (c.TxToneMode == SubToneMode.Off ? "" : "DTCS");
                    string rxK = c.RxToneMode == SubToneMode.Ctcss ? "Tone" : (c.RxToneMode == SubToneMode.Off ? "" : "DTCS");
                    crossMode = txK + "->" + rxK;
                }
                string rTone = c.TxToneMode == SubToneMode.Ctcss ? RadioProtocol.StdTones[Math.Max(0, Math.Min(49, c.TxToneIdx))].ToString("0.0", CultureInfo.InvariantCulture) : "88.5";
                string cTone = c.RxToneMode == SubToneMode.Ctcss ? RadioProtocol.StdTones[Math.Max(0, Math.Min(49, c.RxToneIdx))].ToString("0.0", CultureInfo.InvariantCulture) : rTone;
                string txDcs = (c.TxToneMode == SubToneMode.DcsN || c.TxToneMode == SubToneMode.DcsI) ? Convert.ToString(RadioProtocol.StdDcsCodes[Math.Max(0, Math.Min(103, c.TxToneIdx))], 8).PadLeft(3, '0') : "023";
                string rxDcs = (c.RxToneMode == SubToneMode.DcsN || c.RxToneMode == SubToneMode.DcsI) ? Convert.ToString(RadioProtocol.StdDcsCodes[Math.Max(0, Math.Min(103, c.RxToneIdx))], 8).PadLeft(3, '0') : txDcs;
                string pol = (c.TxToneMode == SubToneMode.DcsI ? "R" : "N") + (c.RxToneMode == SubToneMode.DcsI ? "R" : "N");
                string zn = (c.Zone >= 1 && c.Zone <= 15 && zones != null) ? zones[c.Zone - 1] : "";
                sb.AppendFormat(CultureInfo.InvariantCulture, "{0},\"{1}\",{2:0.000000},{3},{4:0.000000},{5},{6},{7},{8},{9},{10},{11},{12},12.50,{13},\"{14}\"\r\n",
                    c.Number, c.Name.Replace("\"", "\"\""), c.RxMhz, dup, Math.Abs(c.ShiftMhz), toneMode, rTone, cTone, txDcs, rxDcs, pol, crossMode, mods[c.Mod < 5 ? c.Mod : 0], c.Skip ? "S" : "", zn.Replace("\"", "\"\""));
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        private static string GetCol(string[] row, Dictionary<string, int> col, string name) { int idx; return col.TryGetValue(name, out idx) && idx < row.Length ? row[idx] : ""; }
        private static string[] ParseCsvRow(string line)
        {
            var list = new List<string>(); var sb = new StringBuilder(); bool inQ = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (inQ) { if (ch == '"' && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else if (ch == '"') inQ = false; else sb.Append(ch); }
                else { if (ch == '"') inQ = true; else if (ch == ',') { list.Add(sb.ToString()); sb.Clear(); } else sb.Append(ch); }
            }
            list.Add(sb.ToString()); return list.ToArray();
        }

        public static void SaveBackup(string path, byte[] cfg72, byte[] chxb, byte[] wxzn, byte[] wxst, byte[] bootPic, byte[] hmrg, byte[] hmba = null)
        {
            using (var fs = File.Create(path)) using (var bw = new BinaryWriter(fs))
            {
                bw.Write(Encoding.ASCII.GetBytes("HMBK")); bw.Write((ushort)4);
                WriteSection(bw, cfg72); WriteSection(bw, chxb); WriteSection(bw, wxzn);
                WriteSection(bw, wxst); WriteSection(bw, bootPic); WriteSection(bw, hmrg);
                WriteSection(bw, hmba);
            }
        }

        public static byte[][] LoadBackup(string path)
        {
            using (var fs = File.OpenRead(path)) using (var br = new BinaryReader(fs))
            {
                if (Encoding.ASCII.GetString(br.ReadBytes(4)) != "HMBK") throw new InvalidDataException("不是有效的 HeiMao-UV32 备份文件");
                ushort ver = br.ReadUInt16();
                int count = ver >= 4 ? 7 : 6;
                byte[][] secs = new byte[7][];
                for (int i = 0; i < count; i++) { int len = br.ReadInt32(); secs[i] = len > 0 ? br.ReadBytes(len) : null; }
                return secs;
            }
        }
        private static void WriteSection(BinaryWriter bw, byte[] b) { if (b == null || b.Length == 0) { bw.Write(0); return; } bw.Write(b.Length); bw.Write(b); }
    }
}
