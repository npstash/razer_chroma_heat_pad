using HeatPad.Core;

namespace HeatPad.Core.Tests;

public sealed class SettingsTests
{
    [Fact]
    public void Built_in_settings_use_60_to_100_degrees_for_the_cpu_and_50_to_75_degrees_for_the_gpu()
    {
        var settings = new HeatPadSettings();

        Assert.Equal(new TemperatureRange(CoolCelsius: 60, HotCelsius: 100), settings.Cpu);
        Assert.Equal(new TemperatureRange(CoolCelsius: 50, HotCelsius: 75), settings.Gpu);
        Assert.Equal(250, settings.RefreshMilliseconds);
        Assert.Equal([ChromaDevice.CoolingPad], settings.Targets.Select(t => t.Device));
    }
}
