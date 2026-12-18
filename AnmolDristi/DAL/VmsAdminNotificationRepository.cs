using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Web;

namespace AnmolDristi.DAL
{
    public static class VmsNotifyScenario
    {
        public const string PendingApproval = "PENDING_APPROVAL";
        public const string ApprovedNoCheckIn = "APPROVED_NO_CHECKIN";
        public const string CheckedInNoCheckOut = "CHECKEDIN_NO_CHECKOUT";
        public const string MultiDayMismatch = "MULTIDAY_MISMATCH";

        /// <summary>Gate Override tab only: any active approved visit, used when no exception applies.</summary>
        public const string VisitStatusUpdate = "VISIT_STATUS_UPDATE";

        /// <summary>Gate Override auto-detect order; the first matching exception wins.</summary>
        public static readonly string[] GateExceptionPriority =
        {
            CheckedInNoCheckOut,
            ApprovedNoCheckIn,
            MultiDayMismatch
        };

        public static string Normalize(string scenarioCode)
        {
            switch ((scenarioCode ?? string.Empty).Trim().ToUpperInvariant())
            {
                case PendingApproval:
                    return PendingApproval;
                case ApprovedNoCheckIn:
                    return ApprovedNoCheckIn;
                case CheckedInNoCheckOut:
                    return CheckedInNoCheckOut;
                case MultiDayMismatch:
                    return MultiDayMismatch;
                case VisitStatusUpdate:
                    return VisitStatusUpdate;
                default:
                    return PendingApproval;
            }
        }

        public static string GetShortLabel(string scenarioCode)
        {
            switch (Normalize(scenarioCode))
            {
                case PendingApproval:
                    return "Pending Approval";
                case ApprovedNoCheckIn:
                    return "No Check-In";
                case CheckedInNoCheckOut:
                    return "Overstay (No Check-Out)";
                case MultiDayMismatch:
                    return "Multi-Day IN/OUT Mismatch";
                case VisitStatusUpdate:
                    return "Status Update";
                default:
                    return "Notification";
            }
        }

        public static string GetTitle(string scenarioCode)
        {
            switch (Normalize(scenarioCode))
            {
                case PendingApproval:
                    return "Pending Visitor Request Approval";
                case ApprovedNoCheckIn:
                    return "Approved Visit - No Check-In Recorded";
                case CheckedInNoCheckOut:
                    return "Checked-In Visitor - No Check-Out (Overstay)";
                case MultiDayMismatch:
                    return "Multi-Day Visit - Past Day Check-In / Check-Out Mismatch";
                case VisitStatusUpdate:
                    return "Visit Status Update";
                default:
                    return "VMS Notification";
            }
        }

        /// <summary>
        /// NotificationQueue.SourceModule is max 20 chars and ViewEmailLogs filters LIKE '%VMS_%'.
        /// </summary>
        public static string GetPerVisitSourceModule(string scenarioCode)
        {
            switch (Normalize(scenarioCode))
            {
                case PendingApproval:
                    return "VMS_M_PENDING";
                case ApprovedNoCheckIn:
                    return "VMS_M_NO_CHECKIN";
                case CheckedInNoCheckOut:
                    return "VMS_M_NO_CHECKOUT";
                case MultiDayMismatch:
                    return "VMS_M_DAY_MISMATCH";
                case VisitStatusUpdate:
                    return "VMS_M_STATUS";
                default:
                    return "VMS_M_NOTIFY";
            }
        }

        public static string GetDigestSourceModule(string scenarioCode)
        {
            switch (Normalize(scenarioCode))
            {
                case PendingApproval:
                    return "VMS_D_PENDING";
                case ApprovedNoCheckIn:
                    return "VMS_D_NO_CHECKIN";
                case CheckedInNoCheckOut:
                    return "VMS_D_NO_CHECKOUT";
                case MultiDayMismatch:
                    return "VMS_D_DAY_MISMATCH";
                case VisitStatusUpdate:
                    return "VMS_D_STATUS";
                default:
                    return "VMS_D_NOTIFY";
            }
        }

        public static VmsRecipientSelection GetDefaultRecipients(string scenarioCode)
        {
            switch (Normalize(scenarioCode))
            {
                case PendingApproval:
                    return new VmsRecipientSelection
                    {
                        IncludeHost = true,
                        IncludeFactoryManager = true,
                        HostField = VmsMailField.To
                    };
                case ApprovedNoCheckIn:
                    return new VmsRecipientSelection
                    {
                        IncludeHost = true,
                        IncludeReceptionist = true,
                        IncludeSecurity = true,
                        HostField = VmsMailField.To
                    };
                case CheckedInNoCheckOut:
                    return new VmsRecipientSelection
                    {
                        IncludeSecurity = true,
                        IncludeReceptionist = true,
                        IncludeHost = true,
                        IncludeFactoryManager = true,
                        SecurityField = VmsMailField.To
                    };
                case MultiDayMismatch:
                    return new VmsRecipientSelection
                    {
                        IncludeSecurity = true,
                        IncludeReceptionist = true,
                        IncludeHrHead = true,
                        SecurityField = VmsMailField.To
                    };
                case VisitStatusUpdate:
                    return new VmsRecipientSelection
                    {
                        IncludeHost = true,
                        IncludeSecurity = true,
                        IncludeReceptionist = true,
                        HostField = VmsMailField.To
                    };
                default:
                    return new VmsRecipientSelection { IncludeHost = true };
            }
        }
    }

    public static class VmsMailField
    {
        public const string To = "TO";
        public const string Cc = "CC";
        public const string Bcc = "BCC";

        public static string Normalize(string value)
        {
            switch ((value ?? string.Empty).Trim().ToUpperInvariant())
            {
                case To:
                    return To;
                case Bcc:
                    return Bcc;
                default:
                    return Cc;
            }
        }
    }

    public class VmsRecipientSelection
    {
        public bool IncludeHost { get; set; }
        public bool IncludeFactoryManager { get; set; }
        public bool IncludeHrHead { get; set; }
        public bool IncludeSecurity { get; set; }
        public bool IncludeReceptionist { get; set; }

        /// <summary>When true and combined mail is available, one queue row carries To/CC/BCC.</summary>
        public bool CombineIntoSingleEmail { get; set; }

        public string HostField { get; set; } = VmsMailField.Cc;
        public string FactoryManagerField { get; set; } = VmsMailField.Cc;
        public string HrHeadField { get; set; } = VmsMailField.Cc;
        public string SecurityField { get; set; } = VmsMailField.Cc;
        public string ReceptionistField { get; set; } = VmsMailField.Cc;

        public string GetFieldForRole(string roleCode)
        {
            if (string.Equals(roleCode, VmsMailRecipientRoles.Host, StringComparison.OrdinalIgnoreCase))
                return VmsMailField.Normalize(HostField);
            if (string.Equals(roleCode, VmsBranchContactRole.FactoryManager, StringComparison.OrdinalIgnoreCase))
                return VmsMailField.Normalize(FactoryManagerField);
            if (string.Equals(roleCode, VmsBranchContactRole.HrHead, StringComparison.OrdinalIgnoreCase))
                return VmsMailField.Normalize(HrHeadField);
            if (string.Equals(roleCode, VmsBranchContactRole.Security, StringComparison.OrdinalIgnoreCase))
                return VmsMailField.Normalize(SecurityField);
            if (string.Equals(roleCode, VmsBranchContactRole.Receptionist, StringComparison.OrdinalIgnoreCase))
                return VmsMailField.Normalize(ReceptionistField);
            return VmsMailField.Cc;
        }

        public bool HasAnySelected(bool allowHost)
        {
            return (allowHost && IncludeHost)
                || IncludeFactoryManager
                || IncludeHrHead
                || IncludeSecurity
                || IncludeReceptionist;
        }

        public List<string> GetSelectedBranchRoles()
        {
            var roles = new List<string>();
            if (IncludeFactoryManager)
                roles.Add(VmsBranchContactRole.FactoryManager);
            if (IncludeHrHead)
                roles.Add(VmsBranchContactRole.HrHead);
            if (IncludeSecurity)
                roles.Add(VmsBranchContactRole.Security);
            if (IncludeReceptionist)
                roles.Add(VmsBranchContactRole.Receptionist);
            return roles;
        }
    }

    public static class VmsMailRecipientRoles
    {
        public const string Host = "HOST";
    }

    public class VmsNotifyCandidateRow
    {
        public int LogId { get; set; }
        public int TargetBranchId { get; set; }
        public string BranchDescription { get; set; }
        public string VisitorName { get; set; }
        public string VisitorCompany { get; set; }
        public string VisitorEmail { get; set; }
        public string VisitorMobile { get; set; }
        public string PurposeOfVisit { get; set; }
        public string PhotoPath { get; set; }
        public string ScheduleType { get; set; }
        public string ApprovalStatus { get; set; }
        public string VisitStatus { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? RequestedValidFrom { get; set; }
        public DateTime? RequestedValidUpto { get; set; }
        public DateTime? ValidFrom { get; set; }
        public DateTime? ValidUpto { get; set; }
        public DateTime? ActualInTime { get; set; }
        public DateTime? ActualOutTime { get; set; }
        public string HostEmployeeCode { get; set; }
        public string HostName { get; set; }
        public string HostEmail { get; set; }
        public string HostStatus { get; set; }
        public string ScheduleSummary { get; set; }
        public string TriggerSummary { get; set; }
    }

    public class VmsGateNotifyStatus
    {
        public int LogId { get; set; }
        public string ScenarioCode { get; set; }
        public string TriggerSummary { get; set; }
        public bool IsException { get; set; }
    }

    public class VmsManualNotificationResult
    {
        public bool Succeeded { get; set; }
        public int QueuedCount { get; set; }
        public int SkippedInactiveOrNoEmailCount { get; set; }
        public List<string> UnconfiguredRoles { get; set; } = new List<string>();
        public string Message { get; set; }
    }

    /// <summary>
    /// Queries VMS manual-notification exception scenarios, resolves per-branch role + host
    /// recipients with case-insensitive deduplication, and inserts Pending rows into dbo.NotificationQueue.
    /// </summary>
    public class VmsAdminNotificationRepository
    {
        private const int MaxSubjectLength = 450;
        private const int MaxRecipientNameLength = 200;

        private readonly string _connectionString;
        private readonly VmsBranchContactRepository _branchContactRepository;

        private const string CombinedMailSettingKey = "VmsNotifyCombinedMailEnabled";
        private const int MaxCopyListLength = 2000;

        private class ResolvedRecipient
        {
            public string Email { get; set; }
            public string DisplayName { get; set; }
            public string RoleLabel { get; set; }
            public string RoleCode { get; set; }
            public bool IsHost { get; set; }
        }

        private class CombinedMailPlan
        {
            public List<ResolvedRecipient> To { get; } = new List<ResolvedRecipient>();
            public List<ResolvedRecipient> Cc { get; } = new List<ResolvedRecipient>();
            public List<ResolvedRecipient> Bcc { get; } = new List<ResolvedRecipient>();
            public bool PromotedCcToTo { get; set; }
            public int ExtraToMovedToCc { get; set; }
        }

        public VmsAdminNotificationRepository()
        {
            _connectionString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
            _branchContactRepository = new VmsBranchContactRepository();
        }

        public List<VmsNotifyCandidateRow> GetScenarioCandidates(string scenarioCode, int branchId)
        {
            string normalizedScenario = VmsNotifyScenario.Normalize(scenarioCode);

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                return LoadScenarioRows(con, normalizedScenario, branchId);
            }
        }

        private static List<VmsNotifyCandidateRow> LoadScenarioRows(SqlConnection con, string normalizedScenario, int branchId)
        {
            var rows = new List<VmsNotifyCandidateRow>();
            string sql = BuildScenarioSelectSql(normalizedScenario, singleLogIdOnly: false);

            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@BranchId", branchId);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        rows.Add(MapCandidateRow(reader));
                    }
                }
            }

            PopulateScheduleAndTriggerSummaries(con, rows, normalizedScenario);
            return rows;
        }

        /// <summary>
        /// Labels every active approved visit (Gate Override grid) with the first exception scenario
        /// it matches, or <see cref="VmsNotifyScenario.VisitStatusUpdate"/> when none applies.
        /// </summary>
        public Dictionary<int, VmsGateNotifyStatus> GetGateNotifyStatuses(int branchId)
        {
            var map = new Dictionary<int, VmsGateNotifyStatus>();

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                foreach (string scenario in VmsNotifyScenario.GateExceptionPriority)
                {
                    foreach (VmsNotifyCandidateRow row in LoadScenarioRows(con, scenario, branchId))
                    {
                        if (map.ContainsKey(row.LogId))
                            continue;
                        map[row.LogId] = new VmsGateNotifyStatus
                        {
                            LogId = row.LogId,
                            ScenarioCode = scenario,
                            TriggerSummary = row.TriggerSummary,
                            IsException = true
                        };
                    }
                }

                foreach (VmsNotifyCandidateRow row in LoadScenarioRows(con, VmsNotifyScenario.VisitStatusUpdate, branchId))
                {
                    if (map.ContainsKey(row.LogId))
                        continue;
                    map[row.LogId] = new VmsGateNotifyStatus
                    {
                        LogId = row.LogId,
                        ScenarioCode = VmsNotifyScenario.VisitStatusUpdate,
                        TriggerSummary = row.TriggerSummary,
                        IsException = false
                    };
                }
            }

            return map;
        }

        /// <summary>
        /// Gate Override per-visit send: the scenario is re-detected server-side at send time,
        /// so a stale grid label can never pick the email type.
        /// </summary>
        public VmsManualNotificationResult SendGateVisitNotification(
            int logId,
            VmsRecipientSelection selection,
            string adminNote,
            string adminActor)
        {
            string scenario = null;

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                foreach (string candidate in VmsNotifyScenario.GateExceptionPriority)
                {
                    if (LoadSingleCandidate(con, logId, candidate) != null)
                    {
                        scenario = candidate;
                        break;
                    }
                }

                if (scenario == null && LoadSingleCandidate(con, logId, VmsNotifyScenario.VisitStatusUpdate) != null)
                    scenario = VmsNotifyScenario.VisitStatusUpdate;
            }

            if (scenario == null)
            {
                return new VmsManualNotificationResult
                {
                    Succeeded = false,
                    Message = $"Visit #{logId} is no longer an active approved visit (Scheduled / Checked-In). Refresh the list and try again."
                };
            }

            VmsManualNotificationResult result = SendVisitNotification(logId, scenario, selection, adminNote, adminActor);
            result.Message = VmsNotifyScenario.GetShortLabel(scenario) + " email - " + result.Message;
            return result;
        }

        public VmsManualNotificationResult SendVisitNotification(
            int logId,
            string scenarioCode,
            VmsRecipientSelection selection,
            string adminNote,
            string adminActor)
        {
            string normalizedScenario = VmsNotifyScenario.Normalize(scenarioCode);
            if (selection == null || !selection.HasAnySelected(allowHost: true))
            {
                return new VmsManualNotificationResult
                {
                    Succeeded = false,
                    Message = "Select at least one recipient role (or Host) before sending."
                };
            }

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                VmsNotifyCandidateRow visit = LoadSingleCandidate(con, logId, normalizedScenario);
                if (visit == null)
                {
                    return new VmsManualNotificationResult
                    {
                        Succeeded = false,
                        Message = $"Visit #{logId} no longer matches the selected scenario ({VmsNotifyScenario.GetTitle(normalizedScenario)}). Refresh the list and try again."
                    };
                }

                if (selection.GetSelectedBranchRoles().Count > 0 && !_branchContactRepository.IsTableDeployed(con))
                {
                    return new VmsManualNotificationResult
                    {
                        Succeeded = false,
                        Message = "dbo.VMS_BranchContacts is not deployed in this database yet. Deploy the table before notifying branch roles."
                    };
                }

                int skippedCount;
                List<string> unconfiguredRoles;
                List<ResolvedRecipient> recipients = ResolveRecipients(
                    con,
                    visit.TargetBranchId,
                    selection,
                    visit,
                    out skippedCount,
                    out unconfiguredRoles);

                if (recipients.Count == 0)
                {
                    return new VmsManualNotificationResult
                    {
                        Succeeded = false,
                        SkippedInactiveOrNoEmailCount = skippedCount,
                        UnconfiguredRoles = unconfiguredRoles,
                        Message = BuildNoRecipientsMessage(skippedCount, unconfiguredRoles)
                    };
                }

                string branchDisplay = VmsHelper.GetBranchDisplayName(visit.TargetBranchId);
                VmsVisitorEmailCardData card = VmsVisitorEmailCard.TryLoad(con, visit.LogId);
                string sourceModule = VmsNotifyScenario.GetPerVisitSourceModule(normalizedScenario);
                string subject = Truncate(
                    $"[VMS Action] {VmsNotifyScenario.GetTitle(normalizedScenario)} - {visit.VisitorName} (#{visit.LogId})",
                    MaxSubjectLength);

                bool combined = selection.CombineIntoSingleEmail && IsCombinedMailAvailable(con);
                var individualRecipients = new List<ResolvedRecipient>();
                var pooledRecipients = new List<ResolvedRecipient>();
                foreach (ResolvedRecipient r in recipients)
                {
                    // The host quick-approve link is a personal capability URL; never share it in a combined email.
                    bool needsPrivateApproveLink = r.IsHost
                        && normalizedScenario == VmsNotifyScenario.PendingApproval
                        && !string.IsNullOrWhiteSpace(visit.HostEmployeeCode);
                    if (!combined || needsPrivateApproveLink)
                        individualRecipients.Add(r);
                    else
                        pooledRecipients.Add(r);
                }

                CombinedMailPlan plan = null;
                if (pooledRecipients.Count > 0)
                {
                    string planError;
                    plan = BuildCombinedPlan(pooledRecipients, selection, out planError);
                    if (plan == null)
                    {
                        return new VmsManualNotificationResult
                        {
                            Succeeded = false,
                            SkippedInactiveOrNoEmailCount = skippedCount,
                            UnconfiguredRoles = unconfiguredRoles,
                            Message = planError
                        };
                    }
                }

                int queued = 0;
                using (SqlTransaction trans = con.BeginTransaction())
                {
                    try
                    {
                        if (plan != null)
                        {
                            string combinedBody = BuildSingleVisitEmailHtml(
                                visit,
                                card,
                                branchDisplay,
                                normalizedScenario,
                                plan.To[0],
                                includeHostApproveLink: false,
                                adminNote: adminNote,
                                adminActor: adminActor,
                                audienceHtml: BuildAudienceHtml(plan, individualRecipients.Count > 0));

                            InsertCombinedQueueRow(con, trans, visit.LogId, plan, subject, combinedBody, sourceModule);
                            queued++;
                        }

                        foreach (ResolvedRecipient recipient in individualRecipients)
                        {
                            bool includeHostApproveLink = recipient.IsHost
                                && normalizedScenario == VmsNotifyScenario.PendingApproval
                                && !string.IsNullOrWhiteSpace(visit.HostEmployeeCode);

                            string body = BuildSingleVisitEmailHtml(
                                visit,
                                card,
                                branchDisplay,
                                normalizedScenario,
                                recipient,
                                includeHostApproveLink,
                                adminNote,
                                adminActor);

                            InsertQueueRow(
                                con,
                                trans,
                                formSubmissionId: visit.LogId,
                                escalationLevel: 1,
                                recipientEmail: recipient.Email,
                                recipientName: Truncate(recipient.DisplayName, MaxRecipientNameLength),
                                subject: subject,
                                body: body,
                                sourceModule: sourceModule);
                            queued++;
                        }

                        trans.Commit();
                    }
                    catch
                    {
                        try { trans.Rollback(); } catch { }
                        throw;
                    }
                }

                return new VmsManualNotificationResult
                {
                    Succeeded = true,
                    QueuedCount = queued,
                    SkippedInactiveOrNoEmailCount = skippedCount,
                    UnconfiguredRoles = unconfiguredRoles,
                    Message = plan != null
                        ? BuildCombinedSuccessMessage($"Visit #{visit.LogId}", plan, individualRecipients.Count, skippedCount, unconfiguredRoles)
                        : BuildSuccessMessage($"Visit #{visit.LogId}", queued, skippedCount, unconfiguredRoles)
                };
            }
        }

        public VmsManualNotificationResult SendBranchDigestNotification(
            int branchId,
            string scenarioCode,
            VmsRecipientSelection selection,
            string adminNote,
            string adminActor)
        {
            string normalizedScenario = VmsNotifyScenario.Normalize(scenarioCode);
            if (branchId <= 0)
            {
                return new VmsManualNotificationResult
                {
                    Succeeded = false,
                    Message = "Select a specific branch before sending a Branch Digest."
                };
            }

            if (selection == null || !selection.HasAnySelected(allowHost: false))
            {
                return new VmsManualNotificationResult
                {
                    Succeeded = false,
                    Message = "Select at least one branch role (Factory Manager, HR Head, Security, or Receptionist) for a Branch Digest."
                };
            }

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                if (!_branchContactRepository.IsTableDeployed(con))
                {
                    return new VmsManualNotificationResult
                    {
                        Succeeded = false,
                        Message = "dbo.VMS_BranchContacts is not deployed in this database yet."
                    };
                }

                List<VmsNotifyCandidateRow> visits = new List<VmsNotifyCandidateRow>();
                string sql = BuildScenarioSelectSql(normalizedScenario, singleLogIdOnly: false);
                using (SqlCommand cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                            visits.Add(MapCandidateRow(reader));
                    }
                }

                if (visits.Count == 0)
                {
                    return new VmsManualNotificationResult
                    {
                        Succeeded = false,
                        Message = "No matching visits found for this branch and scenario."
                    };
                }

                PopulateScheduleAndTriggerSummaries(con, visits, normalizedScenario);

                int skippedCount;
                List<string> unconfiguredRoles;
                List<ResolvedRecipient> recipients = ResolveRecipients(
                    con,
                    branchId,
                    selection,
                    null,
                    out skippedCount,
                    out unconfiguredRoles);

                if (recipients.Count == 0)
                {
                    return new VmsManualNotificationResult
                    {
                        Succeeded = false,
                        SkippedInactiveOrNoEmailCount = skippedCount,
                        UnconfiguredRoles = unconfiguredRoles,
                        Message = BuildNoRecipientsMessage(skippedCount, unconfiguredRoles)
                    };
                }

                string branchDisplay = VmsHelper.GetBranchDisplayName(branchId);
                string sourceModule = VmsNotifyScenario.GetDigestSourceModule(normalizedScenario);
                string subject = Truncate(
                    $"[VMS Digest - Branch #{branchId}] {VmsNotifyScenario.GetTitle(normalizedScenario)} ({visits.Count} visit(s))",
                    MaxSubjectLength);

                CombinedMailPlan plan = null;
                if (selection.CombineIntoSingleEmail && IsCombinedMailAvailable(con))
                {
                    string planError;
                    plan = BuildCombinedPlan(recipients, selection, out planError);
                    if (plan == null)
                    {
                        return new VmsManualNotificationResult
                        {
                            Succeeded = false,
                            SkippedInactiveOrNoEmailCount = skippedCount,
                            UnconfiguredRoles = unconfiguredRoles,
                            Message = planError
                        };
                    }
                }

                int queued = 0;
                using (SqlTransaction trans = con.BeginTransaction())
                {
                    try
                    {
                        if (plan != null)
                        {
                            string combinedBody = BuildBranchDigestEmailHtml(
                                visits,
                                branchId,
                                branchDisplay,
                                normalizedScenario,
                                plan.To[0],
                                adminNote,
                                adminActor,
                                BuildAudienceHtml(plan, hostSentSeparately: false));

                            InsertCombinedQueueRow(con, trans, 0, plan, subject, combinedBody, sourceModule);
                            queued++;
                        }

                        foreach (ResolvedRecipient recipient in plan != null ? new List<ResolvedRecipient>() : recipients)
                        {
                            string body = BuildBranchDigestEmailHtml(
                                visits,
                                branchId,
                                branchDisplay,
                                normalizedScenario,
                                recipient,
                                adminNote,
                                adminActor);

                            // FormSubmissionId = 0 avoids colliding with per-visit LogID lookups in ViewEmailLogs.
                            InsertQueueRow(
                                con,
                                trans,
                                formSubmissionId: 0,
                                escalationLevel: 1,
                                recipientEmail: recipient.Email,
                                recipientName: Truncate(recipient.DisplayName, MaxRecipientNameLength),
                                subject: subject,
                                body: body,
                                sourceModule: sourceModule);
                            queued++;
                        }

                        trans.Commit();
                    }
                    catch
                    {
                        try { trans.Rollback(); } catch { }
                        throw;
                    }
                }

                return new VmsManualNotificationResult
                {
                    Succeeded = true,
                    QueuedCount = queued,
                    SkippedInactiveOrNoEmailCount = skippedCount,
                    UnconfiguredRoles = unconfiguredRoles,
                    Message = plan != null
                        ? BuildCombinedSuccessMessage($"Branch Digest ({visits.Count} visit(s))", plan, 0, skippedCount, unconfiguredRoles)
                        : BuildSuccessMessage($"Branch Digest ({visits.Count} visit(s))", queued, skippedCount, unconfiguredRoles)
                };
            }
        }

        private VmsNotifyCandidateRow LoadSingleCandidate(SqlConnection con, int logId, string normalizedScenario)
        {
            string sql = BuildScenarioSelectSql(normalizedScenario, singleLogIdOnly: true);
            var list = new List<VmsNotifyCandidateRow>();

            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@LogId", logId);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                        list.Add(MapCandidateRow(reader));
                }
            }

            if (list.Count == 0)
                return null;

            PopulateScheduleAndTriggerSummaries(con, list, normalizedScenario);
            return list[0];
        }

        private static string BuildScenarioSelectSql(string normalizedScenario, bool singleLogIdOnly)
        {
            string scopeFilter = singleLogIdOnly
                ? "AND v.LogID = @LogId"
                : "AND (@BranchId = 0 OR v.TargetBranchID = @BranchId)";

            string scenarioPredicate;
            string orderBy;

            switch (normalizedScenario)
            {
                case VmsNotifyScenario.PendingApproval:
                    scenarioPredicate = "AND v.ApprovalStatus = 'Pending'";
                    orderBy = "ORDER BY v.CreatedDate DESC, v.LogID DESC";
                    break;

                case VmsNotifyScenario.ApprovedNoCheckIn:
                    scenarioPredicate = @"
                        AND v.ApprovalStatus = 'Approved'
                        AND (
                            EXISTS (
                                SELECT 1
                                FROM dbo.VMS_VisitDayLog d
                                WHERE d.LogID = v.LogID
                                  AND d.VisitDate = CAST(GETDATE() AS date)
                                  AND d.IsDayApproved = 1
                                  AND ISNULL(d.VisitStatus, 'Scheduled') = 'Scheduled'
                                  AND d.ActualInTime IS NULL
                                  AND d.DayValidFrom < GETDATE()
                            )
                            OR (
                                NOT EXISTS (SELECT 1 FROM dbo.VMS_VisitDayLog dx WHERE dx.LogID = v.LogID)
                                AND ISNULL(v.VisitStatus, 'Scheduled') = 'Scheduled'
                                AND v.ActualInTime IS NULL
                                AND v.ValidFrom IS NOT NULL
                                AND v.ValidFrom < GETDATE()
                                AND CAST(v.ValidFrom AS date) <= CAST(GETDATE() AS date)
                                AND CAST(ISNULL(v.ValidUpto, v.ValidFrom) AS date) >= CAST(GETDATE() AS date)
                            )
                        )";
                    orderBy = "ORDER BY ISNULL(v.ValidFrom, v.CreatedDate) ASC, v.LogID DESC";
                    break;

                case VmsNotifyScenario.CheckedInNoCheckOut:
                    scenarioPredicate = @"
                        AND v.ApprovalStatus = 'Approved'
                        AND (
                            EXISTS (
                                SELECT 1
                                FROM dbo.VMS_VisitDayLog d
                                WHERE d.LogID = v.LogID
                                  AND d.VisitDate = CAST(GETDATE() AS date)
                                  AND d.IsDayApproved = 1
                                  AND d.VisitStatus = 'Checked-In'
                                  AND d.ActualOutTime IS NULL
                                  AND d.DayValidUpto < GETDATE()
                            )
                            OR (
                                NOT EXISTS (SELECT 1 FROM dbo.VMS_VisitDayLog dx WHERE dx.LogID = v.LogID)
                                AND v.VisitStatus = 'Checked-In'
                                AND v.ActualOutTime IS NULL
                                AND v.ValidUpto IS NOT NULL
                                AND v.ValidUpto < GETDATE()
                            )
                        )";
                    orderBy = "ORDER BY ISNULL(v.ValidUpto, v.ActualInTime) ASC, v.LogID DESC";
                    break;

                case VmsNotifyScenario.MultiDayMismatch:
                    scenarioPredicate = @"
                        AND v.ApprovalStatus = 'Approved'
                        AND (
                            ISNULL(v.ScheduleType, '') = 'MultiDay'
                            OR (SELECT COUNT(1) FROM dbo.VMS_VisitDayLog dc WHERE dc.LogID = v.LogID) > 1
                        )
                        AND EXISTS (
                            SELECT 1
                            FROM dbo.VMS_VisitDayLog dm
                            WHERE dm.LogID = v.LogID
                              AND dm.IsDayApproved = 1
                              AND dm.VisitDate < CAST(GETDATE() AS date)
                              AND (
                                    (dm.ActualInTime IS NOT NULL AND dm.ActualOutTime IS NULL)
                                    OR (dm.ActualInTime IS NULL AND dm.ActualOutTime IS NOT NULL)
                                  )
                        )";
                    orderBy = "ORDER BY v.LogID DESC";
                    break;

                case VmsNotifyScenario.VisitStatusUpdate:
                    scenarioPredicate = @"
                        AND v.ApprovalStatus = 'Approved'
                        AND v.VisitStatus IN ('Scheduled', 'Checked-In')";
                    orderBy = "ORDER BY v.LogID DESC";
                    break;

                default:
                    scenarioPredicate = "AND 1 = 0";
                    orderBy = "ORDER BY v.LogID DESC";
                    break;
            }

            return $@"
                SELECT v.LogID,
                       ISNULL(v.TargetBranchID, 0) AS TargetBranchID,
                       ISNULL(b.Branch_Description, 'Unknown Location') AS Branch_Description,
                       v.VisitorName,
                       v.VisitorCompany,
                       v.VisitorEmail,
                       v.VisitorMobile,
                       v.PurposeOfVisit,
                       v.PhotoPath,
                       ISNULL(v.ScheduleType, 'SingleDay') AS ScheduleType,
                       v.ApprovalStatus,
                       v.VisitStatus,
                       v.CreatedDate,
                       v.RequestedValidFrom,
                       v.RequestedValidUpto,
                       v.ValidFrom,
                       v.ValidUpto,
                       v.ActualInTime,
                       v.ActualOutTime,
                       v.HostEmployeeCode,
                       u.EmployeeName AS HostName,
                       u.Email AS HostEmail,
                       u.EmployeeStatus AS HostStatus
                FROM dbo.VMS_VisitLog v
                LEFT JOIN dbo.MST_UserMaster u ON v.HostEmployeeCode = u.EmployeeCode
                LEFT JOIN dbo.MST_Branch b ON v.TargetBranchID = b.Branch_ID
                WHERE ISNULL(v.ApprovalStatus, '') NOT IN ('Deleted', 'Rejected')
                  AND ISNULL(v.VisitStatus, '') NOT IN ('Cancelled', 'Rejected')
                  {scopeFilter}
                  {scenarioPredicate}
                {orderBy}";
        }

        private static VmsNotifyCandidateRow MapCandidateRow(SqlDataReader reader)
        {
            return new VmsNotifyCandidateRow
            {
                LogId = Convert.ToInt32(reader["LogID"]),
                TargetBranchId = Convert.ToInt32(reader["TargetBranchID"]),
                BranchDescription = reader["Branch_Description"]?.ToString() ?? "Unknown Location",
                VisitorName = reader["VisitorName"]?.ToString() ?? string.Empty,
                VisitorCompany = reader["VisitorCompany"] == DBNull.Value ? string.Empty : reader["VisitorCompany"].ToString(),
                VisitorEmail = reader["VisitorEmail"] == DBNull.Value ? string.Empty : reader["VisitorEmail"].ToString(),
                VisitorMobile = reader["VisitorMobile"] == DBNull.Value ? string.Empty : reader["VisitorMobile"].ToString(),
                PurposeOfVisit = reader["PurposeOfVisit"] == DBNull.Value ? string.Empty : reader["PurposeOfVisit"].ToString(),
                PhotoPath = reader["PhotoPath"] == DBNull.Value ? string.Empty : reader["PhotoPath"].ToString(),
                ScheduleType = reader["ScheduleType"] == DBNull.Value ? "SingleDay" : reader["ScheduleType"].ToString(),
                ApprovalStatus = reader["ApprovalStatus"] == DBNull.Value ? string.Empty : reader["ApprovalStatus"].ToString(),
                VisitStatus = reader["VisitStatus"] == DBNull.Value ? string.Empty : reader["VisitStatus"].ToString(),
                CreatedDate = reader["CreatedDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["CreatedDate"]),
                RequestedValidFrom = reader["RequestedValidFrom"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["RequestedValidFrom"]),
                RequestedValidUpto = reader["RequestedValidUpto"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["RequestedValidUpto"]),
                ValidFrom = reader["ValidFrom"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["ValidFrom"]),
                ValidUpto = reader["ValidUpto"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["ValidUpto"]),
                ActualInTime = reader["ActualInTime"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["ActualInTime"]),
                ActualOutTime = reader["ActualOutTime"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["ActualOutTime"]),
                HostEmployeeCode = reader["HostEmployeeCode"] == DBNull.Value ? string.Empty : reader["HostEmployeeCode"].ToString(),
                HostName = reader["HostName"] == DBNull.Value ? string.Empty : reader["HostName"].ToString(),
                HostEmail = reader["HostEmail"] == DBNull.Value ? string.Empty : reader["HostEmail"].ToString(),
                HostStatus = reader["HostStatus"] == DBNull.Value ? string.Empty : reader["HostStatus"].ToString()
            };
        }

        private static void PopulateScheduleAndTriggerSummaries(
            SqlConnection con,
            List<VmsNotifyCandidateRow> rows,
            string normalizedScenario)
        {
            if (rows == null || rows.Count == 0)
                return;

            var logIds = new List<int>(rows.Count);
            foreach (VmsNotifyCandidateRow r in rows)
                logIds.Add(r.LogId);

            Dictionary<int, List<VisitDayLogInfo>> dayMap = VmsVisitScheduleHelper.GetDayLogsForVisits(con, logIds);
            DateTime today = DateTime.Now.Date;

            foreach (VmsNotifyCandidateRow row in rows)
            {
                row.ScheduleSummary = VmsVisitScheduleHelper.FormatVisitScheduleSummary(
                    row.ScheduleType,
                    row.RequestedValidFrom,
                    row.RequestedValidUpto,
                    row.ValidFrom,
                    row.ValidUpto,
                    row.ApprovalStatus);

                List<VisitDayLogInfo> days;
                dayMap.TryGetValue(row.LogId, out days);
                row.TriggerSummary = BuildTriggerSummary(row, days, normalizedScenario, today);
            }
        }

        private static string BuildTriggerSummary(
            VmsNotifyCandidateRow row,
            List<VisitDayLogInfo> days,
            string normalizedScenario,
            DateTime today)
        {
            switch (normalizedScenario)
            {
                case VmsNotifyScenario.PendingApproval:
                    return row.CreatedDate.HasValue
                        ? "Requested " + row.CreatedDate.Value.ToString("dd MMM yyyy hh:mm tt", CultureInfo.InvariantCulture)
                        : "Pending Host Approval";

                case VmsNotifyScenario.ApprovedNoCheckIn:
                    if (days != null)
                    {
                        foreach (VisitDayLogInfo d in days)
                        {
                            if (d.VisitDate.Date == today && d.IsDayApproved && !d.ActualInTime.HasValue)
                            {
                                return string.Format(
                                    CultureInfo.InvariantCulture,
                                    "Scheduled {0:dd MMM} ({1} - {2}), no Check-In",
                                    d.VisitDate,
                                    VmsVisitScheduleHelper.FormatClockTime(d.DayValidFrom.TimeOfDay),
                                    VmsVisitScheduleHelper.FormatClockTime(d.DayValidUpto.TimeOfDay));
                            }
                        }
                    }
                    return row.ValidFrom.HasValue
                        ? "Scheduled from " + row.ValidFrom.Value.ToString("dd MMM hh:mm tt", CultureInfo.InvariantCulture) + ", no Check-In"
                        : "Approved, no Check-In recorded";

                case VmsNotifyScenario.CheckedInNoCheckOut:
                    if (days != null)
                    {
                        foreach (VisitDayLogInfo d in days)
                        {
                            if (d.VisitDate.Date == today && string.Equals(d.VisitStatus, "Checked-In", StringComparison.OrdinalIgnoreCase))
                            {
                                string inStr = d.ActualInTime.HasValue
                                    ? d.ActualInTime.Value.ToString("hh:mm tt", CultureInfo.InvariantCulture)
                                    : "Checked-In";
                                return string.Format(
                                    CultureInfo.InvariantCulture,
                                    "{0:dd MMM}: IN {1}, valid upto {2} (no OUT)",
                                    d.VisitDate,
                                    inStr,
                                    VmsVisitScheduleHelper.FormatClockTime(d.DayValidUpto.TimeOfDay));
                            }
                        }
                    }
                    return string.Format(
                        CultureInfo.InvariantCulture,
                        "IN {0}, valid upto {1} (no OUT)",
                        row.ActualInTime.HasValue ? row.ActualInTime.Value.ToString("dd MMM hh:mm tt", CultureInfo.InvariantCulture) : "recorded",
                        row.ValidUpto.HasValue ? row.ValidUpto.Value.ToString("dd MMM hh:mm tt", CultureInfo.InvariantCulture) : "elapsed");

                case VmsNotifyScenario.MultiDayMismatch:
                    if (days != null && days.Count > 0)
                    {
                        var parts = new List<string>();
                        foreach (VisitDayLogInfo d in days)
                        {
                            if (!d.IsDayApproved || d.VisitDate.Date >= today)
                                continue;

                            if (d.ActualInTime.HasValue && !d.ActualOutTime.HasValue)
                            {
                                parts.Add(string.Format(
                                    CultureInfo.InvariantCulture,
                                    "{0:dd MMM} (IN {1:hh:mm tt}, no OUT)",
                                    d.VisitDate,
                                    d.ActualInTime.Value));
                            }
                            else if (!d.ActualInTime.HasValue && d.ActualOutTime.HasValue)
                            {
                                parts.Add(string.Format(
                                    CultureInfo.InvariantCulture,
                                    "{0:dd MMM} (no IN, OUT {1:hh:mm tt})",
                                    d.VisitDate,
                                    d.ActualOutTime.Value));
                            }
                        }
                        if (parts.Count > 0)
                            return string.Join("; ", parts);
                    }
                    return "Past approved day(s) missing Check-In or Check-Out";

                case VmsNotifyScenario.VisitStatusUpdate:
                    if (days != null)
                    {
                        foreach (VisitDayLogInfo d in days)
                        {
                            if (d.VisitDate.Date != today)
                                continue;
                            return string.Format(
                                CultureInfo.InvariantCulture,
                                "Today {0:dd MMM} ({1} - {2}): IN {3}, OUT {4}",
                                d.VisitDate,
                                VmsVisitScheduleHelper.FormatClockTime(d.DayValidFrom.TimeOfDay),
                                VmsVisitScheduleHelper.FormatClockTime(d.DayValidUpto.TimeOfDay),
                                d.ActualInTime.HasValue ? d.ActualInTime.Value.ToString("hh:mm tt", CultureInfo.InvariantCulture) : "not recorded",
                                d.ActualOutTime.HasValue ? d.ActualOutTime.Value.ToString("hh:mm tt", CultureInfo.InvariantCulture) : "not recorded");
                        }
                    }
                    if (string.Equals(row.VisitStatus, "Checked-In", StringComparison.OrdinalIgnoreCase))
                    {
                        return string.Format(
                            CultureInfo.InvariantCulture,
                            "Checked-In {0}, valid upto {1}",
                            row.ActualInTime.HasValue ? row.ActualInTime.Value.ToString("dd MMM hh:mm tt", CultureInfo.InvariantCulture) : "(time not recorded)",
                            row.ValidUpto.HasValue ? row.ValidUpto.Value.ToString("dd MMM hh:mm tt", CultureInfo.InvariantCulture) : "N/A");
                    }
                    return string.Format(
                        CultureInfo.InvariantCulture,
                        "Scheduled {0} - {1}, not yet Checked-In",
                        row.ValidFrom.HasValue ? row.ValidFrom.Value.ToString("dd MMM hh:mm tt", CultureInfo.InvariantCulture) : "N/A",
                        row.ValidUpto.HasValue ? row.ValidUpto.Value.ToString("dd MMM hh:mm tt", CultureInfo.InvariantCulture) : "N/A");

                default:
                    return string.Empty;
            }
        }

        private List<ResolvedRecipient> ResolveRecipients(
            SqlConnection con,
            int branchId,
            VmsRecipientSelection selection,
            VmsNotifyCandidateRow includeHostFromVisit,
            out int skippedCount,
            out List<string> unconfiguredRoles)
        {
            skippedCount = 0;
            unconfiguredRoles = new List<string>();
            var resolved = new List<ResolvedRecipient>();
            var seenEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (includeHostFromVisit != null && selection.IncludeHost)
            {
                bool hostActive = string.Equals(includeHostFromVisit.HostStatus, "Active", StringComparison.OrdinalIgnoreCase);
                string hostEmail = (includeHostFromVisit.HostEmail ?? string.Empty).Trim();

                if (hostActive && VmsBranchContactRepository.IsValidEmailAddress(hostEmail))
                {
                    if (seenEmails.Add(hostEmail))
                    {
                        resolved.Add(new ResolvedRecipient
                        {
                            Email = hostEmail,
                            DisplayName = string.IsNullOrWhiteSpace(includeHostFromVisit.HostName)
                                ? "Host"
                                : includeHostFromVisit.HostName.Trim(),
                            RoleLabel = "Host",
                            RoleCode = VmsMailRecipientRoles.Host,
                            IsHost = true
                        });
                    }
                }
                else
                {
                    skippedCount++;
                }
            }

            List<string> selectedRoles = selection.GetSelectedBranchRoles();
            if (selectedRoles.Count == 0 || branchId <= 0)
                return resolved;

            const string contactSql = @"
                SELECT c.RoleCode,
                       c.EmployeeCode,
                       u.EmployeeName,
                       u.EmployeeStatus,
                       CASE WHEN c.RoleCode = 'SECURITY' THEN c.Email ELSE u.Email END AS ResolvedEmail
                FROM dbo.VMS_BranchContacts c
                LEFT JOIN dbo.MST_UserMaster u ON c.EmployeeCode = u.EmployeeCode
                WHERE c.Branch_ID = @BranchId
                  AND c.IsActive = 1
                ORDER BY c.ContactID";

            var roleRowCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (string r in selectedRoles)
                roleRowCounts[r] = 0;

            using (SqlCommand cmd = new SqlCommand(contactSql, con))
            {
                cmd.Parameters.AddWithValue("@BranchId", branchId);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string roleCode = reader["RoleCode"]?.ToString() ?? string.Empty;
                        if (!roleRowCounts.ContainsKey(roleCode))
                            continue;

                        roleRowCounts[roleCode] = roleRowCounts[roleCode] + 1;

                        string email = reader["ResolvedEmail"] == DBNull.Value
                            ? string.Empty
                            : reader["ResolvedEmail"].ToString().Trim();
                        string empStatus = reader["EmployeeStatus"] == DBNull.Value
                            ? string.Empty
                            : reader["EmployeeStatus"].ToString().Trim();
                        string empName = reader["EmployeeName"] == DBNull.Value
                            ? string.Empty
                            : reader["EmployeeName"].ToString().Trim();

                        bool deliverable = VmsBranchContactRole.IsEmailRole(roleCode)
                            ? VmsBranchContactRepository.IsValidEmailAddress(email)
                            : (string.Equals(empStatus, "Active", StringComparison.OrdinalIgnoreCase)
                                && VmsBranchContactRepository.IsValidEmailAddress(email));

                        if (!deliverable)
                        {
                            skippedCount++;
                            continue;
                        }

                        if (seenEmails.Add(email))
                        {
                            string roleLabel = VmsBranchContactRole.GetDisplayName(roleCode);
                            resolved.Add(new ResolvedRecipient
                            {
                                Email = email,
                                DisplayName = string.IsNullOrWhiteSpace(empName) ? roleLabel : empName,
                                RoleLabel = roleLabel,
                                RoleCode = roleCode,
                                IsHost = false
                            });
                        }
                    }
                }
            }

            foreach (string roleCode in selectedRoles)
            {
                if (roleRowCounts[roleCode] == 0)
                    unconfiguredRoles.Add(VmsBranchContactRole.GetDisplayName(roleCode));
            }

            return resolved;
        }

        private static string BuildSingleVisitEmailHtml(
            VmsNotifyCandidateRow visit,
            VmsVisitorEmailCardData card,
            string branchDisplay,
            string normalizedScenario,
            ResolvedRecipient recipient,
            bool includeHostApproveLink,
            string adminNote,
            string adminActor,
            string audienceHtml = null)
        {
            string encRecipient = HttpUtility.HtmlEncode(recipient.DisplayName);
            string encRole = HttpUtility.HtmlEncode(recipient.RoleLabel);
            string encScenario = HttpUtility.HtmlEncode(VmsNotifyScenario.GetTitle(normalizedScenario));
            string encBranch = HttpUtility.HtmlEncode(branchDisplay);
            string encBranchDesc = HttpUtility.HtmlEncode(visit.BranchDescription);
            string encVisitor = HttpUtility.HtmlEncode(visit.VisitorName);
            string encCompany = HttpUtility.HtmlEncode(string.IsNullOrWhiteSpace(visit.VisitorCompany) ? "N/A" : visit.VisitorCompany);
            string encHost = HttpUtility.HtmlEncode(string.IsNullOrWhiteSpace(visit.HostName) ? visit.HostEmployeeCode : $"{visit.HostName} ({visit.HostEmployeeCode})");
            string encPurpose = HttpUtility.HtmlEncode(string.IsNullOrWhiteSpace(visit.PurposeOfVisit) ? "N/A" : visit.PurposeOfVisit);
            string encSchedule = HttpUtility.HtmlEncode(visit.ScheduleSummary);
            string encTrigger = HttpUtility.HtmlEncode(visit.TriggerSummary);
            string encActor = HttpUtility.HtmlEncode(string.IsNullOrWhiteSpace(adminActor) ? "VMS Admin" : adminActor.Trim());

            var sb = new StringBuilder();
            sb.Append("<div style='font-family:Arial,sans-serif;padding:20px;border:2px solid #34495E;border-radius:6px;'>");
            sb.Append("<h3 style='color:#34495E;margin-top:0;'>").Append(encScenario).Append("</h3>");
            AppendGreeting(sb, encRecipient, encRole, audienceHtml);
            sb.Append("<p>Please review the following visitor record at <b>").Append(encBranch).Append("</b> (").Append(encBranchDesc).Append("):</p>");

            sb.Append("<table style='width:100%;border-collapse:collapse;font-size:13px;margin:12px 0;'>");
            AppendDetailRow(sb, "Visit Log ID", "#" + visit.LogId.ToString(CultureInfo.InvariantCulture));
            if (card == null)
            {
                AppendDetailRow(sb, "Visitor", encVisitor + " (" + encCompany + ")");
                AppendDetailRow(sb, "Host", encHost);
                AppendDetailRow(sb, "Purpose", encPurpose);
                AppendDetailRow(sb, "Schedule", encSchedule);
            }
            AppendDetailRow(
                sb,
                normalizedScenario == VmsNotifyScenario.VisitStatusUpdate ? "Current Status" : "Exception Detail",
                "<b>" + encTrigger + "</b>");
            sb.Append("</table>");

            if (card != null)
            {
                sb.Append(VmsVisitorEmailCard.BuildVisitorSectionHtml(card));
                sb.Append(VmsVisitorEmailCard.BuildGatePassSectionHtml(card, branchDisplay));
            }

            if (!string.IsNullOrWhiteSpace(adminNote))
            {
                sb.Append("<div style='background:#fcf8e3;border-left:4px solid #f0ad4e;padding:10px;margin:12px 0;'>");
                sb.Append("<strong>Admin Note:</strong> ").Append(HttpUtility.HtmlEncode(adminNote.Trim()));
                sb.Append("</div>");
            }

            if (includeHostApproveLink)
            {
                string quickLink = HttpUtility.HtmlAttributeEncode(
                    VmsHelper.BuildHostQuickLoginUrl(visit.LogId, visit.HostEmployeeCode));
                sb.Append("<p style='margin-top:16px;'>");
                sb.Append("<a href='").Append(quickLink).Append("' style='background:#1ABB9C;color:#ffffff;padding:10px 22px;text-decoration:none;border-radius:4px;font-weight:bold;display:inline-block;'>Review &amp; Approve Visit</a>");
                sb.Append("</p>");
            }

            sb.Append("<p style='color:#73879C;font-size:11px;margin-top:16px;'>Sent manually by ").Append(encActor).Append(" via Anmol VMS Central Administration.</p>");
            sb.Append("</div>");
            return sb.ToString();
        }

        private static string BuildBranchDigestEmailHtml(
            List<VmsNotifyCandidateRow> visits,
            int branchId,
            string branchDisplay,
            string normalizedScenario,
            ResolvedRecipient recipient,
            string adminNote,
            string adminActor,
            string audienceHtml = null)
        {
            string encRecipient = HttpUtility.HtmlEncode(recipient.DisplayName);
            string encRole = HttpUtility.HtmlEncode(recipient.RoleLabel);
            string encScenario = HttpUtility.HtmlEncode(VmsNotifyScenario.GetTitle(normalizedScenario));
            string encBranch = HttpUtility.HtmlEncode(branchDisplay);
            string encActor = HttpUtility.HtmlEncode(string.IsNullOrWhiteSpace(adminActor) ? "VMS Admin" : adminActor.Trim());

            var sb = new StringBuilder();
            sb.Append("<div style='font-family:Arial,sans-serif;padding:20px;border:2px solid #34495E;border-radius:6px;'>");
            sb.Append("<h3 style='color:#34495E;margin-top:0;'>Branch Digest: ").Append(encScenario).Append("</h3>");
            AppendGreeting(sb, encRecipient, encRole, audienceHtml);
            sb.Append("<p><b>").Append(visits.Count.ToString(CultureInfo.InvariantCulture))
              .Append("</b> visit record(s) at <b>").Append(encBranch)
              .Append("</b> (Branch #").Append(branchId.ToString(CultureInfo.InvariantCulture))
              .Append(") currently require attention:</p>");

            if (!string.IsNullOrWhiteSpace(adminNote))
            {
                sb.Append("<div style='background:#fcf8e3;border-left:4px solid #f0ad4e;padding:10px;margin:12px 0;'>");
                sb.Append("<strong>Admin Note:</strong> ").Append(HttpUtility.HtmlEncode(adminNote.Trim()));
                sb.Append("</div>");
            }

            sb.Append("<table style='width:100%;border-collapse:collapse;font-size:12px;margin:12px 0;'>");
            sb.Append("<thead><tr style='background:#f4f6f9;'>");
            sb.Append("<th style='border:1px solid #ddd;padding:6px;text-align:left;'>Log #</th>");
            sb.Append("<th style='border:1px solid #ddd;padding:6px;text-align:left;'>Photo</th>");
            sb.Append("<th style='border:1px solid #ddd;padding:6px;text-align:left;'>Visitor</th>");
            sb.Append("<th style='border:1px solid #ddd;padding:6px;text-align:left;'>Purpose</th>");
            sb.Append("<th style='border:1px solid #ddd;padding:6px;text-align:left;'>Requested On</th>");
            sb.Append("<th style='border:1px solid #ddd;padding:6px;text-align:left;'>Host</th>");
            sb.Append("<th style='border:1px solid #ddd;padding:6px;text-align:left;'>Schedule</th>");
            sb.Append("<th style='border:1px solid #ddd;padding:6px;text-align:left;'>Exception Detail</th>");
            sb.Append("</tr></thead><tbody>");

            foreach (VmsNotifyCandidateRow v in visits)
            {
                var visitorCell = new StringBuilder();
                visitorCell.Append("<b>").Append(HttpUtility.HtmlEncode(v.VisitorName)).Append("</b>");
                if (!string.IsNullOrWhiteSpace(v.VisitorCompany))
                    visitorCell.Append("<br/>").Append(HttpUtility.HtmlEncode(v.VisitorCompany));
                if (!string.IsNullOrWhiteSpace(v.VisitorMobile))
                    visitorCell.Append("<br/><span style='color:#73879C;'>Mob:</span> ").Append(HttpUtility.HtmlEncode(v.VisitorMobile.Trim()));
                if (!string.IsNullOrWhiteSpace(v.VisitorEmail))
                    visitorCell.Append("<br/><span style='color:#73879C;'>Email:</span> ").Append(HttpUtility.HtmlEncode(v.VisitorEmail.Trim()));
                string hostCell = HttpUtility.HtmlEncode(string.IsNullOrWhiteSpace(v.HostName) ? v.HostEmployeeCode : $"{v.HostName} ({v.HostEmployeeCode})");

                sb.Append("<tr>");
                sb.Append("<td style='border:1px solid #eee;padding:6px;'>#").Append(v.LogId.ToString(CultureInfo.InvariantCulture)).Append("</td>");
                sb.Append("<td style='border:1px solid #eee;padding:6px;width:56px;'>").Append(VmsVisitorEmailCard.BuildPhotoThumbnailHtml(v.PhotoPath, 48)).Append("</td>");
                sb.Append("<td style='border:1px solid #eee;padding:6px;'>").Append(visitorCell.ToString()).Append("</td>");
                sb.Append("<td style='border:1px solid #eee;padding:6px;'>").Append(HttpUtility.HtmlEncode(string.IsNullOrWhiteSpace(v.PurposeOfVisit) ? "N/A" : v.PurposeOfVisit)).Append("</td>");
                sb.Append("<td style='border:1px solid #eee;padding:6px;'>").Append(HttpUtility.HtmlEncode(VmsVisitorEmailCard.FormatDateTime(v.CreatedDate))).Append("</td>");
                sb.Append("<td style='border:1px solid #eee;padding:6px;'>").Append(hostCell).Append("</td>");
                sb.Append("<td style='border:1px solid #eee;padding:6px;'>").Append(HttpUtility.HtmlEncode(v.ScheduleSummary)).Append("</td>");
                sb.Append("<td style='border:1px solid #eee;padding:6px;'>").Append(HttpUtility.HtmlEncode(v.TriggerSummary)).Append("</td>");
                sb.Append("</tr>");
            }

            sb.Append("</tbody></table>");
            sb.Append("<p style='color:#73879C;font-size:11px;margin-top:16px;'>Sent manually by ").Append(encActor).Append(" via Anmol VMS Central Administration.</p>");
            sb.Append("</div>");
            return sb.ToString();
        }

        private static void AppendGreeting(StringBuilder sb, string encRecipient, string encRole, string audienceHtml)
        {
            if (audienceHtml == null)
            {
                sb.Append("<p>Hello <b>").Append(encRecipient).Append("</b> (").Append(encRole).Append("),</p>");
                return;
            }

            sb.Append("<p>Hello <b>Team</b>,</p>");
            sb.Append(audienceHtml);
        }

        private static void AppendDetailRow(StringBuilder sb, string label, string encodedHtmlValue)
        {
            sb.Append("<tr>");
            sb.Append("<td style='padding:6px;border-bottom:1px solid #eee;width:160px;color:#73879C;'>")
              .Append(HttpUtility.HtmlEncode(label))
              .Append("</td>");
            sb.Append("<td style='padding:6px;border-bottom:1px solid #eee;'>")
              .Append(encodedHtmlValue)
              .Append("</td>");
            sb.Append("</tr>");
        }

        private static void InsertQueueRow(
            SqlConnection con,
            SqlTransaction trans,
            int formSubmissionId,
            int escalationLevel,
            string recipientEmail,
            string recipientName,
            string subject,
            string body,
            string sourceModule)
        {
            const string sql = @"
                INSERT INTO dbo.NotificationQueue
                    (FormSubmissionId, EscalationLevel, RecipientEmail, RecipientName, Subject, Body, NotificationType, Status, SourceModule)
                VALUES
                    (@FormSubmissionId, @EscalationLevel, @RecipientEmail, @RecipientName, @Subject, @Body, 'Email', 'Pending', @SourceModule)";

            using (SqlCommand cmd = new SqlCommand(sql, con, trans))
            {
                cmd.Parameters.AddWithValue("@FormSubmissionId", formSubmissionId);
                cmd.Parameters.AddWithValue("@EscalationLevel", escalationLevel);
                cmd.Parameters.AddWithValue("@RecipientEmail", recipientEmail);
                cmd.Parameters.AddWithValue("@RecipientName", string.IsNullOrWhiteSpace(recipientName) ? "VMS Contact" : recipientName);
                cmd.Parameters.AddWithValue("@Subject", subject);
                cmd.Parameters.AddWithValue("@Body", body);
                cmd.Parameters.AddWithValue("@SourceModule", sourceModule);
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Combined To/CC/BCC mail needs the CcEmails/BccEmails queue columns AND an explicit opt-in
        /// (appSettings VmsNotifyCombinedMailEnabled = true) confirming the external sender reads them;
        /// otherwise copy recipients would be silently dropped.
        /// </summary>
        public bool IsCombinedMailAvailable(SqlConnection openConnection = null)
        {
            bool enabled;
            if (!bool.TryParse(ConfigurationManager.AppSettings[CombinedMailSettingKey], out enabled) || !enabled)
                return false;

            const string sql = @"
                SELECT CASE WHEN COL_LENGTH(N'dbo.NotificationQueue', N'CcEmails') IS NOT NULL
                             AND COL_LENGTH(N'dbo.NotificationQueue', N'BccEmails') IS NOT NULL
                            THEN 1 ELSE 0 END";

            if (openConnection != null)
            {
                using (SqlCommand cmd = new SqlCommand(sql, openConnection))
                    return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }

            using (SqlConnection con = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                con.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }

        private static CombinedMailPlan BuildCombinedPlan(
            List<ResolvedRecipient> recipients,
            VmsRecipientSelection selection,
            out string error)
        {
            error = null;
            var plan = new CombinedMailPlan();
            foreach (ResolvedRecipient r in recipients)
            {
                string field = selection.GetFieldForRole(r.RoleCode);
                if (field == VmsMailField.To)
                    plan.To.Add(r);
                else if (field == VmsMailField.Bcc)
                    plan.Bcc.Add(r);
                else
                    plan.Cc.Add(r);
            }

            if (plan.To.Count == 0)
            {
                if (plan.Cc.Count == 0)
                {
                    error = "Assign at least one ticked recipient to To or CC. A single email cannot be sent with BCC recipients only.";
                    return null;
                }

                plan.To.Add(plan.Cc[0]);
                plan.Cc.RemoveAt(0);
                plan.PromotedCcToTo = true;
            }

            // The queue row has one To address (RecipientEmail); further To recipients travel as visible copies.
            while (plan.To.Count > 1)
            {
                ResolvedRecipient extra = plan.To[plan.To.Count - 1];
                plan.To.RemoveAt(plan.To.Count - 1);
                plan.Cc.Insert(0, extra);
                plan.ExtraToMovedToCc++;
            }

            if (JoinEmails(plan.Cc).Length > MaxCopyListLength || JoinEmails(plan.Bcc).Length > MaxCopyListLength)
            {
                error = "Too many copy recipients for a single email. Untick some roles or switch off \"Send as one email\".";
                return null;
            }

            return plan;
        }

        private static string JoinEmails(List<ResolvedRecipient> recipients)
        {
            var emails = new List<string>(recipients.Count);
            foreach (ResolvedRecipient r in recipients)
                emails.Add(r.Email);
            return string.Join("; ", emails);
        }

        private static string BuildAudienceHtml(CombinedMailPlan plan, bool hostSentSeparately)
        {
            var sb = new StringBuilder();
            sb.Append("<p style='font-size:12px;color:#73879C;margin:4px 0 12px;'>");
            sb.Append("<b>To:</b> ").Append(FormatAudienceNames(plan.To));
            if (plan.Cc.Count > 0)
                sb.Append("<br/><b>CC:</b> ").Append(FormatAudienceNames(plan.Cc));
            if (hostSentSeparately)
                sb.Append("<br/><i>The Host was sent a separate email with the approval link.</i>");
            sb.Append("</p>");
            return sb.ToString();
        }

        private static string FormatAudienceNames(List<ResolvedRecipient> recipients)
        {
            var parts = new List<string>(recipients.Count);
            foreach (ResolvedRecipient r in recipients)
                parts.Add(HttpUtility.HtmlEncode(r.DisplayName) + " (" + HttpUtility.HtmlEncode(r.RoleLabel) + ")");
            return string.Join("; ", parts);
        }

        private static void InsertCombinedQueueRow(
            SqlConnection con,
            SqlTransaction trans,
            int formSubmissionId,
            CombinedMailPlan plan,
            string subject,
            string body,
            string sourceModule)
        {
            const string sql = @"
                INSERT INTO dbo.NotificationQueue
                    (FormSubmissionId, EscalationLevel, RecipientEmail, RecipientName, Subject, Body, NotificationType, Status, SourceModule, CcEmails, BccEmails)
                VALUES
                    (@FormSubmissionId, 1, @RecipientEmail, @RecipientName, @Subject, @Body, 'Email', 'Pending', @SourceModule, @CcEmails, @BccEmails)";

            string cc = JoinEmails(plan.Cc);
            string bcc = JoinEmails(plan.Bcc);
            ResolvedRecipient to = plan.To[0];

            using (SqlCommand cmd = new SqlCommand(sql, con, trans))
            {
                cmd.Parameters.AddWithValue("@FormSubmissionId", formSubmissionId);
                cmd.Parameters.AddWithValue("@RecipientEmail", to.Email);
                cmd.Parameters.AddWithValue("@RecipientName", Truncate(string.IsNullOrWhiteSpace(to.DisplayName) ? "VMS Contact" : to.DisplayName, MaxRecipientNameLength));
                cmd.Parameters.AddWithValue("@Subject", subject);
                cmd.Parameters.AddWithValue("@Body", body);
                cmd.Parameters.AddWithValue("@SourceModule", sourceModule);
                cmd.Parameters.AddWithValue("@CcEmails", cc.Length == 0 ? (object)DBNull.Value : cc);
                cmd.Parameters.AddWithValue("@BccEmails", bcc.Length == 0 ? (object)DBNull.Value : bcc);
                cmd.ExecuteNonQuery();
            }
        }

        private static string BuildCombinedSuccessMessage(
            string scopeLabel,
            CombinedMailPlan plan,
            int separateHostEmails,
            int skippedCount,
            List<string> unconfiguredRoles)
        {
            var parts = new List<string>
            {
                $"{scopeLabel}: queued 1 combined email (To: {plan.To.Count}, CC: {plan.Cc.Count}, BCC: {plan.Bcc.Count})."
            };
            if (separateHostEmails > 0)
                parts.Add("The Host received a separate email with the approval link.");
            if (plan.PromotedCcToTo)
                parts.Add("No To recipient was assigned, so the first CC recipient was used as To.");
            if (plan.ExtraToMovedToCc > 0)
                parts.Add($"{plan.ExtraToMovedToCc} additional To recipient(s) were sent as CC (the queue holds one To address).");
            if (skippedCount > 0)
                parts.Add($"{skippedCount} tagged contact(s) skipped (inactive or missing email).");
            if (unconfiguredRoles != null && unconfiguredRoles.Count > 0)
                parts.Add("Unconfigured role(s): " + string.Join(", ", unconfiguredRoles) + ".");
            return string.Join(" ", parts);
        }

        private static string BuildNoRecipientsMessage(int skippedCount, List<string> unconfiguredRoles)
        {
            var parts = new List<string> { "No deliverable email recipients were found for your selection." };
            if (unconfiguredRoles != null && unconfiguredRoles.Count > 0)
                parts.Add("Not configured for this branch: " + string.Join(", ", unconfiguredRoles) + ".");
            if (skippedCount > 0)
                parts.Add($"{skippedCount} contact(s) skipped due to inactive employee status or missing/invalid email.");
            return string.Join(" ", parts);
        }

        private static string BuildSuccessMessage(
            string scopeLabel,
            int queuedCount,
            int skippedCount,
            List<string> unconfiguredRoles)
        {
            var parts = new List<string>
            {
                $"{scopeLabel}: queued {queuedCount} email(s) to NotificationQueue."
            };
            if (skippedCount > 0)
                parts.Add($"{skippedCount} tagged contact(s) skipped (inactive or missing email).");
            if (unconfiguredRoles != null && unconfiguredRoles.Count > 0)
                parts.Add("Unconfigured role(s): " + string.Join(", ", unconfiguredRoles) + ".");
            return string.Join(" ", parts);
        }

        private static string Truncate(string value, int maxLen)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;
            return value.Length <= maxLen ? value : value.Substring(0, maxLen);
        }
    }
}
