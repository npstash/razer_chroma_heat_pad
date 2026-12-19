using System.Runtime.InteropServices;

namespace HeatPad;

/// <summary>
/// Reads the CPU package temperature and the GPU temperature from the NVIDIA FrameView SDK, through HeatPadFv.dll.
/// HeatPadFv.dll links the official FvSDK_x64.lib; the NVIDIA App installs the SDK and its service.
/// The service samples the temperature approximately each 100 ms. Needs no administrator rights.
/// </summary>
internal sealed class FrameViewSource : ITemperatureSource
{
    private const string HelperLibrary = "HeatPadFv.dll";

    // FvStatus values.
    private const int Success = 0x00;

    public FrameViewSource()
    {
        int status;
        try
        {
            status = NativeMethods.HeatPadFv_Open();
        }
        catch (DllNotFoundException)
        {
            throw new InvalidOperationException($"{HelperLibrary} is missing next to the exe.");
        }
        if (status != Success)
        {
            NativeMethods.HeatPadFv_Close();
            throw new InvalidOperationException(status == 0x06
                ? "The NVIDIA FrameView SDK is not installed."
                : $"The NVIDIA FrameView SDK cannot start: status 0x{status:X}.");
        }
    }

    public string Description => "NVIDIA FrameView SDK";

    public TimeSpan UpdatePeriod => TimeSpan.FromMilliseconds(100);

    public Task<TemperatureReading> ReadAsync(CancellationToken cancellationToken)
    {
        _ = NativeMethods.HeatPadFv_Sample();
        double? cpu = NativeMethods.HeatPadFv_ReadCpuPackageTemperature(out double cpuCelsius) == Success ? cpuCelsius : null;
        double? gpu = NativeMethods.HeatPadFv_ReadGpuTemperature(out double gpuCelsius) == Success ? gpuCelsius : null;
        if (cpu is null && gpu is null)
        {
            throw new InvalidOperationException("FrameView gives no temperature yet.");
        }
        return Task.FromResult(new TemperatureReading(CpuCelsius: cpu, GpuCelsius: gpu));
    }

    public void Dispose() => NativeMethods.HeatPadFv_Close();

    private static class NativeMethods
    {
        [DllImport(HelperLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern int HeatPadFv_Open();

        [DllImport(HelperLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern int HeatPadFv_Sample();

        [DllImport(HelperLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern int HeatPadFv_ReadCpuPackageTemperature(out double celsius);

        [DllImport(HelperLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern int HeatPadFv_ReadGpuTemperature(out double celsius);

        [DllImport(HelperLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern void HeatPadFv_Close();
    }
}
