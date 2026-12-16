// ========================================================================
// When: 2026-12-16
// What: Load and save company / request-type notification on/off rows.
// Why:  Admin page and enqueue gate share one company-scoped store.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class ItsmNotificationSettingDto
    {
        public string EventKey { get; set; }

        public string Label { get; set; }

        public bool IsEnabled { get; set; }
    }

    public sealed class ItsmNotificationSettingsSaveResult
    {
        public bool Success { get; set; }

        public string Error { get; set; }

        public static ItsmNotificationSettingsSaveResult Ok()
        {
            return new ItsmNotificationSettingsSaveResult { Success = true };
        }

        public static ItsmNotificationSettingsSaveResult Fail(string error)
        {
            return new ItsmNotificationSettingsSaveResult
            {
                Success = false,
                Error = error
            };
        }
    }

    public class ItsmNotificationSettingsService
    {
        public List<ItsmNotificationSettingDto> LoadMatrix(int companyId, int? requestTypeId)
        {
            var catalog = ItsmNotificationEventKeys.All();
            var result = new List<ItsmNotificationSettingDto>(catalog.Count);
            if (companyId <= 0)
            {
                for (var i = 0; i < catalog.Count; i++)
                {
                    result.Add(new ItsmNotificationSettingDto
                    {
                        EventKey = catalog[i].EventKey,
                        Label = catalog[i].Label,
                        IsEnabled = true
                    });
                }

                return result;
            }

            using (var context = new ItsmDbContext())
            {
                var rows = context.TicketNotificationSettings
                    .AsNoTracking()
                    .Where(s => s.CompanyId == companyId)
                    .Where(s => requestTypeId.HasValue
                        ? s.RequestTypeId == requestTypeId.Value
                        : s.RequestTypeId == null)
                    .ToList();

                for (var i = 0; i < catalog.Count; i++)
                {
                    var key = catalog[i].EventKey;
                    var row = rows.FirstOrDefault(s =>
                        string.Equals(s.EventKey, key, StringComparison.OrdinalIgnoreCase));
                    result.Add(new ItsmNotificationSettingDto
                    {
                        EventKey = key,
                        Label = catalog[i].Label,
                        IsEnabled = row == null ? true : row.IsEnabled
                    });
                }
            }

            return result;
        }

        public ItsmNotificationSettingsSaveResult SaveMatrix(
            int companyId,
            int? requestTypeId,
            IList<ItsmNotificationSettingDto> values,
            string actorCode)
        {
            if (companyId <= 0)
            {
                return ItsmNotificationSettingsSaveResult.Fail("Company is required.");
            }

            if (values == null || values.Count == 0)
            {
                return ItsmNotificationSettingsSaveResult.Fail("No notification settings were submitted.");
            }

            var catalog = ItsmNotificationEventKeys.All();
            var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < catalog.Count; i++)
            {
                allowed.Add(catalog[i].EventKey);
            }

            var now = DateTime.Now;
            var actor = string.IsNullOrWhiteSpace(actorCode) ? null : actorCode.Trim();

            using (var context = new ItsmDbContext())
            {
                if (requestTypeId.HasValue)
                {
                    var typeOk = context.RequestTypes.AsNoTracking()
                        .Any(t => t.Id == requestTypeId.Value && t.IsActive);
                    if (!typeOk)
                    {
                        return ItsmNotificationSettingsSaveResult.Fail(
                            "That request type is not an active ITSM type.");
                    }
                }

                var existing = context.TicketNotificationSettings
                    .Where(s => s.CompanyId == companyId)
                    .Where(s => requestTypeId.HasValue
                        ? s.RequestTypeId == requestTypeId.Value
                        : s.RequestTypeId == null)
                    .ToList();

                for (var i = 0; i < values.Count; i++)
                {
                    var value = values[i];
                    if (value == null || string.IsNullOrWhiteSpace(value.EventKey))
                    {
                        continue;
                    }

                    var key = value.EventKey.Trim();
                    if (!allowed.Contains(key))
                    {
                        return ItsmNotificationSettingsSaveResult.Fail(
                            "Unknown notification event: " + key + ".");
                    }

                    var row = existing.FirstOrDefault(s =>
                        string.Equals(s.EventKey, key, StringComparison.OrdinalIgnoreCase));
                    if (row == null)
                    {
                        context.TicketNotificationSettings.Add(new TicketNotificationSetting
                        {
                            CompanyId = companyId,
                            RequestTypeId = requestTypeId,
                            EventKey = key,
                            IsEnabled = value.IsEnabled,
                            ModifiedOn = now,
                            ModifiedByCode = actor
                        });
                    }
                    else
                    {
                        row.IsEnabled = value.IsEnabled;
                        row.ModifiedOn = now;
                        row.ModifiedByCode = actor;
                    }
                }

                context.SaveChanges();
            }

            return ItsmNotificationSettingsSaveResult.Ok();
        }

        internal static bool IsEventEnabled(ItsmDbContext context, int ticketId, string eventKey)
        {
            if (context == null || ticketId <= 0 || string.IsNullOrWhiteSpace(eventKey))
            {
                return true;
            }

            var ticket = context.Tickets.Local.FirstOrDefault(t => t.Id == ticketId);
            if (ticket == null)
            {
                ticket = context.Tickets.AsNoTracking()
                    .FirstOrDefault(t => t.Id == ticketId);
            }

            if (ticket == null || !ticket.CompanyId.HasValue || ticket.CompanyId.Value <= 0)
            {
                return true;
            }

            var companyId = ticket.CompanyId.Value;
            var requestTypeId = ticket.RequestTypeId;
            var rows = context.TicketNotificationSettings
                .AsNoTracking()
                .Where(s => s.CompanyId == companyId
                    && (s.RequestTypeId == null || s.RequestTypeId == requestTypeId))
                .Select(s => new ItsmNotificationSettingRow
                {
                    EventKey = s.EventKey,
                    RequestTypeId = s.RequestTypeId,
                    IsEnabled = s.IsEnabled
                })
                .ToList();

            return ItsmNotificationSettingsRules.IsEnabled(eventKey, requestTypeId, rows);
        }
    }
}
