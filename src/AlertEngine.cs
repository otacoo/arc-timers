using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ArcTimers
{
    internal sealed class DueAlert
    {
        public MapCondition Condition { get; private set; }
        public int LeadMinutes { get; private set; }
        public List<int> LeadsToMark { get; private set; }

        public DueAlert(MapCondition condition, int leadMinutes, List<int> leadsToMark)
        {
            Condition = condition;
            LeadMinutes = leadMinutes;
            LeadsToMark = leadsToMark;
        }
    }

    internal static class AlertEngine
    {
        public const int CatchUpMinutes = 10;
        public const int StartGraceMinutes = 2;

        public static bool IsLeadDue(MapCondition condition, int leadMinutes, DateTime nowUtc)
        {
            if (condition == null || leadMinutes < 0 || leadMinutes > 720)
            {
                return false;
            }

            DateTime start = condition.StartUtc;
            if (leadMinutes == 0)
            {
                return nowUtc >= start
                       && nowUtc < start.AddMinutes(StartGraceMinutes)
                       && nowUtc < condition.EndUtc;
            }

            DateTime trigger = start.AddMinutes(-leadMinutes);
            return nowUtc >= trigger
                   && nowUtc < trigger.AddMinutes(CatchUpMinutes)
                   && nowUtc < start
                   && nowUtc < condition.EndUtc;
        }

        public static string NotificationKey(MapCondition condition, int leadMinutes)
        {
            return string.Join(
                "|",
                new[]
                {
                    condition.Region ?? string.Empty,
                    condition.StartUtc.ToString("o", CultureInfo.InvariantCulture),
                    condition.MapName ?? string.Empty,
                    condition.ConditionName ?? string.Empty,
                    leadMinutes.ToString(CultureInfo.InvariantCulture)
                });
        }

        public static bool IsCovered(MapCondition condition, IEnumerable<AlertRule> rules)
        {
            if (condition == null || rules == null)
            {
                return false;
            }

            return rules.Any(rule => rule != null && rule.Matches(condition));
        }

        /// <summary>
        /// Returns at most one notification per matching event. When several lead
        /// times have passed (for example right after the PC wakes), the closest
        /// lead is used and all passed leads are marked as consumed.
        /// </summary>
        public static List<DueAlert> FindDue(
            IEnumerable<MapCondition> conditions,
            IEnumerable<AlertRule> rules,
            string region,
            DateTime nowUtc,
            Func<string, bool> alreadyNotified)
        {
            var result = new List<DueAlert>();
            if (conditions == null || rules == null)
            {
                return result;
            }

            List<AlertRule> enabledRules = rules.Where(rule => rule != null).ToList();

            foreach (MapCondition condition in conditions)
            {
                if (condition == null
                    || !string.Equals(condition.Region, region, StringComparison.OrdinalIgnoreCase)
                    || condition.EndUtc <= nowUtc)
                {
                    continue;
                }

                var dueLeads = new SortedSet<int>();
                foreach (AlertRule rule in enabledRules)
                {
                    if (!rule.Matches(condition))
                    {
                        continue;
                    }

                    foreach (int lead in rule.NormalizedLeads())
                    {
                        if (!IsLeadDue(condition, lead, nowUtc))
                        {
                            continue;
                        }

                        string key = NotificationKey(condition, lead);
                        if (alreadyNotified != null && alreadyNotified(key))
                        {
                            continue;
                        }

                        dueLeads.Add(lead);
                    }
                }

                if (dueLeads.Count == 0)
                {
                    continue;
                }

                result.Add(new DueAlert(
                    condition,
                    dueLeads.Min,
                    dueLeads.ToList()));
            }

            result.Sort((left, right) =>
            {
                int byStart = left.Condition.StartUtc.CompareTo(right.Condition.StartUtc);
                return byStart != 0
                    ? byStart
                    : string.Compare(left.Condition.MapName, right.Condition.MapName, StringComparison.Ordinal);
            });

            return result;
        }

        public static MapCondition FindNext(
            IEnumerable<MapCondition> conditions,
            IEnumerable<AlertRule> rules,
            string region,
            DateTime nowUtc)
        {
            if (conditions == null || rules == null)
            {
                return null;
            }

            List<AlertRule> enabledRules = rules.Where(rule => rule != null).ToList();
            if (enabledRules.Count == 0)
            {
                return null;
            }

            MapCondition best = null;
            foreach (MapCondition condition in conditions)
            {
                if (condition == null
                    || !string.Equals(condition.Region, region, StringComparison.OrdinalIgnoreCase)
                    || condition.StartUtc <= nowUtc)
                {
                    continue;
                }

                if (!IsCovered(condition, enabledRules))
                {
                    continue;
                }

                if (best == null || condition.StartUtc < best.StartUtc)
                {
                    best = condition;
                }
            }

            return best;
        }
    }
}
