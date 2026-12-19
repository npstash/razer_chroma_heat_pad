namespace HeatPad.Core;

/// <summary>A device category of the Chroma SDK that can show the strip.</summary>
public enum ChromaDevice
{
    /// <summary>
    /// The Razer Laptop Cooling Pad. Synapse shows the 15 LEDs of the mousepad category on its strip, from right to left.
    /// </summary>
    CoolingPad,

    /// <summary>Mousepad category, 15 LEDs.</summary>
    Mousepad,

    /// <summary>Mousepad category, extended layout with 20 LEDs.</summary>
    MousepadV2,

    /// <summary>Chroma Link category, 5 LEDs.</summary>
    ChromaLink,

    /// <summary>Keyboard category, 22 columns. All 6 rows of a column get the same color.</summary>
    Keyboard,
}

public static class ChromaDeviceInfo
{
    /// <summary>Gives the number of strip positions (LEDs or columns) of the device category.</summary>
    public static int LedCount(this ChromaDevice device) => device switch
    {
        ChromaDevice.CoolingPad => 15,
        ChromaDevice.Mousepad => 15,
        ChromaDevice.MousepadV2 => 20,
        ChromaDevice.ChromaLink => 5,
        ChromaDevice.Keyboard => 22,
        _ => throw new ArgumentOutOfRangeException(nameof(device), device, "Unknown device category."),
    };

    /// <summary>Gives the number of rows of the device category. Each row repeats the strip.</summary>
    public static int Rows(this ChromaDevice device) => device == ChromaDevice.Keyboard ? 6 : 1;
}

/// <summary>One device category that shows the strip.</summary>
public sealed record TargetSettings
{
    public ChromaDevice Device { get; set; } = ChromaDevice.CoolingPad;

    /// <summary>The first LED index of the strip in the device category.</summary>
    public int FirstLed { get; set; }

    /// <summary>The number of LEDs of the strip. Null uses all LEDs from FirstLed to the end.</summary>
    public int? LedCount { get; set; }
}

/// <summary>The settings of the application. They are built in: a change needs a new build.</summary>
public sealed class HeatPadSettings
{
    /// <summary>The range of the CPU package temperature.</summary>
    public TemperatureRange Cpu { get; } = new(CoolCelsius: 60, HotCelsius: 100);

    /// <summary>The range of the GPU temperature.</summary>
    public TemperatureRange Gpu { get; } = new(CoolCelsius: 50, HotCelsius: 75);

    /// <summary>The preferred period of the update loop.</summary>
    public int RefreshMilliseconds { get; } = 250;

    /// <summary>The device categories that show the strip.</summary>
    public IReadOnlyList<TargetSettings> Targets { get; } =
    [
        new TargetSettings { Device = ChromaDevice.CoolingPad },
    ];
}
