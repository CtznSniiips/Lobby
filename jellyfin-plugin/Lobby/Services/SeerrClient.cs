using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Lobby.Services
{
    public class SeerrUser
    {
        public int Id { get; set; }
        public string DisplayName { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string PlexUsername { get; set; }

        /// <summary>Seerr keeps Jellyseerr's field names; both Emby- and Jellyfin-linked accounts store the server user id here.</summary>
        public string JellyfinUserId { get; set; }
        public string JellyfinUsername { get; set; }
        public string Avatar { get; set; }
        public int UserType { get; set; }

        public string BestName =>
            FirstNonEmpty(DisplayName, JellyfinUsername, Username, PlexUsername, Email) ?? ("User " + Id);

        private static string FirstNonEmpty(params string[] values) => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
    }

    public class SeerrPageInfo
    {
        public int Pages { get; set; }
        public int Page { get; set; }
        public int Results { get; set; }
    }

    public class SeerrUserPage
    {
        public SeerrPageInfo PageInfo { get; set; }
        public List<SeerrUser> Results { get; set; }
    }

    public class SeerrMediaInfo
    {
        public int Status { get; set; }

        /// <summary>Present on /movie/{id} and /tv/{id} detail responses; absent on discover rows.</summary>
        public List<SeerrRequest> Requests { get; set; }
    }

    public class SeerrRequest
    {
        /// <summary>1 pending approval, 2 approved, 3 declined.</summary>
        public int Status { get; set; }
        public SeerrUser RequestedBy { get; set; }
    }

    public class SeerrMedia
    {
        public int Id { get; set; }
        public string MediaType { get; set; }
        public string Title { get; set; }
        public string Name { get; set; }
        public string ReleaseDate { get; set; }
        public string FirstAirDate { get; set; }
        public string PosterPath { get; set; }
        public string BackdropPath { get; set; }
        public string Overview { get; set; }
        public double VoteAverage { get; set; }
        public SeerrMediaInfo MediaInfo { get; set; }
    }

    public class SeerrGenre
    {
        public string Name { get; set; }
    }

    public class SeerrPerson
    {
        public string Name { get; set; }
        public string Character { get; set; }
        public string Job { get; set; }
        public string ProfilePath { get; set; }
        public int? Order { get; set; }
    }

    public class SeerrCredits
    {
        public List<SeerrPerson> Cast { get; set; }
        public List<SeerrPerson> Crew { get; set; }
    }

    public class SeerrCompany
    {
        public string Name { get; set; }
    }

    /// <summary>The parts of Seerr's /movie/{id} and /tv/{id} details that Lobby uses.</summary>
    public class SeerrDetails
    {
        public string Tagline { get; set; }
        public string Overview { get; set; }
        public int? Runtime { get; set; }
        public List<int> EpisodeRunTime { get; set; }
        public int? NumberOfSeasons { get; set; }
        public string ReleaseDate { get; set; }
        public string FirstAirDate { get; set; }
        public double? VoteAverage { get; set; }
        public List<SeerrGenre> Genres { get; set; }
        public SeerrCredits Credits { get; set; }
        public List<SeerrPerson> CreatedBy { get; set; }
        public List<SeerrCompany> Networks { get; set; }

        /// <summary>Carries the request(s), and so the requester, for titles already requested in Seerr.</summary>
        public SeerrMediaInfo MediaInfo { get; set; }
    }

    public class SeerrDiscoverPage
    {
        public int Page { get; set; }
        public int TotalPages { get; set; }
        public List<SeerrMedia> Results { get; set; }
    }

    public class SeerrKeyword
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class SeerrKeywordPage
    {
        public List<SeerrKeyword> Results { get; set; }
    }

    public class SeerrRequestResult
    {
        public int Id { get; set; }

        /// <summary>1 pending approval, 2 approved, 3 declined.</summary>
        public int Status { get; set; }
    }

    public class SeerrError
    {
        public string Message { get; set; }
    }

    public class TmdbImage
    {
        [JsonPropertyName("file_path")]
        public string FilePath { get; set; }

        [JsonPropertyName("iso_639_1")]
        public string Language { get; set; }

        [JsonPropertyName("vote_average")]
        public double VoteAverage { get; set; }
    }

    public class TmdbImages
    {
        [JsonPropertyName("logos")]
        public List<TmdbImage> Logos { get; set; }
    }

    public class SeerrException : Exception
    {
        public SeerrException(string message, int statusCode = 0)
            : base(message)
        {
            StatusCode = statusCode;
        }

        public int StatusCode { get; }
    }

    /// <summary>Thin client for the parts of the Seerr API that Lobby uses.</summary>
    public class SeerrClient
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        private static readonly TimeSpan DiscoverCacheLifetime = TimeSpan.FromMinutes(10);

        // Seerr's JSON is camelCase; our model classes are PascalCase, matched case-insensitively.
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
        };

        private readonly ILogger _logger;
        private static readonly TimeSpan DetailsCacheLifetime = TimeSpan.FromHours(12);
        private readonly ConcurrentDictionary<string, Tuple<DateTime, SeerrDetails>> _detailsCache =
            new ConcurrentDictionary<string, Tuple<DateTime, SeerrDetails>>();
        private readonly ConcurrentDictionary<string, Tuple<DateTime, List<SeerrMedia>>> _discoverCache =
            new ConcurrentDictionary<string, Tuple<DateTime, List<SeerrMedia>>>();
        private static readonly TimeSpan LogoCacheLifetime = TimeSpan.FromHours(24);
        private readonly ConcurrentDictionary<string, Tuple<DateTime, string>> _logoCache =
            new ConcurrentDictionary<string, Tuple<DateTime, string>>();

        // TMDB keyword names (id -> name) for the Seasonal editor's chips. Names rarely change; cached for the process.
        private readonly ConcurrentDictionary<int, string> _keywordNameCache = new ConcurrentDictionary<int, string>();

        // Bot-account session (cookie) used to submit requests in approval mode. Shared across instances;
        // re-logged in when it expires, when the credentials/URL change, or after a 401/403.
        private static readonly SemaphoreSlim BotLoginLock = new SemaphoreSlim(1, 1);
        private static readonly TimeSpan BotSessionLifetime = TimeSpan.FromHours(12);
        private static string _botCookie;
        private static string _botCookieKey;
        private static DateTime _botCookieExpiry;

        public SeerrClient(ILogger logger)
        {
            _logger = logger;
        }

        /// <summary>True when request submission should go through the bot account's session (approval mode).</summary>
        public bool ApprovalConfigured
        {
            get
            {
                var c = Plugin.Instance.Configuration;
                return c.RequireApproval
                    && !string.IsNullOrWhiteSpace(c.SeerrBotEmail)
                    && !string.IsNullOrWhiteSpace(c.SeerrBotPassword);
            }
        }

        public bool IsConfigured
        {
            get
            {
                var c = Plugin.Instance.Configuration;
                return !string.IsNullOrWhiteSpace(c.SeerrUrl) && !string.IsNullOrWhiteSpace(c.SeerrApiKey);
            }
        }

        public string BaseUrl => (Plugin.Instance.Configuration.SeerrUrl ?? string.Empty).Trim().TrimEnd('/');

        public async Task<List<SeerrUser>> GetUsers(CancellationToken ct, string baseUrl = null, string apiKey = null)
        {
            var users = new List<SeerrUser>();
            const int take = 100;
            for (var skip = 0; skip < 5000; skip += take)
            {
                var page = await Send<SeerrUserPage>(HttpMethod.Get, "/api/v1/user?take=" + take + "&skip=" + skip + "&sort=created", null, ct, baseUrl, apiKey).ConfigureAwait(false);
                var results = page?.Results ?? new List<SeerrUser>();
                users.AddRange(results);
                var total = page?.PageInfo?.Results ?? 0;
                if (results.Count < take || users.Count >= total)
                {
                    break;
                }
            }

            return users;
        }

        /// <summary>kind: trending, movies or tv.</summary>
        public async Task<List<SeerrMedia>> Discover(string kind, CancellationToken ct)
        {
            if (_discoverCache.TryGetValue(kind, out var cached) && DateTime.UtcNow - cached.Item1 < DiscoverCacheLifetime)
            {
                return cached.Item2;
            }

            var page = await Send<SeerrDiscoverPage>(HttpMethod.Get, "/api/v1/discover/" + kind + "?page=1", null, ct).ConfigureAwait(false);
            var results = (page?.Results ?? new List<SeerrMedia>())
                .Where(m => m.MediaType == "movie" || m.MediaType == "tv" || (m.MediaType == null && kind != "trending"))
                .ToList();

            foreach (var m in results.Where(m => m.MediaType == null))
            {
                m.MediaType = kind == "movies" ? "movie" : "tv";
            }

            _discoverCache[kind] = Tuple.Create(DateTime.UtcNow, results);
            return results;
        }

        /// <summary>Discovers movies matching any of the given TMDB keyword IDs (comma-separated), for the Seasonal row.</summary>
        public async Task<List<SeerrMedia>> DiscoverKeywords(string keywordIds, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(keywordIds))
            {
                return new List<SeerrMedia>();
            }

            var cacheKey = "kw:" + keywordIds;
            if (_discoverCache.TryGetValue(cacheKey, out var cached) && DateTime.UtcNow - cached.Item1 < DiscoverCacheLifetime)
            {
                return cached.Item2;
            }

            var page = await Send<SeerrDiscoverPage>(HttpMethod.Get, "/api/v1/discover/movies?keywords=" + Uri.EscapeDataString(keywordIds) + "&page=1", null, ct).ConfigureAwait(false);
            var results = (page?.Results ?? new List<SeerrMedia>())
                .Where(m => m.MediaType == "movie" || m.MediaType == null)
                .ToList();

            foreach (var m in results.Where(m => m.MediaType == null))
            {
                m.MediaType = "movie";
            }

            _discoverCache[cacheKey] = Tuple.Create(DateTime.UtcNow, results);
            return results;
        }

        /// <summary>Searches TMDB keywords by name through Seerr (no separate TMDB key needed), for the Seasonal editor.</summary>
        public async Task<List<SeerrKeyword>> SearchKeywords(string query, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return new List<SeerrKeyword>();
            }

            var page = await Send<SeerrKeywordPage>(HttpMethod.Get, "/api/v1/search/keyword?query=" + Uri.EscapeDataString(query) + "&page=1", null, ct).ConfigureAwait(false);
            var results = (page?.Results ?? new List<SeerrKeyword>())
                .Where(k => k.Id > 0 && !string.IsNullOrWhiteSpace(k.Name))
                .ToList();
            foreach (var k in results)
            {
                _keywordNameCache[k.Id] = k.Name;
            }

            return results;
        }

        /// <summary>Resolves keyword IDs to their TMDB names (for the Seasonal editor's chips). Unknown IDs are skipped.</summary>
        public async Task<List<SeerrKeyword>> ResolveKeywords(IEnumerable<int> ids, CancellationToken ct)
        {
            var wanted = (ids ?? Enumerable.Empty<int>()).Where(id => id > 0).Distinct().ToList();
            var tasks = wanted.Select(id => GetKeyword(id, ct)).ToList();
            var resolved = await Task.WhenAll(tasks).ConfigureAwait(false);
            return resolved.Where(k => k != null).ToList();
        }

        private async Task<SeerrKeyword> GetKeyword(int id, CancellationToken ct)
        {
            if (_keywordNameCache.TryGetValue(id, out var name))
            {
                return new SeerrKeyword { Id = id, Name = name };
            }

            try
            {
                var k = await Send<SeerrKeyword>(HttpMethod.Get, "/api/v1/keyword/" + id, null, ct).ConfigureAwait(false);
                if (k != null && !string.IsNullOrWhiteSpace(k.Name))
                {
                    _keywordNameCache[id] = k.Name;
                    return new SeerrKeyword { Id = id, Name = k.Name };
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception)
            {
                // An unknown or removed keyword id just has no name to show; never fail the whole resolve.
            }

            return null;
        }

        public async Task<List<SeerrMedia>> Search(string query, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return new List<SeerrMedia>();
            }

            var page = await Send<SeerrDiscoverPage>(HttpMethod.Get, "/api/v1/search?query=" + Uri.EscapeDataString(query) + "&page=1", null, ct).ConfigureAwait(false);
            return (page?.Results ?? new List<SeerrMedia>())
                .Where(m => m.MediaType == "movie" || m.MediaType == "tv")
                .ToList();
        }

        /// <summary>Tagline, runtime and genres for one title. Cached, since they rarely change.</summary>
        public async Task<SeerrDetails> Details(string mediaType, int tmdbId, CancellationToken ct)
        {
            var key = mediaType + ":" + tmdbId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (_detailsCache.TryGetValue(key, out var cached) && DateTime.UtcNow - cached.Item1 < DetailsCacheLifetime)
            {
                return cached.Item2;
            }

            var details = await Send<SeerrDetails>(HttpMethod.Get, "/api/v1/" + (mediaType == "tv" ? "tv/" : "movie/") + key.Substring(key.IndexOf(':') + 1), null, ct).ConfigureAwait(false);
            _detailsCache[key] = Tuple.Create(DateTime.UtcNow, details);
            return details;
        }

        /// <summary>Forget cached discover rows, e.g. after a request changes an item's status.</summary>
        public void InvalidateDiscover()
        {
            _discoverCache.Clear();
        }

        public async Task<SeerrRequestResult> Request(string mediaType, int tmdbId, int seerrUserId, CancellationToken ct)
        {
            var body = new Dictionary<string, object>
            {
                { "mediaType", mediaType },
                { "mediaId", tmdbId },
                { "userId", seerrUserId },
            };

            if (mediaType == "tv")
            {
                body["seasons"] = "all";
            }

            var json = JsonSerializer.Serialize(body);
            SeerrRequestResult result;
            if (ApprovalConfigured)
            {
                // Submit as the bot account so Seerr applies the requester's permissions and holds the
                // request for approval. If the session has expired, log in again once and retry.
                var cookie = await EnsureBotSession(ct, force: false).ConfigureAwait(false);
                try
                {
                    result = await Send<SeerrRequestResult>(HttpMethod.Post, "/api/v1/request", json, ct, cookie: cookie).ConfigureAwait(false);
                }
                catch (SeerrException ex) when (ex.StatusCode == 401 || ex.StatusCode == 403)
                {
                    cookie = await EnsureBotSession(ct, force: true).ConfigureAwait(false);
                    result = await Send<SeerrRequestResult>(HttpMethod.Post, "/api/v1/request", json, ct, cookie: cookie).ConfigureAwait(false);
                }
            }
            else
            {
                result = await Send<SeerrRequestResult>(HttpMethod.Post, "/api/v1/request", json, ct).ConfigureAwait(false);
            }

            InvalidateDiscover();
            return result;
        }

        /// <summary>
        /// Logs the bot account into Seerr and checks it can be read back. Returns the account's Seerr user id.
        /// Used by the admin "Test bot login" button; does not touch the cached session.
        /// </summary>
        public async Task<int> TestBotLogin(string baseUrl, string email, string password, CancellationToken ct)
        {
            baseUrl = (baseUrl ?? string.Empty).Trim().TrimEnd('/');
            var cookie = await BotLogin(baseUrl, email, password, ct).ConfigureAwait(false);
            var me = await Send<SeerrUser>(HttpMethod.Get, "/api/v1/auth/me", null, ct, baseUrl, cookie: cookie).ConfigureAwait(false);
            return me?.Id ?? 0;
        }

        /// <summary>Returns a valid bot session cookie, logging in if needed (or when <paramref name="force"/>).</summary>
        private async Task<string> EnsureBotSession(CancellationToken ct, bool force)
        {
            var c = Plugin.Instance.Configuration;
            var baseUrl = (c.SeerrUrl ?? string.Empty).Trim().TrimEnd('/');
            var email = (c.SeerrBotEmail ?? string.Empty).Trim();
            var password = c.SeerrBotPassword ?? string.Empty;
            var key = baseUrl + "|" + email;

            await BotLoginLock.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                if (!force && _botCookie != null && _botCookieKey == key && DateTime.UtcNow < _botCookieExpiry)
                {
                    return _botCookie;
                }

                var cookie = await BotLogin(baseUrl, email, password, ct).ConfigureAwait(false);
                _botCookie = cookie;
                _botCookieKey = key;
                _botCookieExpiry = DateTime.UtcNow.Add(BotSessionLifetime);
                return cookie;
            }
            finally
            {
                BotLoginLock.Release();
            }
        }

        /// <summary>Logs in with the local Seerr account and returns the "connect.sid=..." cookie to send back.</summary>
        private async Task<string> BotLogin(string baseUrl, string email, string password, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                throw new SeerrException("The Seerr bot account email and password are not set.");
            }

            var payload = JsonSerializer.Serialize(new Dictionary<string, string> { { "email", email }, { "password", password } });
            using (var req = new HttpRequestMessage(HttpMethod.Post, baseUrl + "/api/v1/auth/local"))
            {
                req.Headers.TryAddWithoutValidation("Accept", "application/json");
                req.Content = new StringContent(payload, Encoding.UTF8, "application/json");

                HttpResponseMessage resp;
                try
                {
                    resp = await Http.SendAsync(req, ct).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException) || !ct.IsCancellationRequested)
                {
                    _logger.LogWarning("Seerr bot login failed: {Message}", ex.Message);
                    throw new SeerrException("Could not reach Seerr at " + baseUrl + ": " + ex.Message);
                }

                using (resp)
                {
                    if (!resp.IsSuccessStatusCode)
                    {
                        var text = resp.Content == null ? string.Empty : await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        string message = null;
                        try
                        {
                            message = JsonSerializer.Deserialize<SeerrError>(text, JsonOptions)?.Message;
                        }
                        catch
                        {
                            // Not JSON; fall through to a generic message.
                        }

                        var status = (int)resp.StatusCode;
                        if (status == 401 || status == 403)
                        {
                            message = message ?? "Seerr rejected the bot account's email or password.";
                        }

                        throw new SeerrException(message ?? ("Seerr bot login returned HTTP " + status), status);
                    }

                    var cookie = ExtractSessionCookie(resp);
                    if (cookie == null)
                    {
                        throw new SeerrException("Seerr accepted the bot login but returned no session cookie.");
                    }

                    return cookie;
                }
            }
        }

        private static string ExtractSessionCookie(HttpResponseMessage resp)
        {
            if (!resp.Headers.TryGetValues("Set-Cookie", out var cookies))
            {
                return null;
            }

            const string marker = "connect.sid=";
            foreach (var header in cookies)
            {
                var idx = header.IndexOf(marker, StringComparison.Ordinal);
                if (idx < 0)
                {
                    continue;
                }

                var rest = header.Substring(idx + marker.Length);
                var end = rest.IndexOf(';');
                var value = end >= 0 ? rest.Substring(0, end) : rest;
                return marker + value;
            }

            return null;
        }

        /// <summary>Makes a Seerr-relative path (avatars) absolute.</summary>
        public string Absolute(string pathOrUrl)
        {
            if (string.IsNullOrWhiteSpace(pathOrUrl))
            {
                return null;
            }

            if (pathOrUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || pathOrUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return pathOrUrl;
            }

            if (pathOrUrl.StartsWith("//", StringComparison.Ordinal))
            {
                return "https:" + pathOrUrl;
            }

            return BaseUrl + (pathOrUrl.StartsWith("/", StringComparison.Ordinal) ? pathOrUrl : "/" + pathOrUrl);
        }

        /// <summary>
        /// The best title logo for a TMDB movie/show as a TMDB file path (e.g. "/abc.png"), or null. This
        /// calls TMDB directly - not Seerr - using the optional TMDB API key from the Lobby settings; with
        /// no key, or on any error, it returns null so the hero just keeps its text title. English logos win,
        /// then language-neutral (textless) ones, PNG preferred, each by TMDB vote. Results (hits and misses)
        /// are cached so the hero doesn't re-query TMDB on every refresh.
        /// </summary>
        public async Task<string> TmdbLogoPath(string mediaType, int tmdbId, CancellationToken ct)
        {
            var apiKey = (Plugin.Instance.Configuration.TmdbApiKey ?? string.Empty).Trim();
            if (apiKey.Length == 0 || tmdbId <= 0)
            {
                return null;
            }

            var id = tmdbId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var key = (mediaType == "tv" ? "tv:" : "movie:") + id;
            if (_logoCache.TryGetValue(key, out var cached) && DateTime.UtcNow - cached.Item1 < LogoCacheLifetime)
            {
                return cached.Item2.Length == 0 ? null : cached.Item2;
            }

            string path = null;
            try
            {
                var url = "https://api.themoviedb.org/3/" + (mediaType == "tv" ? "tv/" : "movie/") + id
                    + "/images?include_image_language=en,null&api_key=" + Uri.EscapeDataString(apiKey);
                using (var req = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    req.Headers.TryAddWithoutValidation("Accept", "application/json");
                    using (var resp = await Http.SendAsync(req, ct).ConfigureAwait(false))
                    {
                        if (resp.IsSuccessStatusCode)
                        {
                            var text = resp.Content == null ? string.Empty : await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                            var images = string.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<TmdbImages>(text, JsonOptions);
                            path = BestLogo(images?.Logos);
                        }
                        else
                        {
                            _logger.LogDebug("TMDB logos for {Type} {Id} returned {Status}", mediaType, id, (int)resp.StatusCode);
                        }
                    }
                }
            }
            catch (Exception ex) when (!(ex is OperationCanceledException) || !ct.IsCancellationRequested)
            {
                _logger.LogDebug("TMDB logos for {Type} {Id} failed: {Message}", mediaType, id, ex.Message);
            }

            _logoCache[key] = Tuple.Create(DateTime.UtcNow, path ?? string.Empty);
            return path;
        }

        private static string BestLogo(List<TmdbImage> logos)
        {
            if (logos == null)
            {
                return null;
            }

            return logos
                .Where(l => l != null && !string.IsNullOrWhiteSpace(l.FilePath))
                .OrderByDescending(l => string.Equals(l.Language, "en", StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(l => l.FilePath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(l => l.VoteAverage)
                .Select(l => l.FilePath)
                .FirstOrDefault();
        }

        private async Task<T> Send<T>(HttpMethod method, string path, string jsonBody, CancellationToken ct, string baseUrl = null, string apiKey = null, string cookie = null)
        {
            var c = Plugin.Instance.Configuration;
            baseUrl = (baseUrl ?? c.SeerrUrl ?? string.Empty).Trim().TrimEnd('/');
            apiKey = cookie != null ? null : (apiKey ?? c.SeerrApiKey ?? string.Empty).Trim();
            if (baseUrl.Length == 0 || (cookie == null && apiKey.Length == 0))
            {
                throw new SeerrException("Seerr is not configured in the Lobby plugin settings.");
            }

            using (var req = new HttpRequestMessage(method, baseUrl + path))
            {
                // A session cookie and the API key are mutually exclusive: with both present Seerr honours the
                // API key (admin), which would auto-approve. Approval-mode requests send only the cookie.
                if (cookie != null)
                {
                    req.Headers.TryAddWithoutValidation("Cookie", cookie);
                }
                else
                {
                    req.Headers.TryAddWithoutValidation("X-Api-Key", apiKey);
                }

                req.Headers.TryAddWithoutValidation("Accept", "application/json");
                if (jsonBody != null)
                {
                    req.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                }

                HttpResponseMessage resp;
                try
                {
                    resp = await Http.SendAsync(req, ct).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException) || !ct.IsCancellationRequested)
                {
                    _logger.LogWarning("Seerr request {Method} {Path} failed: {Message}", method, path, ex.Message);
                    throw new SeerrException("Could not reach Seerr at " + baseUrl + ": " + ex.Message);
                }

                using (resp)
                {
                    var text = resp.Content == null ? string.Empty : await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!resp.IsSuccessStatusCode)
                    {
                        string message = null;
                        try
                        {
                            message = JsonSerializer.Deserialize<SeerrError>(text, JsonOptions)?.Message;
                        }
                        catch
                        {
                            // Not JSON; fall through to the status line.
                        }

                        var status = (int)resp.StatusCode;
                        if (status == 401 || status == 403)
                        {
                            message = message ?? "Seerr rejected the API key.";
                        }

                        _logger.LogWarning("Seerr {Method} {Path} returned {Status}: {Message}", method, path, status, message ?? text);
                        throw new SeerrException(message ?? ("Seerr returned HTTP " + status), status);
                    }

                    return string.IsNullOrWhiteSpace(text) ? default(T) : JsonSerializer.Deserialize<T>(text, JsonOptions);
                }
            }
        }
    }
}
