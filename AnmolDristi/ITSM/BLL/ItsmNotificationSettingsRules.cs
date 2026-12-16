// ========================================================================
// When: 2026-12-16
// What: Pure on/off resolution for company and request-type notification
//       matrices. Request-type overrides company. Missing rows default On.
// Why:  Owner-confirmed: both matrices exist; request type is more specific.
//       Resend does not call this path.
// ========================================================================

using System;
using System.Collections.Generic;

namespace AnmolDristi.ITSM.BLL
{
    public static class ItsmNotificationSettingsRules
    {
        /// <summary>
        /// True when the event should queue. Request-type row wins when present.
        /// Company (null request type) is next. No row means On.
        /// </summary>
        public static bool IsEnabled(
            string eventKey,
            int? requestTypeId,
            IList<ItsmNotificationSettingRow> rows)
        {
            if (string.IsNullOrWhiteSpace(eventKey) || rows == null || rows.Count == 0)
            {
                return true;
            }

            var key = eventKey.Trim();
            ItsmNotificationSettingRow typeRow = null;
            ItsmNotificationSettingRow companyRow = null;
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row == null || !SameKey(row.EventKey, key))
                {
                    continue;
                }

                if (requestTypeId.HasValue
                    && row.RequestTypeId.HasValue
                    && row.RequestTypeId.Value == requestTypeId.Value)
                {
                    typeRow = row;
                    break;
                }

                if (!row.RequestTypeId.HasValue)
                {
                    companyRow = row;
                }
            }

            if (typeRow != null)
            {
                return typeRow.IsEnabled;
            }

            if (companyRow != null)
            {
                return companyRow.IsEnabled;
            }

            return true;
        }

        private static bool SameKey(string left, string right)
        {
            return string.Equals(
                left == null ? null : left.Trim(),
                right,
                StringComparison.OrdinalIgnoreCase);
        }
    }

    public sealed class ItsmNotificationSettingRow
    {
        public string EventKey { get; set; }

        public int? RequestTypeId { get; set; }

        public bool IsEnabled { get; set; }
    }
}
