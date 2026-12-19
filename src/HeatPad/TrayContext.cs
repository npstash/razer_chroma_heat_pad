using System.Diagnostics;
using System.Globalization;
using HeatPad.Core;
using Microsoft.Win32;

namespace HeatPad;

/// <summary>Runs the update loop and shows the state in the notification area.</summary>
internal sealed class TrayContext : ApplicationContext
{
    // NotifyIcon.Text of .NET Framework accepts a maximum of 63 characters. A longer text throws an exception.
    private const int MaxTooltipLength = 63;

    private const string IconResource = "HeatPad.ico";

    private static readonly TimeSpan IdentifyStep = TimeSpan.FromSeconds(3);

    // Identify mode: one device category at a time shows its color. The other categories are black.
    private static readonly (ChromaDevice Device, Rgb Color, string ColorName)[] IdentifyColors =
    [
        (ChromaDevice.Mousepad, Rgb.Red, "red"),
        (ChromaDevice.MousepadV2, Rgb.Blue, "blue"),
        (ChromaDevice.ChromaLink, new Rgb(R: 255, G: 255, B: 255), "white"),
        (ChromaDevice.Keyboard, new Rgb(R: 255, G: 0, B: 255), "magenta"),
    ];

    private readonly HeatPadSettings _settings;
    private readonly ITemperatureSource? _source;
    private readonly DateTime _startUtc = DateTime.UtcNow;
    private readonly ChromaOutput _chroma = new();
    private readonly NotifyIcon _icon;
    private readonly Icon _trayIcon;
    private readonly CancellationTokenSource _stop = new();
    private readonly System.Windows.Forms.Timer _timer = new();
    private bool _busy;
    private bool _disposed;

    // The state of the last update, for the status window.
    private TemperatureReading? _lastReading;
    private DateTime _lastReadingUtc;
    private string _temperatureError = "No reading yet.";
    private string _deviceResults = "No update yet.";
    private bool _devicesOk;
    private bool _enabled = true;
    private StatusWindow? _statusWindow;

    /// <param name="settings">The settings.</param>
    /// <param name="source">The temperature source. Null starts the identify mode.</param>
    public TrayContext(HeatPadSettings settings, ITemperatureSource? source)
    {
        _settings = settings;
        _source = source;
        var autostart = new ToolStripMenuItem("Start at logon") { CheckOnClick = true, Checked = Autostart.IsEnabled };
        autostart.CheckedChanged += (_, _) => SetAutostart(autostart.Checked);
        var uninstall = new ToolStripMenuItem("Uninstall");
        uninstall.Click += (_, _) => Uninstall();
        var enabled = new ToolStripMenuItem("On") { CheckOnClick = true, Checked = true };
        enabled.CheckedChanged += (_, _) => SetEnabled(enabled.Checked);
        var menu = new ContextMenuStrip();
        menu.Opening += (_, _) => uninstall.Enabled = Installation.ProductCode() is not null;
        menu.Items.Add(enabled);
        menu.Items.Add("Status", image: null, onClick: (_, _) => ShowStatus());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(autostart);
        menu.Items.Add(uninstall);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", image: null, onClick: (_, _) => Stop());
        _trayIcon = LoadIcon(SystemInformation.SmallIconSize);
        _icon = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = "HeatPad RGB",
            ContextMenuStrip = menu,
            Visible = true,
        };
        // An exception on the UI thread shows in the tooltip, not in an error dialog.
        Application.ThreadException += OnThreadException;
        Start();
    }

    protected override void Dispose(bool disposing)
    {
        // ExitThread disposes the context, and the caller disposes it again. After the end of the message loop,
        // the removal of the ThreadException handler blocks for seconds: thus clean up only once.
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        if (disposing)
        {
            Application.ThreadException -= OnThreadException;
            _stop.Cancel();
            _timer.Dispose();
            _icon.Visible = false;
            _icon.ContextMenuStrip?.Dispose();
            _icon.Dispose();
            _trayIcon.Dispose();
            _chroma.Dispose();
            _source?.Dispose();
            _stop.Dispose();
        }
        base.Dispose(disposing);
    }

    private static Icon LoadIcon(Size size)
    {
        using Stream stream = typeof(TrayContext).Assembly.GetManifestResourceStream(IconResource)
            ?? throw new InvalidOperationException("The exe has no icon resource.");
        return new Icon(stream, size);
    }

    private static void SetAutostart(bool enabled)
    {
        if (enabled)
        {
            Autostart.Enable();
        }
        else
        {
            Autostart.Disable();
        }
    }

    private static void Uninstall()
    {
        if (Installation.ProductCode() is string productCode)
        {
            // The installer closes this app before it removes the files.
            Installation.StartUninstall(productCode);
        }
    }

    /// <summary>Gives the installed .NET Framework 4 release, e.g. "4.8.1 (533325)".</summary>
    private static (bool Ok, string Text) DotNetFramework()
    {
        using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full");
        int release = key?.GetValue("Release") is int value ? value : 0;
        string name = release >= 533320 ? "4.8.1" : release >= 528040 ? "4.8" : "older than 4.8";
        return (release >= 528040, $".NET Framework {name} (release {release})");
    }

    /// <summary>Off gives the lighting of the pad back to Synapse. On takes it again.</summary>
    private void SetEnabled(bool enabled)
    {
        _enabled = enabled;
        if (!enabled)
        {
            _chroma.Release();
            SetText("Off: Synapse controls the pad");
        }
    }

    private void ShowStatus()
    {
        if (_statusWindow is not null)
        {
            _statusWindow.Activate();
            return;
        }
        var lines = new List<StatusLine>();
        lines.Add(_enabled
            ? new StatusLine(Ok: _chroma.Status == "Chroma: ok" && _devicesOk, Text: $"{_chroma.Status}. {_deviceResults}")
            : new StatusLine(Ok: true, Text: "Off: Synapse controls the pad."));
        if (_source is null)
        {
            lines.Add(new StatusLine(Ok: true, Text: "Temperatures: not used in the identify mode."));
        }
        else if (_lastReading is { } reading)
        {
            double age = (DateTime.UtcNow - _lastReadingUtc).TotalSeconds;
            lines.Add(new StatusLine(Ok: age < 5 && reading.CpuCelsius is not null, Text: TemperatureLine(
                name: "CPU", celsius: reading.CpuCelsius, range: _settings.Cpu, age: age)));
            lines.Add(new StatusLine(Ok: age < 5 && reading.GpuCelsius is not null, Text: TemperatureLine(
                name: "GPU", celsius: reading.GpuCelsius, range: _settings.Gpu, age: age)));
        }
        else
        {
            lines.Add(new StatusLine(Ok: false, Text: $"Temperatures: {_temperatureError} ({_source.Description})."));
        }
        (bool dotNetOk, string dotNet) = DotNetFramework();
        lines.Add(new StatusLine(Ok: dotNetOk, Text: dotNet));
        lines.Add(new StatusLine(Ok: true, Text: "Start at logon: " + (Autostart.IsEnabled ? "on." : "off.")));
        lines.Add(new StatusLine(Ok: true, Text: "Installed with the MSI: " + (Installation.ProductCode() is null ? "no." : "yes.")));

        using Icon appIcon = LoadIcon(new Size(64, 64));
        _statusWindow = new StatusWindow(lines: lines, appIcon: appIcon);
        try
        {
            _ = _statusWindow.ShowDialog();
        }
        finally
        {
            _statusWindow.Dispose();
            _statusWindow = null;
        }
    }

    /// <summary>Stops the app, e.g. when the installer asks for it.</summary>
    public void RequestExit() => Stop();

    private string TemperatureLine(string name, double? celsius, TemperatureRange range, double age) => celsius is double value
        ? string.Format(
            CultureInfo.CurrentCulture,
            "{0} temperature: {1:F0} °C (range {2:F0} to {3:F0} °C), {4:F1} s ago ({5}).",
            name,
            value,
            range.CoolCelsius,
            range.HotCelsius,
            age,
            _source?.Description)
        : $"{name} temperature: not available from {_source?.Description}.";

    private void Stop()
    {
        _stop.Cancel();
        _timer.Stop();
        ExitThread();
    }

    private void Start()
    {
        TimeSpan period = RefreshPeriod.Effective(
            preferred: TimeSpan.FromMilliseconds(_settings.RefreshMilliseconds),
            sourcePeriod: _source?.UpdatePeriod ?? TimeSpan.Zero);
        _timer.Interval = (int)Math.Max(1, period.TotalMilliseconds);
        _timer.Tick += async (_, _) => await OnTickAsync().ConfigureAwait(true);
        _timer.Start();
        _ = OnTickAsync();
    }

    private async Task OnTickAsync()
    {
        // A slow read must not start a second update. Off: Synapse controls the pad.
        if (_busy || !_enabled || _stop.IsCancellationRequested)
        {
            return;
        }
        _busy = true;
        try
        {
            if (_source is null)
            {
                IdentifyTick();
            }
            else
            {
                await TickAsync(source: _source, cancellationToken: _stop.Token).ConfigureAwait(true);
            }
        }
        catch (OperationCanceledException)
        {
            // Exit.
        }
        catch (Exception error)
        {
            // Show the error in the tooltip. An exception must not stop the app with an error dialog.
            SetText("Error: " + error.Message);
        }
        finally
        {
            _busy = false;
        }
    }

    private void IdentifyTick()
    {
        int step = (int)((DateTime.UtcNow - _startUtc).TotalMilliseconds / IdentifyStep.TotalMilliseconds) % IdentifyColors.Length;
        (ChromaDevice lit, Rgb litColor, string colorName) = IdentifyColors[step];
        foreach ((ChromaDevice device, _, _) in IdentifyColors)
        {
            var target = new TargetSettings { Device = device };
            Rgb color = device == lit ? litColor : new Rgb(R: 0, G: 0, B: 0);
            _ = _chroma.Show(device: device, frame: StripFrame.Solid(target: target, color: color));
        }
        SetText($"Identify: {lit} is {colorName}\n{_chroma.Status}");
    }

    private async Task TickAsync(ITemperatureSource source, CancellationToken cancellationToken)
    {
        string temperatureText;
        TemperatureReading? reading;
        try
        {
            reading = await source.ReadAsync(cancellationToken).ConfigureAwait(true);
            _lastReading = reading;
            _lastReadingUtc = DateTime.UtcNow;
            temperatureText = string.Format(
                CultureInfo.CurrentCulture,
                "CPU {0} GPU {1}",
                reading.Value.CpuCelsius is double cpu ? cpu.ToString("F0", CultureInfo.CurrentCulture) + " °C" : "-",
                reading.Value.GpuCelsius is double gpu ? gpu.ToString("F0", CultureInfo.CurrentCulture) + " °C" : "-");
        }
        catch (Exception error) when (error is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            reading = null;
            _lastReading = null;
            _temperatureError = error.Message;
            temperatureText = "Temp: " + error.Message;
        }

        // Two targets can use parts of the same device category: merge their frames into one effect.
        var frames = new Dictionary<ChromaDevice, uint[]>();
        double? load = reading is { } r
            ? HeatLoad.Combined(cpuCelsius: r.CpuCelsius, gpuCelsius: r.GpuCelsius, cpu: _settings.Cpu, gpu: _settings.Gpu)
            : null;
        foreach (TargetSettings target in _settings.Targets)
        {
            uint[] frame = load is double value
                ? StripFrame.RenderLoad(load: value, target: target)
                : StripFrame.Unknown(target);
            if (frames.TryGetValue(target.Device, out uint[]? merged))
            {
                StripFrame.Overlay(destination: merged, source: frame);
            }
            else
            {
                frames[target.Device] = frame;
            }
        }
        var results = new List<string>();
        var allResults = new List<string>();
        foreach (KeyValuePair<ChromaDevice, uint[]> entry in frames)
        {
            string result = _chroma.Show(device: entry.Key, frame: entry.Value);
            allResults.Add(result);
            if (!result.EndsWith(": ok", StringComparison.Ordinal))
            {
                results.Add(result);
            }
        }
        _devicesOk = results.Count == 0;
        _deviceResults = string.Join(", ", allResults);

        string text = $"{temperatureText}\n{_chroma.Status}";
        SetText(results.Count == 0 ? text : $"{text}\n{string.Join(", ", results)}");
    }

    private void OnThreadException(object sender, ThreadExceptionEventArgs e) => SetText("Error: " + e.Exception.Message);

    private void SetText(string text) =>
        _icon.Text = text.Length <= MaxTooltipLength ? text : text.Substring(0, MaxTooltipLength);
}
