namespace ServiceLib.Enums;

public enum ESpeedActionType
{
    Tcping,
    Realping,
    UdpTest,
    Speedtest,
    Mixedtest,
    FastRealping,

    /// <summary>Real delay on every server first, then download/upload only on servers that answered.</summary>
    SmartTest
}
