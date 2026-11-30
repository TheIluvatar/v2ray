namespace ServiceLib.Models.Dto;

/// <summary>One row in the footer "Apps using VPN" flyout.</summary>
public partial class AppRoutingEntry : ReactiveObject
{
    /// <summary>Executable name, e.g. "chrome.exe".</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Friendly name shown in the list, e.g. "Google Chrome".</summary>
    public string Title { get; init; } = string.Empty;

    [Reactive] public partial bool IsSelected { get; set; }
}
