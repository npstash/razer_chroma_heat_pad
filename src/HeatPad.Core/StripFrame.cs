namespace HeatPad.Core;

/// <summary>Makes the color array of a device category.</summary>
public static class StripFrame
{
    /// <summary>
    /// Gives a COLORREF for each LED of the device category, row by row. LEDs outside the strip are black.
    /// </summary>
    public static uint[] Render(double celsius, TargetSettings target, double coolCelsius, double hotCelsius) =>
        RenderLoad(load: HeatGradient.Load(celsius: celsius, coolCelsius: coolCelsius, hotCelsius: hotCelsius), target: target);

    /// <summary>Gives a COLORREF for each LED of the device category for a load value from 0 to 1.</summary>
    public static uint[] RenderLoad(double load, TargetSettings target) =>
        Expand(target: target, strip: HeatGradient.RenderLoad(load: load, ledCount: StripLength(target)));

    /// <summary>
    /// Gives the frame for an unknown temperature: the strip is blue. Blue is not on the heat scale.
    /// </summary>
    public static uint[] Unknown(TargetSettings target) => Solid(target: target, color: Rgb.Blue);

    /// <summary>Gives a frame with one color on the strip.</summary>
    public static uint[] Solid(TargetSettings target, Rgb color)
    {
        Rgb[] strip = Enumerable.Repeat(color, StripLength(target)).ToArray();
        return Expand(target: target, strip: strip);
    }

    /// <summary>Copies each LED of the source frame that is not black into the destination frame.</summary>
    public static void Overlay(uint[] destination, uint[] source)
    {
        if (source.Length != destination.Length)
        {
            throw new ArgumentException("The two frames must have the same length.", nameof(source));
        }
        for (int i = 0; i < source.Length; i++)
        {
            if (source[i] != 0)
            {
                destination[i] = source[i];
            }
        }
    }

    private static int StripLength(TargetSettings target) =>
        target.LedCount ?? (target.Device.LedCount() - target.FirstLed);

    private static uint[] Expand(TargetSettings target, Rgb[] strip)
    {
        int columns = target.Device.LedCount();
        int rows = target.Device.Rows();
        var frame = new uint[rows * columns];
        for (int row = 0; row < rows; row++)
        {
            for (int i = 0; i < strip.Length; i++)
            {
                frame[(row * columns) + target.FirstLed + i] = strip[i].ToColorRef();
            }
        }
        return frame;
    }
}
