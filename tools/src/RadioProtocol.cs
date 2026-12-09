using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Ports;
using System.Reflection;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace HeiMaoUV32Tool
{
    public sealed class PortEntry
    {
        public string Port;
        public string Label;
        public bool IsUsbSerial;
        public override string ToString() { return Label; }
    }

    public sealed class RadioConfig
    {
        public byte TxPower = 1;        // 0:0.2W 1:2W 2:5W 3:10W
        public byte TxMode = 0;         // 0:18-660 1:Wide 2:Ham 3:Off
        public bool WideRx = true;
        public byte StepIndex = 2;      // 0..10 (2=2.5kHz default)
        public byte Squelch = 3;        // 0..9
        public byte SqAlgo = 1;         // 0:Classic 1:Factory (default)
        public byte Demod = 0;          // 0:Auto 1:WFM 2:NFM 3:AM 4:USB
        public byte Tot = 0;            // 0..5
        public bool AmFix = true;
        public bool BusyLock = false;
        public bool TailCut = false;
        public bool Burst1750 = false;
        public byte Scrambler = 0;      // 0..10
        public byte ScanMode = 0;       // 0:CO 1:TO 2:SE
        public byte ScanGroup = 0;      // 0..4
        public bool DualWatch = true;
        public bool FmWatch = false;
        public byte Roger = 1;          // 0..15
        public bool CallerId = false;
        public ushort MdcId = 0x1234;
        public byte Vox = 0;            // 0..5
        public byte Mic = 4;            // 1..6 (6=Auto)
        public byte AudioGain = 0;      // 0:Normal 1:Low 2:High
        public byte Theme = 0;          // 0..5
        public byte Brightness = 100;   // 5..100
        public byte Backlight = 0;      // 0..3
        public bool Bluetooth = false;
        public bool GpsKeep = false;
        public byte TimeZone = 20;      // 20=UTC+8
        public bool BatterySaver = false;
        public byte TopKnob = 0;        // 0:Channels 1:Zones
        public byte RxEq = 1;           // 0..4 (1=Voice default)
        public byte TxEq = 1;           // 0..4 (1=Voice default)
        public byte AprsSsid = 7;
        public byte AprsInterval = 0;
        public byte AprsRegion = 4;     // 4=Japan/China 144.640
        public string AprsCall = "";
        public byte[] KeyMap = new byte[15] { 1, 14, 2, 5, 4, 16, 3, 15, 13, 6, 9, 10, 7, 8, 13 };
        public sbyte[] RxEqDb = new sbyte[6];
        public sbyte[] TxEqDb = new sbyte[6];

        public byte[] ToBytes()
        {
            byte[] d = new byte[72];
            d[0] = (byte)'H'; d[1] = (byte)'M'; d[2] = 1; d[3] = 0;
            d[4] = TxPower; d[5] = TxMode; d[6] = (byte)(WideRx ? 1 : 0); d[7] = StepIndex;
            d[8] = Squelch; d[9] = SqAlgo; d[10] = Demod; d[11] = Tot;
            d[12] = (byte)(AmFix ? 0 : 1);
            d[13] = (byte)(BusyLock ? 1 : 0); d[14] = (byte)(TailCut ? 1 : 0); d[15] = (byte)(Burst1750 ? 1 : 0);
            d[16] = Scrambler; d[17] = ScanMode; d[18] = ScanGroup; d[19] = (byte)(DualWatch ? 1 : 0);
            d[20] = (byte)(FmWatch ? 0 : 1); d[21] = Roger; d[22] = (byte)(CallerId ? 1 : 0);
            d[23] = (byte)(MdcId & 0xFF); d[24] = (byte)(MdcId >> 8);
            d[25] = Vox; d[26] = Mic; d[27] = AudioGain; d[28] = 0;
            d[29] = Theme; d[30] = Brightness; d[31] = Backlight;
            d[32] = (byte)(Bluetooth ? 1 : 0); d[33] = (byte)(GpsKeep ? 1 : 0); d[34] = TimeZone;
            d[35] = (byte)(BatterySaver ? 0 : 1); d[36] = TopKnob; d[37] = RxEq; d[38] = TxEq;
            d[39] = (byte)((AprsSsid & 15) | ((AprsInterval & 15) << 4));
            d[40] = AprsRegion;
            uint ac = PackAprsCall(AprsCall);
            d[41] = (byte)(ac & 0xFF); d[42] = (byte)((ac >> 8) & 0xFF);
            d[43] = (byte)((ac >> 16) & 0xFF); d[44] = (byte)((ac >> 24) & 0xFF);
            for (int i = 0; i < 15; i++) d[45 + i] = KeyMap[i];
            for (int i = 0; i < 6; i++) d[60 + i] = unchecked((byte)RxEqDb[i]);
            for (int i = 0; i < 6; i++) d[66 + i] = unchecked((byte)TxEqDb[i]);
            return d;
        }

        public static RadioConfig FromBytes(byte[] d)
        {
            if (d == null || d.Length < 72 || d[0] != 'H' || d[1] != 'M')
                throw new InvalidDataException("无效的配置包格式（需要 HeiMao-UV32 固件）");
            var c = new RadioConfig();
            c.TxPower = d[4]; c.TxMode = d[5]; c.WideRx = d[6] != 0; c.StepIndex = d[7];
            c.Squelch = d[8]; c.SqAlgo = d[9]; c.Demod = d[10]; c.Tot = d[11];
            c.AmFix = d[12] == 0; c.BusyLock = d[13] != 0; c.TailCut = d[14] != 0; c.Burst1750 = d[15] != 0;
            c.Scrambler = d[16]; c.ScanMode = d[17]; c.ScanGroup = d[18]; c.DualWatch = d[19] != 0;
            c.FmWatch = d[20] == 0; c.Roger = d[21]; c.CallerId = d[22] != 0;
            c.MdcId = (ushort)(d[23] | (d[24] << 8));
            c.Vox = d[25]; c.Mic = d[26]; c.AudioGain = d[27];
            c.Theme = d[29]; c.Brightness = d[30]; c.Backlight = d[31];
            c.Bluetooth = d[32] != 0; c.GpsKeep = d[33] != 0; c.TimeZone = d[34];
            c.BatterySaver = d[35] == 0; c.TopKnob = d[36]; c.RxEq = d[37]; c.TxEq = d[38];
            c.AprsSsid = (byte)(d[39] & 15); c.AprsInterval = (byte)((d[39] >> 4) & 15);
            c.AprsRegion = d[40];
            uint ac = (uint)(d[41] | (d[42] << 8) | (d[43] << 16) | (d[44] << 24));
            c.AprsCall = UnpackAprsCall(ac);
            for (int i = 0; i < 15; i++) c.KeyMap[i] = d[45 + i];
            for (int i = 0; i < 6; i++) c.RxEqDb[i] = unchecked((sbyte)d[60 + i]);
            for (int i = 0; i < 6; i++) c.TxEqDb[i] = unchecked((sbyte)d[66 + i]);
            return c;
        }

        public static uint PackAprsCall(string call)
        {
            if (string.IsNullOrWhiteSpace(call)) return 0;
            string s = call.Trim().ToUpperInvariant();
            uint v = 0;
            for (int i = 0; i < 6; i++)
            {
                char ch = i < s.Length ? s[i] : ' ';
                uint d = (ch >= 'A' && ch <= 'Z') ? (uint)(ch - 'A' + 11)
                       : (ch >= '0' && ch <= '9') ? (uint)(ch - '0' + 1) : 0u;
                v = v * 37u + d;
            }
            return v;
        }

        public static string UnpackAprsCall(uint v)
        {
            if (v == 0) return "";
            char[] o = new char[6];
            for (int i = 5; i >= 0; i--)
            {
                uint r = v % 37u;
                v /= 37u;
                o[i] = r == 0 ? ' ' : (r <= 10 ? (char)('0' + r - 1) : (char)('A' + r - 11));
            }
            return new string(o).Trim();
        }
    }

    public enum SubToneMode : byte
    {
        Off = 0,
        Ctcss = 1,
        DcsN = 2,
        DcsI = 3
    }

    public sealed class ChannelEntry
    {
        public ushort Number = 1;
        public string Name = "438.500";
        public double RxMhz = 438.500;
        public double ShiftMhz = 0.0;
        public SubToneMode RxToneMode = SubToneMode.Off;
        public int RxToneIdx = 0;       // 0..49 for CTCSS, 0..103 for DCS
        public SubToneMode TxToneMode = SubToneMode.Off;
        public int TxToneIdx = 0;       // 0..49 for CTCSS, 0..103 for DCS
        public bool NoTx = false;
        public bool Skip = false;
        public byte Zone = 0;
        public byte Power = 0;
        public byte Mod = 0;
    }

    public sealed class RadioStatus
    {
        public byte[] FlashId = new byte[3];
        public byte FlashStatus;
        public byte VerMaj, VerMin, VerPatch, Caps;
        public ushort ChannelCount;
        public bool IsHeiMao;
        public bool FontOk;
        public bool HasBootPic;
        public string BootFormat = "";
        public bool HasBootText;
        public string BootLine1 = "";
        public string BootLine2 = "";
        public bool HasCustomRoger;
        public bool IsCustomRoger3Voice;
        public ushort CustomRogerFrames;
        public ushort CustomRogerMs;
        public bool HasCustomBootAudio;
        public double BootAudioSec;
    }

    public sealed class TelemetryInfo
    {
        public double FreqA;
        public double FreqB;
        public ushort Rssi;
        public int Dbm;
        public double Volts;
        public bool RxOpen;
        public bool Txing;
        public bool IsSideB;
        public bool DualWatch;
        public byte Sql;
        public byte TxPower;
        public byte SLevel;
    }

    public sealed class RadioProtocol : IDisposable
    {
        public const int BAUD = 115200;
        public const int PKG = 1024;
        public const int MAX_BLOCKS = 120;
        public const uint PIC_BASE = 0x180000;
        public const uint BOOT_AUD_BASE = 0x19C000;
        public const uint STU_BASE = 0x1A6000;
        public const uint ROGER_BASE = 0x1A7000;
        public const uint HZ_BASE = 0x1B7000;
        public const uint CHX_BASE = 0x1F0000;
        public const uint ZON_BASE = 0x1F8000;
        public const int CHX_MAX = 1000;

        public static readonly double[] StdTones = new double[] {
            67.0, 69.3, 71.9, 74.4, 77.0, 79.7, 82.5, 85.4, 88.5, 91.5, 94.8, 97.4, 100.0, 103.5, 107.2, 110.9,
            114.8, 118.8, 123.0, 127.3, 131.8, 136.5, 141.3, 146.2, 151.4, 156.7, 159.8, 162.2, 165.5, 167.9,
            171.3, 173.8, 177.3, 179.9, 183.5, 186.2, 189.9, 192.8, 196.6, 199.5, 203.5, 206.5, 210.7, 218.1,
            225.7, 229.1, 233.6, 241.8, 250.3, 254.1
        };

        // 104 standard DCS codes (stored as octal values matching firmware dcs_codes[])
        public static readonly ushort[] StdDcsCodes = new ushort[] {
            0x013, 0x015, 0x016, 0x019, 0x01A, 0x01E, 0x023, 0x027, 0x029, 0x02B, 0x02C, 0x035, 0x039, 0x03A, 0x03B, 0x03C,
            0x04C, 0x04D, 0x04E, 0x052, 0x055, 0x059, 0x05A, 0x05C, 0x063, 0x065, 0x06A, 0x06D, 0x06E, 0x072, 0x075, 0x07A,
            0x07C, 0x085, 0x08A, 0x093, 0x095, 0x096, 0x0A3, 0x0A4, 0x0A5, 0x0A6, 0x0A9, 0x0AA, 0x0AD, 0x0B1, 0x0B3, 0x0B5,
            0x0B6, 0x0B9, 0x0BC, 0x0C6, 0x0C9, 0x0CD, 0x0D5, 0x0D9, 0x0DA, 0x0E3, 0x0E6, 0x0E9, 0x0EE, 0x0F4, 0x0F5, 0x0F9,
            0x109, 0x10A, 0x10B, 0x113, 0x119, 0x11A, 0x125, 0x126, 0x12A, 0x12C, 0x12D, 0x132, 0x134, 0x135, 0x136, 0x143,
            0x146, 0x14E, 0x153, 0x156, 0x15A, 0x166, 0x175, 0x186, 0x18A, 0x194, 0x197, 0x199, 0x19A, 0x1AC, 0x1B2, 0x1B4,
            0x1C3, 0x1CA, 0x1D3, 0x1D9, 0x1DA, 0x1DC, 0x1E3, 0x1EC
        };

        public static int FindDcsIndex(ushort octalVal)
        {
            for (int i = 0; i < StdDcsCodes.Length; i++)
                if (StdDcsCodes[i] == octalVal) return i;
            return 0;
        }

        public static int FindCtcssIndex(double hz)
        {
            for (int i = 0; i < StdTones.Length; i++)
                if (Math.Abs(StdTones[i] - hz) < 0.25) return i;
            return -1;
        }

        private static readonly byte[] Key1 = { 0x4B, 0x44, 0x48, 0x54 };
        private static readonly byte[] Key2 = { 0x52, 0x42, 0x47, 0x49 };
        public static readonly Encoding GbEnc = Encoding.GetEncoding(936);

        private SerialPort _port;
        public Action<string> Log;

        public RadioProtocol(string portName, Action<string> log = null)
        {
            Log = log;
            _port = new SerialPort(portName, BAUD, Parity.None, 8, StopBits.One);
            _port.DtrEnable = true;
            _port.RtsEnable = true;
            _port.ReadTimeout = 1000;
            _port.WriteTimeout = 3000;
            _port.Open();
        }

        public void Dispose()
        {
            try { if (_port != null) { if (_port.IsOpen) _port.Close(); _port.Dispose(); } } catch { }
            _port = null;
        }

        public static List<PortEntry> GetFriendlyPorts()
        {
            var names = SerialPort.GetPortNames();
            var descMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (var enumKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB"))
                {
                    if (enumKey != null)
                    {
                        foreach (string vidPid in enumKey.GetSubKeyNames())
                        {
                            using (var k1 = enumKey.OpenSubKey(vidPid))
                            {
                                if (k1 == null) continue;
                                foreach (string inst in k1.GetSubKeyNames())
                                {
                                    using (var k2 = k1.OpenSubKey(inst))
                                    {
                                        if (k2 == null) continue;
                                        string fn = k2.GetValue("FriendlyName") as string;
                                        if (string.IsNullOrEmpty(fn)) continue;
                                        int lp = fn.LastIndexOf("(COM");
                                        if (lp >= 0)
                                        {
                                            int rp = fn.IndexOf(')', lp);
                                            if (rp > lp)
                                            {
                                                string com = fn.Substring(lp + 1, rp - lp - 1);
                                                string clean = fn.Substring(0, lp).Trim();
                                                descMap[com] = clean;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            var list = new List<PortEntry>();
            Array.Sort(names, (a, b) => a.Length != b.Length ? a.Length.CompareTo(b.Length) : string.Compare(a, b, StringComparison.OrdinalIgnoreCase));
            foreach (string p in names)
            {
                string d;
                bool isUsb = descMap.TryGetValue(p, out d);
                string lbl = isUsb ? (p + " · " + (d.Length > 18 ? d.Substring(0, 18) : d)) : p;
                list.Add(new PortEntry { Port = p, Label = lbl, IsUsbSerial = isUsb });
            }
            return list;
        }

        public static ushort Crc16X(byte[] data, int offset, int count)
        {
            ushort c = 0;
            for (int i = 0; i < count; i++)
            {
                c ^= (ushort)(data[offset + i] << 8);
                for (int b = 0; b < 8; b++)
                    c = (c & 0x8000) != 0 ? (ushort)((c << 1) ^ 0x1021) : (ushort)(c << 1);
            }
            return c;
        }

        public static ushort Crc16X(byte[] data) { return Crc16X(data, 0, data.Length); }

        public static byte[] EncodeGbFixed(string text, int maxBytes)
        {
            byte[] res = new byte[maxBytes + 1];
            if (string.IsNullOrEmpty(text)) return res;
            int pos = 0;
            foreach (char ch in text.Trim())
            {
                byte[] b = GbEnc.GetBytes(new char[] { ch });
                if (pos + b.Length > maxBytes) break;
                Buffer.BlockCopy(b, 0, res, pos, b.Length);
                pos += b.Length;
            }
            return res;
        }

        public static string DecodeGbZ(byte[] buf, int offset, int maxLen)
        {
            int len = 0;
            while (len < maxLen && offset + len < buf.Length && buf[offset + len] != 0) len++;
            if (len == 0) return "";
            return GbEnc.GetString(buf, offset, len).Trim();
        }

        public static byte[] GetEmbeddedResource(string fileName)
        {
            var asm = Assembly.GetExecutingAssembly();
            foreach (var name in asm.GetManifestResourceNames())
            {
                if (name.EndsWith(fileName, StringComparison.OrdinalIgnoreCase))
                {
                    using (var s = asm.GetManifestResourceStream(name))
                    using (var ms = new MemoryStream())
                    {
                        s.CopyTo(ms);
                        return ms.ToArray();
                    }
                }
            }
            return null;
        }

        private byte[] ReadExact(int count, int timeoutMs)
        {
            byte[] buf = new byte[count];
            int got = 0;
            int end = Environment.TickCount + timeoutMs;
            while (got < count)
            {
                int left = end - Environment.TickCount;
                if (left <= 0) break;
                _port.ReadTimeout = Math.Min(150, Math.Max(15, left));
                try
                {
                    int n = _port.Read(buf, got, count - got);
                    if (n > 0) got += n;
                }
                catch (TimeoutException) { }
            }
            if (got < count)
            {
                byte[] partial = new byte[got];
                Buffer.BlockCopy(buf, 0, partial, 0, got);
                return partial;
            }
            return buf;
        }

        private void Drain(int ms)
        {
            int end = Environment.TickCount + ms;
            byte[] tmp = new byte[256];
            while (Environment.TickCount < end)
            {
                try
                {
                    if (_port.BytesToRead > 0) _port.Read(tmp, 0, tmp.Length);
                    else Thread.Sleep(15);
                }
                catch { Thread.Sleep(15); }
            }
        }

        public byte[] Cmd(char op, uint addr, byte[] data, int expect, int timeoutMs = 1500)
        {
            int dlen = data == null ? 0 : data.Length;
            byte[] body = new byte[6 + dlen];
            body[0] = (byte)op;
            body[1] = (byte)((addr >> 16) & 0xFF);
            body[2] = (byte)((addr >> 8) & 0xFF);
            body[3] = (byte)(addr & 0xFF);
            body[4] = (byte)((dlen >> 8) & 0xFF);
            body[5] = (byte)(dlen & 0xFF);
            if (dlen > 0) Buffer.BlockCopy(data, 0, body, 6, dlen);
            ushort crc = Crc16X(body);
            byte[] frame = new byte[2 + body.Length + 2];
            frame[0] = 0x5A; frame[1] = 0xA5;
            Buffer.BlockCopy(body, 0, frame, 2, body.Length);
            frame[2 + body.Length] = (byte)(crc >> 8);
            frame[3 + body.Length] = (byte)(crc & 0xFF);

            for (int tries = 0; tries < 4; tries++)
            {
                _port.DiscardInBuffer();
                _port.Write(frame, 0, frame.Length);
                byte[] ack = ReadExact(1, timeoutMs);
                if (ack.Length == 1 && ack[0] == 0x06)
                {
                    if (expect == 0) return new byte[0];
                    byte[] resp = ReadExact(expect, timeoutMs);
                    if (resp.Length == expect) return resp;
                }
                else if (ack.Length == 1 && ack[0] == 0x15)
                {
                    byte[] why = ReadExact(1, 200);
                    char wc = why.Length > 0 ? (char)why[0] : '?';
                    if (wc != 'C' && wc != 'V')
                        throw new IOException(string.Format("手台拒绝指令 {0} @ 0x{1:X6} (原因: {2})", op, addr, wc));
                }
                Thread.Sleep(60);
            }
            throw new TimeoutException(string.Format("指令 {0} @ 0x{1:X6} 响应超时", op, addr));
        }

        public byte[] OpenLink()
        {
            // First try direct H in case radio is already on the Link screen!
            try
            {
                _port.DiscardInBuffer();
                return Cmd('H', 0, null, 4, 350);
            }
            catch { }

            byte[] knock = new byte[36];
            for (int i = 0; i < knock.Length; i++) knock[i] = 0xFF;
            for (int t = 0; t < 4; t++)
            {
                _port.DiscardInBuffer();
                _port.Write(knock, 0, knock.Length);
                Thread.Sleep(t == 0 ? 340 : 280);
                try
                {
                    _port.DiscardInBuffer();
                    return Cmd('H', 0, null, 4, 800);
                }
                catch { }
            }
            throw new IOException("无法握手连接手台！请确认：1) 选对了 USB 写频线端口；2) 写频线已插紧且手台已开机在主界面（蓝牙关闭）。");
        }

        public byte[] ReadMem(uint addr, int n)
        {
            byte[] outBuf = new byte[n];
            int done = 0;
            while (done < n)
            {
                int chunk = Math.Min(256, n - done);
                byte[] req = new byte[] { (byte)(chunk >> 8), (byte)(chunk & 0xFF) };
                byte[] resp = Cmd('R', addr + (uint)done, req, chunk + 2, 1500);
                ushort gotCrc = (ushort)((resp[chunk] << 8) | resp[chunk + 1]);
                if (Crc16X(resp, 0, chunk) != gotCrc)
                    throw new IOException("读取数据 CRC 校验失败");
                Buffer.BlockCopy(resp, 0, outBuf, done, chunk);
                done += chunk;
            }
            return outBuf;
        }

        public void WriteBlob(uint baseAddr, byte[] blob, string label, Action<int, int> onProgress = null)
        {
            int sectors = (blob.Length + 4095) / 4096;
            var order = new List<int>();
            for (int s = 1; s < sectors; s++) order.Add(s);
            order.Add(0);
            int done = 0;
            foreach (int s in order)
            {
                Cmd('E', baseAddr + (uint)(s * 4096), null, 0, 2200);
                int start = s * 4096;
                int end = Math.Min(blob.Length, start + 4096);
                for (int off = start; off < end; off += 256)
                {
                    int len = Math.Min(256, end - off);
                    byte[] chunk = new byte[len];
                    Buffer.BlockCopy(blob, off, chunk, 0, len);
                    Cmd('W', baseAddr + (uint)off, chunk, 0, 1500);
                    done += len;
                    if (onProgress != null) onProgress(done, blob.Length);
                }
            }
            if (Log != null) Log(string.Format("已写入 {0} ({1} B @ 0x{2:X6})", label, blob.Length, baseAddr));
        }

        public void QuitLink()
        {
            try { Cmd('Q', 0, null, 0, 600); } catch { }
        }

        public void FactoryResetSettings()
        {
            Cmd('F', 0, null, 0, 2000);
        }

        public void RebootClean()
        {
            try { Cmd('F', 1, null, 0, 800); } catch { }
        }

        public void EraseSector(uint addr)
        {
            Cmd('E', addr, null, 0, 2200);
        }

        public RadioStatus QueryStatus()
        {
            byte[] h = OpenLink();
            byte[] v = Cmd('V', 0, null, 7, 1000);
            var st = new RadioStatus();
            st.FlashId = new byte[] { h[0], h[1], h[2] };
            st.FlashStatus = h[3];
            st.VerMaj = v[0]; st.VerMin = v[1]; st.VerPatch = (byte)(v[2] >> 4); st.Caps = (byte)(v[2] & 0x0F);
            st.ChannelCount = (ushort)(v[3] | (v[4] << 8));
            st.IsHeiMao = (v[5] == (byte)'H' && v[6] == (byte)'M');

            byte[] hz = ReadMem(HZ_BASE, 12);
            st.FontOk = hz[0] == 'W' && hz[1] == 'X' && hz[2] == 'H' && hz[3] == 'Z' && hz[4] == 1 && hz[5] == 16 && hz[6] == 16;

            byte[] wxst = ReadMem(STU_BASE, 0xDA);
            if (wxst[0] == 'W' && wxst[1] == 'X' && wxst[2] == 'S' && wxst[3] == 'T' && wxst[4] == 1
                && Crc16X(wxst, 0, 0xD8) == (ushort)(wxst[0xD8] | (wxst[0xD9] << 8)))
            {
                st.HasBootPic = (wxst[5] & 2) != 0;
                st.HasBootText = (wxst[5] & 4) != 0;
                st.BootLine1 = DecodeGbZ(wxst, 0x34, 12);
                st.BootLine2 = DecodeGbZ(wxst, 0x40, 24);
            }
            if (st.HasBootPic)
            {
                byte[] ph = ReadMem(PIC_BASE, 12);
                if (ph[0] == 'H' && ph[1] == 'M' && ph[2] == 'P' && ph[3] == '2')
                    st.BootFormat = "HMP2 240×320 超清压缩";
                else if (ph[0] == 'H' && ph[1] == 'M' && ph[2] == 'P' && ph[3] == '1')
                    st.BootFormat = "HMP1 120×160";
                else
                    st.BootFormat = "RGB565 原图";
            }

            byte[] rg = ReadMem(ROGER_BASE, 12);
            bool v3 = rg[0] == 'H' && rg[1] == 'M' && rg[2] == 'R' && rg[3] == '3';
            bool v2 = rg[0] == 'H' && rg[1] == 'M' && rg[2] == 'R' && rg[3] == 'G';
            if (v3 || v2)
            {
                ushort nf = (ushort)(rg[4] | (rg[5] << 8));
                ushort fms = (ushort)(rg[6] | (rg[7] << 8));
                if (nf >= 1 && nf <= 400 && fms >= 4 && fms <= 250)
                {
                    st.HasCustomRoger = true;
                    st.IsCustomRoger3Voice = v3;
                    st.CustomRogerFrames = nf;
                    st.CustomRogerMs = fms;
                }
            }
            byte[] ba = ReadMem(BOOT_AUD_BASE, 16);
            if (ba[0] == 'H' && ba[1] == 'M' && ba[2] == 'B' && ba[3] == 'A')
            {
                ushort bsr = (ushort)(ba[4] | (ba[5] << 8));
                byte bfmt = ba[6];
                uint blen = BitConverter.ToUInt32(ba, 8);
                uint maxLen = bfmt == 4 ? 73728u : 36864u;
                if (bsr >= 4000 && bsr <= 16000 && blen >= 400 && blen <= maxLen)
                {
                    st.HasCustomBootAudio = true;
                    st.BootAudioSec = blen / (double)bsr;
                }
            }
            return st;
        }

        public void EraseBootAudio()
        {
            Cmd('E', BOOT_AUD_BASE, null, 0, 2200);
        }

        public RadioConfig ReadConfig()
        {
            byte[] resp = Cmd('G', 0, null, 74, 1500);
            ushort gotCrc = (ushort)((resp[72] << 8) | resp[73]);
            if (Crc16X(resp, 0, 72) != gotCrc) throw new IOException("读取整机配置 CRC 错误");
            return RadioConfig.FromBytes(resp);
        }

        public void WriteConfig(RadioConfig cfg)
        {
            Cmd('S', 0, cfg.ToBytes(), 0, 2500);
        }

        public TelemetryInfo PollTelemetry()
        {
            byte[] resp = Cmd('P', 0, null, 18, 800);
            ushort gotCrc = (ushort)((resp[16] << 8) | resp[17]);
            if (Crc16X(resp, 0, 16) != gotCrc) throw new IOException("遥测帧 CRC 错误");
            var t = new TelemetryInfo();
            t.FreqA = BitConverter.ToUInt32(resp, 0) / 100000.0;
            t.FreqB = BitConverter.ToUInt32(resp, 4) / 100000.0;
            t.Rssi = BitConverter.ToUInt16(resp, 8);
            t.Dbm = (t.Rssi >> 1) - 160;
            t.Volts = BitConverter.ToUInt16(resp, 10) / 1000.0;
            byte fl = resp[12];
            t.RxOpen = (fl & 1) != 0;
            t.Txing = (fl & 2) != 0;
            t.IsSideB = (fl & 4) != 0;
            t.DualWatch = (fl & 8) != 0;
            t.Sql = resp[13];
            t.TxPower = resp[14];
            t.SLevel = resp[15];
            return t;
        }

        public Tuple<List<ChannelEntry>, string[]> ReadChannelsAndZones(Action<int, int> onProgress = null)
        {
            var list = new List<ChannelEntry>();
            string[] zones = new string[15];
            for (int i = 0; i < 15; i++) zones[i] = "";

            byte[] hdr = ReadMem(CHX_BASE, 16);
            if (hdr[0] == 'C' && hdr[1] == 'H' && hdr[2] == 'X' && hdr[3] == 'B')
            {
                uint cnt = BitConverter.ToUInt32(hdr, 4);
                if (cnt > CHX_MAX) cnt = CHX_MAX;
                if (cnt > 0)
                {
                    int totalBytes = (int)(cnt * 28);
                    byte[] raw = new byte[totalBytes];
                    int done = 0;
                    while (done < totalBytes)
                    {
                        int chunk = Math.Min(256, totalBytes - done);
                        byte[] part = ReadMem(CHX_BASE + 16u + (uint)done, chunk);
                        Buffer.BlockCopy(part, 0, raw, done, chunk);
                        done += chunk;
                        if (onProgress != null) onProgress(done, totalBytes);
                    }
                    for (int i = 0; i < cnt; i++)
                    {
                        int o = i * 28;
                        var ch = new ChannelEntry();
                        ch.RxMhz = BitConverter.ToUInt32(raw, o) / 100000.0;
                        ch.ShiftMhz = BitConverter.ToInt32(raw, o + 4) / 100000.0;
                        ch.Number = BitConverter.ToUInt16(raw, o + 8);
                        ushort dcsWord = BitConverter.ToUInt16(raw, o + 10);
                        byte txTone = raw[o + 12];
                        byte fl = raw[o + 13];
                        ch.Skip = (fl & 1) != 0;
                        ch.NoTx = (fl & 2) != 0;
                        // Unpack TX sub-tone
                        if ((fl & 4) != 0)
                        {
                            ch.TxToneMode = (fl & 8) != 0 ? SubToneMode.DcsI : SubToneMode.DcsN;
                            ch.TxToneIdx = FindDcsIndex((ushort)(dcsWord & 0x01FF));
                        }
                        else if (txTone >= 1 && txTone <= StdTones.Length)
                        {
                            ch.TxToneMode = SubToneMode.Ctcss;
                            ch.TxToneIdx = txTone - 1;
                        }
                        else ch.TxToneMode = SubToneMode.Off;
                        // Unpack independent RX sub-tone (CH_RXSPLIT = 0x10)
                        if ((fl & 16) != 0)
                        {
                            int rxCode = ((dcsWord >> 9) & 0x7F) | ((fl & 32) != 0 ? 0x80 : 0);
                            if (rxCode >= 1 && rxCode <= StdTones.Length)
                            {
                                ch.RxToneMode = SubToneMode.Ctcss;
                                ch.RxToneIdx = rxCode - 1;
                            }
                            else if (rxCode > 50 && rxCode <= 50 + StdDcsCodes.Length)
                            {
                                ch.RxToneMode = (fl & 64) != 0 ? SubToneMode.DcsI : SubToneMode.DcsN;
                                ch.RxToneIdx = rxCode - 51;
                            }
                            else ch.RxToneMode = SubToneMode.Off;
                        }
                        else ch.RxToneMode = SubToneMode.Off;
                        ch.Name = DecodeGbZ(raw, o + 14, 12);
                        ch.Zone = raw[o + 26];
                        byte mp = raw[o + 27];
                        ch.Power = (byte)((mp & 0x20) != 0 ? 1 : (mp & 3) != 0 ? ((mp & 3) + 1) : 0);
                        ch.Mod = (byte)((mp >> 2) & 7);
                        list.Add(ch);
                    }
                }
            }
            else
            {
                list.Add(new ChannelEntry { Number = 1, Name = "438.500", RxMhz = 438.500 });
            }

            byte[] zn = ReadMem(ZON_BASE, 4 + 15 * 12);
            if (zn[0] == 'W' && zn[1] == 'X' && zn[2] == 'Z' && zn[3] == 'N')
            {
                for (int i = 0; i < 15; i++)
                    zones[i] = DecodeGbZ(zn, 4 + i * 12, 12);
            }
            return Tuple.Create(list, zones);
        }

        public static Tuple<byte[], byte[]> PackChannelsAndZones(List<ChannelEntry> channels, string[] zones)
        {
            int n = Math.Min(channels.Count, CHX_MAX);
            byte[] chxb = new byte[16 + n * 28];
            chxb[0] = (byte)'C'; chxb[1] = (byte)'H'; chxb[2] = (byte)'X'; chxb[3] = (byte)'B';
            Buffer.BlockCopy(BitConverter.GetBytes((uint)n), 0, chxb, 4, 4);
            for (int i = 0; i < n; i++)
            {
                var c = channels[i];
                int o = 16 + i * 28;
                uint f = (uint)Math.Round(c.RxMhz * 100000.0);
                int sh = (int)Math.Round(c.ShiftMhz * 100000.0);
                Buffer.BlockCopy(BitConverter.GetBytes(f), 0, chxb, o, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(sh), 0, chxb, o + 4, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(c.Number), 0, chxb, o + 8, 2);
                ushort txDcs = (c.TxToneMode == SubToneMode.DcsN || c.TxToneMode == SubToneMode.DcsI)
                    ? StdDcsCodes[Math.Max(0, Math.Min(StdDcsCodes.Length - 1, c.TxToneIdx))] : (ushort)0;
                byte txToneByte = (c.TxToneMode == SubToneMode.Ctcss)
                    ? (byte)(Math.Max(0, Math.Min(StdTones.Length - 1, c.TxToneIdx)) + 1) : (byte)0;
                int rxCode = 0;
                if (c.RxToneMode == SubToneMode.Ctcss)
                    rxCode = Math.Max(0, Math.Min(StdTones.Length - 1, c.RxToneIdx)) + 1;
                else if (c.RxToneMode == SubToneMode.DcsN || c.RxToneMode == SubToneMode.DcsI)
                    rxCode = 51 + Math.Max(0, Math.Min(StdDcsCodes.Length - 1, c.RxToneIdx));
                ushort packedDcs = (ushort)((txDcs & 0x01FF) | ((rxCode & 0x7F) << 9));
                byte flags = (byte)((c.Skip ? 1 : 0) | (c.NoTx ? 2 : 0)
                    | ((c.TxToneMode == SubToneMode.DcsN || c.TxToneMode == SubToneMode.DcsI) ? 4 : 0)
                    | (c.TxToneMode == SubToneMode.DcsI ? 8 : 0)
                    | 16 /* CH_RXSPLIT: explicit independent RX sub-tone */
                    | ((rxCode & 0x80) != 0 ? 32 : 0)
                    | (c.RxToneMode == SubToneMode.DcsI ? 64 : 0));
                Buffer.BlockCopy(BitConverter.GetBytes(packedDcs), 0, chxb, o + 10, 2);
                chxb[o + 12] = txToneByte;
                chxb[o + 13] = flags;
                byte[] nm = EncodeGbFixed(string.IsNullOrWhiteSpace(c.Name) ? ("CH" + c.Number) : c.Name, 11);
                Buffer.BlockCopy(nm, 0, chxb, o + 14, 12);
                chxb[o + 26] = c.Zone <= 15 ? c.Zone : (byte)0;
                byte pBits = (byte)(c.Power == 1 ? 0x20 : c.Power >= 2 ? ((c.Power - 1) & 3) : 0);
                chxb[o + 27] = (byte)(pBits | ((c.Mod & 7) << 2));
            }

            byte[] wxzn = new byte[4 + 15 * 12];
            wxzn[0] = (byte)'W'; wxzn[1] = (byte)'X'; wxzn[2] = (byte)'Z'; wxzn[3] = (byte)'N';
            for (int i = 0; i < 15; i++)
            {
                string zn = (zones != null && i < zones.Length) ? zones[i] : "";
                byte[] b = EncodeGbFixed(zn, 11);
                Buffer.BlockCopy(b, 0, wxzn, 4 + i * 12, 12);
            }
            return Tuple.Create(chxb, wxzn);
        }

        public byte[] ReadWxstOrBlank()
        {
            byte[] b = ReadMem(STU_BASE, 0xDA);
            if (b[0] == 'W' && b[1] == 'X' && b[2] == 'S' && b[3] == 'T' && b[4] == 1
                && Crc16X(b, 0, 0xD8) == (ushort)(b[0xD8] | (b[0xD9] << 8)))
                return b;
            byte[] fresh = new byte[0xDA];
            fresh[0] = (byte)'W'; fresh[1] = (byte)'X'; fresh[2] = (byte)'S'; fresh[3] = (byte)'T'; fresh[4] = 1;
            return fresh;
        }

        public static void FinalizeWxst(byte[] b)
        {
            b[0] = (byte)'W'; b[1] = (byte)'X'; b[2] = (byte)'S'; b[3] = (byte)'T'; b[4] = 1;
            ushort crc = Crc16X(b, 0, 0xD8);
            b[0xD8] = (byte)(crc & 0xFF);
            b[0xD9] = (byte)(crc >> 8);
        }

        // ---- Hands-free UV-32 Bootloader Flasher ----
        private static void ScrambleBlock(byte[] block, int k, int n)
        {
            int count = n < 2 ? 5 : n;
            if (k < 2 || k >= count - 2 || (k % 3) == 0) return;
            byte[] key = (k % 3) == 1 ? Key1 : Key2;
            for (int i = 0; i < block.Length; i++)
            {
                byte b = block[i];
                byte q = key[i & 3];
                if (b != 0 && b != 0xFF && b != q && b != (q ^ 0xFF))
                    block[i] = (byte)(b ^ q);
            }
        }

        private static byte[] PackBootFrame(byte cmd, byte arg, byte[] data)
        {
            int dlen = data == null ? 0 : data.Length;
            byte[] body = new byte[4 + dlen];
            body[0] = cmd; body[1] = arg;
            body[2] = (byte)((dlen >> 8) & 0xFF); body[3] = (byte)(dlen & 0xFF);
            if (dlen > 0) Buffer.BlockCopy(data, 0, body, 4, dlen);
            ushort crc = Crc16X(body);
            byte[] f = new byte[1 + body.Length + 3];
            f[0] = 0xAA;
            Buffer.BlockCopy(body, 0, f, 1, body.Length);
            f[1 + body.Length] = (byte)(crc >> 8);
            f[2 + body.Length] = (byte)(crc & 0xFF);
            f[3 + body.Length] = 0xEF;
            return f;
        }

        private Tuple<byte, byte> ReadBootFrame(int timeoutMs)
        {
            int end = Environment.TickCount + timeoutMs;
            while (Environment.TickCount < end)
            {
                byte[] b = ReadExact(1, Math.Min(100, Math.Max(10, end - Environment.TickCount)));
                if (b.Length == 0 || b[0] != 0xAA) continue;
                byte[] rest = ReadExact(7, Math.Max(150, end - Environment.TickCount));
                if (rest.Length < 7) return null;
                if (rest[2] == 0 && rest[3] == 0 && rest[6] == 0xEF)
                {
                    ushort got = (ushort)((rest[4] << 8) | rest[5]);
                    if (Crc16X(rest, 0, 4) == got)
                        return Tuple.Create(rest[0], rest[1]);
                }
            }
            return null;
        }

        private int BootCmd(byte cmd, byte arg, byte[] data, int timeoutMs, int tries)
        {
            byte[] frame = PackBootFrame(cmd, arg, data);
            for (int i = 0; i < tries; i++)
            {
                _port.DiscardInBuffer();
                _port.Write(frame, 0, frame.Length);
                var r = ReadBootFrame(timeoutMs);
                if (r != null && r.Item1 == cmd && r.Item2 != 0xE1) return r.Item2;
                if (i + 1 < tries) Drain(250);
            }
            return -1;
        }

        public void FlashFirmware(byte[] fw, Action<int, int> onProgress = null, int waitSec = 25)
        {
            if (fw == null || fw.Length < 1024 || fw.Length > PKG * MAX_BLOCKS)
                throw new InvalidDataException("固件大小异常（超出 UV-32 120 KB 限制）");
            uint sp = BitConverter.ToUInt32(fw, 0);
            uint entry = BitConverter.ToUInt32(fw, 4);
            if ((sp & 0x2FFE0000) != 0x20000000 || (entry & 1) != 1 || entry < 0x08001000 || entry >= 0x08001000 + fw.Length)
                throw new InvalidDataException(string.Format("无效的 UV-32 ARM 固件头 (SP=0x{0:X8}, Entry=0x{1:X8})", sp, entry));

            int n = (fw.Length + PKG - 1) / PKG;
            byte[] enter = PackBootFrame(0x42, 0, null);
            if (Log != null) Log(string.Format("正在自动重启手台进入 Bootloader 并刷入 {0} 块 ({1} B)...", n, fw.Length));

            int end = Environment.TickCount + waitSec * 1000;
            var tail = new List<byte>();
            int caught = -1;
            byte[] tmp = new byte[256];
            while (Environment.TickCount < end && caught < 0)
            {
                _port.Write(enter, 0, enter.Length);
                Thread.Sleep(35);
                try
                {
                    if (_port.BytesToRead > 0)
                    {
                        int r = _port.Read(tmp, 0, tmp.Length);
                        for (int i = 0; i < r; i++) tail.Add(tmp[i]);
                        for (int i = 0; i <= tail.Count - 8; i++)
                        {
                            if (tail[i] == 0xAA && tail[i + 1] == 0x42 && tail[i + 3] == 0 && tail[i + 4] == 0 && tail[i + 7] == 0xEF)
                            {
                                byte[] chk = new byte[] { tail[i + 1], tail[i + 2], tail[i + 3], tail[i + 4] };
                                if (Crc16X(chk) == (ushort)((tail[i + 5] << 8) | tail[i + 6]))
                                {
                                    caught = tail[i + 2];
                                    break;
                                }
                            }
                        }
                        if (tail.Count > 16) tail.RemoveRange(0, tail.Count - 8);
                    }
                }
                catch { }
            }
            if (caught < 0)
                throw new TimeoutException("未能捕获 Bootloader！请关闭手台后重新开机重试。");

            Drain(150);
            if (BootCmd(0x01, 0, Encoding.ASCII.GetBytes("BOOTLOADER"), 2000, 3) != 0x06)
                throw new IOException("Bootloader 握手失败");
            if (BootCmd(0x04, 0, new byte[] { (byte)n }, 2000, 3) != 0x06)
                throw new IOException("Bootloader 块数协商失败");

            for (int k = 0; k < n; k++)
            {
                byte[] blk = new byte[PKG];
                for (int i = 0; i < PKG; i++) blk[i] = 0xFF;
                int chunk = Math.Min(PKG, fw.Length - k * PKG);
                Buffer.BlockCopy(fw, k * PKG, blk, 0, chunk);
                ScrambleBlock(blk, k, n);
                bool stored = false, unanswered = false;
                for (int t = 0; t < 4; t++)
                {
                    int r = BootCmd(0x03, (byte)k, blk, 6000, 1);
                    if (r == 0x06 || (r == 0xE2 && unanswered)) { stored = true; break; }
                    if (r < 0) unanswered = true;
                    else if (r != 0xE1 && r != 0xE3)
                        throw new IOException(string.Format("第 {0}/{1} 块被拒绝 (0x{2:X2})", k + 1, n, r));
                    Drain(250);
                }
                if (!stored) throw new IOException(string.Format("写入第 {0}/{1} 块失败", k + 1, n));
                if (onProgress != null) onProgress(k + 1, n);
            }
            BootCmd(0x45, 0, null, 1000, 1);
            if (Log != null) Log("固件刷入完成，手台正在重启...");
        }
    }
}
