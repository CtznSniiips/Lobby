namespace Lobby.Configuration
{
    /// <summary>
    /// One admin-editable "Seasonal" definition: a date window and the TMDB keyword IDs whose movies show in the
    /// Seasonal home row while that window is active. Serialised by Emby as XML, so it is a plain POCO.
    /// </summary>
    public class SeasonDefinition
    {
        /// <summary>Stable slug, e.g. "christmas". Used as the forced-season id and to keep order stable.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Row title shown while this season is active, e.g. "Christmas Movies".</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Window start/end as month (1-12) and day (1-31). A window whose start is after its end wraps the year end.</summary>
        public int StartMonth { get; set; }
        public int StartDay { get; set; }
        public int EndMonth { get; set; }
        public int EndDay { get; set; }

        /// <summary>TMDB keyword IDs; the row shows movies matching any of them (TMDB with_keywords).</summary>
        public int[] Keywords { get; set; } = new int[0];

        public bool Enabled { get; set; } = true;
    }
}
