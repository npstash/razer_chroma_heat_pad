// A small C interface over the NVIDIA FrameView SDK: it reads the CPU package temperature and the GPU temperature.
// It also has the custom actions of the installer that check the runtime dependencies.
// It links FvSDK_x64.lib of the installed NVIDIA FrameView SDK and calls only the documented FvSDK functions.
#include <windows.h>
#include <msi.h>
#include <msiquery.h>
#include <string>
#include <vector>
#include "FvSDK.h"

static FvSession g_session = nullptr;

extern "C" __declspec(dllexport) int __cdecl HeatPadFv_Open(void)
{
    FvStatus status = FvSDK_Initialize();
    if (status != FV_SUCCESS)
    {
        return status;
    }
    status = FvSDK_CreateSession(&g_session);
    if (status != FV_SUCCESS)
    {
        return status;
    }
    FvMetricType metrics[] = { eCPUPkgTemp, eGPUTemp };
    status = FvSDK_EnableMetrics(g_session, metrics, 2);
    if (status != FV_SUCCESS)
    {
        return status;
    }
    status = FvSDK_StartSession(g_session);
    // A session of another client can run already: the service then also gives the data to this session.
    return status == FV_SDK_SESSION_IN_PROGRESS ? FV_SUCCESS : status;
}

// Copies the samples of one metric since the last call. Gives FV_NO_DATA if there is no sample.
template <typename T>
static int ReadSamples(FvMetricType type, std::vector<T>& data)
{
    Samples samples;
    samples.type = type;
    samples.mData = nullptr;
    // The first call gives the number of samples.
    FvSDK_ReadData(g_session, &samples, 1);
    if (samples.mNumSamples == 0)
    {
        return FV_NO_DATA;
    }
    data.assign(samples.mNumSamples, T());
    samples.mData = data.data();
    FvStatus status = FvSDK_ReadData(g_session, &samples, 1);
    if (status != FV_SUCCESS)
    {
        return status;
    }
    if (samples.mNumSamples < data.size())
    {
        data.resize(samples.mNumSamples);
    }
    return data.empty() ? FV_NO_DATA : FV_SUCCESS;
}

// Takes a new snapshot of the data. Call it once before the Read functions of one update.
extern "C" __declspec(dllexport) int __cdecl HeatPadFv_Sample(void)
{
    if (g_session == nullptr)
    {
        return FV_INVALID_SESSION;
    }
    return FvSDK_SampleData(g_session, FVSDK_SAMPLEDATA_DONOTWAIT);
}

extern "C" __declspec(dllexport) int __cdecl HeatPadFv_ReadCpuPackageTemperature(double* celsius)
{
    if (g_session == nullptr || celsius == nullptr)
    {
        return FV_INVALID_SESSION;
    }
    std::vector<CPUPkgTemp> data;
    int status = ReadSamples(eCPUPkgTemp, data);
    if (status == FV_SUCCESS)
    {
        *celsius = data.back().mCPUPkgTemp;
    }
    return status;
}

// Gives the temperature of the hottest GPU: the last sample of each GPU index.
extern "C" __declspec(dllexport) int __cdecl HeatPadFv_ReadGpuTemperature(double* celsius)
{
    if (g_session == nullptr || celsius == nullptr)
    {
        return FV_INVALID_SESSION;
    }
    std::vector<GPUTemp> data;
    int status = ReadSamples(eGPUTemp, data);
    if (status != FV_SUCCESS)
    {
        return status;
    }
    std::vector<size_t> seen;
    bool found = false;
    double hottest = 0;
    for (auto it = data.rbegin(); it != data.rend(); ++it)
    {
        bool known = false;
        for (size_t index : seen)
        {
            known = known || index == it->mGPUIndex;
        }
        if (known)
        {
            continue;
        }
        seen.push_back(it->mGPUIndex);
        if (!found || it->mGPUTemp > hottest)
        {
            hottest = it->mGPUTemp;
            found = true;
        }
    }
    *celsius = hottest;
    return FV_SUCCESS;
}

extern "C" __declspec(dllexport) void __cdecl HeatPadFv_Close(void)
{
    if (g_session != nullptr)
    {
        FvSDK_StopSession(g_session);
        FvSDK_DestroySession(g_session);
        g_session = nullptr;
    }
    FvSDK_Shutdown();
}

// Gives the version of the installed FrameView SDK service, e.g. "1.9.12728.0", or an empty text.
static std::wstring FrameViewVersion()
{
    wchar_t path[MAX_PATH];
    if (ExpandEnvironmentStringsW(L"%ProgramFiles%\\NVIDIA Corporation\\FrameViewSDK\\nvfvsdksvc_x64.exe", path, MAX_PATH) == 0)
    {
        return L"";
    }
    DWORD ignored = 0;
    DWORD size = GetFileVersionInfoSizeW(path, &ignored);
    if (size == 0)
    {
        return L"";
    }
    std::vector<BYTE> data(size);
    VS_FIXEDFILEINFO* info = nullptr;
    UINT length = 0;
    if (!GetFileVersionInfoW(path, 0, size, data.data()) || !VerQueryValueW(data.data(), L"\\", (void**)&info, &length) || info == nullptr)
    {
        return L"";
    }
    return std::to_wstring(HIWORD(info->dwFileVersionMS)) + L"." + std::to_wstring(LOWORD(info->dwFileVersionMS)) + L"."
        + std::to_wstring(HIWORD(info->dwFileVersionLS)) + L"." + std::to_wstring(LOWORD(info->dwFileVersionLS));
}

// Custom action of the installer: checks that the NVIDIA FrameView SDK gives the CPU temperature.
// Sets HEATPADCPUSOURCE if it works. Else sets HEATPADCHECKMESSAGE to the reason, for the launch condition.
extern "C" __declspec(dllexport) UINT __stdcall CheckCpuSource(MSIHANDLE install)
{
    std::wstring version = FrameViewVersion();
    std::wstring sdk = version.empty() ? L"The NVIDIA FrameView SDK" : L"The NVIDIA FrameView SDK " + version;
    std::wstring message;
    int status = HeatPadFv_Open();
    if (status == FV_LIBRARY_NOT_FOUND)
    {
        message = L"HeatPad RGB needs the CPU temperature from the NVIDIA FrameView SDK, but the SDK is not installed. "
                  L"Install the NVIDIA App, then run this installer again.";
    }
    else if (status != FV_SUCCESS)
    {
        message = sdk + L" does not start (status " + std::to_wstring(status) + L"). "
                  L"Restart the service \"NVIDIA FrameView SDK service\" or update the NVIDIA App, then run this installer again.";
    }
    else
    {
        double celsius = 0;
        bool found = false;
        // The service gives the first sample after a short time.
        for (int i = 0; i < 24 && !found; i++)
        {
            Sleep(250);
            HeatPadFv_Sample();
            found = HeatPadFv_ReadCpuPackageTemperature(&celsius) == FV_SUCCESS && celsius > 0;
        }
        if (found)
        {
            MsiSetPropertyW(install, L"HEATPADCPUSOURCE", (sdk + L": CPU " + std::to_wstring((int)celsius) + L" \u00B0C").c_str());
        }
        else
        {
            message = sdk + L" gives no CPU temperature on this computer within 6 seconds. "
                      L"Update the NVIDIA App, then run this installer again.";
        }
    }
    HeatPadFv_Close();
    if (!message.empty())
    {
        MsiSetPropertyW(install, L"HEATPADCHECKMESSAGE", message.c_str());
    }
    return ERROR_SUCCESS;
}

// APPINFOTYPE of the Razer Chroma SDK.
struct ChromaAppInfo
{
    wchar_t Title[256];
    wchar_t Description[1024];
    wchar_t AuthorName[256];
    wchar_t AuthorContact[256];
    DWORD SupportedDevice;
    DWORD Category;
};

// Custom action of the installer: connects to the Razer Chroma SDK and disconnects at once. It changes no colors.
// Sets HEATPADCHROMA if this works. Else sets HEATPADCHROMAMESSAGE to the reason, for the launch condition.
extern "C" __declspec(dllexport) UINT __stdcall CheckChroma(MSIHANDLE install)
{
    std::wstring message;
    HMODULE sdk = LoadLibraryExW(L"RzChromaSDK64.dll", nullptr, LOAD_LIBRARY_SEARCH_SYSTEM32);
    if (sdk == nullptr)
    {
        message = L"HeatPad RGB needs the Razer Chroma SDK (RzChromaSDK64.dll), but it is not installed. "
                  L"Install Razer Synapse with Chroma, then run this installer again.";
    }
    else
    {
        typedef LONG(__cdecl * InitSdkFunction)(ChromaAppInfo*);
        typedef LONG(__cdecl * InitFunction)();
        typedef LONG(__cdecl * UnInitFunction)();
        auto initSdk = (InitSdkFunction)GetProcAddress(sdk, "InitSDK");
        auto init = (InitFunction)GetProcAddress(sdk, "Init");
        auto unInit = (UnInitFunction)GetProcAddress(sdk, "UnInit");
        LONG result = -1;
        if (initSdk != nullptr)
        {
            ChromaAppInfo info = {};
            wcscpy_s(info.Title, L"HeatPad RGB installer");
            wcscpy_s(info.Description, L"Checks the Chroma SDK before the installation.");
            wcscpy_s(info.AuthorName, L"heatpad_rgb");
            wcscpy_s(info.AuthorContact, L"-");
            info.SupportedDevice = 0x08;
            info.Category = 1;
            result = initSdk(&info);
        }
        else if (init != nullptr)
        {
            result = init();
        }
        if (result == 0)
        {
            if (unInit != nullptr)
            {
                unInit();
            }
            MsiSetPropertyW(install, L"HEATPADCHROMA", L"1");
        }
        else if (result == 1062)
        {
            message = L"The Razer Chroma SDK does not answer: the Chroma service of Razer Synapse is not running. "
                      L"Start Razer Synapse, then run this installer again.";
        }
        else
        {
            message = L"The Razer Chroma SDK does not start (result " + std::to_wstring(result) + L"). "
                      L"Restart or update Razer Synapse, then run this installer again.";
        }
        FreeLibrary(sdk);
    }
    if (!message.empty())
    {
        MsiSetPropertyW(install, L"HEATPADCHROMAMESSAGE", message.c_str());
    }
    return ERROR_SUCCESS;
}
