# HeatPad RGB

**A heat RGB effect for Razer Chroma and the Razer Laptop Cooling Pad. See how hot your laptop runs, at a glance.** A free Windows tray app that shows the CPU temperature
and the GPU temperature on the LED strip of the Razer Laptop Cooling Pad: green when cool, red when hot.

[![Latest release](https://img.shields.io/github/v/release/npstash/heatpad_rgb?label=download)](https://github.com/npstash/heatpad_rgb/releases/latest)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6)
![No admin rights](https://img.shields.io/badge/admin%20rights-not%20needed-44D62C)

<!-- Demo video or GIF: put the file into docs/media/ and enable the next line. -->
<!-- ![The strip changes from green to red under CPU load](docs/media/demo.gif) -->

## Features

- **Live CPU and GPU temperature on the pad.** The strip updates 4 times a second.
- **Easy to read.** When both are cool, the strip is green. From the middle, it turns yellow, orange and red.
  At the hot limit, the strip is all red. The hotter of CPU and GPU, relative to its own range, sets the color.
- **Small and light.** One 60 KB program. It uses the .NET Framework of Windows and needs no administrator rights.
- **Tray icon.** Turn the strip on or off, start the app at logon, and see the status of all dependencies.
- **Works with Razer Synapse.** When the app is off or closed, Synapse controls the lighting again.

<!-- Screenshots: put the files into docs/media/ and enable the next lines. -->
<!-- ![The tray menu](docs/media/tray-menu.png) -->
<!-- ![The status window](docs/media/status.png) -->

## Download and install

1. Download `HeatPadRGB-<version>.msi` from the [latest release](https://github.com/npstash/heatpad_rgb/releases/latest).
2. Open the MSI and accept the license agreement. The installer needs no administrator rights.
   Windows can show a SmartScreen warning, because the MSI has no signature. Select **More info > Run anyway**.
3. On the last page, keep **Start now** and **Start at logon** selected.

The installer checks the requirements below: it connects to the Razer Chroma SDK for a moment (no color changes),
and reads one CPU temperature. If a requirement is missing, it stops with the reason and installs nothing.
To remove the app, use **Settings > Apps > Installed apps**, or **Uninstall** in the tray menu.

## Requirements

- Windows 10 (version 1903 or later) or Windows 11, x64.
- A Razer Laptop Cooling Pad, and Razer Synapse 4 with Chroma. In Synapse, enable Chroma Connect for the app.
- The NVIDIA App, which installs the NVIDIA FrameView SDK. See [Temperature source](#temperature-source).

## How the colors work

Each temperature gets a value `t` from 0 to 1 in its own range. The strip shows the higher value:

| Sensor | `t` = 0 (green) at | `t` = 1 (red) at |
|---|---|---|
| CPU package | 60 °C or less | 100 °C or more |
| GPU | 50 °C or less | 75 °C or more |

For example, CPU 70 °C (`t` = 0.25) and GPU 62.5 °C (`t` = 0.5) show `t` = 0.5. If only one temperature is available,
the strip shows that one. The table below uses the CPU range.

| Temperature | Strip |
|---|---|
| 60 °C or less | All green. |
| 60 °C to 80 °C | The middle LED goes from green to yellow to orange to red. The edges stay green. |
| 80 °C | The middle is red. The edges are green. Between them: yellow, amber. |
| 80 °C to 100 °C | The red area spreads from the middle to the edges. |
| 100 °C or more | All red. |
| Unknown | All blue. |

The change is continuous. The heat of an LED is `clamp(2t - d)`:

- `t` is the temperature in the range: 0 at the cool limit, 1 at the hot limit.
- `d` is the distance of the LED from the middle: 0 in the middle, 1 at the two edges.
- Heat 0 is green, 0.5 is yellow, 0.75 is orange, 1 is red.

The update period is 250 ms. If the temperature source updates more slowly, the app uses the period of the source.

## Tray icon

Point at the icon to see the temperature and the Chroma state. Right-click the icon for the menu:

| Item | Action |
|---|---|
| On | On: the strip shows the temperature. Off: Synapse controls the lighting of the pad. The app starts with On. |
| Status | Shows if the app and each runtime dependency work: Chroma SDK, Synapse CPU temperature, .NET Framework. Also shows the version, the About text and the link to this repository. |
| Start at logon | Starts the app when you log on. The uninstaller removes this entry. |
| Uninstall | Starts the uninstall of the MSI. Available only for an MSI installation. |
| Exit | Stops the app. Synapse controls the lighting again. |

The Start menu entry **HeatPad RGB** starts the app again after **Exit**, or when **Start at logon** is off.

## Settings

The settings are in the code: [HeatPadSettings.cs](src/HeatPad.Core/HeatPadSettings.cs). Change them and make a new build.

| Setting | Value |
|---|---|
| `Cpu` | 60 to 100 °C: the range of the CPU package temperature. |
| `Gpu` | 50 to 75 °C: the range of the GPU temperature. |
| `RefreshMilliseconds` | 250: the preferred update period. A slower temperature source makes the period longer. |
| `Targets` | `CoolingPad`: the Chroma device category that shows the strip. |

## The device category of the cooling pad

The Chroma SDK has no device category for a cooling pad. Synapse 4 shows the category `mousepad` on the Razer Laptop
Cooling Pad. It spreads LEDs 0 to 14 over the strip, from right to left, and ignores LEDs 15 to 19 of `mousepadV2`.
Thus the target `CoolingPad` sends 15 LEDs in the category `mousepad`.

For a different device, start `HeatPadRGB.exe --identify`. The app lights one category at a time, for 3 seconds each:

| Color | Category |
|---|---|
| Red | `Mousepad` |
| Blue | `MousepadV2` |
| White | `ChromaLink` |
| Magenta | `Keyboard` |

`Keyboard` also changes the laptop keyboard. `Mousepad` also changes a Razer mouse mat.

To see the gradient without heat, start `HeatPadRGB.exe --demo`.
The temperature then goes from 50 °C to 110 °C and back in 20 seconds.

## Temperature source

The app reads the CPU package temperature and the GPU temperature from the **NVIDIA FrameView SDK**.
It needs no administrator rights.

- The NVIDIA App installs the SDK (`%WINDIR%\System32\FvSDK_x64.dll` and the service *NVIDIA FrameView SDK service*).
  The service samples approximately each 100 ms; the NVIDIA App overlay shows the same values.
- The app reads it through `HeatPadFv.dll`, which links the official `FvSDK_x64.lib`
  (source and build script in [native/HeatPadFv](native/HeatPadFv)). The strip updates each 250 ms.
- A GPU in a power-saving state gives 0 °C. Its value is then 0, and the CPU sets the color.
- The installer reads one CPU temperature before it installs. If the SDK is missing, does not start or gives no
  CPU temperature, the installer stops and shows the reason.
- If the SDK stops working after the installation, the strip is blue and the Status window shows the error.

## Build

A push or a pull request to `main` builds the MSI in GitHub Actions. A push to `main` with a new version in
`Directory.Build.props` publishes a GitHub release with the MSI.

To build the exe on Linux or WSL:

```bash
./run.sh build   # .local_assets/publish/HeatPadRGB.exe
./run.sh test    # runs the tests
```

`run.sh` installs the .NET SDK into `.local_assets/dotnet/`. The build draws the icon with
[make_icon.py](assets/make_icon.py), and needs Python 3. The MSI needs WiX Toolset 5 on Windows:
see [release.yml](.github/workflows/release.yml).

## License

- Source code: see [LICENSE](LICENSE).
- Installer and program: free to use, with no warranty. See [License.rtf](installer/License.rtf).

RAZER is the trademark or registered trademark of Razer Inc. NVIDIA and FrameView are trademarks of NVIDIA Corporation.
This app is not a product of Razer Inc. or NVIDIA Corporation, and they do not support it.

## Structure

| Folder | Content |
|---|---|
| `src/HeatPad.Core/` | Gradient, settings. netstandard2.0, for the tests on Linux. The exe compiles these sources in. |
| `src/HeatPad/` | Windows app: Chroma SDK, temperature sources, tray icon. |
| `native/HeatPadFv/` | Source and build script of `HeatPadFv.dll`, the helper for the NVIDIA FrameView SDK. |
| `native/prebuilt/` | The built `HeatPadFv.dll`. CI cannot build it: the build needs the installed NVIDIA FrameView SDK. |
| `tests/HeatPad.Core.Tests/` | Tests of `HeatPad.Core`. |
| `assets/` | The script that draws the icon. |
| `installer/` | The WiX source of the MSI and its license agreement. |
