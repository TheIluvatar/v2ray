V2Ray 2.0.0

The whole interface is rebuilt to match the Figma design: Windows 11 look, Segoe UI Variable, light and dark themes, native title bars.

Unzip anywhere and run V2Ray.exe (it asks for admin, needed for Tun and the kill switch). Xray and sing-box are in the bin folder. Your servers and settings carry over if you unzip over the old folder.

- New main window: subscription chips with one-click update, gauge = delay test, bolt = delay + download/upload, running server tinted, Connect / Restart buttons, collapsible log.
- Right-click a server: Edit, Duplicate, Delete, Show QR code, Copy share link, Move to group, ordering, Select all, Remove duplicates, Remove failed servers.
- Settings menu: Options (General, Connection, Tun & kill switch, Engines, Updates, Speed test, Appearance), Routing, DNS, Global hotkeys, Update engines and data.
- Theme button: Use system setting, Light or Dark, plus text size.
- Rebuilt windows: Routing (rule sets, rules, rule editor), DNS, Global hotkeys, Subscription groups and editor, server editor, custom config, policy group, select server, Share QR, camera scan (with "Use screen instead").
- DNS leak check (bash.ws) added to the footer warnings, next to the IP leak and weak-security checks.
- English everywhere (some Windows setups showed French text before).
- Fixed: turning the kill switch on and off could stack duplicate handlers after reconnecting.
