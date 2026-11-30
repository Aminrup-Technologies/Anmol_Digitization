// ========================================================================
// When: 2026-11-26
// What: Pure business-time add/between for R7 ITSM calendars (+ TZ).
// Why:  Due dates must consume open windows only; resume uses remaining BH.
//       No EF, no System.Web.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class SlaHoursWindow
    {
        public byte DayOfWeek { get; set; }

        public TimeSpan OpenTime { get; set; }

        public TimeSpan CloseTime { get; set; }
    }

    public sealed class SlaCalendarVersionDto
    {
        public int Id { get; set; }

        /// <summary>Windows Time Zone Id, e.g. India Standard Time.</summary>
        public string TimeZoneId { get; set; }

        public IList<SlaHoursWindow> Hours { get; set; }

        public IList<DateTime> Holidays { get; set; }

        public SlaCalendarVersionDto()
        {
            Hours = new List<SlaHoursWindow>();
            Holidays = new List<DateTime>();
            TimeZoneId = "India Standard Time";
        }
    }

    public static class SlaBusinessTimeCalculator
    {
        public static string ValidateWorkingCalendar(SlaCalendarVersionDto calendar)
        {
            if (calendar == null)
            {
                return "Calendar is required.";
            }

            var hours = calendar.Hours ?? new List<SlaHoursWindow>();
            if (hours.Count == 0)
            {
                return "Calendar has no business-hour windows.";
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var window in hours)
            {
                if (window.DayOfWeek > 6)
                {
                    return "DayOfWeek must be 0 (Sunday) through 6 (Saturday).";
                }

                if (window.CloseTime <= window.OpenTime)
                {
                    return "Each working interval requires OpenTime < CloseTime.";
                }

                var key = window.DayOfWeek + "|" + window.OpenTime.Ticks + "|" + window.CloseTime.Ticks;
                if (!seen.Add(key))
                {
                    return "Duplicate business-hour window for the same day and interval.";
                }
            }

            for (var i = 0; i < hours.Count; i++)
            {
                for (var j = i + 1; j < hours.Count; j++)
                {
                    if (hours[i].DayOfWeek != hours[j].DayOfWeek)
                    {
                        continue;
                    }

                    if (hours[i].OpenTime < hours[j].CloseTime
                        && hours[j].OpenTime < hours[i].CloseTime)
                    {
                        return "Overlapping business-hour windows on the same day are not allowed.";
                    }
                }
            }

            try
            {
                ResolveTimeZone(calendar.TimeZoneId);
            }
            catch (TimeZoneNotFoundException)
            {
                return "Unknown calendar time zone: " + calendar.TimeZoneId;
            }
            catch (InvalidTimeZoneException)
            {
                return "Invalid calendar time zone: " + calendar.TimeZoneId;
            }

            return null;
        }

        /// <summary>
        /// Pure successor plan for calendar-version copy (hours preserved by value).
        /// </summary>
        public static List<SlaHoursWindow> PlanSuccessorHours(IEnumerable<SlaHoursWindow> source)
        {
            return (source ?? Enumerable.Empty<SlaHoursWindow>())
                .Select(h => new SlaHoursWindow
                {
                    DayOfWeek = h.DayOfWeek,
                    OpenTime = h.OpenTime,
                    CloseTime = h.CloseTime
                })
                .ToList();
        }

        /// <summary>
        /// Pure successor plan for holidays; optional exclude mirrors remove-on-version.
        /// </summary>
        public static List<KeyValuePair<DateTime, string>> PlanSuccessorHolidays(
            IEnumerable<Tuple<int, DateTime, string>> source,
            int? excludeHolidayId)
        {
            return (source ?? Enumerable.Empty<Tuple<int, DateTime, string>>())
                .Where(h => !excludeHolidayId.HasValue || h.Item1 != excludeHolidayId.Value)
                .Select(h => new KeyValuePair<DateTime, string>(h.Item2, h.Item3))
                .ToList();
        }

        /// <summary>
        /// ViewState-safe hour-draft encoding used by SlaConfig (preserve across postbacks).
        /// </summary>
        public static string EncodeHourDraft(IEnumerable<SlaHoursWindow> hours)
        {
            return string.Join(
                ";",
                (hours ?? Enumerable.Empty<SlaHoursWindow>()).Select(h =>
                    h.DayOfWeek + "|"
                    + h.OpenTime.Hours.ToString("00") + ":" + h.OpenTime.Minutes.ToString("00") + "|"
                    + h.CloseTime.Hours.ToString("00") + ":" + h.CloseTime.Minutes.ToString("00")));
        }

        public static List<SlaHoursWindow> DecodeHourDraft(string raw)
        {
            var list = new List<SlaHoursWindow>();
            if (string.IsNullOrWhiteSpace(raw))
            {
                return list;
            }

            foreach (var line in raw.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = line.Split('|');
                byte day;
                TimeSpan open;
                TimeSpan close;
                if (parts.Length != 3
                    || !byte.TryParse(parts[0], out day)
                    || !TimeSpan.TryParseExact(parts[1], @"hh\:mm", CultureInfo.InvariantCulture, out open)
                    || !TimeSpan.TryParseExact(parts[2], @"hh\:mm", CultureInfo.InvariantCulture, out close))
                {
                    continue;
                }

                list.Add(new SlaHoursWindow
                {
                    DayOfWeek = day,
                    OpenTime = open,
                    CloseTime = close
                });
            }

            return list;
        }

        public static DateTime AddBusinessHours(
            DateTime start,
            double hours,
            SlaCalendarVersionDto calendar)
        {
            if (calendar == null)
            {
                throw new ArgumentNullException("calendar");
            }

            if (hours < 0)
            {
                throw new ArgumentOutOfRangeException("hours");
            }

            var validation = ValidateWorkingCalendar(calendar);
            if (validation != null)
            {
                throw new InvalidOperationException(validation);
            }

            if (hours == 0)
            {
                return start;
            }

            var tz = ResolveTimeZone(calendar.TimeZoneId);
            var cursor = ToCalendarLocal(start, tz);
            var remaining = hours;
            var holidaySet = new HashSet<DateTime>(
                (calendar.Holidays ?? new List<DateTime>()).Select(d => d.Date));
            var hoursByDay = calendar.Hours
                .GroupBy(h => h.DayOfWeek)
                .ToDictionary(g => g.Key, g => g.OrderBy(x => x.OpenTime).ToList());

            var guard = 0;
            while (remaining > 0.0001 && guard < 20000)
            {
                guard++;
                var day = cursor.Date;
                if (holidaySet.Contains(day))
                {
                    cursor = day.AddDays(1);
                    continue;
                }

                List<SlaHoursWindow> windows;
                if (!hoursByDay.TryGetValue((byte)day.DayOfWeek, out windows) || windows.Count == 0)
                {
                    cursor = day.AddDays(1);
                    continue;
                }

                var progressed = false;
                foreach (var window in windows)
                {
                    if (window.CloseTime <= window.OpenTime)
                    {
                        continue;
                    }

                    var open = day.Add(window.OpenTime);
                    var close = day.Add(window.CloseTime);
                    if (cursor >= close)
                    {
                        continue;
                    }

                    if (cursor < open)
                    {
                        cursor = open;
                    }

                    var available = (close - cursor).TotalHours;
                    if (available <= 0)
                    {
                        continue;
                    }

                    var consume = Math.Min(remaining, available);
                    cursor = cursor.AddHours(consume);
                    remaining -= consume;
                    progressed = true;
                    if (remaining <= 0.0001)
                    {
                        break;
                    }
                }

                if (!progressed || (cursor.Date == day && remaining > 0.0001))
                {
                    cursor = day.AddDays(1);
                }
            }

            if (remaining > 0.0001)
            {
                throw new InvalidOperationException(
                    "Calendar cannot accommodate the requested business hours (exhausted search).");
            }

            return FromCalendarLocal(cursor, tz, start.Kind);
        }

        /// <summary>
        /// Business hours strictly between <paramref name="from"/> and <paramref name="to"/>
        /// on the calendar (0 when to &lt;= from).
        /// </summary>
        public static double BusinessHoursBetween(
            DateTime from,
            DateTime to,
            SlaCalendarVersionDto calendar)
        {
            if (calendar == null)
            {
                throw new ArgumentNullException("calendar");
            }

            var validation = ValidateWorkingCalendar(calendar);
            if (validation != null)
            {
                throw new InvalidOperationException(validation);
            }

            if (to <= from)
            {
                return 0;
            }

            var tz = ResolveTimeZone(calendar.TimeZoneId);
            var cursor = ToCalendarLocal(from, tz);
            var end = ToCalendarLocal(to, tz);
            var holidaySet = new HashSet<DateTime>(
                (calendar.Holidays ?? new List<DateTime>()).Select(d => d.Date));
            var hoursByDay = calendar.Hours
                .GroupBy(h => h.DayOfWeek)
                .ToDictionary(g => g.Key, g => g.OrderBy(x => x.OpenTime).ToList());

            double total = 0;
            var guard = 0;
            while (cursor < end && guard < 20000)
            {
                guard++;
                var day = cursor.Date;
                if (holidaySet.Contains(day) || day > end.Date)
                {
                    cursor = day.AddDays(1);
                    continue;
                }

                List<SlaHoursWindow> windows;
                if (!hoursByDay.TryGetValue((byte)day.DayOfWeek, out windows) || windows.Count == 0)
                {
                    cursor = day.AddDays(1);
                    continue;
                }

                var progressed = false;
                foreach (var window in windows)
                {
                    if (window.CloseTime <= window.OpenTime)
                    {
                        continue;
                    }

                    var open = day.Add(window.OpenTime);
                    var close = day.Add(window.CloseTime);
                    var segmentStart = cursor > open ? cursor : open;
                    var segmentEnd = end < close ? end : close;
                    if (segmentEnd > segmentStart)
                    {
                        total += (segmentEnd - segmentStart).TotalHours;
                        progressed = true;
                    }
                }

                cursor = day.AddDays(1);
                if (!progressed && cursor <= day)
                {
                    break;
                }
            }

            return total;
        }

        public static TimeZoneInfo ResolveTimeZone(string timeZoneId)
        {
            var id = string.IsNullOrWhiteSpace(timeZoneId)
                ? "India Standard Time"
                : timeZoneId.Trim();
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }

        public static DateTime ToCalendarLocal(DateTime value, TimeZoneInfo tz)
        {
            if (tz == null)
            {
                throw new ArgumentNullException("tz");
            }

            if (value.Kind == DateTimeKind.Utc)
            {
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(value, DateTimeKind.Utc), tz);
            }

            // Unspecified and Local: treat as wall time already in the host zone, then map.
            var asLocal = value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(value, DateTimeKind.Local)
                : value;
            var utc = asLocal.ToUniversalTime();
            return TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
        }

        public static DateTime FromCalendarLocal(DateTime calendarLocal, TimeZoneInfo tz, DateTimeKind preferKind)
        {
            var unspecified = DateTime.SpecifyKind(calendarLocal, DateTimeKind.Unspecified);
            var utc = TimeZoneInfo.ConvertTimeToUtc(unspecified, tz);
            if (preferKind == DateTimeKind.Utc)
            {
                return utc;
            }

            var local = utc.ToLocalTime();
            if (preferKind == DateTimeKind.Unspecified)
            {
                return DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
            }

            return local;
        }

        /// <summary>
        /// Resume helper: remaining = BH(pausedAt, frozenDue); new due = AddBH(now, remaining).
        /// Does not re-add the original full target.
        /// </summary>
        public static void ResumeDueDates(
            DateTime pausedAt,
            DateTime now,
            ref DateTime targetDue,
            ref DateTime? warningDue,
            SlaCalendarVersionDto calendar)
        {
            var remainingTarget = BusinessHoursBetween(pausedAt, targetDue, calendar);
            double? remainingWarning = null;
            if (warningDue.HasValue && warningDue.Value > pausedAt)
            {
                remainingWarning = BusinessHoursBetween(pausedAt, warningDue.Value, calendar);
            }

            targetDue = remainingTarget <= 0
                ? now
                : AddBusinessHours(now, remainingTarget, calendar);
            if (remainingWarning.HasValue)
            {
                warningDue = remainingWarning.Value <= 0
                    ? now
                    : AddBusinessHours(now, remainingWarning.Value, calendar);
            }
        }
    }
}
