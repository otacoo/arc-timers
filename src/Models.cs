using System;
using System.Collections.Generic;

namespace ArcTimers
{
    /// <summary>A single map condition occurrence for one server region.</summary>
    internal sealed class MapCondition
    {
        public string Region { get; set; }
        public string MapName { get; set; }
        public string ConditionName { get; set; }
        public string Severity { get; set; }
        public DateTime StartUtc { get; set; }
        public DateTime EndUtc { get; set; }

        public bool Matches(string mapName, string conditionName)
        {
            if (!string.IsNullOrEmpty(mapName)
                && !string.Equals(MapName, mapName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(conditionName)
                && !string.Equals(ConditionName, conditionName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return true;
        }
    }

    internal static class RegionCatalog
    {
        public const string Europe = "europe";
        public const string NorthAmerica = "north-america";
        public const string Brazil = "brazil";
        public const string EastAsia = "east-asia";
        public const string Oceania = "oceania";

        public static readonly string[] Keys =
        {
            Europe,
            NorthAmerica,
            Brazil,
            EastAsia,
            Oceania
        };

        private static readonly Dictionary<string, string> WindowsZoneMap =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "GMT Standard Time", Europe },
                { "W. Europe Standard Time", Europe },
                { "Central Europe Standard Time", Europe },
                { "Central European Standard Time", Europe },
                { "Romance Standard Time", Europe },
                { "FLE Standard Time", Europe },
                { "GTB Standard Time", Europe },
                { "E. Europe Standard Time", Europe },
                { "Russian Standard Time", Europe },
                { "Turkey Standard Time", Europe },
                { "Israel Standard Time", Europe },
                { "Arabian Standard Time", Europe },
                { "E. South America Standard Time", Brazil },
                { "SA Eastern Standard Time", Brazil },
                { "AUS Eastern Standard Time", Oceania },
                { "AUS Central Standard Time", Oceania },
                { "Cen. Australia Standard Time", Oceania },
                { "W. Australia Standard Time", Oceania },
                { "Tasmania Standard Time", Oceania },
                { "New Zealand Standard Time", Oceania },
                { "Tokyo Standard Time", EastAsia },
                { "Korea Standard Time", EastAsia },
                { "China Standard Time", EastAsia },
                { "Taipei Standard Time", EastAsia },
                { "Singapore Standard Time", EastAsia },
                { "SE Asia Standard Time", EastAsia },
                { "Myanmar Standard Time", EastAsia },
                { "North Asia Standard Time", EastAsia },
                { "North Asia East Standard Time", EastAsia }
            };

        public static string Name(string key)
        {
            switch (key)
            {
                case Europe:
                    return "Europe";
                case NorthAmerica:
                    return "North America";
                case Brazil:
                    return "Brazil";
                case EastAsia:
                    return "East Asia";
                case Oceania:
                    return "Oceania";
                default:
                    return string.IsNullOrEmpty(key) ? "Unknown" : key;
            }
        }

        public static bool IsKnown(string key)
        {
            return Array.IndexOf(Keys, key) >= 0;
        }

        /// <summary>Best-effort mapping from the PC's Windows time zone to a game region.</summary>
        public static string Detect()
        {
            try
            {
                var zone = TimeZoneInfo.Local;
                string mapped;
                if (WindowsZoneMap.TryGetValue(zone.Id, out mapped))
                {
                    return mapped;
                }

                if (zone.Id.IndexOf("South America", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return Brazil;
                }

                if (zone.Id.IndexOf("Australia", StringComparison.OrdinalIgnoreCase) >= 0
                    || zone.Id.IndexOf("Tasmania", StringComparison.OrdinalIgnoreCase) >= 0
                    || zone.Id.IndexOf("New Zealand", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return Oceania;
                }

                double offset = zone.BaseUtcOffset.TotalHours;
                if (offset >= 12.0)
                {
                    return Oceania;
                }

                if (offset >= 7.0)
                {
                    return EastAsia;
                }

                if (offset >= -1.0)
                {
                    return Europe;
                }

                return NorthAmerica;
            }
            catch
            {
                return Europe;
            }
        }
    }

    internal static class Defaults
    {
        public static readonly string[] Maps =
        {
            "Buried City",
            "Dam Battlegrounds",
            "Pendola Pass",
            "Riven Tides",
            "Spaceport",
            "Stella Montis",
            "The Blue Gate"
        };

        public static readonly string[] Conditions =
        {
            "ARC Frigate",
            "Bird City",
            "Close Scrutiny",
            "Cold Snap",
            "Electromagnetic Storm",
            "Harvester",
            "Hurricane",
            "Husk Graveyard",
            "Launch Tower Loot",
            "Locked Gate",
            "Lush Blooms",
            "Matriarch",
            "Night Raid",
            "Redirection",
            "Uncovered Caches"
        };
    }
}
