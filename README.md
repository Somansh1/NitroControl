# NitroControl

A lightweight, performant, and advanced telemetry and fan tuning utility designed specifically for Acer Nitro laptops. It serves as an open-source, model-aware replacement for OEM software like Acer NitroSense, stripped of the bloat and featuring precise manual hardware control.

## Features

- **Precise Fan Curve Manipulation**: Take control of your thermal profile with independent manual fan curve editors for your CPU and GPU.
- **Cooling Modes**: Quickly toggle between `Auto` (letting the embedded controller manage speeds) and `Max` (forcing 100% cooling) fan modes.
- **Real-Time Telemetry**: Monitor core temperatures, fan RPMs, power wattage, and component utilization with an interactive, scrollable graph built on `LibreHardwareMonitor`.
- **Integrated Stress Testing**: Test your newly configured fan curves with an embedded multi-threaded CPU stress test.
- **System Tray Operation**: Minimizes into the Windows system tray and reliably runs in the background. Fan curve configurations are persisted across restarts.

## Tech Stack
- **.NET 8 & C#**: High-performance backend telemetry and hardware communication logic.
- **WinUI 3 (Windows App SDK)**: Beautiful, native, fluent design system featuring Mica backgrounds and smooth animations.
- **LibreHardwareMonitorLib**: Safe and detailed hardware sensor abstraction for reading and interacting with the system hardware.

## Building from Source

### Prerequisites
- Windows 10/11
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download)
- [Visual Studio 2022](https://visualstudio.microsoft.com/) with the "Windows application development" workload installed (for WinUI 3 tools).

### Steps
1. Clone this repository to your local machine:
   ```bash
   git clone https://github.com/Somansh1/NitroControl.git
   ```
2. Open `NitroControl.sln` in Visual Studio 2022.
3. Build the solution. Restore NuGet packages if they don't automatically restore.
4. Run the `NitroControl.App` project. The app requires Administrator privileges to interface with low-level hardware sensors (WMI and Ring 0 drivers).

## Project Structure

- `src/` — Contains the application source code.
  - `NitroControl.App` — The WinUI 3 user interface and frontend components.
  - `NitroControl.Core` — Telemetry monitoring, stress testing, and fan policy enforcement.
  - `NitroControl.Hardware` — Low-level backend interfacing using LibreHardwareMonitor and WMI.
- `tests/` — Unit testing and structural tests for core backend capabilities.
- `NitroControl.sln` — The root Visual Studio solution linking the backend and UI projects.

## Warning & Safety Disclaimer
*Use at your own risk.* NitroControl writes configuration changes directly to your hardware's embedded controller. Unreasonable fan curves or improper configurations can result in hardware overheating or permanent damage. The developers are not responsible for any damage caused by the use of this software.

## License
Open source under the MIT License. See [LICENSE](LICENSE) for details.
