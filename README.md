<div align="center">

# ⚡ ARC Power

**Power, Thermal & Hybrid Core Optimizer for Intel® Core™ Ultra & Intel® Arc™ Laptops**

[![Release](https://img.shields.io/github/v/release/L1epie/ARC-Power?include_prereleases&style=for-the-badge&color=0095FF)](https://github.com/L1epie/ARC-Power/releases/latest)
[![Platform](https://img.shields.io/badge/Windows%2011-x64-0078D4?style=for-the-badge&logo=windows)](https://github.com/L1epie/ARC-Power)
[![License](https://img.shields.io/badge/License-MIT-22C55E?style=for-the-badge)](LICENSE)

🌐 **[Download Website](https://L1epie.github.io/ARC-Power/)** · 📦 **[Releases](https://github.com/L1epie/ARC-Power/releases/latest)** · 🇷🇺 **[Русская версия](README.ru.md)**

</div>

---

> **Status:** Public beta (`v1.0-beta`). Tested on **Intel Core Ultra 9 185H (Meteor Lake) + Intel Arc Graphics**. Feature availability depends on your laptop model, BIOS/DTT firmware, and Intel driver version.
>
> **Disclaimer:** ARC Power is an unofficial open-source project by **NaZlo**. It is **not affiliated with or endorsed by Intel Corporation** or any laptop manufacturer. `Intel`, `Intel Arc`, and `Intel Core` are trademarks of Intel Corporation.

---

## Why ARC Power?

On thin laptops with **Intel® Core™ Ultra**, CPU cores (`IA`), the memory/SoC domain (`SA`), and the integrated **Intel® Arc™ GPU** (`GT`) share a strict power and current (`PL4` / `IccMax`) budget. Under Windows High Performance or aggressive turbo behavior, P-cores burn current on unnecessary frequency spikes and starve the Arc iGPU — dropping GPU clocks to `400–650 MHz` on AC (or `100 MHz` on battery) even at cool temperatures (`50–65 °C`).

**ARC Power** fixes this using documented **Windows Power Management APIs**, separate **Class 0 (E/LP-E) & Class 1 (P-core)** tuning, and direct **Intel Level Zero / IGCL** telemetry — with zero BIOS edits, zero MSR hacks, and zero interference with Intel DTT/IPF (`ipfsvc` / `dptftcs`).

### Measured Result (Core Ultra 9 185H · Built-in Calibration)
- **Unlimited CPU ceiling:** Arc iGPU averaged **`842 MHz`** (100% current-limited).
- **Calibrated `3.1 GHz` P-core cap (`AC-1`):** Arc iGPU jumped to **`1200 MHz`** (+42% GPU frequency) with cooler temps and smoother frame pacing.

---

## Key Features

- **4 Smart Base Profiles + Custom Profiles:**
  - `DC-1` (*Battery Life / Office*): Deep C-states, E/LP-E priority, capped Turbo, optional auto-switch to **60 Hz** on battery.
  - `DC-2` (*Mobile Gaming*): Prevents Arc iGPU from collapsing to `100 MHz` on battery.
  - `AC-1` (*Gaming · Arc iGPU*): Restrains CPU spikes so current headroom goes to Intel Arc.
  - `AC-2` (*Work / Code / Local AI / Rendering*): Full CPU & LPDDR5X performance under load without 10 W desktop idle waste.
- **Built-in 3-Minute Auto-Calibration:** Benchmarks CPU efficiency, combined WebGL2 + CPU gaming load, and Turbo Boost modes on your actual laptop.
- **Direct Driver Telemetry & Non-Intrusive Overlay (`Ctrl + Shift + O`):**
  - Reads GPU clock, requested clock, utilization, and throttle reason (`Current / Power / Thermal`) directly via **Intel Level Zero / IGCL**.
  - Measures **FPS, 1% Low, and Frame Time** via DXGI ETW events (`PresentMon`-style) with a click-through overlay (no DLL injection, anti-cheat safe; use Borderless Windowed mode in games).
  - Optional **HWiNFO Shared Memory** support for extra sensors.
- **Game Library & EcoQoS Background Throttling:** Scans Steam, Epic Games, and Rockstar launchers; boosts active game priority and moves background browsers/launchers (and optionally `ESRV_SVC` telemetry) to Windows Efficiency Mode during gameplay.
- **Safe Vulkan (DXVK) Helper:** Installs DXVK from official `doitsujin/dxvk` releases for older DX9/10/11 single-player games while automatically blocking DX12 and anti-cheat titles (`BattlEye`, `EasyAntiCheat`, `Vanguard`, etc.).
- **Multi-Language UI:** Built-in **English** and **Russian**, plus AI-assisted JSON localization import/export in **Settings → Language**.
- **100% Reversible:** Exports original `.pow` power plans on first launch, backs up registry/service tweaks, and offers 1-click factory reset + anonymized ZIP diagnostic export.

---

## Requirements

- **OS:** Windows 11 (x64)
- **Runtime:** Microsoft Edge WebView2 Runtime (built into Windows 11) + [.NET Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) *(if using framework-dependent build)*
- **Privileges:** Administrator rights (requested via `app.manifest` to edit Windows power plans, EcoQoS, and Task Scheduler autostart)

---

## Build from Source

```powershell
# Optional: download Remix Icon locally so UI icons work offline
powershell -ExecutionPolicy Bypass -File .\get-icons.ps1

dotnet restore .\TecnoPower.csproj
dotnet publish .\TecnoPower.csproj -c Release -r win-x64 --self-contained false