#!/usr/bin/env python3
"""Generate external SPI NOR Flash 16x16 GB2312 font pack (wavex-hz-font.bin) for WaveX UV-32.

Layout at HZ_BASE (0x1B7000, 220 KB reserved up to 0x1EDFFF):
  Header (16 bytes):
    0..3   : b"WXHZ"
    4      : version = 1
    5      : glyph width  = 16
    6      : glyph height = 16
    7      : flags = 0 (1bpp, MSB-first, 2 bytes/row, 32 bytes/glyph)
    8..11  : glyph count  = 6956 (uint32 LE)
    12..15 : payload size = 222592 (uint32 LE)
  Glyphs (6956 * 32 = 222592 bytes):
    Index 0..93     : GB2312 zone 0xA1 (punctuation & symbols: 。、“”《》【】·—…)
    Index 94..187   : GB2312 zone 0xA3 (full-width punctuation/digits/Latin: ，！？：（）)
    Index 188..6955 : GB2312 zones 0xB0..0xF7 (Level 1 + Level 2 Hanzi, 6763 chars in 6768 slots)

Uses Windows GDI with SimSun (NONANTIALIASED_QUALITY) so the embedded hand-tuned
16x16 pixel bitmap strikes (EBDT/EBLC) are extracted with zero blur.
"""
import ctypes
from ctypes import wintypes
import os
import struct
import sys

W, H = 16, 16
STRIDE = (W * H) // 8  # 32 bytes per glyph

# GDI constants
BI_RGB = 0
DIB_RGB_COLORS = 0
NONANTIALIASED_QUALITY = 3
DEFAULT_CHARSET = 1
FW_NORMAL = 400
OUT_DEFAULT_PRECIS = 0
CLIP_DEFAULT_PRECIS = 0
FIXED_PITCH = 1
FF_DONTCARE = 0
TRANSPARENT = 1


class BITMAPINFOHEADER(ctypes.Structure):
    _fields_ = [
        ("biSize", wintypes.DWORD),
        ("biWidth", wintypes.LONG),
        ("biHeight", wintypes.LONG),
        ("biPlanes", wintypes.WORD),
        ("biBitCount", wintypes.WORD),
        ("biCompression", wintypes.DWORD),
        ("biSizeImage", wintypes.DWORD),
        ("biXPelsPerMeter", wintypes.LONG),
        ("biYPelsPerMeter", wintypes.LONG),
        ("biClrUsed", wintypes.DWORD),
        ("biClrImportant", wintypes.DWORD),
    ]


class BITMAPINFO(ctypes.Structure):
    _fields_ = [("bmiHeader", BITMAPINFOHEADER), ("bmiColors", wintypes.DWORD * 3)]


class RECT(ctypes.Structure):
    _fields_ = [
        ("left", wintypes.LONG),
        ("top", wintypes.LONG),
        ("right", wintypes.LONG),
        ("bottom", wintypes.LONG),
    ]


class GdiRenderer:
    def __init__(self, face="SimSun", size=16):
        self.gdi32 = ctypes.windll.gdi32
        self.user32 = ctypes.windll.user32

        self.gdi32.CreateCompatibleDC.argtypes = [wintypes.HDC]
        self.gdi32.CreateCompatibleDC.restype = wintypes.HDC
        self.gdi32.CreateDIBSection.argtypes = [
            wintypes.HDC, ctypes.POINTER(BITMAPINFO), wintypes.UINT,
            ctypes.POINTER(ctypes.c_void_p), wintypes.HANDLE, wintypes.DWORD,
        ]
        self.gdi32.CreateDIBSection.restype = wintypes.HBITMAP
        self.gdi32.SelectObject.argtypes = [wintypes.HDC, wintypes.HGDIOBJ]
        self.gdi32.SelectObject.restype = wintypes.HGDIOBJ
        self.gdi32.CreateFontW.argtypes = [
            ctypes.c_int, ctypes.c_int, ctypes.c_int, ctypes.c_int, ctypes.c_int,
            wintypes.DWORD, wintypes.DWORD, wintypes.DWORD, wintypes.DWORD,
            wintypes.DWORD, wintypes.DWORD, wintypes.DWORD, wintypes.DWORD,
            wintypes.LPCWSTR,
        ]
        self.gdi32.CreateFontW.restype = wintypes.HFONT
        self.gdi32.TextOutW.argtypes = [wintypes.HDC, ctypes.c_int, ctypes.c_int, wintypes.LPCWSTR, ctypes.c_int]
        self.gdi32.TextOutW.restype = wintypes.BOOL
        self.gdi32.SetTextColor.argtypes = [wintypes.HDC, wintypes.DWORD]
        self.gdi32.SetBkColor.argtypes = [wintypes.HDC, wintypes.DWORD]
        self.gdi32.SetBkMode.argtypes = [wintypes.HDC, ctypes.c_int]
        self.gdi32.DeleteObject.argtypes = [wintypes.HGDIOBJ]
        self.gdi32.DeleteDC.argtypes = [wintypes.HDC]
        self.gdi32.GdiFlush.argtypes = []

        self.hdc = self.gdi32.CreateCompatibleDC(None)
        bmi = BITMAPINFO()
        bmi.bmiHeader.biSize = ctypes.sizeof(BITMAPINFOHEADER)
        bmi.bmiHeader.biWidth = W
        bmi.bmiHeader.biHeight = -H  # top-down DIB
        bmi.bmiHeader.biPlanes = 1
        bmi.bmiHeader.biBitCount = 32
        bmi.bmiHeader.biCompression = BI_RGB

        self.bits = ctypes.c_void_p()
        self.hbmp = self.gdi32.CreateDIBSection(self.hdc, ctypes.byref(bmi), DIB_RGB_COLORS, ctypes.byref(self.bits), None, 0)
        self.old_bmp = self.gdi32.SelectObject(self.hdc, self.hbmp)

        # Negative height requests exact character pixel height (triggers SimSun 16px bitmap strike)
        self.hfont = self.gdi32.CreateFontW(
            -size, 0, 0, 0, FW_NORMAL, 0, 0, 0,
            DEFAULT_CHARSET, OUT_DEFAULT_PRECIS, CLIP_DEFAULT_PRECIS,
            NONANTIALIASED_QUALITY, FIXED_PITCH | FF_DONTCARE, face,
        )
        self.old_font = self.gdi32.SelectObject(self.hdc, self.hfont)
        self.gdi32.SetTextColor(self.hdc, 0x00FFFFFF)
        self.gdi32.SetBkColor(self.hdc, 0x00000000)
        self.gdi32.SetBkMode(self.hdc, 2)  # OPAQUE
        self.buf_type = ctypes.c_uint32 * (W * H)

    def render(self, ch: str) -> bytes:
        # Clear DIB to black
        ctypes.memset(self.bits.value, 0, W * H * 4)
        self.gdi32.TextOutW(self.hdc, 0, 0, ch, len(ch))
        self.gdi32.GdiFlush()
        pixels = self.buf_type.from_address(self.bits.value)
        out = bytearray(STRIDE)
        for y in range(H):
            row_bits = 0
            base = y * W
            for x in range(W):
                if (pixels[base + x] & 0xFF) >= 128:
                    row_bits |= 1 << (15 - x)
            out[y * 2] = (row_bits >> 8) & 0xFF
            out[y * 2 + 1] = row_bits & 0xFF
        return bytes(out)

    def close(self):
        self.gdi32.SelectObject(self.hdc, self.old_font)
        self.gdi32.SelectObject(self.hdc, self.old_bmp)
        self.gdi32.DeleteObject(self.hfont)
        self.gdi32.DeleteObject(self.hbmp)
        self.gdi32.DeleteDC(self.hdc)


def gb2312_index(b0: int, b1: int) -> int:
    if b0 == 0xA1 and 0xA1 <= b1 <= 0xFE:
        return b1 - 0xA1
    if b0 == 0xA3 and 0xA1 <= b1 <= 0xFE:
        return 94 + (b1 - 0xA1)
    if 0xB0 <= b0 <= 0xF7 and 0xA1 <= b1 <= 0xFE:
        return 188 + (b0 - 0xB0) * 94 + (b1 - 0xA1)
    raise ValueError(f"Out of range GB2312: {b0:02X} {b1:02X}")


def preview_glyph(glyph: bytes) -> str:
    rows = []
    for y in range(H):
        v = (glyph[y * 2] << 8) | glyph[y * 2 + 1]
        rows.append("".join("##" if (v & (1 << (15 - x))) else ".." for x in range(W)))
    return "\n".join(rows)


def main():
    out_path = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "..", "firmware", "wavex-hz-font.bin")
    out_path = os.path.abspath(out_path)

    zones = [0xA1, 0xA3] + list(range(0xB0, 0xF8))
    total_slots = len(zones) * 94
    assert total_slots == 6956

    renderer = GdiRenderer("SimSun", 16)
    payload = bytearray()
    valid_count = 0
    try:
        for b0 in zones:
            for b1 in range(0xA1, 0xFF):
                raw = bytes([b0, b1])
                try:
                    ch = raw.decode("gb2312")
                    g = renderer.render(ch)
                    valid_count += 1
                except UnicodeDecodeError:
                    g = bytes(STRIDE)
                payload.extend(g)
    finally:
        renderer.close()

    assert len(payload) == total_slots * STRIDE == 222592
    header = struct.pack("<4sBBBBII", b"WXHZ", 1, W, H, 0, total_slots, len(payload))
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, "wb") as f:
        f.write(header)
        f.write(payload)

    print(f"Generated {out_path}")
    print(f"  Header: 16 B, Payload: {len(payload)} B, Total: {len(header) + len(payload)} B ({(len(header)+len(payload))/1024:.2f} KB)")
    print(f"  Slots: {total_slots}, Valid GB2312 chars: {valid_count}, Max budget (0x1B7000..0x1EDFFF): 225280 B")

    # Sanity preview for a few chars (including Level 2 '圳'!)
    for sample in ["频", "圳", "噪", "，"]:
        b = sample.encode("gb2312")
        idx = gb2312_index(b[0], b[1])
        g = bytes(payload[idx * STRIDE : (idx + 1) * STRIDE])
        print(f"\n--- Preview '{sample}' (GB2312 {b[0]:02X}{b[1]:02X}, idx={idx}) ---")
        print(preview_glyph(g))


if __name__ == "__main__":
    main()
