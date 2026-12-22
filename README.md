# MPC-HC Watch Party

Watch local videos in sync with friends in [MPC-HC](https://github.com/clsid2/mpc-hc) (Media Player Classic Home Cinema). Like Jellyfin's SyncPlay, but without a media server: everyone plays their own copy of the file, and play, pause and seek are shared.

Now with a modern, zero-dependency cinema UI — still a single standalone Windows executable (~122 KB) built with Windows' own C# compiler.

## Features

- **Modern Cinema UI & 4 Live Skins:** Instant switching between **Obsidian Amber** (default), **Midnight Ice**, **Theater Crimson**, and **Studio Light** with dark/light DWM title bar matching.
- **Syncplay Room Chat (`Chat` tab):** Real-time text chat compatible with official Syncplay clients, unread indicator badge, system join/leave notices, and quick reaction chips.
- **Ready / Not Ready Checks (`Alt+R`):** Syncplay readiness sync with `READY` / `WAIT` / `IDLE` badges per member and a live ready counter (`2/4`).
- **Now Playing Controls:** Local title display, interactive scrub bar with hover timestamp preview, `-10s` / `Play-Pause` / `+10s`, **Open video**, **Focus MPC-HC**, and drag-and-drop video loading.
- **Live Sync Diagnostics (`Activity` tab):** Centered **Sync Drift Meter** (`±ms`), anti-aliased **RTT latency sparkline** (`min · avg · max ms`), TLS/speed/MPC-HC status bar, and timestamped **Party Timeline**.
- **Local Library & Jump (`Library` tab):** Jump directly to `mm:ss` or `hh:mm:ss`, plus a strictly local **Recent Videos** quick-launcher with one-click clear.
- **Command Palette (`Ctrl+K`):** Fuzzy-searchable command menu with keyboard navigation and shortcut hints for playback, tabs, sharing, window controls, and themes.
- **Compact Mini-Mode (`Alt+M`):** Borderless, draggable, always-on-top floating pill bar (`444 × 66`) for tucking at the edge of your screen during playback.
- **System Tray & Settings (`Ctrl+,`):** Minimize to tray with quick controls, Syncplay server presets (`syncplay.pl:8999`–`8995`), MPC-HC OSD toggle, always-on-top, leave confirmation, recent room codes, and formatted invite copy.

## Use it

1. Everyone needs MPC-HC and the same video file.
2. Start `mpc-hc-watch-party.exe` (download from [Releases](https://github.com/electr0x0/mpc-hc-watch-party/releases) or build it yourself).
3. Share your party code (or click **Copy invite text**), or paste a friend's code over it.
4. Click **Join watch party**. MPC-HC opens automatically.
5. Open your video in MPC-HC, drop it onto Watch Party, or pick it from the **Library** tab.

The first video opened in a party is paused at the start. Anyone who opens theirs later jumps to where the party is.

## Keyboard Shortcuts

| Shortcut | Action |
|---|---|
| `Ctrl+K` | Open Command Palette |
| `Ctrl+,` | Open Settings & Themes |
| `Alt+P` | Play / Pause |
| `Alt+Left` / `Alt+Right` | Seek `-10s` / `+10s` |
| `Alt+R` | Toggle Ready state |
| `Alt+M` | Toggle Mini-Mode |
| `Alt+C` | Copy party code |
| `Ctrl+1` – `Ctrl+4` | Switch tabs (`Party`, `Chat`, `Activity`, `Library`) |

## How it works

The app is a small companion to an unmodified MPC-HC. It controls the player through MPC-HC's remote-control API (`WM_COPYDATA`) and meets your friends on a [Syncplay](https://syncplay.pl) server, so nobody has to open a port. Official Syncplay users can join too, using the party code as their room name.

- **Shared with the server and the party:** your display name, the party code, the length of your video, your position, whether you are paused, your ready state, and room chat messages. The server also sees your IP address.
- **Not shared:** the video, its file name, your local path, or your recent-videos list.

The default server is Syncplay's public one (`syncplay.pl:8999`, with presets for `:8995`–`:8999`). To use your own, run a [Syncplay server](https://syncplay.pl/guide/server/) and enter its address in Settings. Servers with a password are not supported yet.

Local preferences (name, server, theme, toggles, custom MPC-HC path, recent rooms, and recent local videos) are stored atomically in `%APPDATA%\mpc-hc-watch-party\settings.txt`.

## Build

Run `build.cmd` on 64-bit Windows 10 or 11. It uses the C# compiler that ships with Windows (no SDK or package installs required), runs the automated party tests, and puts `mpc-hc-watch-party.exe` in `bin/`.

## License

[MIT](LICENSE)
