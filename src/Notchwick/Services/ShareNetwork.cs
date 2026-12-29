using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using Notchwick.Core.Drawer;

namespace Notchwick.Services;

/// <summary>Finds this computer's address on the home network (see <see cref="LanAddress"/>).</summary>
public static class ShareNetwork
{
    public static (System.Net.IPAddress? Address, LanAddress.Problem Problem) Find()
    {
        var isPublic = ReadCategories();
        var candidates =
            from adapter in NetworkInterface.GetAllNetworkInterfaces()
            where adapter.OperationalStatus == OperationalStatus.Up
            let ip = adapter.GetIPProperties()
            from address in ip.UnicastAddresses
            where address.Address.AddressFamily == AddressFamily.InterNetwork
            let wifi = adapter.NetworkInterfaceType == NetworkInterfaceType.Wireless80211
            let wired = adapter.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet
            select new LanCandidate(address.Address,
                HasGateway: ip.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(System.Net.IPAddress.Any)),
                wifi, IsTunnel: !wifi && !wired,
                Guid.TryParse(adapter.Id, out var id) && isPublic.TryGetValue(id, out var p) ? p : null);
        return LanAddress.Choose(candidates.ToArray());
    }

    /// <summary>For each connected adapter: did the user mark its network as public in Windows?</summary>
    private static Dictionary<Guid, bool> ReadCategories()
    {
        var result = new Dictionary<Guid, bool>();
        try
        {
            var manager = (INetworkListManager)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B"))!)!;
            var all = manager.GetNetworkConnections();
            while (all.Next(1, out var connection, out var fetched) == 0 && fetched == 1)
                result[connection.GetAdapterId()] = connection.GetNetwork().GetCategory() == 0;
        }
        catch (Exception e) { Log.Error("share.network", e); }
        return result;
    }

    // Windows' network list; only what is called here is spelled out, the rest keeps the order.
    [ComImport, Guid("DCB00000-570F-4A9B-8D69-199FDBA5723B"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    private interface INetworkListManager
    {
        void GetNetworks();
        void GetNetwork();
        IEnumNetworkConnections GetNetworkConnections();
    }

    [ComImport, Guid("DCB00006-570F-4A9B-8D69-199FDBA5723B"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    private interface IEnumNetworkConnections
    {
        void NewEnum();
        [PreserveSig] int Next(uint count, out INetworkConnection connection, out uint fetched);
    }

    [ComImport, Guid("DCB00005-570F-4A9B-8D69-199FDBA5723B"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    private interface INetworkConnection
    {
        INetwork GetNetwork();
        void IsConnectedToInternet();
        void IsConnected();
        void GetConnectivity();
        Guid GetConnectionId();
        Guid GetAdapterId();
    }

    [ComImport, Guid("DCB00002-570F-4A9B-8D69-199FDBA5723B"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    private interface INetwork
    {
        void GetName();
        void SetName();
        void GetDescription();
        void SetDescription();
        void GetNetworkId();
        void GetDomainType();
        void GetNetworkConnections();
        void GetTimeCreatedAndConnected();
        void IsConnectedToInternet();
        void IsConnected();
        void GetConnectivity();
        int GetCategory();
    }
}
