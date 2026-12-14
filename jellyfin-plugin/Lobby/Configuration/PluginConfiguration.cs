using MediaBrowser.Model.Plugins;

namespace Lobby.Configuration
{
    /// <summary>
    /// Persisted plugin settings. Saved by Jellyfin as XML, so collections are plain arrays.
    /// </summary>
    public class PluginConfiguration : BasePluginConfiguration
    {
        /// <summary>Base URL of the Seerr instance, e.g. http://192.168.1.10:5055.</summary>
        public string SeerrUrl { get; set; } = string.Empty;

        /// <summary>Seerr admin API key (Settings → General → API Key). Used for reading Seerr (users,
        /// discover, details); request submission uses the bot account below when approval mode is on.</summary>
        public string SeerrApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Email of a dedicated non-admin Seerr account used to submit requests. Give it the "Manage Users"
        /// permission (so it can request on behalf of the linked user) with Auto-Approve off, so requests
        /// wait for admin approval. Only used when <see cref="RequireApproval"/> is on.
        /// </summary>
        public string SeerrBotEmail { get; set; } = string.Empty;

        /// <summary>Password for the Seerr bot account. Write-only in the admin UI.</summary>
        public string SeerrBotPassword { get; set; } = string.Empty;

        /// <summary>
        /// When on (and the bot account is set), requests are submitted under the bot account's Seerr session
        /// instead of the admin API key, so Seerr applies the requester's own permissions and holds the request
        /// for approval unless that user has Auto-Approve. Unlinked TVs are blocked (the fallback is ignored).
        /// </summary>
        public bool RequireApproval { get; set; }

        /// <summary>
        /// Optional TMDB API key (v3). When set, the featured/hero area fetches a title logo from TMDB for
        /// Seerr titles that aren't in the library yet, so the hero shows the logo instead of plain text.
        /// Leave blank to disable; library titles still use their own server logo either way.
        /// </summary>
        public string TmdbApiKey { get; set; } = string.Empty;

        /// <summary>Whether TVs may submit Seerr requests.</summary>
        public bool RequestsEnabled { get; set; } = true;

        /// <summary>
        /// Seerr user to request as when the TV's Jellyfin user has no linked Seerr account.
        /// 0 means requests are blocked for unlinked users.
        /// </summary>
        public int FallbackSeerrUserId { get; set; }

        /// <summary>Maximum items per home row.</summary>
        public int RowLimit { get; set; } = 20;

        /// <summary>How far ahead (hours) the Sports row looks for games.</summary>
        public int SportsLookaheadHours { get; set; } = 12;

        /// <summary>Delay (ms) between the Jellyfin app becoming controllable and sending the play command.</summary>
        public int PlayDelayMs { get; set; } = 1500;

        /// <summary>How long (seconds) a queued play request waits for the Jellyfin app to connect.</summary>
        public int PlayTimeoutSeconds { get; set; } = 45;

        /// <summary>How long (minutes) the last requester stays pre-selected on a TV.</summary>
        public int RememberRequesterMinutes { get; set; } = 30;

        public bool ShowContinueWatching { get; set; } = true;
        public bool ShowNextUp { get; set; } = true;
        public bool ShowRecentlyAdded { get; set; } = true;
        public bool ShowLiveNow { get; set; } = true;
        public bool ShowSports { get; set; } = true;
        public bool ShowSeerrTrending { get; set; } = true;
        public bool ShowSeerrPopularMovies { get; set; } = true;
        public bool ShowSeerrPopularShows { get; set; } = true;
        public bool ShowSeasonal { get; set; } = true;

        /// <summary>"auto" shows the season whose date window contains today; "off" hides the row.</summary>
        public string SeasonalMode { get; set; } = "auto";

        /// <summary>When set to a season id, that season is forced on regardless of date (manual override / testing).</summary>
        public string SeasonalForcedId { get; set; } = string.Empty;

        /// <summary>False until the built-in seasons have been seeded once; after that the stored list is authoritative.</summary>
        public bool SeasonsInitialized { get; set; }

        /// <summary>Admin-editable seasonal movie definitions (date window + TMDB keyword IDs).</summary>
        public SeasonDefinition[] Seasons { get; set; } = new SeasonDefinition[0];

        /// <summary>When true (default), the featured area and "Your teams" row show only sports the guide flags as Live.</summary>
        public bool SportsLiveOnly { get; set; } = true;

        /// <summary>When true, sports cards and backdrops use matchup art from a game-thumbs service instead of the guide image.</summary>
        public bool GameThumbsEnabled { get; set; }

        /// <summary>Base URL of the game-thumbs service, e.g. http://192.168.1.5:3000 or https://thumbs.example.com. IP or FQDN; http:// is assumed when no scheme is given.</summary>
        public string GameThumbsUrl { get; set; }

        /// <summary>game-thumbs matchup style, 1-6.</summary>
        public int GameThumbsStyle { get; set; } = 1;

        /// <summary>Paired TVs.</summary>
        public TvDevice[] Tvs { get; set; } = new TvDevice[0];

        /// <summary>Jellyfin user → Seerr user links. One Jellyfin user may link to several Seerr users.</summary>
        public UserLink[] UserLinks { get; set; } = new UserLink[0];
    }

    /// <summary>A TV running Lobby that has been paired with this server.</summary>
    public class TvDevice
    {
        public string Id { get; set; }

        public string Name { get; set; }

        /// <summary>SHA-256 hex of the TV's Lobby token. The token itself is never stored.</summary>
        public string TokenHash { get; set; }

        /// <summary>Jellyfin user (GUID, "N" format) the TV acts as.</summary>
        public string JellyfinUserId { get; set; }

        /// <summary>DeviceId reported by the Jellyfin app on this TV, used to find its session for remote control.</summary>
        public string JellyfinDeviceId { get; set; }

        /// <summary>Samsung DUID reported by Lobby. Matched against session DeviceIds as a fallback.</summary>
        public string Duid { get; set; }

        /// <summary>Team names / keywords for the Sports row.</summary>
        public string[] SportsTeams { get; set; } = new string[0];

        /// <summary>Weather chip for this TV. Off when WeatherEnabled is false or both coordinates are 0.</summary>
        public bool WeatherEnabled { get; set; }
        public double WeatherLatitude { get; set; }
        public double WeatherLongitude { get; set; }
        public bool WeatherFahrenheit { get; set; }

        /// <summary>Settings changed from the TV. Null until the TV saves its own; until then the server defaults apply.</summary>
        public TvPreferences Preferences { get; set; }

        public string PairedUtc { get; set; }

        public string LastSeenUtc { get; set; }
    }

    /// <summary>
    /// Viewing and playback settings a TV manages itself. Any value left null/0 falls back to the
    /// server default in <see cref="PluginConfiguration"/>.
    /// </summary>
    public class TvPreferences
    {
        /// <summary>Row ids in display order. Rows not listed keep their default order after these.</summary>
        public string[] RowOrder { get; set; } = new string[0];

        /// <summary>Row ids the TV has turned off.</summary>
        public string[] HiddenRows { get; set; } = new string[0];

        public int RowLimit { get; set; }
        public int SportsLookaheadHours { get; set; }

        /// <summary>-1 means "use the default"; 0 is a valid choice (no delay).</summary>
        public int PlayDelayMs { get; set; } = -1;
        public int PlayTimeoutSeconds { get; set; }

        public string UpdatedUtc { get; set; }
    }

    public static class LinkSource
    {
        /// <summary>Seerr already stores this Jellyfin user id on the Seerr account.</summary>
        public const string Auto = "auto";

        /// <summary>Username/email match that an admin still needs to confirm. Not used for requests.</summary>
        public const string Suggested = "suggested";

        /// <summary>Added or confirmed by an admin.</summary>
        public const string Manual = "manual";
    }

    public class UserLink
    {
        /// <summary>Jellyfin user id (GUID, "N" format).</summary>
        public string JellyfinUserId { get; set; }

        public int SeerrUserId { get; set; }

        /// <summary>One of <see cref="LinkSource"/>.</summary>
        public string Source { get; set; }

        /// <summary>Cached Seerr display name, for the admin page.</summary>
        public string SeerrDisplayName { get; set; }
    }
}
