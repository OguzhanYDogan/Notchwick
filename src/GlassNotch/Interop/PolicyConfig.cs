using System.Runtime.InteropServices;

namespace GlassNotch.Interop;

/// <summary>
/// Undocumented but long-stable COM interface Windows' own Sound panel uses to change the default endpoint.
/// The vtable order below matches the widely published layout (EarTrumpet, SoundSwitch); only
/// <see cref="IPolicyConfig.SetDefaultEndpoint"/> is called, the other slots are placeholders.
/// </summary>
[ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPolicyConfig
{
    [PreserveSig] int GetMixFormat(nint a, nint b);
    [PreserveSig] int GetDeviceFormat(nint a, int b, nint c);
    [PreserveSig] int ResetDeviceFormat(nint a);
    [PreserveSig] int SetDeviceFormat(nint a, nint b, nint c);
    [PreserveSig] int GetProcessingPeriod(nint a, int b, nint c, nint d);
    [PreserveSig] int SetProcessingPeriod(nint a, nint b);
    [PreserveSig] int GetShareMode(nint a, nint b);
    [PreserveSig] int SetShareMode(nint a, nint b);
    [PreserveSig] int GetPropertyValue(nint a, int b, nint c, nint d);
    [PreserveSig] int SetPropertyValue(nint a, int b, nint c, nint d);
    [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int role);
    [PreserveSig] int SetEndpointVisibility(nint a, int b);
}

[ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
internal class CPolicyConfigClient { }

internal static class PolicyConfig
{
    /// <summary>Makes the endpoint default for Console (0), Multimedia (1) and Communications (2).</summary>
    public static void SetDefaultEndpoint(string deviceId)
    {
        var config = (IPolicyConfig)new CPolicyConfigClient();
        try
        {
            for (var role = 0; role <= 2; role++)
                Marshal.ThrowExceptionForHR(config.SetDefaultEndpoint(deviceId, role));
        }
        finally { Marshal.ReleaseComObject(config); }
    }
}
