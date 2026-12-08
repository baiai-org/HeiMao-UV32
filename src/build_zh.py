#!/usr/bin/env python3
"""Cross-platform builder for HeiMao-UV32 Simplified Chinese firmware.

Steps:
  1. Run zh_cn.py to generate src/main_zh.c (UTF-8 -> GB2312 hex escapes).
  2. Compile src/main_zh.c + src/start.S with clang (thumbv6m-none-eabi, -Oz).
  3. Link with ld.lld against src/link.ld (--gc-sections, checks _ebss <= 0x20001000).
  4. Extract firmware/HeiMao-UV32.bin via llvm-objcopy and verify <= 122880 B.
"""
import os
import re
import shutil
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
FW_OUT = os.path.join(ROOT, "firmware", "HeiMao-UV32.bin")


def find_tool(name: str) -> str:
    p = shutil.which(name)
    if p:
        return p
    for cand in [
        rf"C:\Program Files\LLVM\bin\{name}.exe",
        rf"C:\Program Files (x86)\LLVM\bin\{name}.exe",
        f"/usr/bin/{name}",
        f"/opt/homebrew/opt/llvm/bin/{name}",
    ]:
        if os.path.exists(cand):
            return cand
    raise FileNotFoundError(f"Required LLVM tool not found: {name}")


def run(cmd: list[str], cwd: str):
    print("+", " ".join(cmd))
    subprocess.run(cmd, cwd=cwd, check=True)


def parse_ram_usage(map_path: str):
    text = open(map_path, encoding="utf-8", errors="ignore").read()
    m_sbss = re.search(r"\b([0-9a-fA-F]+)\s+\S+\s+\S+\s+_sbss\b", text)
    m_ebss = re.search(r"\b([0-9a-fA-F]+)\s+\S+\s+\S+\s+_ebss\b", text)
    if m_sbss and m_ebss:
        sbss = int(m_sbss.group(1), 16)
        ebss = int(m_ebss.group(1), 16)
        used = ebss - sbss
        print(f"RAM (.bss): {used} / 4096 bytes (_sbss=0x{sbss:08X}, _ebss=0x{ebss:08X}, free={4096 - used} B)")


def main():
    clang = find_tool("clang")
    lld = find_tool("ld.lld")
    objcopy = find_tool("llvm-objcopy")

    wx_au_cb = os.environ.get("WX_AU_CB", "0")
    wx_pager = os.environ.get("WX_PAGER", "1")

    # 1. Generate GB2312 preprocessed C source
    run([sys.executable, os.path.join(HERE, "zh_cn.py")], cwd=HERE)

    # 2. Compile
    cf = [
        f"-DWX_AU_CB={wx_au_cb}",
        f"-DWX_PAGER={wx_pager}",
        "--target=thumbv6m-none-eabi",
        "-mcpu=cortex-m0",
        "-mthumb",
        "-Oz",
        "-ffreestanding",
        "-nostdlib",
        "-fno-builtin",
        "-fno-jump-tables",
        "-fno-unwind-tables",
        "-fno-asynchronous-unwind-tables",
        "-fomit-frame-pointer",
        "-ffunction-sections",
        "-fdata-sections",
        "-Wall",
        "-Wextra",
        "-Werror",
        "-Wno-unknown-warning-option",
        "-Wno-unused-but-set-global",
    ]
    run([clang, *cf, "-c", "main_zh.c", "-o", "main_zh.o"], cwd=HERE)
    run([clang, *cf, "-c", "start.S", "-o", "start.o"], cwd=HERE)

    # 3. Link
    map_path = os.path.join(HERE, "fw_zh.map")
    run([lld, "-T", "link.ld", "--gc-sections", f"-Map={map_path}", "-o", "fw_zh.elf", "start.o", "main_zh.o"], cwd=HERE)

    # 4. Objcopy
    os.makedirs(os.path.dirname(FW_OUT), exist_ok=True)
    run([objcopy, "-O", "binary", "fw_zh.elf", FW_OUT], cwd=HERE)

    sz = os.path.getsize(FW_OUT)
    blocks = (sz + 1023) // 1024
    print(f"\nBuilt: {FW_OUT}")
    print(f"Flash: {sz} / 122880 bytes ({blocks} of 120 blocks, free={122880 - sz} B)")
    parse_ram_usage(map_path)
    if sz > 122880:
        print("ERROR: Firmware exceeds 120 KB radio flash limit!", file=sys.stderr)
        sys.exit(1)


if __name__ == "__main__":
    main()
