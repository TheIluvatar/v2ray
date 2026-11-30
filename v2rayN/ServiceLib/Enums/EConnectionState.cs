namespace ServiceLib.Enums;

/// <summary>State of the main Connect button.</summary>
public enum EConnectionState
{
    /// <summary>Nothing running. Button: "Connect".</summary>
    Disconnected = 0,

    /// <summary>Core starting and checking the server. Button: "Connecting…" (not clickable).</summary>
    Connecting = 1,

    /// <summary>Core running and system proxy set. Button: "Disconnect".</summary>
    Connected = 2,

    /// <summary>Last attempt failed; everything was rolled back. Button: "Try again".</summary>
    Failed = 3,
}
