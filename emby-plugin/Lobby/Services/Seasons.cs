using System;
using System.Collections.Generic;
using System.Linq;
using Lobby.Configuration;

namespace Lobby.Services
{
    /// <summary>
    /// Resolves which admin-defined season (if any) is active, and supplies the built-in defaults that are seeded
    /// once. A season maps a date window to TMDB keyword IDs; its movies fill the Seasonal home row while active.
    /// </summary>
    public static class Seasons
    {
        /// <summary>Seeded on first run; editable and removable afterwards. Halloween's keyword is a starter to verify.</summary>
        public static SeasonDefinition[] BuiltInDefaults()
        {
            return new[]
            {
                new SeasonDefinition { Id = "halloween", Name = "Halloween Movies", StartMonth = 10, StartDay = 1, EndMonth = 10, EndDay = 31, Keywords = new[] { 10292 }, Enabled = true },
                new SeasonDefinition { Id = "christmas", Name = "Christmas Movies", StartMonth = 12, StartDay = 1, EndMonth = 12, EndDay = 31, Keywords = new[] { 207317 }, Enabled = true },
            };
        }

        /// <summary>The effective season list: the stored one once seeded, otherwise the built-in defaults.</summary>
        public static SeasonDefinition[] Current(PluginConfiguration c)
        {
            if (c == null)
            {
                return new SeasonDefinition[0];
            }

            return c.SeasonsInitialized ? (c.Seasons ?? new SeasonDefinition[0]) : BuiltInDefaults();
        }

        /// <summary>The season to show now, or null. "off" hides the row; a forced id overrides the date in "auto".</summary>
        public static SeasonDefinition Active(PluginConfiguration c, DateTime now)
        {
            if (c == null || !c.ShowSeasonal || !string.Equals(c.SeasonalMode ?? "auto", "auto", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var usable = Current(c).Where(Usable).ToList();
            if (usable.Count == 0)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(c.SeasonalForcedId))
            {
                return usable.FirstOrDefault(s => string.Equals(s.Id, c.SeasonalForcedId, StringComparison.OrdinalIgnoreCase));
            }

            return usable.FirstOrDefault(s => InWindow(s, now));
        }

        private static bool Usable(SeasonDefinition s)
        {
            return s != null && s.Enabled && s.Keywords != null && s.Keywords.Length > 0 && !string.IsNullOrWhiteSpace(s.Id);
        }

        /// <summary>Inclusive month/day window; a window whose start falls after its end wraps across the year end.</summary>
        public static bool InWindow(SeasonDefinition s, DateTime now)
        {
            var today = (now.Month * 100) + now.Day;
            var start = (Clamp(s.StartMonth, 1, 12) * 100) + Clamp(s.StartDay, 1, 31);
            var end = (Clamp(s.EndMonth, 1, 12) * 100) + Clamp(s.EndDay, 1, 31);
            return start <= end ? today >= start && today <= end : today >= start || today <= end;
        }

        private static int Clamp(int value, int min, int max)
        {
            return value < min ? min : (value > max ? max : value);
        }

        /// <summary>Comma-separated keyword IDs for the discover call.</summary>
        public static string KeywordParam(SeasonDefinition s)
        {
            return s == null || s.Keywords == null ? string.Empty : string.Join(",", s.Keywords.Where(k => k > 0));
        }
    }
}
