using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace ArcTimers
{
    internal static class AppPaths
    {
        public static string DataDirectory
        {
            get
            {
                string custom = Environment.GetEnvironmentVariable("ARCTIMERS_DATA");
                if (!string.IsNullOrWhiteSpace(custom))
                {
                    return custom;
                }

                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ArcTimers");
            }
        }

        public static string SettingsFile
        {
            get { return Path.Combine(DataDirectory, "settings.json"); }
        }

        public static string StateFile
        {
            get { return Path.Combine(DataDirectory, "state.json"); }
        }

        public static string CacheFile
        {
            get { return Path.Combine(DataDirectory, "conditions-cache.json"); }
        }

        public static string LogFile
        {
            get { return Path.Combine(DataDirectory, "arc-timers.log"); }
        }
    }

    internal static class AtomicFile
    {
        public static void Write(string path, string text)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string temporary = path + ".tmp";
            File.WriteAllText(temporary, text, new UTF8Encoding(false));

            try
            {
                if (File.Exists(path))
                {
                    File.Replace(temporary, path, null);
                }
                else
                {
                    File.Move(temporary, path);
                }
            }
            catch
            {
                // File.Replace is not supported everywhere; fall back to a simple move.
                try
                {
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }

                    File.Move(temporary, path);
                }
                catch
                {
                    try
                    {
                        File.Delete(temporary);
                    }
                    catch
                    {
                    }

                    throw;
                }
            }
        }
    }

    internal sealed class AlertRule
    {
        public string MapName { get; set; }
        public string ConditionName { get; set; }
        public List<int> LeadMinutes { get; set; }

        public AlertRule()
        {
            MapName = string.Empty;
            ConditionName = string.Empty;
            LeadMinutes = new List<int>();
        }

        public bool Matches(MapCondition condition)
        {
            return condition != null && condition.Matches(MapName, ConditionName);
        }

        public List<int> NormalizedLeads()
        {
            if (LeadMinutes == null)
            {
                return new List<int>();
            }

            return LeadMinutes
                .Where(value => value >= 0 && value <= 720)
                .Distinct()
                .OrderByDescending(value => value)
                .ToList();
        }

        public string DescribeLeads()
        {
            List<int> leads = NormalizedLeads();
            var positive = leads.Where(value => value > 0).ToList();
            string text = positive.Count == 0
                ? string.Empty
                : string.Join(", ", positive.Select(value => value.ToString(CultureInfo.InvariantCulture)).ToArray()) + " min before";

            if (leads.Contains(0))
            {
                text = text.Length == 0 ? "At start" : text + " + at start";
            }

            return text.Length == 0 ? "Not set" : text;
        }

        public AlertRule Clone()
        {
            return new AlertRule
            {
                MapName = MapName,
                ConditionName = ConditionName,
                LeadMinutes = new List<int>(NormalizedLeads())
            };
        }

        public void Normalize()
        {
            MapName = MapName ?? string.Empty;
            ConditionName = ConditionName ?? string.Empty;
            LeadMinutes = NormalizedLeads();
        }
    }

    internal sealed class AppSettings
    {
        public string Region { get; set; }
        public List<AlertRule> Rules { get; set; }
        public bool Paused { get; set; }
        public bool TrayHintShown { get; set; }

        public AppSettings()
        {
            Region = RegionCatalog.Detect();
            Rules = new List<AlertRule>();
            Paused = false;
            TrayHintShown = false;
        }

        public void Normalize()
        {
            if (string.IsNullOrEmpty(Region) || !RegionCatalog.IsKnown(Region))
            {
                Region = RegionCatalog.Detect();
            }

            if (Rules == null)
            {
                Rules = new List<AlertRule>();
            }

            Rules.RemoveAll(rule => rule == null);
            foreach (AlertRule rule in Rules)
            {
                rule.Normalize();
            }
        }
    }

    internal sealed class AppState
    {
        public Dictionary<string, string> Notified { get; set; }

        public AppState()
        {
            Notified = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        public bool IsNotified(string key)
        {
            if (Notified == null || string.IsNullOrEmpty(key))
            {
                return false;
            }

            string stamp;
            if (!Notified.TryGetValue(key, out stamp))
            {
                return false;
            }

            DateTime when;
            if (!DateTime.TryParse(
                stamp,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                out when)
                || when < DateTime.UtcNow.AddDays(-4))
            {
                Notified.Remove(key);
                return false;
            }

            return true;
        }

        public void MarkNotified(string key)
        {
            if (Notified == null)
            {
                Notified = new Dictionary<string, string>(StringComparer.Ordinal);
            }

            Notified[key] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        }

        public void Cleanup()
        {
            if (Notified == null)
            {
                Notified = new Dictionary<string, string>(StringComparer.Ordinal);
                return;
            }

            DateTime cutoff = DateTime.UtcNow.AddDays(-4);
            var expired = new List<string>();
            foreach (var pair in Notified)
            {
                DateTime when;
                if (!DateTime.TryParse(
                        pair.Value,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                        out when)
                    || when < cutoff)
                {
                    expired.Add(pair.Key);
                }
            }

            foreach (string key in expired)
            {
                Notified.Remove(key);
            }
        }
    }

    internal static class SettingsStore
    {
        public static bool Exists
        {
            get { return File.Exists(AppPaths.SettingsFile); }
        }

        public static AppSettings Load()
        {
            if (!File.Exists(AppPaths.SettingsFile))
            {
                return new AppSettings();
            }

            try
            {
                AppSettings settings = JsonCodec.Deserialize<AppSettings>(
                    File.ReadAllText(AppPaths.SettingsFile, Encoding.UTF8));
                if (settings == null)
                {
                    return new AppSettings();
                }

                settings.Normalize();
                return settings;
            }
            catch (Exception ex)
            {
                Log.Error("Could not read settings. Defaults will be used.", ex);
                return new AppSettings();
            }
        }

        public static void Save(AppSettings settings)
        {
            try
            {
                settings.Normalize();
                AtomicFile.Write(AppPaths.SettingsFile, JsonCodec.Serialize(settings));
            }
            catch (Exception ex)
            {
                Log.Error("Could not save settings.", ex);
            }
        }
    }

    internal static class StateStore
    {
        public static AppState Load()
        {
            if (!File.Exists(AppPaths.StateFile))
            {
                return new AppState();
            }

            try
            {
                AppState state = JsonCodec.Deserialize<AppState>(
                    File.ReadAllText(AppPaths.StateFile, Encoding.UTF8));
                if (state == null)
                {
                    return new AppState();
                }

                if (state.Notified == null)
                {
                    state.Notified = new Dictionary<string, string>(StringComparer.Ordinal);
                }

                state.Cleanup();
                return state;
            }
            catch (Exception ex)
            {
                Log.Warn("Could not read notification state: " + ex.Message);
                return new AppState();
            }
        }

        public static void Save(AppState state)
        {
            try
            {
                state.Cleanup();
                AtomicFile.Write(AppPaths.StateFile, JsonCodec.Serialize(state));
            }
            catch (Exception ex)
            {
                Log.Warn("Could not save notification state: " + ex.Message);
            }
        }
    }
}
