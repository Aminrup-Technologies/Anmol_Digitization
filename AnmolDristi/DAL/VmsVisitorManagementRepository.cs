using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace AnmolDristi.DAL
{
    public enum ApprovalFailureReason
    {
        None = 0,
        NotFoundOrNotOwned = 1,
        NotPending = 2,
        Unexpected = 3
    }

    /// <summary>
    /// WHO may approve — separate from the VisitLog+DayLog lifecycle WHAT.
    /// HostOwnership: Pending + HostEmployeeCode.
    /// PendingOnly: Pending (Admin/Receptionist page authority; no host match).
    /// </summary>
    public enum ApprovalAuthorizationMode
    {
        HostOwnership = 0,
        PendingOnly = 1
    }

    public class SelectedVisitDay
    {
        public DateTime VisitDate { get; set; }
        public bool IsApproved { get; set; }
    }

    public class VisitorApprovalRequest
    {
        public int LogId { get; set; }
        public string HostEmployeeCode { get; set; }
        public IList<SelectedVisitDay> SelectedDays { get; set; }
        public TimeSpan? ApprovedFromTime { get; set; }
        public TimeSpan? ApprovedToTime { get; set; }

        /// <summary>Optional remark appended to ApprovalRemarks (Admin/Receptionist).</summary>
        public string ApprovalRemarksSuffix { get; set; }

        /// <summary>When set, used instead of GETDATE() for ApprovedOn (Admin schedDate).</summary>
        public DateTime? ApprovedOnOverride { get; set; }

        /// <summary>Queue VMS_ADMIN_ACTION to the visit host after successful approval.</summary>
        public bool QueueHostOnBehalfNotification { get; set; }

        public string OnBehalfHostEmail { get; set; }
        public string OnBehalfHostName { get; set; }

        /// <summary>
        /// After-hours audit actor. Host uses employee code; Admin/Receptionist pass "Admin:…" / "Receptionist:…".
        /// </summary>
        public string ApprovedBy { get; set; }
    }

    public class VisitorApprovalResult
    {
        public bool Succeeded { get; set; }
        public ApprovalFailureReason FailureReason { get; set; }
        public int LogId { get; set; }
        public Guid? QrToken { get; set; }
        public DateTime? ValidUpto { get; set; }
    }

    /// <summary>
    /// Controlled failure reasons for Receptionist desk Check-In/Out (AR-VMS-03B).
    /// </summary>
    public enum ReceptionistAttendanceFailureReason
    {
        None = 0,
        /// <summary>Expected VisitStatus/DayLog status did not match (stale or concurrent mutation).</summary>
        StateChanged = 1,
        /// <summary>Today's VisitDayLog exists but IsDayApproved = 0 — normal CI/CO must fail.</summary>
        TodayNotApproved = 2,
        Unexpected = 3
    }

    public class ReceptionistAttendanceResult
    {
        public bool Succeeded { get; set; }
        public ReceptionistAttendanceFailureReason FailureReason { get; set; }
        public int LogId { get; set; }
    }

    public enum AttendanceCorrectionFailure
    {
        None = 0,
        NotAuthorized = 1,
        Impersonated = 2,
        NotEligible = 3,
        PathMismatch = 4,
        StaleValue = 5,
        Chronology = 6,
        OutOfBounds = 7,
        OpenCycle = 8,
        Inconsistent = 9,
        ParentMismatch = 10,
        Replay = 11,
        AuditUnavailable = 12,
        Unchanged = 13,
        ReasonRequired = 14,
        Unexpected = 15
    }

    public sealed class AttendanceCorrectionCandidate
    {
        public int LogId { get; set; }
        public int DayLogId { get; set; }
        public int HistoryId { get; set; }
        public string Path { get; set; }
        public string FieldName { get; set; }
        public DateTime ExpectedOldValue { get; set; }
        public DateTime CorrectionDate { get; set; }
    }

    public sealed class AttendanceCorrectionRequest
    {
        public int LogId { get; set; }
        public int? DayLogId { get; set; }
        public int? HistoryId { get; set; }
        public string ExpectedPath { get; set; }
        public string FieldName { get; set; }
        public DateTime ExpectedOldValue { get; set; }
        public DateTime NewValue { get; set; }
        public Guid CorrectionRequestId { get; set; }
        public int ActorUserId { get; set; }
        public string ActorEmployeeCode { get; set; }
        public string ActorDisplayName { get; set; }
        public bool IsImpersonated { get; set; }
        public string Reason { get; set; }
        public string ClientIp { get; set; }
        public string AppSessionId { get; set; }
    }

    public sealed class AttendanceCorrectionResult
    {
        public bool Succeeded { get; set; }
        public AttendanceCorrectionFailure Failure { get; set; }
        public bool HistoryUpdated { get; set; }
        public bool DayLogUpdated { get; set; }
        public bool ParentUpdated { get; set; }
    }

    [Serializable]
    public sealed class AttendanceCorrectionTicket
    {
        public int LogId { get; set; }
        public int DayLogId { get; set; }
        public int HistoryId { get; set; }
        public string Path { get; set; }
        public string FieldName { get; set; }
        public long ExpectedTicks { get; set; }
        public Guid RequestId { get; set; }
        public string Summary { get; set; }
    }

    public class DigitalPassDetails
    {
        public int LogId { get; set; }
        public string VisitorName { get; set; }
        public string VisitorCompany { get; set; }
        public string PhotoPath { get; set; }
        public DateTime? ValidFrom { get; set; }
        public DateTime? ValidUpto { get; set; }
        public string ApprovalStatus { get; set; }
        public string ScheduleType { get; set; }
        public string HostName { get; set; }
        public string PlantAlias { get; set; }
        public string PolicyText { get; set; }
    }

    /// <summary>
    /// Persistence access for VMS host My Visitors operations.
    /// </summary>
    public class VmsVisitorManagementRepository
    {
        private readonly string _connectionString;

        public VmsVisitorManagementRepository()
        {
            _connectionString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
        }

        public DataTable GetPendingVisits(string empCode)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                string pendingQuery =
                    "SELECT * FROM VMS_VisitLog WHERE HostEmployeeCode = @EmpCode AND ApprovalStatus = 'Pending' ORDER BY CreatedDate DESC";

                using (SqlDataAdapter sda = new SqlDataAdapter(pendingQuery, con))
                {
                    sda.SelectCommand.Parameters.AddWithValue("@EmpCode", empCode);
                    DataTable dtPending = new DataTable();
                    sda.Fill(dtPending);
                    return dtPending;
                }
            }
        }

        public DataTable GetHostVisitHistory(string empCode)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                string historyQuery =
                    "SELECT TOP 50 * FROM VMS_VisitLog WHERE HostEmployeeCode = @EmpCode AND ApprovalStatus IN ('Approved', 'Rejected') ORDER BY CreatedDate DESC";

                using (SqlDataAdapter sda = new SqlDataAdapter(historyQuery, con))
                {
                    sda.SelectCommand.Parameters.AddWithValue("@EmpCode", empCode);
                    DataTable dtHistory = new DataTable();
                    sda.Fill(dtHistory);
                    return dtHistory;
                }
            }
        }

        /// <summary>
        /// Host reject of a pending visit (AR-VMS-06B + AR-VMS-07A).
        /// Guarded: ApprovalStatus must be Pending AND HostEmployeeCode must match.
        /// Atomically cascades all associated VisitDayLog rows to Cancelled / IsDayApproved=0.
        /// Does not delete DayLog rows. No notifications.
        /// </summary>
        /// <returns>True only when the owned Parent Pending→Rejected update affected exactly one row.</returns>
        public bool RejectVisitor(int logId, string hostEmployeeCode)
        {
            if (string.IsNullOrWhiteSpace(hostEmployeeCode))
                return false;

            string resolvedHost = hostEmployeeCode.Trim();

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                using (SqlTransaction trans = con.BeginTransaction())
                {
                    try
                    {
                        int parentRows;
                        using (SqlCommand cmd = new SqlCommand(@"
                            UPDATE VMS_VisitLog
                            SET ApprovalStatus = 'Rejected',
                                VisitStatus = 'Rejected',
                                ApprovedOn = GETDATE()
                            WHERE LogID = @LogID
                              AND ApprovalStatus = 'Pending'
                              AND HostEmployeeCode = @HostEmployeeCode", con, trans))
                        {
                            cmd.Parameters.AddWithValue("@LogID", logId);
                            cmd.Parameters.AddWithValue("@HostEmployeeCode", resolvedHost);
                            parentRows = cmd.ExecuteNonQuery();
                        }

                        if (parentRows != 1)
                        {
                            try { trans.Rollback(); } catch { }
                            return false;
                        }

                        CancelVisitDayLogs(con, logId, trans);
                        trans.Commit();
                        return true;
                    }
                    catch
                    {
                        try { trans.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Admin soft-delete of a pending duplicate/invalid request (AR-VMS-06B).
        /// Guarded: ApprovalStatus must be Pending. Cascades all DayLogs to Cancelled /
        /// IsDayApproved=0. Preserves ApprovalRemarks append (LEFT 250). No notifications.
        /// </summary>
        /// <returns>True only when the Parent Pending→Deleted update affected exactly one row.</returns>
        public bool SoftDeleteDuplicate(int logId, string adminName)
        {
            string resolvedAdmin = string.IsNullOrWhiteSpace(adminName) ? "Admin" : adminName.Trim();

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                using (SqlTransaction trans = con.BeginTransaction())
                {
                    try
                    {
                        int parentRows;
                        using (SqlCommand cmd = new SqlCommand(@"
                            UPDATE VMS_VisitLog
                            SET ApprovalStatus = 'Deleted',
                                VisitStatus = 'Cancelled',
                                ApprovalRemarks = LEFT(ISNULL(ApprovalRemarks, '') + ' | Deleted by ' + @AdminName, 250)
                            WHERE LogID = @LogId
                              AND ApprovalStatus = 'Pending'", con, trans))
                        {
                            cmd.Parameters.AddWithValue("@LogId", logId);
                            cmd.Parameters.AddWithValue("@AdminName", resolvedAdmin);
                            parentRows = cmd.ExecuteNonQuery();
                        }

                        if (parentRows != 1)
                        {
                            try { trans.Rollback(); } catch { }
                            return false;
                        }

                        CancelVisitDayLogs(con, logId, trans);
                        trans.Commit();
                        return true;
                    }
                    catch
                    {
                        try { trans.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Cancel all VisitDayLog rows for a visit (AR-VMS-06B). Retains rows; sets
        /// IsDayApproved=0 and VisitStatus=Cancelled. Zero rows affected is OK (legacy).
        /// </summary>
        private static void CancelVisitDayLogs(SqlConnection con, int logId, SqlTransaction trans)
        {
            using (SqlCommand cmd = new SqlCommand(@"
                UPDATE VMS_VisitDayLog
                SET IsDayApproved = 0,
                    VisitStatus = 'Cancelled'
                WHERE LogID = @LogID", con, trans))
            {
                cmd.Parameters.AddWithValue("@LogID", logId);
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Host convenience Check-In (AR-VMS-03A + AR-VMS-07A ownership).
        /// When an approved today VisitDayLog exists: reuse CheckInDay (Parent+DayLog, guarded).
        /// When no today DayLog row exists: legacy guarded parent-only VisitLog update.
        /// Requires HostEmployeeCode ownership under the same transaction.
        /// Does not create DayLogs, enforce Gate validity, or queue arrival notifications.
        /// </summary>
        /// <returns>True only when ownership and the guarded mutation succeeded.</returns>
        public bool ManualCheckIn(int logId, string hostEmployeeCode)
        {
            if (string.IsNullOrWhiteSpace(hostEmployeeCode))
                return false;

            string resolvedHost = hostEmployeeCode.Trim();

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                using (SqlTransaction trans = con.BeginTransaction())
                {
                    try
                    {
                        if (!TryAssertHostOwnsVisit(con, trans, logId, resolvedHost))
                        {
                            try { trans.Rollback(); } catch { }
                            return false;
                        }

                        VisitDayLogInfo todayLog = VmsVisitScheduleHelper.GetTodayDayLog(con, logId, trans);

                        // Applicable = today's DayLog row exists and is host-approved for the day.
                        // Missing row → legacy parent-only. Unapproved/cancelled today → not DayLog-aware
                        // (do not fabricate/approve a day); fall through to legacy only when no row.
                        bool useDayLogPath = todayLog != null && todayLog.DayLogId > 0 && todayLog.IsDayApproved;

                        bool succeeded;
                        if (useDayLogPath)
                        {
                            // Reuse canonical CheckInDay — do not duplicate status-guard SQL.
                            succeeded = VmsVisitScheduleHelper.CheckInDay(
                                con,
                                todayLog.DayLogId,
                                logId,
                                "HostManual",
                                trans);
                        }
                        else if (todayLog != null && todayLog.DayLogId > 0 && !todayLog.IsDayApproved)
                        {
                            // Today exists but not approved (or not selectable): do not parent-only
                            // desync; controlled failure.
                            succeeded = false;
                        }
                        else
                        {
                            // Legacy niche: VisitLog with no VisitDayLog for today.
                            succeeded = LegacyManualCheckInParentOnly(con, trans, logId, resolvedHost);
                        }

                        if (!succeeded)
                        {
                            try { trans.Rollback(); } catch { }
                            return false;
                        }

                        trans.Commit();
                        return true;
                    }
                    catch
                    {
                        try { trans.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Host convenience Check-Out (AR-VMS-03A + AR-VMS-07A ownership).
        /// When an approved today VisitDayLog exists: reuse CheckOutDay (MultiDay → Parent Scheduled
        /// when future approved days remain). Otherwise legacy guarded parent-only Check-Out.
        /// Requires HostEmployeeCode ownership under the same transaction. No departure notifications.
        /// </summary>
        public bool ManualCheckOut(int logId, string hostEmployeeCode)
        {
            if (string.IsNullOrWhiteSpace(hostEmployeeCode))
                return false;

            string resolvedHost = hostEmployeeCode.Trim();

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                using (SqlTransaction trans = con.BeginTransaction())
                {
                    try
                    {
                        if (!TryAssertHostOwnsVisit(con, trans, logId, resolvedHost))
                        {
                            try { trans.Rollback(); } catch { }
                            return false;
                        }

                        VisitDayLogInfo todayLog = VmsVisitScheduleHelper.GetTodayDayLog(con, logId, trans);

                        bool useDayLogPath = todayLog != null && todayLog.DayLogId > 0 && todayLog.IsDayApproved;

                        bool succeeded;
                        if (useDayLogPath)
                        {
                            succeeded = VmsVisitScheduleHelper.CheckOutDay(
                                con,
                                todayLog.DayLogId,
                                logId,
                                "HostManual",
                                trans);
                        }
                        else if (todayLog != null && todayLog.DayLogId > 0 && !todayLog.IsDayApproved)
                        {
                            succeeded = false;
                        }
                        else
                        {
                            succeeded = LegacyManualCheckOutParentOnly(con, trans, logId, resolvedHost);
                        }

                        if (!succeeded)
                        {
                            try { trans.Rollback(); } catch { }
                            return false;
                        }

                        trans.Commit();
                        return true;
                    }
                    catch
                    {
                        try { trans.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Assert Host ownership under the open transaction (UPDLOCK) so SyncHost reassignment
        /// cannot race a stale Host CI/CO/Reject between check and mutation.
        /// </summary>
        private static bool TryAssertHostOwnsVisit(
            SqlConnection con,
            SqlTransaction trans,
            int logId,
            string hostEmployeeCode)
        {
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT HostEmployeeCode
                FROM VMS_VisitLog WITH (UPDLOCK, ROWLOCK)
                WHERE LogID = @LogID", con, trans))
            {
                cmd.Parameters.AddWithValue("@LogID", logId);
                object value = cmd.ExecuteScalar();
                if (value == null || value == DBNull.Value)
                    return false;

                return string.Equals(
                    value.ToString().Trim(),
                    hostEmployeeCode,
                    StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>
        /// Legacy parent-only Check-In when no today VisitDayLog row exists.
        /// Guarded: VisitStatus must be Scheduled, HostEmployeeCode must match, and
        /// ApprovalStatus must be Approved (AR-VMS-07B); ActualInTime preserves first stamp.
        /// </summary>
        private static bool LegacyManualCheckInParentOnly(
            SqlConnection con,
            SqlTransaction trans,
            int logId,
            string hostEmployeeCode)
        {
            using (SqlCommand cmd = new SqlCommand(@"
                UPDATE VMS_VisitLog
                SET VisitStatus = 'Checked-In',
                    ActualInTime = COALESCE(ActualInTime, GETDATE())
                WHERE LogID = @LogID
                  AND VisitStatus = 'Scheduled'
                  AND HostEmployeeCode = @HostEmployeeCode
                  AND ApprovalStatus = 'Approved'", con, trans))
            {
                cmd.Parameters.AddWithValue("@LogID", logId);
                cmd.Parameters.AddWithValue("@HostEmployeeCode", hostEmployeeCode);
                return cmd.ExecuteNonQuery() == 1;
            }
        }

        /// <summary>
        /// Legacy parent-only Check-Out when no today VisitDayLog row exists.
        /// Guarded: VisitStatus must be Checked-In, HostEmployeeCode must match, and
        /// ApprovalStatus must be Approved (AR-VMS-07B).
        /// Does not set CheckedOutBy (MyVisitors contract).
        /// </summary>
        private static bool LegacyManualCheckOutParentOnly(
            SqlConnection con,
            SqlTransaction trans,
            int logId,
            string hostEmployeeCode)
        {
            using (SqlCommand cmd = new SqlCommand(@"
                UPDATE VMS_VisitLog
                SET VisitStatus = 'Checked-Out',
                    ActualOutTime = GETDATE()
                WHERE LogID = @LogID
                  AND VisitStatus = 'Checked-In'
                  AND HostEmployeeCode = @HostEmployeeCode
                  AND ApprovalStatus = 'Approved'", con, trans))
            {
                cmd.Parameters.AddWithValue("@LogID", logId);
                cmd.Parameters.AddWithValue("@HostEmployeeCode", hostEmployeeCode);
                return cmd.ExecuteNonQuery() == 1;
            }
        }

        /// <summary>
        /// Receptionist desk Check-In (AR-VMS-03B). DayLog-aware when today's DayLog is approved;
        /// legacy guarded parent-only when no today row; FAIL when today exists but unapproved.
        /// Preserves [Reception Override] remarks. No Gate validity, branch predicate, or notifications.
        /// </summary>
        public ReceptionistAttendanceResult ReceptionistManualCheckIn(int logId)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                using (SqlTransaction trans = con.BeginTransaction())
                {
                    try
                    {
                        VisitDayLogInfo todayLog = VmsVisitScheduleHelper.GetTodayDayLog(con, logId, trans);

                        if (todayLog != null && todayLog.DayLogId > 0 && !todayLog.IsDayApproved)
                        {
                            try { trans.Rollback(); } catch { }
                            return FailReceptionistAttendance(logId, ReceptionistAttendanceFailureReason.TodayNotApproved);
                        }

                        bool useDayLogPath = todayLog != null && todayLog.DayLogId > 0 && todayLog.IsDayApproved;
                        bool succeeded;

                        if (useDayLogPath)
                        {
                            succeeded = VmsVisitScheduleHelper.CheckInDay(
                                con,
                                todayLog.DayLogId,
                                logId,
                                "Receptionist",
                                trans);

                            if (succeeded)
                            {
                                // Metadata-only: do not alter VisitStatus / ActualInTime / DayLog status.
                                AppendReceptionOverrideRemark(
                                    con,
                                    trans,
                                    logId,
                                    "[Reception Override] Manual Check-In on " + DateTime.Now.ToString("dd-MMM-yy HH:mm"));
                            }
                        }
                        else
                        {
                            succeeded = LegacyReceptionistCheckInParentOnly(con, trans, logId);
                        }

                        if (!succeeded)
                        {
                            try { trans.Rollback(); } catch { }
                            return FailReceptionistAttendance(logId, ReceptionistAttendanceFailureReason.StateChanged);
                        }

                        trans.Commit();
                        return new ReceptionistAttendanceResult
                        {
                            Succeeded = true,
                            FailureReason = ReceptionistAttendanceFailureReason.None,
                            LogId = logId
                        };
                    }
                    catch
                    {
                        try { trans.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Receptionist desk Check-Out (AR-VMS-03B). Reuses CheckOutDay for MultiDay Parent→Scheduled
        /// when future approved days remain. CheckedOutBy = Receptionist on DayLog path via helper
        /// and on legacy path explicitly. No departure notifications.
        /// </summary>
        public ReceptionistAttendanceResult ReceptionistManualCheckOut(int logId)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                using (SqlTransaction trans = con.BeginTransaction())
                {
                    try
                    {
                        VisitDayLogInfo todayLog = VmsVisitScheduleHelper.GetTodayDayLog(con, logId, trans);

                        if (todayLog != null && todayLog.DayLogId > 0 && !todayLog.IsDayApproved)
                        {
                            try { trans.Rollback(); } catch { }
                            return FailReceptionistAttendance(logId, ReceptionistAttendanceFailureReason.TodayNotApproved);
                        }

                        bool useDayLogPath = todayLog != null && todayLog.DayLogId > 0 && todayLog.IsDayApproved;
                        bool succeeded;

                        if (useDayLogPath)
                        {
                            succeeded = VmsVisitScheduleHelper.CheckOutDay(
                                con,
                                todayLog.DayLogId,
                                logId,
                                "Receptionist",
                                trans);

                            if (succeeded)
                            {
                                AppendReceptionOverrideRemark(
                                    con,
                                    trans,
                                    logId,
                                    "[Reception Override] Manual Check-Out on " + DateTime.Now.ToString("dd-MMM-yy HH:mm"));
                            }
                        }
                        else
                        {
                            succeeded = LegacyReceptionistCheckOutParentOnly(con, trans, logId);
                        }

                        if (!succeeded)
                        {
                            try { trans.Rollback(); } catch { }
                            return FailReceptionistAttendance(logId, ReceptionistAttendanceFailureReason.StateChanged);
                        }

                        trans.Commit();
                        return new ReceptionistAttendanceResult
                        {
                            Succeeded = true,
                            FailureReason = ReceptionistAttendanceFailureReason.None,
                            LogId = logId
                        };
                    }
                    catch
                    {
                        try { trans.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        private static ReceptionistAttendanceResult FailReceptionistAttendance(
            int logId,
            ReceptionistAttendanceFailureReason reason)
        {
            return new ReceptionistAttendanceResult
            {
                Succeeded = false,
                FailureReason = reason,
                LogId = logId
            };
        }

        /// <summary>
        /// Metadata-only remarks append after a successful canonical DayLog transition.
        /// Does not change VisitStatus, ActualInTime, ActualOutTime, or DayLog status.
        /// </summary>
        private static void AppendReceptionOverrideRemark(
            SqlConnection con,
            SqlTransaction trans,
            int logId,
            string remark)
        {
            using (SqlCommand cmd = new SqlCommand(@"
                UPDATE VMS_VisitLog
                SET ApprovalRemarks = ISNULL(CAST(ApprovalRemarks AS NVARCHAR(MAX)), '') + ' | ' + @Remark
                WHERE LogID = @LogID", con, trans))
            {
                cmd.Parameters.AddWithValue("@LogID", logId);
                cmd.Parameters.AddWithValue("@Remark", remark);
                cmd.ExecuteNonQuery();
            }
        }

        private static bool LegacyReceptionistCheckInParentOnly(
            SqlConnection con,
            SqlTransaction trans,
            int logId)
        {
            string remark =
                "[Reception Override] Manual Check-In on " + DateTime.Now.ToString("dd-MMM-yy HH:mm");

            using (SqlCommand cmd = new SqlCommand(@"
                UPDATE VMS_VisitLog
                SET VisitStatus = 'Checked-In',
                    ActualInTime = COALESCE(ActualInTime, GETDATE()),
                    ApprovalRemarks = ISNULL(CAST(ApprovalRemarks AS NVARCHAR(MAX)), '') + ' | ' + @Remark
                WHERE LogID = @LogID
                  AND VisitStatus = 'Scheduled'
                  AND ApprovalStatus = 'Approved'", con, trans))
            {
                cmd.Parameters.AddWithValue("@LogID", logId);
                cmd.Parameters.AddWithValue("@Remark", remark);
                return cmd.ExecuteNonQuery() == 1;
            }
        }

        private static bool LegacyReceptionistCheckOutParentOnly(
            SqlConnection con,
            SqlTransaction trans,
            int logId)
        {
            string remark =
                "[Reception Override] Manual Check-Out on " + DateTime.Now.ToString("dd-MMM-yy HH:mm");

            using (SqlCommand cmd = new SqlCommand(@"
                UPDATE VMS_VisitLog
                SET VisitStatus = 'Checked-Out',
                    ActualOutTime = GETDATE(),
                    CheckedOutBy = 'Receptionist',
                    ApprovalRemarks = ISNULL(CAST(ApprovalRemarks AS NVARCHAR(MAX)), '') + ' | ' + @Remark
                WHERE LogID = @LogID
                  AND VisitStatus = 'Checked-In'
                  AND ApprovalStatus = 'Approved'", con, trans))
            {
                cmd.Parameters.AddWithValue("@LogID", logId);
                cmd.Parameters.AddWithValue("@Remark", remark);
                return cmd.ExecuteNonQuery() == 1;
            }
        }

        public bool IsAttendanceCorrectionAuthorized(int userId, string employeeCode)
        {
            if (userId <= 0 || string.IsNullOrWhiteSpace(employeeCode))
                return false;

            using (SqlConnection con = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT CASE WHEN
                    (SELECT COUNT(*) FROM dbo.Role WHERE RoleKey = N'VMS_Admin') = 1
                    AND EXISTS (
                        SELECT 1
                        FROM dbo.MST_UserMaster u
                        INNER JOIN dbo.UserRole ur ON ur.UserId = u.Id
                        INNER JOIN dbo.Role r ON r.RoleId = ur.RoleId
                        INNER JOIN dbo.RolePermission rp ON rp.RoleId = r.RoleId
                        INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
                        WHERE u.Id = @UserId
                          AND u.EmployeeCode = @EmployeeCode
                          AND u.EmployeeStatus = N'Active'
                          AND r.RoleKey = N'VMS_Admin'
                          AND r.IsSystem = 1
                          AND p.PermissionKey = N'VMS.AttendanceTimestamp.Correct'
                          AND p.IsObsolete = 0
                    )
                THEN 1 ELSE 0 END", con))
            {
                cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                cmd.Parameters.Add("@EmployeeCode", SqlDbType.VarChar, 50).Value = employeeCode.Trim();
                con.Open();
                object value = cmd.ExecuteScalar();
                return value != null && value != DBNull.Value && Convert.ToInt32(value) == 1;
            }
        }

        public List<AttendanceCorrectionCandidate> GetAttendanceCorrectionCandidates(int logId)
        {
            var results = new List<AttendanceCorrectionCandidate>();
            if (logId <= 0)
                return results;

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                string approvalStatus = null;
                string visitStatus = null;
                DateTime? parentIn = null;
                DateTime? parentOut = null;
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT ApprovalStatus, VisitStatus, ActualInTime, ActualOutTime
                    FROM dbo.VMS_VisitLog
                    WHERE LogID = @LogID", con))
                {
                    cmd.Parameters.Add("@LogID", SqlDbType.Int).Value = logId;
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                            return results;
                        approvalStatus = reader["ApprovalStatus"] as string;
                        visitStatus = reader["VisitStatus"] as string;
                        if (reader["ActualInTime"] != DBNull.Value)
                            parentIn = reader.GetDateTime(reader.GetOrdinal("ActualInTime"));
                        if (reader["ActualOutTime"] != DBNull.Value)
                            parentOut = reader.GetDateTime(reader.GetOrdinal("ActualOutTime"));
                    }
                }

                if (!string.Equals(approvalStatus, "Approved", StringComparison.Ordinal)
                    || (visitStatus != "Scheduled" && visitStatus != "Checked-In" && visitStatus != "Checked-Out"))
                    return results;

                var days = new List<CorrectionDayRow>();
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT DayLogID, VisitDate, VisitStatus, ActualInTime, ActualOutTime, IsDayApproved
                    FROM dbo.VMS_VisitDayLog
                    WHERE LogID = @LogID", con))
                {
                    cmd.Parameters.Add("@LogID", SqlDbType.Int).Value = logId;
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            days.Add(new CorrectionDayRow
                            {
                                DayLogId = reader.GetInt32(0),
                                VisitDate = reader.GetDateTime(1),
                                VisitStatus = reader["VisitStatus"] as string,
                                ActualIn = reader["ActualInTime"] == DBNull.Value ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ActualInTime")),
                                ActualOut = reader["ActualOutTime"] == DBNull.Value ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ActualOutTime")),
                                IsApproved = reader["IsDayApproved"] != DBNull.Value && Convert.ToBoolean(reader["IsDayApproved"])
                            });
                        }
                    }
                }

                var history = new List<CorrectionHistoryRow>();
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT HistoryID, DayLogID, CheckInTime, CheckOutTime
                    FROM dbo.VMS_VisitAttendanceHistory
                    WHERE LogID = @LogID", con))
                {
                    cmd.Parameters.Add("@LogID", SqlDbType.Int).Value = logId;
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            history.Add(new CorrectionHistoryRow
                            {
                                HistoryId = reader.GetInt32(0),
                                DayLogId = reader.GetInt32(1),
                                CheckIn = reader.GetDateTime(2),
                                CheckOut = reader["CheckOutTime"] == DBNull.Value ? (DateTime?)null : reader.GetDateTime(3)
                            });
                        }
                    }
                }

                if (days.Count == 0 && history.Count == 0)
                {
                    if (parentIn.HasValue)
                        results.Add(BuildCandidate(logId, 0, 0, "LegacyParent", "CheckIn", parentIn.Value, parentIn.Value.Date));
                    if (parentOut.HasValue && visitStatus == "Checked-Out")
                        results.Add(BuildCandidate(logId, 0, 0, "LegacyParent", "CheckOut", parentOut.Value, parentOut.Value.Date));
                    return results;
                }

                foreach (CorrectionDayRow day in days)
                {
                    if (!day.IsApproved || string.Equals(day.VisitStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
                        continue;

                    List<CorrectionHistoryRow> rows = history.FindAll(h => h.DayLogId == day.DayLogId);
                    if (rows.Count == 0)
                    {
                        if (day.ActualIn.HasValue)
                            results.Add(BuildCandidate(logId, day.DayLogId, 0, "DayLogSnapshot", "CheckIn", day.ActualIn.Value, day.VisitDate.Date));
                        if (day.ActualOut.HasValue && day.VisitStatus == "Checked-Out")
                            results.Add(BuildCandidate(logId, day.DayLogId, 0, "DayLogSnapshot", "CheckOut", day.ActualOut.Value, day.VisitDate.Date));
                    }
                    else
                    {
                        foreach (CorrectionHistoryRow row in rows)
                        {
                            results.Add(BuildCandidate(logId, day.DayLogId, row.HistoryId, "DayLogHistory", "CheckIn", row.CheckIn, day.VisitDate.Date));
                            if (row.CheckOut.HasValue)
                                results.Add(BuildCandidate(logId, day.DayLogId, row.HistoryId, "DayLogHistory", "CheckOut", row.CheckOut.Value, day.VisitDate.Date));
                        }
                    }
                }

                return results;
            }
        }

        public AttendanceCorrectionResult CorrectAttendanceTimestamp(AttendanceCorrectionRequest request)
        {
            if (request == null)
                return FailCorrection(AttendanceCorrectionFailure.Unexpected);

            using (SqlConnection con = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_VMS_CorrectAttendanceTimestamp", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@LogID", SqlDbType.Int).Value = request.LogId;
                cmd.Parameters.Add("@DayLogID", SqlDbType.Int).Value = (object)request.DayLogId ?? DBNull.Value;
                cmd.Parameters.Add("@HistoryID", SqlDbType.Int).Value = (object)request.HistoryId ?? DBNull.Value;
                cmd.Parameters.Add("@ExpectedPath", SqlDbType.VarChar, 20).Value = request.ExpectedPath ?? string.Empty;
                cmd.Parameters.Add("@FieldName", SqlDbType.VarChar, 10).Value = request.FieldName ?? string.Empty;
                cmd.Parameters.Add("@ExpectedOldValue", SqlDbType.DateTime).Value = request.ExpectedOldValue;
                cmd.Parameters.Add("@NewValue", SqlDbType.DateTime).Value = request.NewValue;
                cmd.Parameters.Add("@CorrectionRequestId", SqlDbType.UniqueIdentifier).Value = request.CorrectionRequestId;
                cmd.Parameters.Add("@ActorUserId", SqlDbType.Int).Value = request.ActorUserId;
                cmd.Parameters.Add("@ActorEmployeeCode", SqlDbType.VarChar, 50).Value = request.ActorEmployeeCode ?? string.Empty;
                cmd.Parameters.Add("@ActorDisplayName", SqlDbType.NVarChar, 200).Value =
                    (object)request.ActorDisplayName ?? DBNull.Value;
                cmd.Parameters.Add("@IsImpersonated", SqlDbType.Bit).Value = request.IsImpersonated;
                cmd.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = request.Reason ?? string.Empty;
                cmd.Parameters.Add("@ClientIp", SqlDbType.VarChar, 64).Value = (object)request.ClientIp ?? DBNull.Value;
                cmd.Parameters.Add("@AppSessionId", SqlDbType.NVarChar, 100).Value = (object)request.AppSessionId ?? DBNull.Value;
                SqlParameter historyUpdated = cmd.Parameters.Add("@HistoryUpdated", SqlDbType.Bit);
                historyUpdated.Direction = ParameterDirection.Output;
                SqlParameter dayUpdated = cmd.Parameters.Add("@DayLogUpdated", SqlDbType.Bit);
                dayUpdated.Direction = ParameterDirection.Output;
                SqlParameter parentUpdated = cmd.Parameters.Add("@ParentUpdated", SqlDbType.Bit);
                parentUpdated.Direction = ParameterDirection.Output;

                try
                {
                    con.Open();
                    cmd.ExecuteNonQuery();
                    return new AttendanceCorrectionResult
                    {
                        Succeeded = true,
                        Failure = AttendanceCorrectionFailure.None,
                        HistoryUpdated = historyUpdated.Value != DBNull.Value && Convert.ToBoolean(historyUpdated.Value),
                        DayLogUpdated = dayUpdated.Value != DBNull.Value && Convert.ToBoolean(dayUpdated.Value),
                        ParentUpdated = parentUpdated.Value != DBNull.Value && Convert.ToBoolean(parentUpdated.Value)
                    };
                }
                catch (SqlException ex)
                {
                    return FailCorrection(MapCorrectionError(ex));
                }
            }
        }

        private static AttendanceCorrectionCandidate BuildCandidate(
            int logId, int dayLogId, int historyId, string path, string fieldName, DateTime oldValue, DateTime correctionDate)
        {
            return new AttendanceCorrectionCandidate
            {
                LogId = logId,
                DayLogId = dayLogId,
                HistoryId = historyId,
                Path = path,
                FieldName = fieldName,
                ExpectedOldValue = oldValue,
                CorrectionDate = correctionDate
            };
        }

        private static AttendanceCorrectionResult FailCorrection(AttendanceCorrectionFailure failure)
        {
            return new AttendanceCorrectionResult { Succeeded = false, Failure = failure };
        }

        private static AttendanceCorrectionFailure MapCorrectionError(SqlException ex)
        {
            switch (ex.Number)
            {
                case 57701: return AttendanceCorrectionFailure.NotAuthorized;
                case 57702: return AttendanceCorrectionFailure.Impersonated;
                case 57703: return AttendanceCorrectionFailure.NotEligible;
                case 57704: return AttendanceCorrectionFailure.PathMismatch;
                case 57705: return AttendanceCorrectionFailure.StaleValue;
                case 57706: return AttendanceCorrectionFailure.Chronology;
                case 57707: return AttendanceCorrectionFailure.OutOfBounds;
                case 57708: return AttendanceCorrectionFailure.OpenCycle;
                case 57709: return AttendanceCorrectionFailure.Inconsistent;
                case 57710: return AttendanceCorrectionFailure.ParentMismatch;
                case 57714:
                case 2601:
                case 2627: return AttendanceCorrectionFailure.Replay;
                case 57715:
                case 208:
                case 2812: return AttendanceCorrectionFailure.AuditUnavailable;
                case 57716: return AttendanceCorrectionFailure.Unchanged;
                case 57717: return AttendanceCorrectionFailure.ReasonRequired;
                default: return AttendanceCorrectionFailure.Unexpected;
            }
        }

        private sealed class CorrectionDayRow
        {
            public int DayLogId;
            public DateTime VisitDate;
            public string VisitStatus;
            public DateTime? ActualIn;
            public DateTime? ActualOut;
            public bool IsApproved;
        }

        private sealed class CorrectionHistoryRow
        {
            public int HistoryId;
            public int DayLogId;
            public DateTime CheckIn;
            public DateTime? CheckOut;
        }

        /// <summary>
        /// Host/MyVisitors approval — Pending + HostEmployeeCode authorization.
        /// Lifecycle owned by <see cref="ApproveVisitCore"/>.
        /// </summary>
        public VisitorApprovalResult ApprovePendingVisit(VisitorApprovalRequest request)
        {
            return ApproveVisitCore(request, ApprovalAuthorizationMode.HostOwnership);
        }

        /// <summary>
        /// Admin on-behalf approval — Pending-only authorization (host ownership bypassed).
        /// Produces the same VisitLog + DayLog + QR + validity + pass-notification lifecycle.
        /// Valid* comes from ApproveVisitSchedule(RequestedValid*); ApprovedOn may use schedDate override.
        /// </summary>
        public VisitorApprovalResult ApproveVisitOnBehalf(VisitorApprovalRequest request)
        {
            return ApproveVisitCore(request, ApprovalAuthorizationMode.PendingOnly);
        }

        /// <summary>
        /// Receptionist force-approve — Pending-only authorization.
        /// Issues QR, DayLog authorization via ApproveVisitSchedule, and visitor pass notification.
        /// </summary>
        public VisitorApprovalResult ApproveVisitByReceptionist(VisitorApprovalRequest request)
        {
            return ApproveVisitCore(request, ApprovalAuthorizationMode.PendingOnly);
        }

        /// <summary>
        /// Shared approval lifecycle (AR-VMS-02):
        /// selected days → QR → guarded VisitLog UPDATE → ApproveVisitSchedule →
        /// re-apply selected days → optional time override → pass notify → optional host on-behalf notify → COMMIT.
        /// </summary>
        private VisitorApprovalResult ApproveVisitCore(
            VisitorApprovalRequest request,
            ApprovalAuthorizationMode authMode)
        {
            if (request == null)
                throw new ArgumentNullException("request");

            string hostEmployeeCode = request.HostEmployeeCode ?? string.Empty;

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                using (SqlTransaction trans = con.BeginTransaction())
                {
                    try
                    {
                        if (request.SelectedDays != null)
                        {
                            ApplySelectedDayApprovals(con, trans, request.LogId, request.SelectedDays);
                        }

                        Guid qrToken = Guid.NewGuid();

                        int rowsAffected = ExecuteGuardedApprovalUpdate(
                            con,
                            trans,
                            request,
                            authMode,
                            hostEmployeeCode,
                            qrToken);

                        if (rowsAffected != 1)
                        {
                            ApprovalFailureReason reason =
                                ResolveApprovalFailure(con, trans, request.LogId, hostEmployeeCode, authMode);

                            try
                            {
                                trans.Rollback();
                            }
                            catch
                            {
                                // Do not mask the approval failure result.
                            }

                            return new VisitorApprovalResult
                            {
                                Succeeded = false,
                                FailureReason = reason,
                                LogId = request.LogId,
                                QrToken = null
                            };
                        }

                        // Full requested range: SelectedDays null → all RequestedValid* days approved;
                        // out-of-range days cancelled. MultiDay Admin/Receptionist use this path (no day UI).
                        VmsVisitScheduleHelper.ApproveVisitSchedule(con, trans, request.LogId, null, null);

                        // Re-apply selective day flags so range-based schedule approval does not overwrite them
                        if (request.SelectedDays != null)
                        {
                            ApplySelectedDayApprovals(con, trans, request.LogId, request.SelectedDays);
                        }

                        if (request.ApprovedFromTime.HasValue && request.ApprovedToTime.HasValue)
                        {
                            ApplyApprovedValidityTimes(
                                con,
                                trans,
                                request.LogId,
                                request.ApprovedFromTime.Value,
                                request.ApprovedToTime.Value);
                        }

                        string visitorName;
                        string visitorEmail;
                        string visitorMobile;
                        LoadVisitorContact(con, trans, request.LogId, out visitorName, out visitorEmail, out visitorMobile);

                        VmsHelper.QueueVisitorPassNotification(
                            con,
                            request.LogId,
                            qrToken,
                            visitorName,
                            visitorEmail,
                            visitorMobile,
                            trans);

                        if (request.QueueHostOnBehalfNotification)
                        {
                            QueueHostOnBehalfNotification(
                                con,
                                trans,
                                request.LogId,
                                visitorName,
                                request.OnBehalfHostEmail,
                                request.OnBehalfHostName,
                                request.ApprovalRemarksSuffix);
                        }

                        DateTime? validUpto = LoadValidUpto(con, trans, request.LogId);

                        TryWriteAfterHoursApprovalAudit(
                            con,
                            trans,
                            request,
                            hostEmployeeCode,
                            authMode);

                        trans.Commit();

                        return new VisitorApprovalResult
                        {
                            Succeeded = true,
                            FailureReason = ApprovalFailureReason.None,
                            LogId = request.LogId,
                            QrToken = qrToken,
                            ValidUpto = validUpto
                        };
                    }
                    catch
                    {
                        try
                        {
                            trans.Rollback();
                        }
                        catch
                        {
                            // Do not mask the original exception.
                        }

                        throw;
                    }
                }
            }
        }

        private static int ExecuteGuardedApprovalUpdate(
            SqlConnection con,
            SqlTransaction trans,
            VisitorApprovalRequest request,
            ApprovalAuthorizationMode authMode,
            string hostEmployeeCode,
            Guid qrToken)
        {
            bool hasRemarks = !string.IsNullOrWhiteSpace(request.ApprovalRemarksSuffix);
            bool useApprovedOnOverride = request.ApprovedOnOverride.HasValue;

            string remarksSql = hasRemarks
                ? ", ApprovalRemarks = LEFT(ISNULL(ApprovalRemarks, '') + ' | ' + @Remarks, 250)"
                : string.Empty;

            string approvedOnSql = useApprovedOnOverride
                ? "ApprovedOn = @ApprovedOn"
                : "ApprovedOn = GETDATE()";

            string ownershipSql = authMode == ApprovalAuthorizationMode.HostOwnership
                ? " AND HostEmployeeCode = @HostEmployeeCode"
                : string.Empty;

            string updateQuery = $@"
                UPDATE VMS_VisitLog
                SET ApprovalStatus = 'Approved',
                    VisitStatus = 'Scheduled',
                    QRToken = @Token,
                    {approvedOnSql}
                    {remarksSql}
                WHERE LogID = @LogID
                  AND ApprovalStatus = 'Pending'
                  {ownershipSql}";

            using (SqlCommand cmd = new SqlCommand(updateQuery, con, trans))
            {
                cmd.Parameters.AddWithValue("@Token", qrToken);
                cmd.Parameters.AddWithValue("@LogID", request.LogId);

                if (useApprovedOnOverride)
                    cmd.Parameters.AddWithValue("@ApprovedOn", request.ApprovedOnOverride.Value);

                if (hasRemarks)
                    cmd.Parameters.AddWithValue("@Remarks", request.ApprovalRemarksSuffix.Trim());

                if (authMode == ApprovalAuthorizationMode.HostOwnership)
                    cmd.Parameters.AddWithValue("@HostEmployeeCode", hostEmployeeCode);

                return cmd.ExecuteNonQuery();
            }
        }

        private static void QueueHostOnBehalfNotification(
            SqlConnection con,
            SqlTransaction trans,
            int logId,
            string visitorName,
            string hostEmail,
            string hostName,
            string remarks)
        {
            if (string.IsNullOrWhiteSpace(hostEmail))
                return;

            string resolvedHostName = string.IsNullOrWhiteSpace(hostName) ? "Host" : hostName;
            string resolvedRemarks = string.IsNullOrWhiteSpace(remarks) ? "(none)" : remarks.Trim();
            string subject = $"FYI: Visitor {visitorName} Approved On-Behalf";
            string body = $@"<div style='padding:20px;'><h3 style='color:#3498DB;'>Admin Action Notification</h3><p>Hello {resolvedHostName},</p><p>Please note that your pending visitor <b>{visitorName}</b> was successfully <b>Approved On-Behalf</b> by the Administration Team.</p><p>Remarks: {resolvedRemarks}</p></div>";

            string qQuery = @"
                INSERT INTO NotificationQueue
                (FormSubmissionId, EscalationLevel, RecipientEmail, RecipientName, Subject, Body, NotificationType, Status, SourceModule)
                VALUES
                (@LogId, 0, @Email, @Name, @Subject, @Body, 'Email', 'Pending', 'VMS_ADMIN_ACTION')";

            using (SqlCommand qCmd = new SqlCommand(qQuery, con, trans))
            {
                qCmd.Parameters.AddWithValue("@LogId", logId);
                qCmd.Parameters.AddWithValue("@Email", hostEmail);
                qCmd.Parameters.AddWithValue("@Name", resolvedHostName);
                qCmd.Parameters.AddWithValue("@Subject", subject);
                qCmd.Parameters.AddWithValue("@Body", body);
                qCmd.ExecuteNonQuery();
            }
        }

        private static DateTime? LoadValidUpto(SqlConnection con, SqlTransaction trans, int logId)
        {
            using (SqlCommand cmd = new SqlCommand(
                "SELECT ValidUpto FROM VMS_VisitLog WHERE LogID = @LogID", con, trans))
            {
                cmd.Parameters.AddWithValue("@LogID", logId);
                object result = cmd.ExecuteScalar();
                if (result == null || result == DBNull.Value)
                    return null;
                return Convert.ToDateTime(result);
            }
        }

        private static void TryWriteAfterHoursApprovalAudit(
            SqlConnection con,
            SqlTransaction trans,
            VisitorApprovalRequest request,
            string hostEmployeeCode,
            ApprovalAuthorizationMode authMode)
        {
            var selectedDates = new List<DateTime>();
            if (request.SelectedDays != null)
            {
                foreach (SelectedVisitDay day in request.SelectedDays)
                {
                    if (day.IsApproved)
                        selectedDates.Add(day.VisitDate.Date);
                }
            }

            VisitHoursEvaluation evaluation = VmsVisitScheduleHelper.EvaluateVisitHoursForLog(
                con,
                request.LogId,
                request.ApprovedFromTime,
                request.ApprovedToTime,
                selectedDates.Count > 0 ? selectedDates : null,
                trans);

            if (evaluation == null || !evaluation.RequiresNotice)
                return;

            int branchId = 0;
            DateTime scheduledFrom = DateTime.Now;
            DateTime scheduledTo = DateTime.Now;
            string visitHost = hostEmployeeCode ?? string.Empty;
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT ISNULL(TargetBranchID, 0) AS TargetBranchID,
                       HostEmployeeCode,
                       ISNULL(ValidFrom, ISNULL(RequestedValidFrom, GETDATE())) AS ValidFrom,
                       ISNULL(ValidUpto, ISNULL(RequestedValidUpto, GETDATE())) AS ValidUpto
                FROM VMS_VisitLog
                WHERE LogID = @LogID", con, trans))
            {
                cmd.Parameters.AddWithValue("@LogID", request.LogId);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        return;
                    branchId = Convert.ToInt32(reader["TargetBranchID"]);
                    if (reader["HostEmployeeCode"] != DBNull.Value)
                        visitHost = reader["HostEmployeeCode"].ToString();
                    scheduledFrom = Convert.ToDateTime(reader["ValidFrom"]);
                    scheduledTo = Convert.ToDateTime(reader["ValidUpto"]);
                }
            }

            DateTime scheduledDate = evaluation.FirstAffectedDate ?? scheduledFrom.Date;
            int? dayLogId = null;
            using (SqlCommand dayCmd = new SqlCommand(@"
                SELECT TOP 1 DayLogID
                FROM VMS_VisitDayLog
                WHERE LogID = @LogID AND VisitDate = @VisitDate", con, trans))
            {
                dayCmd.Parameters.AddWithValue("@LogID", request.LogId);
                dayCmd.Parameters.AddWithValue("@VisitDate", scheduledDate);
                object dayIdObj = dayCmd.ExecuteScalar();
                if (dayIdObj != null && dayIdObj != DBNull.Value)
                    dayLogId = Convert.ToInt32(dayIdObj);
            }

            string approvedBy;
            if (!string.IsNullOrWhiteSpace(request.ApprovedBy))
                approvedBy = request.ApprovedBy.Trim();
            else if (!string.IsNullOrWhiteSpace(hostEmployeeCode))
                approvedBy = hostEmployeeCode.Trim();
            else
                approvedBy = authMode == ApprovalAuthorizationMode.PendingOnly ? "Receptionist" : "Host";
            if (approvedBy.Length > 50)
                approvedBy = approvedBy.Substring(0, 50);

            string reason = evaluation.HostWarningMessage ?? string.Empty;
            if (reason.Length > 500)
                reason = reason.Substring(0, 500);

            using (SqlCommand insertCmd = new SqlCommand(@"
                IF OBJECT_ID('dbo.VMS_AfterHoursApprovalAudit', 'U') IS NOT NULL
                   AND NOT EXISTS (
                        SELECT 1 FROM VMS_AfterHoursApprovalAudit WHERE LogID = @LogID
                   )
                BEGIN
                    INSERT INTO VMS_AfterHoursApprovalAudit
                    (
                        LogID, DayLogID, BranchID, HostEmpCode,
                        ScheduledDate, ScheduledFrom, ScheduledTo,
                        PlantOpenTime, PlantCloseTime,
                        ApprovedOn, ApprovedBy, Reason
                    )
                    VALUES
                    (
                        @LogID, @DayLogID, @BranchID, @HostEmpCode,
                        @ScheduledDate, @ScheduledFrom, @ScheduledTo,
                        @PlantOpenTime, @PlantCloseTime,
                        GETDATE(), @ApprovedBy, @Reason
                    )
                END", con, trans))
            {
                insertCmd.Parameters.AddWithValue("@LogID", request.LogId);
                insertCmd.Parameters.AddWithValue("@DayLogID", (object)dayLogId ?? DBNull.Value);
                insertCmd.Parameters.AddWithValue("@BranchID", branchId);
                insertCmd.Parameters.AddWithValue("@HostEmpCode",
                    string.IsNullOrWhiteSpace(visitHost) ? (object)DBNull.Value : visitHost);
                insertCmd.Parameters.AddWithValue("@ScheduledDate", scheduledDate);
                insertCmd.Parameters.AddWithValue("@ScheduledFrom", scheduledFrom);
                insertCmd.Parameters.AddWithValue("@ScheduledTo", scheduledTo);
                insertCmd.Parameters.AddWithValue("@PlantOpenTime",
                    evaluation.PlantOpenTime.HasValue ? (object)evaluation.PlantOpenTime.Value : DBNull.Value);
                insertCmd.Parameters.AddWithValue("@PlantCloseTime",
                    evaluation.PlantCloseTime.HasValue ? (object)evaluation.PlantCloseTime.Value : DBNull.Value);
                insertCmd.Parameters.AddWithValue("@ApprovedBy", approvedBy);
                insertCmd.Parameters.AddWithValue("@Reason",
                    string.IsNullOrEmpty(reason) ? (object)DBNull.Value : reason);
                insertCmd.ExecuteNonQuery();
            }
        }

        private static void ApplySelectedDayApprovals(
            SqlConnection con,
            SqlTransaction trans,
            int logId,
            IList<SelectedVisitDay> selectedDays)
        {
            foreach (SelectedVisitDay day in selectedDays)
            {
                using (SqlCommand dayCmd = new SqlCommand(@"
                    UPDATE VMS_VisitDayLog
                    SET IsDayApproved = @IsDayApproved
                    WHERE LogID = @LogID AND VisitDate = @VisitDate", con, trans))
                {
                    dayCmd.Parameters.AddWithValue("@IsDayApproved", day.IsApproved ? 1 : 0);
                    dayCmd.Parameters.AddWithValue("@LogID", logId);
                    dayCmd.Parameters.AddWithValue("@VisitDate", day.VisitDate.Date);
                    dayCmd.ExecuteNonQuery();
                }
            }
        }

        private static void ApplyApprovedValidityTimes(
            SqlConnection con,
            SqlTransaction trans,
            int logId,
            TimeSpan approvedFromTime,
            TimeSpan approvedToTime)
        {
            // Preserve MyVisitors calendar-date behavior; replace only the time portion.
            using (SqlCommand cmd = new SqlCommand(@"
                UPDATE VMS_VisitLog
                SET ValidFrom = DATEADD(MINUTE, @FromMinutes, CAST(CAST(ISNULL(ValidFrom, RequestedValidFrom) AS date) AS datetime)),
                    ValidUpto = DATEADD(MINUTE, @ToMinutes, CAST(CAST(ISNULL(ValidUpto, RequestedValidUpto) AS date) AS datetime)),
                    ApprovedValidFrom = DATEADD(MINUTE, @FromMinutes, CAST(CAST(ISNULL(ApprovedValidFrom, ISNULL(ValidFrom, RequestedValidFrom)) AS date) AS datetime)),
                    ApprovedValidUpto = DATEADD(MINUTE, @ToMinutes, CAST(CAST(ISNULL(ApprovedValidUpto, ISNULL(ValidUpto, RequestedValidUpto)) AS date) AS datetime))
                WHERE LogID = @LogID", con, trans))
            {
                cmd.Parameters.AddWithValue("@LogID", logId);
                cmd.Parameters.AddWithValue("@FromMinutes", (int)approvedFromTime.TotalMinutes);
                cmd.Parameters.AddWithValue("@ToMinutes", (int)approvedToTime.TotalMinutes);
                cmd.ExecuteNonQuery();
            }

            using (SqlCommand dayCmd = new SqlCommand(@"
                UPDATE VMS_VisitDayLog
                SET DayValidFrom = DATEADD(MINUTE, @FromMinutes, CAST(VisitDate AS datetime)),
                    DayValidUpto = DATEADD(MINUTE, @ToMinutes, CAST(VisitDate AS datetime))
                WHERE LogID = @LogID AND IsDayApproved = 1", con, trans))
            {
                dayCmd.Parameters.AddWithValue("@LogID", logId);
                dayCmd.Parameters.AddWithValue("@FromMinutes", (int)approvedFromTime.TotalMinutes);
                dayCmd.Parameters.AddWithValue("@ToMinutes", (int)approvedToTime.TotalMinutes);
                dayCmd.ExecuteNonQuery();
            }
        }

        private static void LoadVisitorContact(
            SqlConnection con,
            SqlTransaction trans,
            int logId,
            out string visitorName,
            out string visitorEmail,
            out string visitorMobile)
        {
            visitorName = string.Empty;
            visitorEmail = string.Empty;
            visitorMobile = string.Empty;

            using (SqlCommand lookupCmd = new SqlCommand(
                "SELECT VisitorEmail, VisitorMobile, VisitorName FROM VMS_VisitLog WHERE LogID = @LogID",
                con,
                trans))
            {
                lookupCmd.Parameters.AddWithValue("@LogID", logId);
                using (SqlDataReader sdr = lookupCmd.ExecuteReader())
                {
                    if (sdr.Read())
                    {
                        visitorEmail = sdr["VisitorEmail"] == DBNull.Value ? string.Empty : sdr["VisitorEmail"].ToString();
                        visitorMobile = sdr["VisitorMobile"] == DBNull.Value ? string.Empty : sdr["VisitorMobile"].ToString();
                        visitorName = sdr["VisitorName"] == DBNull.Value ? string.Empty : sdr["VisitorName"].ToString();
                    }
                }
            }
        }

        private static ApprovalFailureReason ResolveApprovalFailure(
            SqlConnection con,
            SqlTransaction trans,
            int logId,
            string hostEmployeeCode,
            ApprovalAuthorizationMode authMode)
        {
            using (SqlCommand cmd = new SqlCommand(
                "SELECT HostEmployeeCode, ApprovalStatus FROM VMS_VisitLog WHERE LogID = @LogID",
                con,
                trans))
            {
                cmd.Parameters.AddWithValue("@LogID", logId);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        return ApprovalFailureReason.NotFoundOrNotOwned;

                    string rowHost = reader["HostEmployeeCode"] == DBNull.Value
                        ? string.Empty
                        : reader["HostEmployeeCode"].ToString();
                    string status = reader["ApprovalStatus"] == DBNull.Value
                        ? string.Empty
                        : reader["ApprovalStatus"].ToString();

                    if (authMode == ApprovalAuthorizationMode.HostOwnership
                        && !string.Equals(rowHost, hostEmployeeCode, StringComparison.OrdinalIgnoreCase))
                        return ApprovalFailureReason.NotFoundOrNotOwned;

                    if (!string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase))
                        return ApprovalFailureReason.NotPending;

                    return ApprovalFailureReason.Unexpected;
                }
            }
        }

        public DigitalPassDetails GetDigitalPassDetails(Guid token)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                string query = @"
                    SELECT 
                        v.LogID,
                        v.VisitorName, 
                        v.VisitorCompany, 
                        v.PhotoPath, 
                        v.ValidFrom,
                        v.ValidUpto, 
                        v.ApprovalStatus,
                        ISNULL(v.ScheduleType, 'SingleDay') AS ScheduleType,
                        u.EmployeeName AS HostName,
                        ISNULL(s.AliasName, 'Anmol Industries') AS PlantAlias,
                        ISNULL(s.VisitorPolicyText, 'Standard safety rules apply.') AS PolicyText
                    FROM VMS_VisitLog v
                    LEFT JOIN MST_UserMaster u ON v.HostEmployeeCode = u.EmployeeCode
                    LEFT JOIN VMS_OfficeSettings s ON v.TargetBranchID = s.Branch_ID
                    WHERE v.QRToken = @Token";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@Token", token);
                    con.Open();

                    using (SqlDataReader sdr = cmd.ExecuteReader())
                    {
                        if (!sdr.Read())
                            return null;

                        return new DigitalPassDetails
                        {
                            LogId = Convert.ToInt32(sdr["LogID"]),
                            VisitorName = sdr["VisitorName"].ToString(),
                            VisitorCompany = sdr["VisitorCompany"].ToString(),
                            PhotoPath = sdr["PhotoPath"].ToString(),
                            ValidFrom = sdr["ValidFrom"] == DBNull.Value
                                ? (DateTime?)null
                                : Convert.ToDateTime(sdr["ValidFrom"]),
                            ValidUpto = sdr["ValidUpto"] == DBNull.Value
                                ? (DateTime?)null
                                : Convert.ToDateTime(sdr["ValidUpto"]),
                            ApprovalStatus = sdr["ApprovalStatus"].ToString(),
                            ScheduleType = sdr["ScheduleType"].ToString(),
                            HostName = sdr["HostName"].ToString(),
                            PlantAlias = sdr["PlantAlias"].ToString(),
                            PolicyText = sdr["PolicyText"].ToString()
                        };
                    }
                }
            }
        }

        public string GetMultiDayApprovedDatesText(int logId)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                return VmsHelper.GetMultiDayApprovedDatesText(con, logId);
            }
        }

        public VisitDayLogInfo GetTodayVisitDayLog(int logId)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                return VmsVisitScheduleHelper.GetTodayDayLog(con, logId);
            }
        }

        public List<VisitDayLogInfo> GetVisitDayLogs(int logId)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                return VmsVisitScheduleHelper.GetDayLogsForVisit(con, logId);
            }
        }

        public Dictionary<int, List<VisitDayLogInfo>> GetDayLogsForVisits(IList<int> logIds)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                return VmsVisitScheduleHelper.GetDayLogsForVisits(con, logIds);
            }
        }
    }
}
