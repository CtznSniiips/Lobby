# Lobby Key (Home-button key app)

A ~10-line Tizen web app whose only job is to raise Lobby and exit. The TV's Home button is pointed at
this app instead of at Lobby directly, which fixes the **two-presses-to-return-to-Lobby** problem. The
full explanation is in [`docs/home-button.md`](../docs/home-button.md); the short version:

- When `db/appfw/home_appid` points straight at a resident web-app launcher, the TV relaunches it through
  an internal `__NO_RAISE_WINDOW` path that **will not raise a paused app**. Lobby is paused whenever
  another app (Netflix, YouTube) is in front, so the first Home press does not bring it forward and a
  second press is needed.
- This key app is ephemeral — it never stays resident, so the Home relaunch always starts it fresh, and
  it foregrounds Lobby with an ordinary `tizen.application.launch`, which **does** raise a paused app.

## Build and install

Build and sign it exactly like Lobby (same author certificate is fine), then install it on the TV. For
example, with the Tizen CLI:

```sh
tizen build-web -- homekey
tizen package -t wgt -s <your-profile> -- homekey/.buildResult
tizen install -n LobbyKey.wgt -t <device>
```

Then point Home at it with the `homekey` helper mode (see `docs/home-button.md`). `startup_appid` and
`first_screen/type` stay on Lobby, so power-on and the first screen still land on Lobby directly.

## Identity

`config.xml` uses app id `lobbyKey01.LobbyKey` (package `lobbyKey01`) and launches `lobbyTV001.Lobby`.
If your Lobby build uses a different application id, change `LOBBY` in `index.html` to match, and set the
key app's own id/package to whatever you sign it with — then use that id as the key target in the helper.
