# MPC-HC Watch Party

Watch local videos in sync with friends in [MPC-HC](https://github.com/clsid2/mpc-hc) (Media Player Classic Home Cinema). Like Jellyfin's SyncPlay, but without a media server: everyone plays their own copy of the file, and play, pause and seek are shared.

> **Status:** early development. The sync logic has automated tests, but it has not been tested with real players in a party yet.

## Use it

1. Everyone needs MPC-HC and the same video file.
2. Start `mpc-hc-watch-party.exe`. It shows a new party code: send it to your friends, or paste theirs over it.
3. Click **Join party**. MPC-HC opens.
4. Open your video in that MPC-HC window, and use the player as usual.

The first video opened in a party is paused at the start. Anyone who opens theirs later jumps to where the party is.

## How it works

The app is a small companion to an unmodified MPC-HC. It controls the player through MPC-HC's remote-control API and meets your friends on a [Syncplay](https://syncplay.pl) server, so nobody has to open a port. Syncplay users can join too, with the party code as their room name.

- **Shared with the server and the party:** your name, the party code, the length of your video, your position, and whether you are paused. The server also sees your IP address.
- **Not shared:** the video and its file name.

The default server is Syncplay's public one. To use your own, run a [Syncplay server](https://syncplay.pl/guide/server/) and enter its address. Servers with a password are not supported yet.

## Build

Run `build.cmd` on 64-bit Windows 10 or 11. It uses the C# compiler that ships with Windows, runs the tests, and puts the app in `bin`.

## License

[MIT](LICENSE)
