using System.Text.Json.Nodes;

namespace ServiceLib.Services;

public sealed record DnsServerInfo(string Ip, string? Country, string? Asn);

/// <summary>
/// DNS leak test via bash.ws (same flow as its public dnsleaktest scripts): resolve a few unique
/// subdomains of a random test id through the system resolver, then ask bash.ws which DNS servers
/// sent those queries. With Tun on, both the lookups and the HTTPS request go through the VPN.
/// </summary>
public static class DnsLeakService
{
    private const string Domain = "bash.ws";
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

    public static async Task<List<DnsServerInfo>?> TestAsync(CancellationToken ct = default)
    {
        try
        {
            var id = Random.Shared.Next(1_000_000, 9_999_999);
            var lookups = Enumerable.Range(1, 6).Select(async i =>
            {
                try
                {
                    using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    cts.CancelAfter(TimeSpan.FromSeconds(4));
                    await Dns.GetHostAddressesAsync($"{i}.{id}.{Domain}", cts.Token);
                }
                catch
                {
                    // NXDOMAIN or timeout is expected; bash.ws only needs to see the query.
                }
            });
            await Task.WhenAll(lookups);

            using var client = new HttpClient(new SocketsHttpHandler { UseProxy = false, ConnectTimeout = _timeout }, true) { Timeout = _timeout };
            var json = await client.GetStringAsync($"https://{Domain}/dnsleak/test/{id}?json", ct);
            return Parse(json);
        }
        catch
        {
            return null;
        }
    }

    public static List<DnsServerInfo>? Parse(string json)
    {
        if (JsonNode.Parse(json) is not JsonArray arr)
        {
            return null;
        }
        var list = new List<DnsServerInfo>();
        foreach (var e in arr)
        {
            if (e?["type"]?.GetValue<string>() != "dns")
            {
                continue;
            }
            var ip = e["ip"]?.GetValue<string>();
            if (ip is null || !IPAddress.TryParse(ip, out _))
            {
                continue;
            }
            list.Add(new DnsServerInfo(ip, e["country_name"]?.GetValue<string>(), e["asn"]?.GetValue<string>()));
        }
        return list;
    }

    /// <summary>
    /// A leak is a DNS server that answers from where you really are: your own IP, or your real
    /// country while the VPN exits somewhere else. DNS resolved by the VPN server (often a public
    /// resolver near it) is normal and not reported.
    /// </summary>
    public static string? FindLeak(List<DnsServerInfo>? servers, PublicIpInfo? real, PublicIpInfo? vpn)
    {
        if (servers is null || servers.Count == 0 || real is null)
        {
            return null;
        }
        if (servers.FirstOrDefault(s => s.Ip == real.Ip) is { } self)
        {
            return $"DNS leak: lookups go out from your real IP ({self.Ip}).";
        }
        if (real.Country.IsNullOrEmpty() || vpn?.Country.IsNullOrEmpty() != false
            || string.Equals(real.Country, vpn.Country, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        var local = servers.FirstOrDefault(s => string.Equals(s.Country, real.Country, StringComparison.OrdinalIgnoreCase));
        return local == null ? null : $"DNS leak: a DNS server in {real.Country} ({local.Ip}) sees your lookups.";
    }
}
