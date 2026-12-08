# RAMYXEN v1.2.0 — Leak Investigation First

**Version:** `1.2.0` · **Target Platform:** Windows 11 (`x64`, Build 22000+)
**Runtime Stack:** Self-contained `.NET 10 LTS` + Windows App SDK 2.7.0 + C++20 Native Engine

## What changed

- RAMYXEN now opens on **Leak Investigation**, and the setup completion action leads directly to that workspace.
- The investigation view compares system physical use and commit pressure, reports baseline readiness, and lists up to 12 processes with sustained private-memory growth.
- Each candidate surfaces the measured trend, evidence, suspected memory domain, confidence, and suggested next steps. Stable large processes are not presented as leak candidates.
- The analyzer keeps its four-sample warm-up guardrail and exposes sample count to the UI so the first readings are clearly presented as baseline collection.
- Updated the English, Arabic, Simplified Chinese, and Japanese UI translations, four localized READMEs, user guide, and application screenshots.
- RAMYXEN remains a diagnostic tool; it does not forcibly free memory owned by other applications.

## Downloads

- `RAMYXEN-Portable-win-x64.zip` — self-contained portable application.
- `RAMYXEN-Setup.exe` — single-file Windows installer.
- `SHA256SUMS.txt` — checksums for both downloads.

## System requirements

- Windows 11 x64, build 22000 or later.
- Standard-user mode for routine monitoring; elevation is needed only for protected processes and selected ETW operations.

## Verification

Release build and native, .NET, and four-locale validation results are recorded with the release artifacts.
