# Home button: returning to Lobby in one press

When Lobby is the TV's native Home, the physical **Home** button could take **two presses** to come back
to Lobby from another app (Netflix, YouTube): the first press appeared to do nothing (or hung on a loading
screen) and the second brought Lobby forward. This explains why, and how the **key app** fixes it.

## It is not a routing problem

A read-only `query` of a set showing the symptom had every Home-routing value already pointing at the
launcher:

```
home_op / db/appfw/home_appid / db/appfw/startup_appid
db/appfw/booting_appid_backup / db/first_screen/type   all = <launcher app id>
autostart = 1        bootsupported = 0
```

So `first_screen/type`, the startup ids and the Home operation are all correct. Setting them is necessary
but **not sufficient**.

## Why two presses

The TV relaunches the Home app through an internal `__NO_RAISE_WINDOW` code path, and that path **does not
raise a window that is currently paused**. A web-app launcher set to stay resident
(`background-support="enable"`) is *paused* whenever another app is in the foreground. So when Home points
`db/appfw/home_appid` straight at the launcher:

1. First Home press → the TV "relaunches" the already-resident, paused launcher, but declines to raise its
   window. Nothing visibly happens (you stay on the other app or a loading screen).
2. Second Home press → the launcher is now resumable and comes forward.

This is also why `background-support="enable"` did not help — keeping the launcher resident is exactly what
leaves a *paused* window for the relaunch to refuse to raise. `bootsupported=0`
(`util_is_appbooting_supported_webapp_byappid`) is the corroborating sign that the TV is not treating the
launcher as a warm boot app. A background "watcher" that re-opens the launcher does not work either: Tizen
suspends background web apps, so its `setTimeout`/`visibilitychange` never fire.

## The fix: a one-shot key app

Point Home at a tiny **key app** instead of at the launcher. The key app does one thing on launch — raise
the launcher with an ordinary `tizen.application.launch(...)`, which **does** foreground a paused app — then
exits in a fraction of a second. Because it is ephemeral it is never itself a paused window, so the Home
relaunch always starts it fresh, and one press returns to the launcher.

The key app source is in [`homekey/`](../homekey). Only the Home target moves to it; power-on stays direct:

| vconf / operation              | after the fix          |
| ------------------------------ | ---------------------- |
| Home operation (`home_op`)     | **key app**            |
| `db/appfw/home_appid`          | **key app**            |
| `db/appfw/startup_appid`       | launcher (unchanged)   |
| `db/first_screen/type`         | launcher (unchanged)   |
| `db/appfw/booting_appid_backup`| launcher (unchanged)   |

### Steps

1. **Build and sign the key app** (`homekey/`) like the launcher — the same author certificate is fine —
   and install it on the TV. Set `LOBBY` in `homekey/index.html` to your launcher's application id, and
   give the key app its own id/package to sign (e.g. `lobbyKey01.LobbyKey`).
2. **Apply the launcher Home as usual** first (so `startup_appid`/`first_screen` are on the launcher).
3. **Re-point Home at the key app.** The native-home helper (`scripts/native-home/Control.cs`) has a
   `homekey` mode that sets the Home operation + `home_appid` to `KeyTarget` and leaves everything else
   alone (`homekeyoff` moves Home back to the launcher). Set `KeyTarget` to the key app's id for your TV.
4. **Cold-boot the TV** — a full mains power cycle, not a standby toggle — then test Home from inside
   Netflix/YouTube. It should return to the launcher in one press.

### Quick experiment without recompiling

If you want to test before rebuilding the helper, the Home button reads `db/appfw/home_appid`, so a single
privileged vconf write is often enough on its own:

```sh
vconftool set -t string db/appfw/home_appid "lobbyKey01.LobbyKey" -f   # run as the SDK user (uid 901)
```

Reverse it by writing the launcher id back. If one-press return works after this and a cold boot, the
`homekey` helper mode (which also sets the Home *operation*) makes it permanent and complete.

## Credits

The `__NO_RAISE_WINDOW` behaviour and the key-app indirection are as described by others replacing Samsung's
Smart Hub home on current sets; the background-watcher limitation (Tizen suspending background web apps) is
noted there too.
