# Releases

## 0.4.0 — 2026-12-19 — f113dee7c499

### Functional changes
- The app is now named HeatPad RGB (before: Razer Chroma Heat Pad). An upgrade removes the old installation, and the old Start at logon entry.
- The strip also shows the GPU temperature, in the range 50 to 75 °C. The CPU range is 60 to 100 °C. The hotter of the two, relative to its range, sets the color.
- The app reads FrameView through a helper DLL that links the official NVIDIA library.
- The installer reads one CPU temperature through the NVIDIA FrameView SDK, and connects to the Razer Chroma SDK, before it installs. If one of them fails, it stops and shows the reason.
- The hardware monitor of Razer Synapse is no longer a temperature source.
- A second run of the installer repairs the installation, and a new build of the same version replaces the installed one. Neither asks a question.
- The installer stops the running app before it changes the files. It does not ask to close the app.
- A silent install (msiexec /qn) turns on Start at logon. The property AUTOSTART=0 turns it off.

### UI changes
- The logo is a green four-armed star. The installer dialogs show it too.
- The last page of the installer has two checkboxes: start the app now, and start the app at logon. Both are on.
- The progress bar of the installer does not wait at the start: the installer makes no system restore point and does not use the Restart Manager.

### Bug fixes
- The app stops within 1 second when asked. Before, it needed 6 seconds, and an uninstall or a repair waited up to 3 minutes for it.

## 0.3.0 — 2026-12-19 — 4218ad404abf

### Functional changes
- The app reads the CPU package temperature from the NVIDIA FrameView SDK, which samples each 100 ms. The strip updates each 250 ms again.
- If the FrameView SDK is not available, the app uses the hardware monitor of Razer Synapse as before.
- The installer stops with a message if .NET Framework 4.8, the Razer Chroma SDK or a CPU temperature source is missing.

### UI changes
- The Status window shows the temperature source in use.

### Bug fixes
- The strip follows the CPU temperature without a delay of many seconds. Before, the hardware monitor of Synapse gave values that were 10 seconds or more late.

## 0.2.0 — 2026-12-19 — 318d9b9a5b76

### Functional changes
- A per-user MSI installer installs the app with no administrator rights, after the user accepts the license agreement.
- The GitHub release has the MSI.
- The settings are built in. The app reads no settings file.
- The app reads the CPU package temperature from the hardware monitor of Razer Synapse 4, with no administrator rights.
  The Windows thermal zones and the LibreHardwareMonitor source are removed.
- The strip updates each 500 ms, the sample period of the Synapse hardware monitor.

### UI changes
- The tray icon is a green three-armed star on a black rounded square with an RGB outline.
- The tray menu has the items On, Status, Start at logon, Uninstall and Exit.
- Off gives the lighting of the pad back to Synapse.
- The Status window shows if the app and each runtime dependency work, the About text and the link to the repository.
- A Start menu entry starts the app.

## 0.1.0 — 2026-12-18 — c0094cb61a0f

### Functional changes
- The cooling pad strip shows the temperature: green at or below 60 °C, red at or above 100 °C, a gradient from the middle in between.
- The strip updates each 250 ms, or at the period of a slower temperature source.
- The temperature comes from the Windows thermal zones, or from LibreHardwareMonitor.
- The settings file `heatpad.json` selects the limits, the period, the temperature source and the Chroma device categories.
- The option `--identify` shows which Chroma device category reaches the cooling pad.
- The option `--demo` sweeps the temperature to show the gradient.
- A GitHub release has the exe and heatpad.json for each new version.
- The app is one exe of approximately 60 KB. It needs only .NET Framework 4.8, a part of Windows.

### UI changes
- A tray icon shows the temperature and the Chroma state, and has the command Exit.
