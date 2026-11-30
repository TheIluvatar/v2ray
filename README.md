# v2rayN (custom build)

A private, simplified build of [v2rayN](https://github.com/2dust/v2rayN) for Windows 11, based on v2rayN 8.0.2.
It uses [Xray](https://github.com/XTLS/Xray-core) and [sing-box](https://github.com/SagerNet/sing-box) as proxy engines.

## Install

Unzip the release package anywhere and run `v2rayN.exe`. The engines and routing data are included:

| Folder | Contents |
| --- | --- |
| `bin\xray` | Xray |
| `bin\sing_box` | sing-box |
| `bin\` | `geoip.dat`, `geosite.dat` |

The app asks for administrator rights on start. It needs them for Tun, the kill switch and per-app routing.

## How it works

- **Nothing runs until you press Connect.** The app always starts disconnected.
- **Connect** uses the server selected in the list. Tun turns on automatically, so every app goes through the VPN.
- **Disconnect** (or Exit from the tray) stops the engine and restores Windows' proxy and firewall exactly as they were. This also happens on the next launch if the app crashed.
- **Kill switch** (footer): while connected, Windows Firewall blocks all traffic that isn't going through the VPN.
- **Apps** (footer): choose which apps use the VPN: all apps, only selected apps, or all apps except selected.
- **Footer** shows your public IP and country, and warns about IP leaks and weak server security.
- **Test** (gauge button): real delay on every server, then download/upload speed on the servers that respond.
- **Update** (toolbar): appears when newer Xray, sing-box or routing data is available; one click installs it, no dialogs.

## Differences from stock v2rayN

- English only.
- Simplified toolbar (Configs, Settings), single Connect button, tray menu with Open app / Connect / Exit.
- Self-update from stock v2rayN releases is disabled, because it would overwrite this build.

## License

GPL-3.0, same as upstream v2rayN. See [LICENSE](LICENSE).
