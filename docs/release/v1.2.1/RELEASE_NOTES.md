# RAMYXEN v1.2.1 — System Pressure Visibility

**Version:** `1.2.1` · **Target Platform:** Windows 11 (`x64`, Build 22000+)

## What changed

- System commit or kernel pool pressure now takes priority over the process leak baseline status, so the investigation screen reports system-wide memory trouble immediately.
- Added localized names for all exhaustion states and immediate guidance for near-limit commit and elevated nonpaged pool readings.
- The investigation summary now includes nonpaged pool usage, with an explicit kernel/driver warning when it crosses the engine threshold.
- Added a regression scenario matching the reported Task Manager readings: 94.6% commit charge and a 2.8 GiB nonpaged pool.

## Downloads

- `RAMYXEN-Portable-win-x64.zip` — self-contained portable application.
- `RAMYXEN-Setup.exe` — single-file Windows installer.
- `SHA256SUMS.txt` — checksums for both downloads.

## Verification

Native, .NET, and all four locale verification suites must pass for this release.
