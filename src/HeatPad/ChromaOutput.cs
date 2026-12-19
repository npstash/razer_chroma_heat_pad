using HeatPad.Core;

namespace HeatPad;

/// <summary>Sends frames to the Chroma SDK. Connects again when Synapse is not available.</summary>
internal sealed unsafe class ChromaOutput : IDisposable
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    private bool _initialized;
    private DateTime _nextAttemptUtc = DateTime.MinValue;

    /// <summary>A short text for the user: the state of the connection to the Chroma SDK.</summary>
    public string Status { get; private set; } = "Chroma: not connected";

    /// <summary>Shows a frame on a device category. Gives a short result text for the user.</summary>
    public string Show(ChromaDevice device, uint[] frame)
    {
        if (!EnsureInitialized())
        {
            return $"{device}: -";
        }
        int result;
        fixed (uint* colors = frame)
        {
            result = device switch
            {
                ChromaDevice.CoolingPad or ChromaDevice.Mousepad => ChromaNative.CreateMousepadEffect(ChromaNative.MousepadCustom, colors, null),
                ChromaDevice.MousepadV2 => ChromaNative.CreateMousepadEffect(ChromaNative.MousepadCustom2, colors, null),
                ChromaDevice.ChromaLink => ChromaNative.CreateChromaLinkEffect(ChromaNative.ChromaLinkCustom, colors, null),
                ChromaDevice.Keyboard => ChromaNative.CreateKeyboardEffect(ChromaNative.KeyboardCustom, colors, null),
                _ => throw new ArgumentOutOfRangeException(nameof(device), device, "Unknown device category."),
            };
        }
        if (result == ChromaNative.ServiceNotActive)
        {
            // Synapse stopped: connect again later.
            Disconnect();
            Status = "Chroma: Synapse not active";
            return $"{device}: -";
        }
        return result switch
        {
            ChromaNative.Success => $"{device}: ok",
            ChromaNative.DeviceNotConnected or ChromaNative.NotFound => $"{device}: no device",
            _ => $"{device}: error {result}",
        };
    }

    public void Dispose() => Disconnect();

    /// <summary>Gives the lighting back to Synapse. The next Show connects again.</summary>
    public void Release()
    {
        Disconnect();
        _nextAttemptUtc = DateTime.MinValue;
        Status = "Chroma: off";
    }

    private bool EnsureInitialized()
    {
        if (_initialized)
        {
            return true;
        }
        if (DateTime.UtcNow < _nextAttemptUtc)
        {
            return false;
        }
        _nextAttemptUtc = DateTime.UtcNow + RetryDelay;
        int result;
        try
        {
            result = InitWithAppInfo();
        }
        catch (DllNotFoundException)
        {
            Status = "Chroma: no SDK, install Synapse";
            return false;
        }
        if (result != ChromaNative.Success)
        {
            Status = $"Chroma: init error {result}";
            return false;
        }
        _initialized = true;
        Status = "Chroma: ok";
        return true;
    }

    private static int InitWithAppInfo()
    {
        ChromaNative.AppInfo info = default;
        ChromaNative.Copy("HeatPad RGB", info.Title, 256);
        ChromaNative.Copy("Shows the laptop temperature on the cooling pad.", info.Description, 1024);
        ChromaNative.Copy("heatpad_rgb", info.AuthorName, 256);
        ChromaNative.Copy("-", info.AuthorContact, 256);
        // Keyboards (0x01), mousepads (0x08) and Chroma Link devices (0x20).
        info.SupportedDevice = 0x01 | 0x08 | 0x20;
        // 1 is the category "utility" (2 is "game").
        info.Category = 1;
        try
        {
            return ChromaNative.InitSDK(&info);
        }
        catch (EntryPointNotFoundException)
        {
            // An old SDK has no InitSDK.
            return ChromaNative.Init();
        }
    }

    private void Disconnect()
    {
        if (_initialized)
        {
            _initialized = false;
            // The SDK gives the lighting back to Synapse. A failure at exit needs no action.
            _ = ChromaNative.UnInit();
        }
    }
}
