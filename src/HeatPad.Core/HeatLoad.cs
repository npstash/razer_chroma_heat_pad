namespace HeatPad.Core;

/// <summary>A temperature range: the strip is all green at Cool or less, and all red at Hot or more.</summary>
public readonly record struct TemperatureRange(double CoolCelsius, double HotCelsius);

/// <summary>Combines the CPU and the GPU temperature into one load value for the strip.</summary>
public static class HeatLoad
{
    /// <summary>
    /// Normalizes each temperature into its own range (0 at Cool, 1 at Hot), and gives the higher value.
    /// A missing temperature is ignored. Gives null if both are missing.
    /// </summary>
    public static double? Combined(double? cpuCelsius, double? gpuCelsius, TemperatureRange cpu, TemperatureRange gpu)
    {
        double? cpuLoad = cpuCelsius is double c
            ? HeatGradient.Load(celsius: c, coolCelsius: cpu.CoolCelsius, hotCelsius: cpu.HotCelsius)
            : null;
        double? gpuLoad = gpuCelsius is double g
            ? HeatGradient.Load(celsius: g, coolCelsius: gpu.CoolCelsius, hotCelsius: gpu.HotCelsius)
            : null;
        if (cpuLoad is double a && gpuLoad is double b)
        {
            return Math.Max(a, b);
        }
        return cpuLoad ?? gpuLoad;
    }
}
