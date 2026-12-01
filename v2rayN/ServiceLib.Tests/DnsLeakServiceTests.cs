namespace ServiceLib.Tests;

public class DnsLeakServiceTests
{
    private const string Sample = """
    [{"ip":"185.12.4.9","country":"DE","country_name":"Germany","asn":"AS24940 Hetzner","type":"ip"},
     {"ip":"1.1.1.1","country":"US","country_name":"United States","asn":"AS13335 Cloudflare","type":"dns"},
     {"ip":"5.160.1.1","country":"IR","country_name":"Iran","asn":"AS58224 TCI","type":"dns"},
     {"ip":"0","type":"conclusion"}]
    """;

    private static readonly PublicIpInfo Real = new("5.160.9.9", "Iran");
    private static readonly PublicIpInfo Vpn = new("185.12.4.9", "Germany");

    [Test]
    public async Task Parse_KeepsOnlyDnsEntries()
    {
        var list = DnsLeakService.Parse(Sample)!;
        await list.Count.Should().BeEqualTo(2);
        await list[0].Ip.Should().BeEqualTo("1.1.1.1");
    }

    [Test]
    public async Task FindLeak_ReportsDnsInRealCountry()
    {
        var leak = DnsLeakService.FindLeak(DnsLeakService.Parse(Sample), Real, Vpn);
        await (leak != null && leak.Contains("Iran")).Should().BeTrue();
    }

    [Test]
    public async Task FindLeak_IgnoresResolverNearVpn()
    {
        var servers = DnsLeakService.Parse(Sample)!.Where(s => s.Country != "Iran").ToList();
        await (DnsLeakService.FindLeak(servers, Real, Vpn) == null).Should().BeTrue();
    }

    [Test]
    public async Task FindLeak_ReportsRealIp()
    {
        var servers = new List<DnsServerInfo> { new("5.160.9.9", "Iran", null) };
        await (DnsLeakService.FindLeak(servers, Real, Real) != null).Should().BeTrue();
    }
}
