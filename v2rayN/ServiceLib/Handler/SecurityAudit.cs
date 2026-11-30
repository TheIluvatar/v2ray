namespace ServiceLib.Handler;

/// <summary>
/// Local, offline check of a server config for weak security. No network calls.
/// Returns short, user-facing warnings; empty list means nothing obviously weak.
/// </summary>
public static class SecurityAudit
{
    // Shadowsocks ciphers that are broken or deprecated (no AEAD / no authentication).
    private static readonly HashSet<string> _weakSsMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        "none", "plain", "table", "rc4", "rc4-md5", "rc4-md5-6",
        "aes-128-cfb", "aes-192-cfb", "aes-256-cfb",
        "aes-128-ctr", "aes-192-ctr", "aes-256-ctr",
        "aes-128-ofb", "aes-192-ofb", "aes-256-ofb",
        "bf-cfb", "cast5-cfb", "des-cfb", "idea-cfb", "rc2-cfb", "seed-cfb",
        "camellia-128-cfb", "camellia-192-cfb", "camellia-256-cfb",
        "chacha20", "chacha20-ietf", "salsa20",
    };

    public static List<string> Analyze(ProfileItem? item)
    {
        var warnings = new List<string>();
        if (item == null)
        {
            return warnings;
        }

        var security = item.StreamSecurity ?? string.Empty;
        var hasTls = security.Equals(Global.StreamSecurity, StringComparison.OrdinalIgnoreCase)
                     || security.Equals(Global.StreamSecurityReality, StringComparison.OrdinalIgnoreCase);
        var extra = item.GetProtocolExtra();

        switch (item.ConfigType)
        {
            case EConfigType.VLESS:
                var vlessEnc = extra.VlessEncryption ?? string.Empty;
                if (!hasTls && (vlessEnc.IsNullOrEmpty() || vlessEnc.Equals(Global.None, StringComparison.OrdinalIgnoreCase)))
                {
                    warnings.Add("No encryption: VLESS without TLS or Reality sends your traffic in plain text.");
                }
                break;

            case EConfigType.VMess:
                var vmessSec = extra.VmessSecurity ?? string.Empty;
                if (!hasTls && (vmessSec.Equals("none", StringComparison.OrdinalIgnoreCase)
                                || vmessSec.Equals("zero", StringComparison.OrdinalIgnoreCase)))
                {
                    warnings.Add("No encryption: VMess security is set to none.");
                }
                if (int.TryParse(extra.AlterId, out var alterId) && alterId > 0)
                {
                    warnings.Add("Legacy VMess (alterId > 0) uses outdated MD5 authentication.");
                }
                break;

            case EConfigType.Shadowsocks:
                var method = extra.SsMethod ?? string.Empty;
                if (_weakSsMethods.Contains(method))
                {
                    warnings.Add($"Outdated Shadowsocks cipher ({method}). Use an AEAD or 2022 cipher.");
                }
                break;

            case EConfigType.SOCKS:
            case EConfigType.HTTP:
                if (!hasTls)
                {
                    warnings.Add($"Plain {item.ConfigType} proxy: traffic to the server is not encrypted.");
                }
                break;
        }

        if (item.GetAllowInsecure())
        {
            warnings.Add("Certificate checks are off (allowInsecure): the server could be impersonated.");
        }

        return warnings;
    }
}
