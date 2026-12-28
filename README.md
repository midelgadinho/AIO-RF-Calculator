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

## Building and running

The program is a Visual Basic **Windows Forms** application. It runs natively on Windows only; on Linux and Android it runs through Wine.

| Platform | How |
| --- | --- |
| Windows | Build with Visual Studio or the .NET SDK |
| Linux | Build with the .NET SDK, run with Wine |
| Android | Run the Windows build with Winlator (experimental) |

### Windows

#### Option A: Visual Studio

1. Install [Visual Studio 2022](https://visualstudio.microsoft.com/) with the **.NET desktop development** workload.
2. Open `RF Calculator.sln`.
3. Press **F5** to build and run.

#### Option B: .NET SDK (command line)

1. Install the [.NET SDK](https://dotnet.microsoft.com/download) (8.0 or newer).
2. Open a terminal in the project folder (the one with `RF Calculator.vbproj`) and run:

```powershell
git clone https://github.com/midelgadinho/aio-rf-calculator
cd aio-rf-calculator
dotnet publish "RF Calculator.vbproj" -c Release -r win-x64 --self-contained true -o publish
.\publish\"RF Calculator.exe"
```

The `--self-contained` option bundles the .NET runtime, so the `publish` folder runs on any 64-bit Windows without installing anything else.

### Linux (Ubuntu / Debian)

Windows Forms does not run natively on Linux, so you build a Windows executable and run it with Wine. The commands below were written for Ubuntu 26.04.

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

### Android (experimental)

There is no native Android version. The Windows build can be run with [Winlator](https://github.com/brunodev85/winlator), an app that runs Windows programs on Android (ARM64 devices). This has not been tested by the author, so expect rough edges.

1. Build the `publish` folder on a PC (see the Windows or Linux section above).
2. Copy the whole `publish` folder to your phone or tablet.
3. Install Winlator and create a container (the default settings are a good start).
4. Add the `publish` folder to the container's storage and launch `RF Calculator.exe` from Winlator's file browser or shortcut.

The interface is designed for a desktop mouse and keyboard, so a touch screen is awkward and a small display may not fit the whole window.

## Troubleshooting

- **`dotnet: command not found`**: the .NET SDK is not installed or not on your `PATH`.
- **Build warning about an unsupported .NET version**: the project targets .NET 6, which is out of support. It still builds, or switch to `net8.0-windows` as shown in the Linux section.
- **Git conflict markers (`<<<<<<<`) in a source file**: the checkout is broken; run `git pull` again, or open an issue.

If you have any issues while using this software, feel free to open an issue.
