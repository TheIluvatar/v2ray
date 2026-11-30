using System.Text.Json.Nodes;

namespace ServiceLib.Services;

public sealed record PublicIpInfo(string Ip, string? Country);

/// <summary>
/// Public IP + country via CIRCL's mmdb-server (https://ip.circl.lu/), the same API Proxy Settler uses.
/// The body is a JSON array, one entry per GeoOpen database, each with "ip" and "country_info.Country".
/// </summary>
public static class IpCheckService
{
    public const string Url = "https://ip.circl.lu/";
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(8);

    /// <summary>Through the tunnel (local socks inbound).</summary>
    public static Task<PublicIpInfo?> ViaTunnelAsync(int socksPort, CancellationToken ct = default)
        => FetchAsync(HttpClientHelper.CreateProxySocketsHttpHandler(socksPort), ct);

    /// <summary>Ignoring any proxy. With Tun on, this still goes through the VPN (that's the point of Tun).</summary>
    public static Task<PublicIpInfo?> DirectAsync(CancellationToken ct = default)
        => FetchAsync(new SocketsHttpHandler { UseProxy = false, UseCookies = false, ConnectTimeout = _timeout }, ct);

    private static async Task<PublicIpInfo?> FetchAsync(HttpMessageHandler handler, CancellationToken ct)
    {
        try
        {
            using var client = new HttpClient(handler, true) { Timeout = _timeout };
            client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            var json = await client.GetStringAsync(Url, ct);
            return Parse(json);
        }
        catch
        {
            return null;
        }
    }

    public static PublicIpInfo? Parse(string json)
    {
        if (JsonNode.Parse(json) is not JsonArray arr)
        {
            return null;
        }
        string? ip = null, country = null;
        foreach (var e in arr)
        {
            ip ??= e?["ip"]?.GetValue<string>();
            var c = e?["country_info"]?["Country"]?.GetValue<string>()?.Trim();
            if (country == null && !string.IsNullOrEmpty(c) && c.Length <= 64)
            {
                country = c;
            }
        }
        // Only ever show something that really is an IP address.
        if (ip is null || !IPAddress.TryParse(ip, out var addr))
        {
            return null;
        }
        return new PublicIpInfo(addr.ToString(), country);
    }
}
