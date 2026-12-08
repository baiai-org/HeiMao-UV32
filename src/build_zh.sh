#!/bin/sh
# Build WaveX UV-32 Simplified Chinese firmware (requires python3, clang, lld, llvm-objcopy).
set -e
cd "$(dirname "$0")"
python3 build_zh.py
