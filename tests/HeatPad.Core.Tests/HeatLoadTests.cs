using HeatPad.Core;

namespace HeatPad.Core.Tests;

public sealed class HeatLoadTests
{
    private static readonly TemperatureRange Cpu = new(CoolCelsius: 60, HotCelsius: 100);
    private static readonly TemperatureRange Gpu = new(CoolCelsius: 50, HotCelsius: 75);

    [Theory]
    [InlineData(70.0, 62.5, 0.5)]
    [InlineData(90.0, 55.0, 0.75)]
    [InlineData(50.0, 40.0, 0.0)]
    [InlineData(110.0, 60.0, 1.0)]
    [InlineData(65.0, 80.0, 1.0)]
    public void Higher_normalized_temperature_wins(double cpu, double gpu, double expected)
    {
        Assert.Equal(expected, HeatLoad.Combined(cpuCelsius: cpu, gpuCelsius: gpu, cpu: Cpu, gpu: Gpu)!.Value, precision: 9);
    }

    [Fact]
    public void Missing_gpu_uses_the_cpu()
    {
        Assert.Equal(0.25, HeatLoad.Combined(cpuCelsius: 70, gpuCelsius: null, cpu: Cpu, gpu: Gpu)!.Value, precision: 9);
    }

    [Fact]
    public void Missing_cpu_uses_the_gpu()
    {
        Assert.Equal(0.2, HeatLoad.Combined(cpuCelsius: null, gpuCelsius: 55, cpu: Cpu, gpu: Gpu)!.Value, precision: 9);
    }

    [Fact]
    public void Both_missing_gives_no_load()
    {
        Assert.Null(HeatLoad.Combined(cpuCelsius: null, gpuCelsius: null, cpu: Cpu, gpu: Gpu));
    }

    [Fact]
    public void Load_render_equals_temperature_render()
    {
        var target = new TargetSettings { Device = ChromaDevice.CoolingPad };

        Assert.Equal(
            StripFrame.Render(celsius: 80, target: target, coolCelsius: 60, hotCelsius: 100),
            StripFrame.RenderLoad(load: 0.5, target: target));
    }
}
