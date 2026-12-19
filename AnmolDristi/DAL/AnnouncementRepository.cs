using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;

namespace AnmolDristi.DAL
{
    public static class AnnouncementTypes
    {
        public const string Announcement = "ANNOUNCEMENT";
        public const string Survey = "SURVEY";
    }

    public static class AnnouncementQuestionTypes
    {
        public const string Single = "SINGLE";
        public const string Multi = "MULTI";
        public const string Rating = "RATING";
        public const string Text = "TEXT";

        public static bool IsValid(string type)
        {
            return type == Single || type == Multi || type == Rating || type == Text;
        }

        public static bool HasOptions(string type)
        {
            return type == Single || type == Multi;
        }
    }

    /// <summary>
    /// One organisation dimension stored on MST_UserMaster that can be used to target recipients.
    /// Table and column names are fixed here and never taken from user input.
    /// </summary>
    public class AnnouncementTargetDimension
    {
        public string Code { get; private set; }
        public string Label { get; private set; }
        public string MasterTable { get; private set; }
        public string ValueColumn { get; private set; }
        public string TextColumn { get; private set; }
        public string UserColumn { get; private set; }

        private AnnouncementTargetDimension(string code, string label, string masterTable, string valueColumn, string textColumn, string userColumn)
        {
            Code = code;
            Label = label;
            MasterTable = masterTable;
            ValueColumn = valueColumn;
            TextColumn = textColumn;
            UserColumn = userColumn;
        }

        public static readonly AnnouncementTargetDimension[] All =
        {
            new AnnouncementTargetDimension("COMPANY", "Company", "dbo.MST_Company", "Company_ID", "Company_Description", "CompanyId"),
            new AnnouncementTargetDimension("REGION", "Region", "dbo.MST_Region", "Region_ID", "Region_Description", "RegionId"),
            new AnnouncementTargetDimension("BRANCH", "Branch", "dbo.MST_Branch", "Branch_ID", "Branch_Description", "BranchId"),
            new AnnouncementTargetDimension("PLANT", "Plant", "dbo.MST_Plant", "PlantID_ID", "PlantID_Description", "PlantId"),
            new AnnouncementTargetDimension("DIVISION", "Division", "dbo.MST_Division", "Division_ID", "Division_Description", "DivisionId"),
            new AnnouncementTargetDimension("DEPARTMENT", "Department", "dbo.MST_Department", "Department_ID", "Department_Description", "DepartmentId"),
            new AnnouncementTargetDimension("SUBDEPARTMENT", "Sub-Department", "dbo.MST_SubDepartment", "SubDepartment_ID", "SubDepartment_Description", "SubDepartmentId"),
            new AnnouncementTargetDimension("CATEGORY", "Category", "dbo.MST_Category", "Category_ID", "Category_Description", "CategoryId"),
            new AnnouncementTargetDimension("GRADE", "Grade", "dbo.MST_Grade", "Grade_ID", "Grade_Description", "GradeId"),
            new AnnouncementTargetDimension("DESIGNATION", "Designation", "dbo.MST_Designation", "Id", "Designation_Description", "Designation_ID")
        };

        public static AnnouncementTargetDimension Find(string code)
        {
            return All.FirstOrDefault(d => string.Equals(d.Code, code, StringComparison.OrdinalIgnoreCase));
        }
    }

    public class AnnouncementTargetCriteria
    {
        public AnnouncementTargetCriteria()
        {
            Selections = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Dimension code to selected master values. Values within a dimension are OR-ed; dimensions are AND-ed.</summary>
        public Dictionary<string, List<string>> Selections { get; private set; }

        public string ReportingManagerCode { get; set; }
        public bool IncludeIndirectReports { get; set; }
        public bool OnlineOnly { get; set; }
    }

    public class AnnouncementQuestionDraft
    {
        public AnnouncementQuestionDraft()
        {
            Options = new List<string>();
        }

        public string Text { get; set; }
        public string Type { get; set; }
        public bool Required { get; set; }
        public List<string> Options { get; set; }
    }

    public class AnnouncementDraft
    {
        public AnnouncementDraft()
        {
            Questions = new List<AnnouncementQuestionDraft>();
        }

        public string Title { get; set; }
        public string Body { get; set; }
        public string ItemType { get; set; }
        public bool IsMandatory { get; set; }
        public List<AnnouncementQuestionDraft> Questions { get; set; }
    }

    public class AnnouncementOptionItem
    {
        public int Id { get; set; }
        public string Text { get; set; }
    }

    public class AnnouncementQuestionItem
    {
        public AnnouncementQuestionItem()
        {
            Options = new List<AnnouncementOptionItem>();
        }

        public int Id { get; set; }
        public string Text { get; set; }
        public string Type { get; set; }
        public bool Required { get; set; }
        public List<AnnouncementOptionItem> Options { get; set; }
    }

    public class AnnouncementItem
    {
        public AnnouncementItem()
        {
            Questions = new List<AnnouncementQuestionItem>();
        }

        public int Id { get; set; }
        public string Title { get; set; }
        public string Body { get; set; }
        public string ItemType { get; set; }
        public bool IsMandatory { get; set; }
        public string Status { get; set; }
        public bool OnlineOnly { get; set; }
        public string TargetSummary { get; set; }
        public int RecipientCount { get; set; }
        public string CreatedBy { get; set; }
        public string CreatedByName { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime? ClosedOn { get; set; }
        public List<AnnouncementQuestionItem> Questions { get; set; }
    }

    public class AnnouncementAnswer
    {
        public int QuestionId { get; set; }
        public List<int> OptionIds { get; set; }
        public int? Rating { get; set; }
        public string Text { get; set; }
    }

    public class AnnouncementRepository
    {
        public const string ManagePermission = "Announcements.Manage";

        // Must stay above the 60-second client and server heartbeat interval.
        public const int OnlineWindowMinutes = 3;

        public const int SnoozeMinutes = 30;
        public const int MaxQuestions = 20;
        public const int MaxOptionsPerQuestion = 15;
        public const int MaxTextAnswerLength = 2000;
        private const int MaxReportingDepth = 15;

        private readonly string _connectionString;

        public AnnouncementRepository()
        {
            _connectionString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
        }

        // ------------------------------------------------------------------ Targeting

        public DataTable GetDimensionOptions(AnnouncementTargetDimension dimension)
        {
            string sql = string.Format(@"
                SELECT DISTINCT CAST({0} AS varchar(50)) AS Value, {1} AS Text
                FROM {2} WITH(NOLOCK)
                WHERE {0} IS NOT NULL AND {1} IS NOT NULL AND LTRIM(RTRIM({1})) <> ''
                ORDER BY Text", dimension.ValueColumn, dimension.TextColumn, dimension.MasterTable);

            return Fill(sql, null);
        }

        public DataTable PreviewRecipients(AnnouncementTargetCriteria criteria)
        {
            var parameters = new List<SqlParameter>();
            string withClause;
            string select = BuildTargetQuery(criteria, parameters, @"
                DISTINCT u.EmployeeCode,
                u.EmployeeName,
                d.Department_Description AS DepartmentName,
                desg.Designation_Description AS DesignationName,
                b.Branch_Description AS BranchName,
                u.ReportingManager", true, out withClause);

            return Fill(withClause + select + " ORDER BY u.EmployeeName", parameters);
        }

        /// <summary>
        /// Builds the recipient SELECT. When the audience walks the reporting line, the recursive CTE is
        /// returned separately in <paramref name="withClause"/> because it must start the statement.
        /// </summary>
        private static string BuildTargetQuery(AnnouncementTargetCriteria criteria, List<SqlParameter> parameters, string selectList, bool includeDisplayJoins, out string withClause)
        {
            var sql = new StringBuilder();
            bool hasManager = !string.IsNullOrWhiteSpace(criteria.ReportingManagerCode);
            withClause = string.Empty;

            if (hasManager && criteria.IncludeIndirectReports)
            {
                withClause = @"
                ;WITH Reportees AS (
                    SELECT EmployeeCode, 1 AS Depth
                    FROM dbo.MST_UserMaster
                    WHERE ReportingManagerCode = @ManagerCode
                    UNION ALL
                    SELECT c.EmployeeCode, r.Depth + 1
                    FROM dbo.MST_UserMaster c
                    INNER JOIN Reportees r ON c.ReportingManagerCode = r.EmployeeCode
                    WHERE r.Depth < @MaxDepth
                )";
                parameters.Add(new SqlParameter("@MaxDepth", SqlDbType.Int) { Value = MaxReportingDepth });
            }

            sql.Append(" SELECT ").Append(selectList).Append(@"
                FROM dbo.MST_UserMaster u WITH(NOLOCK)");

            if (includeDisplayJoins)
            {
                sql.Append(@"
                LEFT JOIN dbo.MST_Designation desg ON u.Designation_ID = desg.Id
                LEFT JOIN dbo.MST_Branch b ON u.BranchId = b.Branch_ID
                LEFT JOIN dbo.MST_Department d ON CAST(u.DepartmentId AS VARCHAR(50)) = d.Department_ID");
            }

            sql.Append(" WHERE u.EmployeeStatus = 'Active'");

            int dimensionIndex = 0;
            foreach (var selection in criteria.Selections)
            {
                var dimension = AnnouncementTargetDimension.Find(selection.Key);
                var values = (selection.Value ?? new List<string>())
                    .Where(v => !string.IsNullOrWhiteSpace(v))
                    .Select(v => v.Trim())
                    .Distinct()
                    .ToList();

                if (dimension == null || values.Count == 0) continue;

                var names = new List<string>();
                for (int i = 0; i < values.Count; i++)
                {
                    string name = "@d" + dimensionIndex + "_" + i;
                    names.Add(name);
                    parameters.Add(new SqlParameter(name, SqlDbType.VarChar, 50) { Value = values[i] });
                }

                sql.AppendFormat(" AND CAST(u.{0} AS varchar(50)) IN ({1})", dimension.UserColumn, string.Join(", ", names));
                dimensionIndex++;
            }

            if (hasManager)
            {
                parameters.Add(new SqlParameter("@ManagerCode", SqlDbType.VarChar, 50) { Value = criteria.ReportingManagerCode.Trim() });
                sql.Append(criteria.IncludeIndirectReports
                    ? " AND u.EmployeeCode IN (SELECT EmployeeCode FROM Reportees)"
                    : " AND u.ReportingManagerCode = @ManagerCode");
            }

            if (criteria.OnlineOnly)
            {
                parameters.Add(new SqlParameter("@OnlineWindowMinutes", SqlDbType.Int) { Value = OnlineWindowMinutes });
                sql.Append(@"
                AND EXISTS (
                    SELECT 1 FROM dbo.ActiveUserSession s WITH(NOLOCK)
                    WHERE s.EmployeeCode = u.EmployeeCode
                      AND s.IsActive = 1
                      AND COALESCE(s.LastHeartbeat, s.LoginTime) >= DATEADD(MINUTE, -@OnlineWindowMinutes, GETDATE()))");
            }

            return sql.ToString();
        }

        // ------------------------------------------------------------------ Publish / admin

        /// <summary>
        /// Saves the item, its questions, and the recipient list resolved at this moment, in one transaction.
        /// Returns the new AnnouncementId, or throws when no recipient matches.
        /// </summary>
        public int Publish(AnnouncementDraft draft, AnnouncementTargetCriteria criteria, string targetSummary, string createdBy, string createdByName)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        int announcementId;
                        using (var cmd = new SqlCommand(@"
                            INSERT INTO dbo.ANN_Announcement
                                (Title, Body, ItemType, IsMandatory, Status, OnlineOnly, TargetSummary, CreatedBy, CreatedByName)
                            VALUES
                                (@Title, @Body, @ItemType, @IsMandatory, 'PUBLISHED', @OnlineOnly, @TargetSummary, @CreatedBy, @CreatedByName);
                            SELECT CAST(SCOPE_IDENTITY() AS int);", conn, tx))
                        {
                            cmd.Parameters.Add("@Title", SqlDbType.NVarChar, 200).Value = draft.Title;
                            cmd.Parameters.Add("@Body", SqlDbType.NVarChar, 4000).Value = draft.Body ?? string.Empty;
                            cmd.Parameters.Add("@ItemType", SqlDbType.VarChar, 20).Value = draft.ItemType;
                            cmd.Parameters.Add("@IsMandatory", SqlDbType.Bit).Value = draft.IsMandatory;
                            cmd.Parameters.Add("@OnlineOnly", SqlDbType.Bit).Value = criteria.OnlineOnly;
                            cmd.Parameters.Add("@TargetSummary", SqlDbType.NVarChar, 2000).Value = Truncate(targetSummary, 2000) ?? (object)DBNull.Value;
                            cmd.Parameters.Add("@CreatedBy", SqlDbType.VarChar, 50).Value = createdBy;
                            cmd.Parameters.Add("@CreatedByName", SqlDbType.NVarChar, 100).Value = (object)Truncate(createdByName, 100) ?? DBNull.Value;
                            announcementId = (int)cmd.ExecuteScalar();
                        }

                        if (draft.ItemType == AnnouncementTypes.Survey)
                        {
                            for (int q = 0; q < draft.Questions.Count; q++)
                            {
                                var question = draft.Questions[q];
                                int questionId;
                                using (var cmd = new SqlCommand(@"
                                    INSERT INTO dbo.ANN_Question (AnnouncementId, SortOrder, QuestionText, QuestionType, IsRequired)
                                    VALUES (@AnnouncementId, @SortOrder, @Text, @Type, @Required);
                                    SELECT CAST(SCOPE_IDENTITY() AS int);", conn, tx))
                                {
                                    cmd.Parameters.Add("@AnnouncementId", SqlDbType.Int).Value = announcementId;
                                    cmd.Parameters.Add("@SortOrder", SqlDbType.Int).Value = q + 1;
                                    cmd.Parameters.Add("@Text", SqlDbType.NVarChar, 500).Value = question.Text;
                                    cmd.Parameters.Add("@Type", SqlDbType.VarChar, 10).Value = question.Type;
                                    cmd.Parameters.Add("@Required", SqlDbType.Bit).Value = question.Required;
                                    questionId = (int)cmd.ExecuteScalar();
                                }

                                if (!AnnouncementQuestionTypes.HasOptions(question.Type)) continue;

                                for (int o = 0; o < question.Options.Count; o++)
                                {
                                    using (var cmd = new SqlCommand(@"
                                        INSERT INTO dbo.ANN_QuestionOption (QuestionId, SortOrder, OptionText)
                                        VALUES (@QuestionId, @SortOrder, @Text);", conn, tx))
                                    {
                                        cmd.Parameters.Add("@QuestionId", SqlDbType.Int).Value = questionId;
                                        cmd.Parameters.Add("@SortOrder", SqlDbType.Int).Value = o + 1;
                                        cmd.Parameters.Add("@Text", SqlDbType.NVarChar, 200).Value = question.Options[o];
                                        cmd.ExecuteNonQuery();
                                    }
                                }
                            }
                        }

                        var targetParameters = new List<SqlParameter>();
                        string withClause;
                        string targetSelect = BuildTargetQuery(criteria, targetParameters, "DISTINCT u.EmployeeCode", false, out withClause);

                        string insertSql = withClause
                            + " INSERT INTO dbo.ANN_Recipient (AnnouncementId, EmployeeCode)"
                            + " SELECT @AnnouncementId, x.EmployeeCode FROM (" + targetSelect + ") x;"
                            + " SELECT @@ROWCOUNT;";

                        int recipientCount;
                        using (var cmd = new SqlCommand(insertSql, conn, tx))
                        {
                            cmd.Parameters.AddRange(targetParameters.ToArray());
                            cmd.Parameters.Add("@AnnouncementId", SqlDbType.Int).Value = announcementId;
                            cmd.CommandTimeout = 120;
                            recipientCount = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        if (recipientCount == 0)
                            throw new InvalidOperationException("No active user matches the selected audience. Nothing was published.");

                        using (var cmd = new SqlCommand("UPDATE dbo.ANN_Announcement SET RecipientCount = @Count WHERE AnnouncementId = @Id", conn, tx))
                        {
                            cmd.Parameters.Add("@Count", SqlDbType.Int).Value = recipientCount;
                            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = announcementId;
                            cmd.ExecuteNonQuery();
                        }

                        tx.Commit();
                        return announcementId;
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        public DataTable GetAnnouncements()
        {
            return Fill(@"
                SELECT a.AnnouncementId, a.Title, a.ItemType, a.IsMandatory, a.Status, a.OnlineOnly,
                       a.TargetSummary, a.RecipientCount, a.CreatedBy, a.CreatedByName, a.CreatedOn, a.ClosedOn,
                       ISNULL(r.SeenCount, 0) AS SeenCount,
                       ISNULL(r.CompletedCount, 0) AS CompletedCount
                FROM dbo.ANN_Announcement a WITH(NOLOCK)
                OUTER APPLY (
                    SELECT SUM(CASE WHEN FirstShownOn IS NOT NULL THEN 1 ELSE 0 END) AS SeenCount,
                           SUM(CASE WHEN CompletedOn IS NOT NULL THEN 1 ELSE 0 END) AS CompletedCount
                    FROM dbo.ANN_Recipient WITH(NOLOCK)
                    WHERE AnnouncementId = a.AnnouncementId
                ) r
                ORDER BY a.AnnouncementId DESC", null);
        }

        public bool Close(int announcementId, string closedBy)
        {
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(@"
                UPDATE dbo.ANN_Announcement
                SET Status = 'CLOSED', ClosedBy = @ClosedBy, ClosedOn = GETDATE()
                WHERE AnnouncementId = @Id AND Status = 'PUBLISHED'", conn))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = announcementId;
                cmd.Parameters.Add("@ClosedBy", SqlDbType.VarChar, 50).Value = closedBy;
                conn.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        public AnnouncementItem GetAnnouncement(int announcementId)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                return LoadAnnouncement(conn, null, announcementId);
            }
        }

        // ------------------------------------------------------------------ Recipient side

        /// <summary>
        /// Returns the next item the employee still has to act on and records that it was shown.
        /// Mandatory items come first, then oldest first.
        /// </summary>
        public AnnouncementItem GetNextPending(string employeeCode, out int pendingCount)
        {
            pendingCount = 0;
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                int announcementId = 0;
                using (var cmd = new SqlCommand(@"
                    SELECT TOP 1 a.AnnouncementId, COUNT(*) OVER () AS PendingCount
                    FROM dbo.ANN_Recipient r WITH(NOLOCK)
                    INNER JOIN dbo.ANN_Announcement a WITH(NOLOCK) ON a.AnnouncementId = r.AnnouncementId
                    WHERE r.EmployeeCode = @EmployeeCode
                      AND r.CompletedOn IS NULL
                      AND a.Status = 'PUBLISHED'
                      AND (a.IsMandatory = 1 OR r.SnoozedUntil IS NULL OR r.SnoozedUntil <= GETDATE())
                    ORDER BY a.IsMandatory DESC, a.AnnouncementId ASC", conn))
                {
                    cmd.Parameters.Add("@EmployeeCode", SqlDbType.VarChar, 50).Value = employeeCode;
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            announcementId = reader.GetInt32(0);
                            pendingCount = reader.GetInt32(1);
                        }
                    }
                }

                if (announcementId == 0) return null;

                using (var cmd = new SqlCommand(@"
                    UPDATE dbo.ANN_Recipient
                    SET FirstShownOn = ISNULL(FirstShownOn, GETDATE()),
                        LastShownOn = GETDATE(),
                        ShowCount = ShowCount + 1
                    WHERE AnnouncementId = @Id AND EmployeeCode = @EmployeeCode", conn))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = announcementId;
                    cmd.Parameters.Add("@EmployeeCode", SqlDbType.VarChar, 50).Value = employeeCode;
                    cmd.ExecuteNonQuery();
                }

                return LoadAnnouncement(conn, null, announcementId);
            }
        }

        public bool Acknowledge(int announcementId, string employeeCode)
        {
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(@"
                UPDATE r
                SET CompletedOn = GETDATE(), SnoozedUntil = NULL
                FROM dbo.ANN_Recipient r
                INNER JOIN dbo.ANN_Announcement a ON a.AnnouncementId = r.AnnouncementId
                WHERE r.AnnouncementId = @Id
                  AND r.EmployeeCode = @EmployeeCode
                  AND r.CompletedOn IS NULL
                  AND a.Status = 'PUBLISHED'
                  AND a.ItemType = 'ANNOUNCEMENT'", conn))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = announcementId;
                cmd.Parameters.Add("@EmployeeCode", SqlDbType.VarChar, 50).Value = employeeCode;
                conn.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        public bool Snooze(int announcementId, string employeeCode)
        {
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(@"
                UPDATE r
                SET SnoozedUntil = DATEADD(MINUTE, @Minutes, GETDATE())
                FROM dbo.ANN_Recipient r
                INNER JOIN dbo.ANN_Announcement a ON a.AnnouncementId = r.AnnouncementId
                WHERE r.AnnouncementId = @Id
                  AND r.EmployeeCode = @EmployeeCode
                  AND r.CompletedOn IS NULL
                  AND a.Status = 'PUBLISHED'
                  AND a.IsMandatory = 0", conn))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = announcementId;
                cmd.Parameters.Add("@EmployeeCode", SqlDbType.VarChar, 50).Value = employeeCode;
                cmd.Parameters.Add("@Minutes", SqlDbType.Int).Value = SnoozeMinutes;
                conn.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        /// <summary>
        /// Validates the answers against the stored questions and saves them with the completion stamp.
        /// Returns null on success, otherwise a message safe to show to the user.
        /// </summary>
        public string SubmitSurvey(int announcementId, string employeeCode, IList<AnnouncementAnswer> answers)
        {
            answers = answers ?? new List<AnnouncementAnswer>();

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        int recipientId = 0;
                        using (var cmd = new SqlCommand(@"
                            SELECT r.RecipientId
                            FROM dbo.ANN_Recipient r WITH(UPDLOCK, HOLDLOCK)
                            INNER JOIN dbo.ANN_Announcement a ON a.AnnouncementId = r.AnnouncementId
                            WHERE r.AnnouncementId = @Id
                              AND r.EmployeeCode = @EmployeeCode
                              AND r.CompletedOn IS NULL
                              AND a.Status = 'PUBLISHED'
                              AND a.ItemType = 'SURVEY'", conn, tx))
                        {
                            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = announcementId;
                            cmd.Parameters.Add("@EmployeeCode", SqlDbType.VarChar, 50).Value = employeeCode;
                            object result = cmd.ExecuteScalar();
                            if (result != null) recipientId = (int)result;
                        }

                        if (recipientId == 0)
                        {
                            tx.Rollback();
                            return "This survey is no longer open for you, or it was already submitted.";
                        }

                        var survey = LoadAnnouncement(conn, tx, announcementId);
                        var rows = new List<Tuple<int, int?, int?, string>>();

                        foreach (var question in survey.Questions)
                        {
                            var answer = answers.FirstOrDefault(a => a.QuestionId == question.Id);
                            var validOptionIds = new HashSet<int>(question.Options.Select(o => o.Id));

                            switch (question.Type)
                            {
                                case AnnouncementQuestionTypes.Single:
                                case AnnouncementQuestionTypes.Multi:
                                    var picked = (answer != null && answer.OptionIds != null ? answer.OptionIds : new List<int>())
                                        .Distinct().ToList();
                                    if (picked.Any(id => !validOptionIds.Contains(id)))
                                        return Abort(tx, "An answer contained an option that does not belong to the question.");
                                    if (question.Type == AnnouncementQuestionTypes.Single && picked.Count > 1)
                                        return Abort(tx, "Only one choice is allowed for: " + question.Text);
                                    if (question.Required && picked.Count == 0)
                                        return Abort(tx, "Please answer: " + question.Text);
                                    rows.AddRange(picked.Select(id => Tuple.Create(question.Id, (int?)id, (int?)null, (string)null)));
                                    break;

                                case AnnouncementQuestionTypes.Rating:
                                    int? rating = answer != null ? answer.Rating : null;
                                    if (rating.HasValue && (rating < 1 || rating > 5))
                                        return Abort(tx, "Ratings must be between 1 and 5.");
                                    if (question.Required && !rating.HasValue)
                                        return Abort(tx, "Please answer: " + question.Text);
                                    if (rating.HasValue)
                                        rows.Add(Tuple.Create(question.Id, (int?)null, rating, (string)null));
                                    break;

                                case AnnouncementQuestionTypes.Text:
                                    string text = answer != null && answer.Text != null ? answer.Text.Trim() : string.Empty;
                                    if (text.Length > MaxTextAnswerLength)
                                        return Abort(tx, "Answers can be at most " + MaxTextAnswerLength + " characters.");
                                    if (question.Required && text.Length == 0)
                                        return Abort(tx, "Please answer: " + question.Text);
                                    if (text.Length > 0)
                                        rows.Add(Tuple.Create(question.Id, (int?)null, (int?)null, text));
                                    break;
                            }
                        }

                        foreach (var row in rows)
                        {
                            using (var cmd = new SqlCommand(@"
                                INSERT INTO dbo.ANN_Response (RecipientId, QuestionId, OptionId, RatingValue, AnswerText)
                                VALUES (@RecipientId, @QuestionId, @OptionId, @Rating, @Text);", conn, tx))
                            {
                                cmd.Parameters.Add("@RecipientId", SqlDbType.Int).Value = recipientId;
                                cmd.Parameters.Add("@QuestionId", SqlDbType.Int).Value = row.Item1;
                                cmd.Parameters.Add("@OptionId", SqlDbType.Int).Value = (object)row.Item2 ?? DBNull.Value;
                                cmd.Parameters.Add("@Rating", SqlDbType.TinyInt).Value = row.Item3.HasValue ? (object)(byte)row.Item3.Value : DBNull.Value;
                                cmd.Parameters.Add("@Text", SqlDbType.NVarChar, MaxTextAnswerLength).Value = (object)row.Item4 ?? DBNull.Value;
                                cmd.ExecuteNonQuery();
                            }
                        }

                        using (var cmd = new SqlCommand(
                            "UPDATE dbo.ANN_Recipient SET CompletedOn = GETDATE(), SnoozedUntil = NULL WHERE RecipientId = @RecipientId", conn, tx))
                        {
                            cmd.Parameters.Add("@RecipientId", SqlDbType.Int).Value = recipientId;
                            cmd.ExecuteNonQuery();
                        }

                        tx.Commit();
                        return null;
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        // ------------------------------------------------------------------ Results

        public DataTable GetRecipients(int announcementId)
        {
            return Fill(@"
                SELECT r.EmployeeCode, u.EmployeeName,
                       d.Department_Description AS DepartmentName,
                       desg.Designation_Description AS DesignationName,
                       b.Branch_Description AS BranchName,
                       r.FirstShownOn, r.LastShownOn, r.ShowCount, r.SnoozedUntil, r.CompletedOn,
                       CASE WHEN r.CompletedOn IS NOT NULL THEN 'Completed'
                            WHEN r.FirstShownOn IS NOT NULL THEN 'Seen'
                            ELSE 'Not seen' END AS DeliveryStatus
                FROM dbo.ANN_Recipient r WITH(NOLOCK)
                LEFT JOIN dbo.MST_UserMaster u ON u.EmployeeCode = r.EmployeeCode
                LEFT JOIN dbo.MST_Designation desg ON u.Designation_ID = desg.Id
                LEFT JOIN dbo.MST_Branch b ON u.BranchId = b.Branch_ID
                LEFT JOIN dbo.MST_Department d ON CAST(u.DepartmentId AS VARCHAR(50)) = d.Department_ID
                WHERE r.AnnouncementId = @Id
                ORDER BY CASE WHEN r.CompletedOn IS NULL THEN 1 ELSE 0 END, r.CompletedOn DESC, u.EmployeeName",
                new List<SqlParameter> { new SqlParameter("@Id", SqlDbType.Int) { Value = announcementId } });
        }

        public DataTable GetOptionTallies(int announcementId)
        {
            return Fill(@"
                SELECT q.QuestionId, o.OptionId, o.OptionText, o.SortOrder, COUNT(resp.ResponseId) AS Votes
                FROM dbo.ANN_Question q WITH(NOLOCK)
                INNER JOIN dbo.ANN_QuestionOption o WITH(NOLOCK) ON o.QuestionId = q.QuestionId
                LEFT JOIN dbo.ANN_Response resp WITH(NOLOCK) ON resp.OptionId = o.OptionId
                WHERE q.AnnouncementId = @Id
                GROUP BY q.QuestionId, o.OptionId, o.OptionText, o.SortOrder
                ORDER BY q.QuestionId, o.SortOrder",
                new List<SqlParameter> { new SqlParameter("@Id", SqlDbType.Int) { Value = announcementId } });
        }

        public DataTable GetRatingTallies(int announcementId)
        {
            return Fill(@"
                SELECT q.QuestionId, resp.RatingValue, COUNT(*) AS Votes
                FROM dbo.ANN_Question q WITH(NOLOCK)
                INNER JOIN dbo.ANN_Response resp WITH(NOLOCK) ON resp.QuestionId = q.QuestionId
                WHERE q.AnnouncementId = @Id AND resp.RatingValue IS NOT NULL
                GROUP BY q.QuestionId, resp.RatingValue",
                new List<SqlParameter> { new SqlParameter("@Id", SqlDbType.Int) { Value = announcementId } });
        }

        /// <summary>One row per answer (option, rating, or text) with the respondent, for text listings and export.</summary>
        public DataTable GetResponseDetails(int announcementId)
        {
            return Fill(@"
                SELECT q.SortOrder AS QuestionNo, q.QuestionId, q.QuestionText, q.QuestionType,
                       r.EmployeeCode, u.EmployeeName,
                       COALESCE(o.OptionText, CAST(resp.RatingValue AS nvarchar(10)), resp.AnswerText) AS Answer,
                       resp.CreatedOn AS AnsweredOn
                FROM dbo.ANN_Response resp WITH(NOLOCK)
                INNER JOIN dbo.ANN_Recipient r WITH(NOLOCK) ON r.RecipientId = resp.RecipientId
                INNER JOIN dbo.ANN_Question q WITH(NOLOCK) ON q.QuestionId = resp.QuestionId
                LEFT JOIN dbo.ANN_QuestionOption o WITH(NOLOCK) ON o.OptionId = resp.OptionId
                LEFT JOIN dbo.MST_UserMaster u ON u.EmployeeCode = r.EmployeeCode
                WHERE r.AnnouncementId = @Id
                ORDER BY q.SortOrder, u.EmployeeName, o.SortOrder",
                new List<SqlParameter> { new SqlParameter("@Id", SqlDbType.Int) { Value = announcementId } });
        }

        // ------------------------------------------------------------------ Helpers

        private static AnnouncementItem LoadAnnouncement(SqlConnection conn, SqlTransaction tx, int announcementId)
        {
            AnnouncementItem item = null;
            using (var cmd = new SqlCommand(@"
                SELECT AnnouncementId, Title, Body, ItemType, IsMandatory, Status, OnlineOnly, TargetSummary,
                       RecipientCount, CreatedBy, CreatedByName, CreatedOn, ClosedOn
                FROM dbo.ANN_Announcement WHERE AnnouncementId = @Id;

                SELECT QuestionId, QuestionText, QuestionType, IsRequired
                FROM dbo.ANN_Question WHERE AnnouncementId = @Id ORDER BY SortOrder;

                SELECT o.OptionId, o.QuestionId, o.OptionText
                FROM dbo.ANN_QuestionOption o
                INNER JOIN dbo.ANN_Question q ON q.QuestionId = o.QuestionId
                WHERE q.AnnouncementId = @Id
                ORDER BY o.QuestionId, o.SortOrder;", conn, tx))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = announcementId;
                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return null;

                    item = new AnnouncementItem
                    {
                        Id = reader.GetInt32(0),
                        Title = reader.GetString(1),
                        Body = reader.GetString(2),
                        ItemType = reader.GetString(3),
                        IsMandatory = reader.GetBoolean(4),
                        Status = reader.GetString(5),
                        OnlineOnly = reader.GetBoolean(6),
                        TargetSummary = reader.IsDBNull(7) ? null : reader.GetString(7),
                        RecipientCount = reader.GetInt32(8),
                        CreatedBy = reader.GetString(9),
                        CreatedByName = reader.IsDBNull(10) ? null : reader.GetString(10),
                        CreatedOn = reader.GetDateTime(11),
                        ClosedOn = reader.IsDBNull(12) ? (DateTime?)null : reader.GetDateTime(12)
                    };

                    reader.NextResult();
                    var byId = new Dictionary<int, AnnouncementQuestionItem>();
                    while (reader.Read())
                    {
                        var question = new AnnouncementQuestionItem
                        {
                            Id = reader.GetInt32(0),
                            Text = reader.GetString(1),
                            Type = reader.GetString(2),
                            Required = reader.GetBoolean(3)
                        };
                        item.Questions.Add(question);
                        byId[question.Id] = question;
                    }

                    reader.NextResult();
                    while (reader.Read())
                    {
                        AnnouncementQuestionItem question;
                        if (byId.TryGetValue(reader.GetInt32(1), out question))
                            question.Options.Add(new AnnouncementOptionItem { Id = reader.GetInt32(0), Text = reader.GetString(2) });
                    }
                }
            }
            return item;
        }

        private static string Abort(SqlTransaction tx, string message)
        {
            tx.Rollback();
            return message;
        }

        private static string Truncate(string value, int max)
        {
            if (value == null) return null;
            return value.Length <= max ? value : value.Substring(0, max);
        }

        private DataTable Fill(string sql, List<SqlParameter> parameters)
        {
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                if (parameters != null) cmd.Parameters.AddRange(parameters.ToArray());
                cmd.CommandTimeout = 120;
                var table = new DataTable();
                using (var adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(table);
                }
                return table;
            }
        }
    }
}
