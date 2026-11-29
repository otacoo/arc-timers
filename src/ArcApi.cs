using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace ArcTimers
{
    internal sealed class ArcApi : IDisposable
    {
        public const string Endpoint = "https://arcraiders.com/external-api/map-conditions";

        private readonly HttpClient _http;
        private readonly JavaScriptSerializer _json = JsonCodec.CreateSerializer();

        public ArcApi()
        {
            var handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            };

            _http = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(25)
            };
            _http.DefaultRequestHeaders.TryAddWithoutValidation(
                "User-Agent",
                "ArcTimers/1.0 (Windows tray notifier)");
            _http.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/json");
        }

        public async Task<string> DownloadAsync()
        {
            using (HttpResponseMessage response = await _http
                       .GetAsync(Endpoint)
                       .ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            }
        }

        public List<MapCondition> Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidDataException("The ARC API returned an empty response.");
            }

            var root = _json.DeserializeObject(json) as Dictionary<string, object>;
            if (root == null)
            {
                throw new InvalidDataException("The ARC API returned an unexpected response.");
            }

            object conditionsObject;
            if (!root.TryGetValue("conditions", out conditionsObject))
            {
                throw new InvalidDataException("The ARC API response did not contain any conditions.");
            }

            var items = conditionsObject as object[];
            if (items == null)
            {
                throw new InvalidDataException("The ARC API response had an unexpected format.");
            }

            var result = new List<MapCondition>();
            foreach (object entry in items)
            {
                var item = entry as Dictionary<string, object>;
                if (item == null)
                {
                    continue;
                }

                string mapName = GetString(item, "mapDisplayName");
                string conditionName = GetString(item, "conditionName");
                string severity = GetString(item, "type");

                if (string.IsNullOrEmpty(mapName) || string.IsNullOrEmpty(conditionName))
                {
                    continue;
                }

                var regions = GetDictionary(item, "regions");
                if (regions == null)
                {
                    continue;
                }

                foreach (var regionPair in regions)
                {
                    var times = regionPair.Value as Dictionary<string, object>;
                    if (times == null)
                    {
                        continue;
                    }

                    DateTime start;
                    DateTime end;
                    if (!TryParseUtc(GetString(times, "start"), out start)
                        || !TryParseUtc(GetString(times, "end"), out end))
                    {
                        continue;
                    }

                    result.Add(new MapCondition
                    {
                        Region = regionPair.Key,
                        MapName = mapName,
                        ConditionName = conditionName,
                        Severity = severity,
                        StartUtc = start,
                        EndUtc = end
                    });
                }
            }

            if (result.Count == 0)
            {
                throw new InvalidDataException("The ARC API response contained no usable map conditions.");
            }

            result.Sort((left, right) => left.StartUtc.CompareTo(right.StartUtc));
            return result;
        }

        private static string GetString(Dictionary<string, object> source, string key)
        {
            object value;
            if (!source.TryGetValue(key, out value) || value == null)
            {
                return string.Empty;
            }

            return value as string ?? Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static Dictionary<string, object> GetDictionary(
            Dictionary<string, object> source,
            string key)
        {
            object value;
            if (!source.TryGetValue(key, out value))
            {
                return null;
            }

            return value as Dictionary<string, object>;
        }

        private static bool TryParseUtc(string value, out DateTime result)
        {
            result = DateTime.MinValue;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            return DateTime.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out result);
        }

        public void Dispose()
        {
            _http.Dispose();
        }
    }

    internal static class ConditionsCache
    {
        public static string Load(out DateTime fetchedUtc)
        {
            fetchedUtc = DateTime.MinValue;

            try
            {
                if (!File.Exists(AppPaths.CacheFile))
                {
                    return null;
                }

                fetchedUtc = File.GetLastWriteTimeUtc(AppPaths.CacheFile);
                return File.ReadAllText(AppPaths.CacheFile);
            }
            catch (Exception ex)
            {
                Log.Warn("Could not read the cached schedule: " + ex.Message);
                return null;
            }
        }

        public static void Save(string rawJson)
        {
            try
            {
                AtomicFile.Write(AppPaths.CacheFile, rawJson);
            }
            catch (Exception ex)
            {
                Log.Warn("Could not cache the schedule: " + ex.Message);
            }
        }
    }
}
