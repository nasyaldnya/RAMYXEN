# RAMYXEN v1.2.2 — Kernel Pool-Tag Investigation

**Version:** `1.2.2` · **Target platform:** Windows 11 (`x64`, Build 22000+)

## What changed

- Samples kernel paged and nonpaged pool counters grouped by four-character pool tag every five seconds.
- Ranks persistent pool-tag growth across a rolling sample window to help narrow down kernel or driver memory pressure.
- Shows an optional driver hint when a local Windows Driver Kit `pooltag.txt` mapping is available.
- Reports unavailable pool-tag data clearly when Windows does not return the counters.

Pool tags are system-wide accounting clues. A tag-to-driver mapping is not proof of ownership or a leak, and this feature does not identify individual allocations or safely free kernel memory. Use Windows debugging tools for allocation-stack evidence; RAMYXEN does not free another process's or the kernel's allocations.

## Downloads

The GitHub Release attaches `RAMYXEN-Setup.exe` (single-file installer), `RAMYXEN-Portable-win-x64.zip` (self-contained portable build), and `SHA256SUMS.txt` (integrity checks for both downloads).

## Platform

Windows 11 x64, build 22000 or later. The application and .NET runtime are self-contained.
