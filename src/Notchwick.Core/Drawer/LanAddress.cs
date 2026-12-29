using System.Net;
using System.Net.Sockets;

namespace Notchwick.Core.Drawer;

/// <summary>A network connection of this computer, as far as it matters for reaching it from a phone.</summary>
/// <param name="IsPublic">Marked in Windows as public (a café, an airport); null when Windows does not say.</param>
public sealed record LanCandidate(IPAddress Address, bool HasGateway, bool IsWifi, bool IsTunnel, bool? IsPublic);

public static class LanAddress
{
    public enum Problem { None, NoNetwork, PublicNetwork }

    /// <summary>
    /// The address a phone on the same network can reach. Virtual adapters have no gateway, a VPN leads elsewhere,
    /// and on a public network nothing is shared at all.
    /// </summary>
    public static (IPAddress? Address, Problem Problem) Choose(IEnumerable<LanCandidate> candidates)
    {
        var usable = candidates.Where(c => c.HasGateway && !c.IsTunnel && IsPrivate(c.Address)).ToArray();
        if (usable.Length == 0) return (null, Problem.NoNetwork);
        var best = usable.Where(c => c.IsPublic == false).OrderByDescending(c => c.IsWifi).FirstOrDefault();
        return best != null ? (best.Address, Problem.None) : (null, Problem.PublicNetwork);
    }

    /// <summary>10.x, 172.16–31.x and 192.168.x: addresses that are never reachable from the internet.</summary>
    public static bool IsPrivate(IPAddress address)
    {
        if (address.AddressFamily != AddressFamily.InterNetwork) return false;
        var b = address.GetAddressBytes();
        return b[0] == 10 || b[0] == 172 && b[1] is >= 16 and <= 31 || b[0] == 192 && b[1] == 168;
    }
}
