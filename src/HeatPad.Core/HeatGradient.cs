namespace HeatPad.Core;

/// <summary>
/// Calculates the colors of the LED strip from a temperature.
/// </summary>
/// <remarks>
/// The temperature gives a load value t from 0 (cool limit) to 1 (hot limit).
/// Each LED has a distance d from the middle of the strip: 0 in the middle, 1 at the two edges.
/// The heat of an LED is clamp(2t - d). Thus the middle goes from green to red in the first half
/// of the range. In the second half, the red area spreads to the edges.
/// The heat goes on the hue path green (120°), yellow (60°), orange (30°), red (0°).
/// </remarks>
public static class HeatGradient
{
    /// <summary>Gives the load value: 0 at or below the cool limit, 1 at or above the hot limit.</summary>
    public static double Load(double celsius, double coolCelsius, double hotCelsius)
    {
        if (!(hotCelsius > coolCelsius))
        {
            throw new ArgumentException("The hot limit must be above the cool limit.", nameof(hotCelsius));
        }
        if (double.IsNaN(celsius))
        {
            return 0;
        }
        return Clamp01((celsius - coolCelsius) / (hotCelsius - coolCelsius));
    }

    /// <summary>Gives the distance of an LED from the middle of the strip: 0 in the middle, 1 at an edge.</summary>
    public static double DistanceFromMiddle(int index, int ledCount)
    {
        if (ledCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(ledCount), ledCount, "The strip needs one LED or more.");
        }
        if (index < 0 || index >= ledCount)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "The index must be inside the strip.");
        }
        if (ledCount == 1)
        {
            return 0;
        }
        double position = (2.0 * index / (ledCount - 1)) - 1.0;
        return Math.Abs(position);
    }

    /// <summary>Gives the heat of an LED from 0 (green) to 1 (red).</summary>
    public static double LedHeat(double load, double distanceFromMiddle) =>
        Clamp01((2.0 * Clamp01(load)) - Clamp01(distanceFromMiddle));

    /// <summary>Gives the color of a heat value: 0 is green, 0.5 is yellow, 0.75 is orange, 1 is red.</summary>
    public static Rgb ColorOf(double heat)
    {
        double h = Clamp01(heat);
        if (h <= 0.5)
        {
            return new Rgb(R: ToByte(2.0 * h), G: 255, B: 0);
        }
        return new Rgb(R: 255, G: ToByte(2.0 - (2.0 * h)), B: 0);
    }

    /// <summary>Gives the colors of all LEDs of a strip, from the first LED to the last LED.</summary>
    public static Rgb[] Render(double celsius, int ledCount, double coolCelsius, double hotCelsius) =>
        RenderLoad(load: Load(celsius: celsius, coolCelsius: coolCelsius, hotCelsius: hotCelsius), ledCount: ledCount);

    /// <summary>Gives the colors of all LEDs of a strip for a load value from 0 to 1.</summary>
    public static Rgb[] RenderLoad(double load, int ledCount)
    {
        var colors = new Rgb[ledCount];
        for (int i = 0; i < ledCount; i++)
        {
            colors[i] = ColorOf(LedHeat(load: load, distanceFromMiddle: DistanceFromMiddle(index: i, ledCount: ledCount)));
        }
        return colors;
    }

    private static double Clamp01(double value) => value < 0.0 ? 0.0 : value > 1.0 ? 1.0 : value;

    private static byte ToByte(double fraction) => (byte)Math.Round(Clamp01(fraction) * 255.0);
}
