# AIO RF Calculator

A simple (almost) All-In-One RF calculator, suitable for telecom engineers and students.

It has various calculators designed to help in Radio-Frequency projects.

## Available calculators

- Frequency / Wavelength Calculator
- Line of Sight Calculator
- Units Converter (Metric <-> Imperial)
- Watts <-> dBm
- Isotropic Converter (dBd <-> dBi)
- ERP / EIRP Calculator
- Field Strength Calculator
- Cable Loss Calculator
- Free Space Path Loss and Received Power Calculator
- SNR Calculator
- SNR (Cascade): noise figure, equivalent noise temperature and SNR of a chain of amplifiers, mixers and attenuators (Friis formula)

## Installation

| Platform | How |
| --- | --- |
| Windows | Download the `.exe` from the [Releases](https://github.com/midelgadinho/aio-rf-calculator/releases) tab |
| Android | Download the `.apk` from the [Releases](https://github.com/midelgadinho/aio-rf-calculator/releases) tab |
| Linux | Build and run from the terminal (see below) |

### Windows

1. Open the [Releases](https://github.com/midelgadinho/aio-rf-calculator/releases) tab and download the latest `.exe`.
2. Run it. No installation is needed.

### Android

1. Open the [Releases](https://github.com/midelgadinho/aio-rf-calculator/releases) tab on your phone and download the latest `.apk`.
2. Open the downloaded file and install it. Android may ask you to allow installing apps from this source (or from "unknown sources"); this is normal for apps that are not on the Play Store.

### Linux (Ubuntu / Debian)

The program is a Windows Forms application, which does not run natively on Linux. On Linux you build a Windows executable and run it with Wine. The commands below were written for Ubuntu 26.04.

```bash
sudo apt install -y git dotnet-sdk-10.0 wine && \
git clone https://github.com/midelgadinho/aio-rf-calculator ~/aio-rf-calculator && \
cd ~/aio-rf-calculator && \
sed -i 's/net6.0-windows/net8.0-windows/' "RF Calculator.vbproj" && \
dotnet publish "RF Calculator.vbproj" -c Release -r win-x64 --self-contained true \
  -p:EnableWindowsTargeting=true -o publish && \
wine "publish/RF Calculator.exe"
```

Notes:

- If `wine` is not found, use `wine64` instead. On other distributions, install the .NET SDK and Wine with your package manager.
- The `sed` line moves the project from .NET 6 (end of life) to .NET 8. It only changes your local copy; do not commit it unless you want to change the target framework.
- `EnableWindowsTargeting` lets the Linux SDK build a `net*-windows` project.
- The first `dotnet publish` downloads packages from NuGet, so it needs internet access.
- If the folder `~/aio-rf-calculator` already exists, replace the `git clone` step with `git -C ~/aio-rf-calculator pull`.
- To run it again later: `wine ~/aio-rf-calculator/publish/"RF Calculator.exe"`

## Building from source on Windows (optional)

Open `RF Calculator.sln` in Visual Studio 2022 (with the **.NET desktop development** workload) and press **F5**.

## Troubleshooting

- **`dotnet: command not found`**: the .NET SDK is not installed or not on your `PATH`.
- **Build warning about an unsupported .NET version**: the project targets .NET 6, which is out of support. It still builds, or switch to `net8.0-windows` as shown in the Linux section.

If you have any issues while using this software, feel free to open an issue.
