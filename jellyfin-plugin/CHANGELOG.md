## 0.1.13

- Seasonal movies now has its own **Seasonal** tab instead of sitting inside Defaults, with its own Save
  button. The row-visibility toggle stays under Defaults.

## 0.1.12

- Settings page is now organised into tabs (TVs, Seerr, Links, Defaults) so you don't have to
  scroll through every section — pick a tab to see just that section. The last tab you used is remembered.

## 0.1.11

- Seasonal editor: the Name and Start/End month-day inputs now use the plugin's own input styling
  (translucent fill, border, inherited text colour) instead of the browser default white boxes, matching
  the rest of the settings page.

## 0.1.10

- Seasonal editor: keywords are now chips. Each keyword shows its friendly TMDB name (resolved through
  Seerr) with an × to remove it, and the type-ahead adds a picked keyword as a chip rather than a raw ID.
  Existing seasons' IDs are labelled with their names on load.

## 0.1.9

- Seasonal editor: keyword search is now inline. Type a name in a **Keyword IDs** box and matching TMDB
  keywords appear beneath it as you type; click one to add its ID. Replaces the separate "Find keyword
  IDs" box from 0.1.8.

## 0.1.8

- Added a **Seasonal** home row driven by TMDB keywords through Seerr (no TMDB key of your own needed).
  It shows seasonal movies (Christmas, Halloween) and feeds one title to the hero with no duplicate in the
  row. Seasons are configurable under Settings → TV defaults → **Seasonal movies**: add, edit or remove
  seasons, each with its own name, date range and TMDB keyword IDs. Christmas (Dec 1–31) and Halloween
  (Oct 1–31) ship as editable/removable defaults. Timing is **Auto** (follows the date) by default, with a
  manual override to force a specific season for testing or to run one off-season. Movies only for now.
  Toggle the row's global default under **Default rows → Seasonal (Seerr)**; per-TV visibility and order
  work like any other row. A **Find keyword IDs** box in the editor searches TMDB by name through Seerr
  and adds the ID you pick to the keyword box you were editing, so you don't have to look IDs up by hand.

## 0.1.7

- Settings → Seerr: the "Require approval" checkbox was pushed to the far right of the card (the checkbox
  row is an auto-fit grid). The two request checkboxes now stack together on the left.

## 0.1.6

- Packaging fix: 0.1.5 bumped the plugin version but left `AssemblyVersion`/`FileVersion` at 0.1.4. Since
  the repository manifest is built from `AssemblyVersion`, the 0.1.5 code was published to the manifest as
  0.1.4. All version fields are now in sync. No functional changes from 0.1.5.

## 0.1.5

- Added an optional "require approval" mode for Seerr requests (Settings → Seerr). A request sent with
  the Seerr API key is treated as an admin action and auto-approved. When you set up a dedicated non-admin
  Seerr account (with the **Manage Users** permission and Auto-Approve off), enter its login, and turn on
  "Require approval", requests are submitted under that account's session on behalf of the linked Seerr
  user, so Seerr holds them for admin approval unless the requester has Auto-Approve. In this mode the
  fallback user is ignored and unlinked TVs are blocked; grant one access with a manual account link.
  The API key is still used for all reads. Off by default — existing setups are unchanged. Added a
  `POST /Lobby/Admin/Seerr/TestBot` endpoint and a "Test bot login" button.

## 0.1.4

- Added an optional TMDB API key (Settings → Seerr). When set, the featured/hero area fetches a title
  logo from TMDB for Seerr titles that aren't in the library yet, so the hero shows the logo instead of
  plain text. Without a key it's disabled and the hero behaves as before; library titles keep using
  their own server logo either way. Logos are cached for 24h (hits and misses) to avoid re-querying TMDB.

## 0.1.3

- The title details endpoint now returns `RequestedBy`, the Seerr display name of whoever requested a
  title (the first requester on the Seerr `/movie` or `/tv` detail response), so the TV can show
  "Requested by <name>" on the details screen. Null for titles that haven't been requested.

## 0.1.2

- Continue Watching and Next Up titles are no longer pulled into the Watch hero (parity with the Emby
  plugin). The hero previously featured the most recently watched title, and the de-duplication pass that
  fills the hero first then removed that same title from the Continue Watching row below - so an in-progress
  show could go missing from its row. The hero now draws only on games, newly added titles and Seerr
  trending, leaving the Continue Watching and Next Up rows complete.

## 0.1.1

- Home row items (Continue Watching, Next Up, Recently Added) now carry `LogoUrl` for titles that have
  logo art, not just the featured hero - the TV uses it to show a title's logo on its card instead of its
  name. A movie or series reads its own Logo image tag directly; an episode reads its series' logo through
  the inherited `ParentLogoItemId`/`ParentLogoImageTag` (a season essentially never has its own Logo, so
  this resolves to the series' logo without paying for a separate per-row DTO fetch the way the hero's
  episode branch already does for its backdrop). Titles with no logo art - common for Live TV, Seerr
  not-yet-available titles and plenty of older library content - still send no `LogoUrl`, so the TV falls
  back to the title's name.

## 0.1.0

- First Jellyfin build of Lobby, ported from the Emby plugin: Continue Watching, Next Up, Recently Added,
  Live TV ("On Now" and "Your Teams"), Seerr discovery and requests, and one-press playback for paired
  Samsung TVs, all served over the same Lobby TV API the Emby plugin exposes.
- Fixed several API-shape mistakes CI's first real build caught (no `IServerEntryPoint`/`IHasThumbImage` in
  Jellyfin's plugin API, `IDtoService.GetBaseItemDtos` is synchronous, `ILiveTvManager.GetPrograms` instead of
  a guessed `GetProgramsAsync`), cross-checked against the `jellyfin/jellyfin` v10.9.11 source.
- Fixed a second round of build errors: missing `Jellyfin.Data.Enums` usings (`BaseItemKind`/`ItemSortBy`/
  `SortOrder`), `InternalItemsQuery`'s date filters being `DateTime` rather than `DateTimeOffset`, a missing
  `using Microsoft.Extensions.Logging;`, `SessionInfo.LastActivityDate` already being `DateTime` (no
  `.UtcDateTime`), an array's LINQ `Count()` extension used where `Length` was needed, and
  `InternalItemsQuery` having no way to filter by several TMDB ids at once (now matched after the query
  instead of in it).
- Fixed: a continuing episode in the Watch hero could show a blurry backdrop — the Episode branch of
  `MapFeaturedLibrary` used `ParentBackdropItemId`/`ParentBackdropImageTags`, which inherits from the
  nearest ancestor with an image and can land on a lower-resolution season (or even the episode's own)
  image instead of the series' real fanart. The hero now looks up the series' own backdrop and logo
  directly.
- Fixed: the plugin's settings page loaded but was entirely non-functional — every field blank, every
  button dead, nothing saved. The page split its controller into a second embedded resource (`lobby.js`)
  loaded via `data-controller="__plugin/lobbyjs"` and wrapped in `define([], function () {...})`, an
  Emby-web AMD/RequireJS convention that current jellyfin-web doesn't provide (`Uncaught ReferenceError:
  define is not defined`), so the controller threw immediately and never attached a single listener. The
  controller is now a plain inline `<script>` in `lobby.html` itself, matching the convention in
  [jellyfin/jellyfin-plugin-template](https://github.com/jellyfin/jellyfin-plugin-template)'s own
  `configPage.html`, and listens for `pageshow` instead of `viewshow` to match it.
- First real verification against a running Jellyfin server, which caught the issue above. Still worth
  a careful look at the TV-pairing and Seerr-linking flows end to end; this confirmed the settings page
  loads and the admin API round-trips, not every feature.
- Ported to Jellyfin 12.4.0, after that same server threw `System.TypeLoadException: Could not load type
  'Jellyfin.Data.Entities.User' from assembly 'Jellyfin.Data, Version=12.4.0.0...'` the first time an admin
  page loaded Lobby's settings — this plugin was still built against the 10.9.11 SDK, and 12.4.0 is a
  breaking change for third-party plugins. Checked against the real `jellyfin/jellyfin` source at tag
  `v12.4` (not just its current `main`, which is already further ahead, past the v13 line): `User` moved
  from `Jellyfin.Data.Entities` to `Jellyfin.Database.Implementations.Entities`, as did `PermissionKind`
  and `IHasPermissions` (now under `Jellyfin.Database.Implementations.Enums`/`.Interfaces`); `HasPermission`
  stayed an extension method in `Jellyfin.Data`, just on the moved types; and `IUserManager.Users` was
  removed in favour of `GetUsers()`. Every other Jellyfin API this plugin calls (`ILibraryManager`,
  `IDtoService`, `ITVSeriesManager`, `ILiveTvManager`, `IUserDataManager`, `ISessionManager`,
  `IPluginServiceRegistrator`, `BasePlugin<T>`, `InternalItemsQuery`, `DtoOptions`, `SessionInfo`, and so on)
  was checked the same way and is unchanged. The plugin now targets the `12.4.0` SDK and `net10.0` (Jellyfin
  12.4.0's own target framework), dropping 10.9.11 compatibility; CI's .NET SDK and build output path were
  updated to match. **Not yet verified by an actual build** — this sandbox has no NuGet access and only the
  .NET 8 SDK installed, so GitHub Actions' build on push is the first real compile check; watch that run
  before trusting this release.
- Added [`manifest.json`](manifest.json), so Lobby can be installed and updated as a Jellyfin plugin
  repository (Dashboard → Plugins → Repositories) instead of only by hand. The **Jellyfin plugin release**
  workflow now also zips `Lobby.dll`, attaches the zip to the release alongside the raw DLL, and adds a
  matching entry to `manifest.json` on `main` automatically.
