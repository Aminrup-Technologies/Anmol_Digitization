// ========================================================================
// When: 2026-12-28
// What: Raises SKU and tare weight requests from the QA forms, and applies an
//       approved one to dbo.MST_Brand_SKU.
// Why:  QA users could not submit when a SKU or its tare weight was missing.
//       The ticket is an ordinary ITSM ticket of type MD created by
//       TicketService; the request details are saved in the same transaction.
// Master write: only through dbo.usp_ApplyApprovedSkuRequest, inside the
//       ApproveTicket transaction. This is the one exception to "ITSM does
//       not write dbo masters" (requester decision, 2026-12-28).
// Trust: names, SKU and current tare are read here from the master tables;
//       only IDs and the typed values come from the browser. The requester is
//       the signed-in employee passed by the handler.
// Language level: C# 5 compatible.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class SkuRequestInput
    {
        public string Kind { get; set; }
        public string SourcePage { get; set; }
        public int PlantId { get; set; }
        public int LineId { get; set; }
        public int ProductCategoryId { get; set; }
        public int BrandId { get; set; }

        /// <summary>MST_Brand_SKU.SKUId, for a tare weight request.</summary>
        public string SkuId { get; set; }

        /// <summary>For a new SKU.</summary>
        public string SkuName { get; set; }

        public string TareWeight { get; set; }
        public string Orientation { get; set; }
        public string Reason { get; set; }
    }

    public sealed class OpenSkuRequest
    {
        public int TicketId { get; set; }
        public string TicketNumber { get; set; }
        public string Kind { get; set; }
        public string TargetSkuId { get; set; }
        public string SkuName { get; set; }
        public decimal NewTareWeight { get; set; }
        public string RequestedBy { get; set; }
        public DateTime RequestedOn { get; set; }
        public string WaitingFor { get; set; }
    }

    /// <summary>What the popup shows before the user types anything.</summary>
    public sealed class SkuRequestInfo
    {
        public SkuRequestInfo()
        {
            OpenRequests = new List<OpenSkuRequest>();
            ExistingSkus = new List<ExistingSku>();
        }

        /// <summary>Null when a request can be raised for this selection.</summary>
        public string Refusal { get; set; }

        public string PlantName { get; set; }
        public string LineName { get; set; }
        public string ProductCategoryName { get; set; }
        public string BrandName { get; set; }
        public string SkuName { get; set; }
        public decimal? CurrentTare { get; set; }
        public List<OpenSkuRequest> OpenRequests { get; private set; }

        /// <summary>Active SKUs already on this brand record.</summary>
        public List<ExistingSku> ExistingSkus { get; private set; }
    }

    public sealed class ExistingSku
    {
        public string SkuId { get; set; }
        public string SkuName { get; set; }
        public string Tare { get; set; }
    }

    public sealed class SkuRequestResult
    {
        public bool Success { get; set; }
        public string Error { get; set; }
        public int TicketId { get; set; }
        public string TicketNumber { get; set; }

        public static SkuRequestResult Fail(string error)
        {
            return new SkuRequestResult { Success = false, Error = error };
        }
    }

    public sealed class SkuRequestService
    {
        private const string NotInstalledMessage =
            "SKU requests are not available yet. Please contact an ITSM administrator.";

        private const string NotSetUpMessage =
            "SKU requests are not set up correctly in ITSM. Please contact an ITSM administrator.";

        public SkuRequestInfo Describe(string requesterCode, SkuRequestInput input)
        {
            var info = new SkuRequestInfo();
            using (var context = new ItsmDbContext())
            {
                if (!MasterDataApprovalAccess.IsInstalled(context))
                {
                    info.Refusal = NotInstalledMessage;
                    return info;
                }

                string error;
                var selection = LoadSelection(context, input, out error);
                if (selection == null)
                {
                    info.Refusal = error;
                    return info;
                }

                info.PlantName = selection.PlantName;
                info.LineName = selection.LineName;
                info.ProductCategoryName = selection.CategoryName;
                info.BrandName = selection.BrandName;
                info.OpenRequests.AddRange(LoadOpenRequests(context, input.BrandId));
                if (input.Kind == SkuRequestRules.KindNewSku)
                {
                    info.ExistingSkus.AddRange(LoadExistingSkus(context, input.BrandId));
                }

                if (input.Kind == SkuRequestRules.KindTareCorrection)
                {
                    var sku = LoadSku(context, input.BrandId, input.SkuId);
                    if (sku == null)
                    {
                        info.Refusal = "Select an active SKU first.";
                        return info;
                    }

                    info.SkuName = sku.SKU_name;
                    info.CurrentTare = SkuRequestRules.ReadMasterWeight(sku.SKU_details1);
                }

                info.Refusal = RouteRefusal(context, requesterCode);
                return info;
            }
        }

        public SkuRequestResult Submit(string requesterCode, SkuRequestInput input)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(requesterCode);
            if (code == null)
            {
                return SkuRequestResult.Fail("Your employee code was not found. Please sign in again.");
            }

            if (input == null || !SkuRequestRules.IsKnownKind(input.Kind))
            {
                return SkuRequestResult.Fail("The request could not be read. Close this window and try again.");
            }

            decimal tare;
            string error;
            if (!SkuRequestRules.TryParseTare(input.TareWeight, out tare, out error))
            {
                return SkuRequestResult.Fail(error);
            }

            error = SkuRequestRules.OptionalTextError(input.Orientation, SkuRequestRules.OrientationMax, "Orientation")
                ?? SkuRequestRules.OptionalTextError(input.Reason, SkuRequestRules.ReasonMax, "Reason");
            if (error != null)
            {
                return SkuRequestResult.Fail(error);
            }

            var details = new SkuMasterRequest
            {
                RequestKind = input.Kind,
                SourcePage = Clip(input.SourcePage, 100) ?? "Unknown",
                PlantId = input.PlantId,
                LineId = input.LineId,
                ProductCategoryId = input.ProductCategoryId,
                BrandId = input.BrandId,
                NewTareWeight = tare,
                Reason = Clip(input.Reason, SkuRequestRules.ReasonMax),
                RequestedByCode = code
            };

            TicketFields fields;
            string nearMatchNote = null;
            using (var context = new ItsmDbContext())
            {
                if (!MasterDataApprovalAccess.IsInstalled(context))
                {
                    return SkuRequestResult.Fail(NotInstalledMessage);
                }

                var selection = LoadSelection(context, input, out error);
                if (selection == null)
                {
                    return SkuRequestResult.Fail(error);
                }

                details.PlantName = Clip(selection.PlantName, 255);
                details.LineName = Clip(selection.LineName, 255);
                details.ProductCategoryName = Clip(selection.CategoryName, 255);
                details.BrandName = Clip(selection.BrandName, 255);

                error = input.Kind == SkuRequestRules.KindNewSku
                    ? FillNewSku(input, details)
                    : FillTareCorrection(context, input, details);
                error = error ?? DuplicateError(context, details);
                if (error != null)
                {
                    return SkuRequestResult.Fail(error);
                }

                if (details.RequestKind == SkuRequestRules.KindNewSku && details.SkuWeight.HasValue)
                {
                    nearMatchNote = NearMatchNote(context, details.BrandId, details.SkuWeight.Value);
                }

                fields = LoadTicketFields(context, code);
                if (fields == null)
                {
                    return SkuRequestResult.Fail(NotSetUpMessage);
                }
            }

            try
            {
                var ticketId = new TicketService().CreateMasterDataTicket(
                    code,
                    fields.RequestTypeId,
                    SkuRequestRules.Title(details.RequestKind, details.SkuName, details.BrandName),
                    Description(details, nearMatchNote),
                    fields.CategoryId,
                    fields.SubCategoryId,
                    fields.ImpactId,
                    fields.UrgencyId,
                    fields.ServiceBranchId,
                    (context, ticket) => SaveDetails(context, ticket, details));

                using (var context = new ItsmDbContext())
                {
                    return new SkuRequestResult
                    {
                        Success = true,
                        TicketId = ticketId,
                        TicketNumber = context.Tickets.AsNoTracking()
                            .Where(t => t.Id == ticketId)
                            .Select(t => t.TicketNumber)
                            .FirstOrDefault()
                    };
                }
            }
            catch (InvalidOperationException ex)
            {
                // Planner refusals (approval route, routing) and the duplicate
                // recheck carry user-facing text. Nothing was saved.
                System.Diagnostics.Trace.TraceWarning("SKU request refused: " + ex.Message);
                return SkuRequestResult.Fail(ex.Message);
            }
        }

        /// <summary>The request saved with this ticket, or null for every other ticket.</summary>
        internal static SkuMasterRequest Find(ItsmDbContext context, int ticketId)
        {
            return MasterDataApprovalAccess.IsInstalled(context)
                ? context.SkuMasterRequests.FirstOrDefault(r => r.TicketId == ticketId)
                : null;
        }

        /// <summary>
        /// Final approval: changes the SKU master inside the caller's
        /// transaction. The approval rows must already be saved, because the
        /// procedure checks them. On an error the caller must roll back.
        /// </summary>
        internal static string Apply(
            ItsmDbContext context, SkuMasterRequest request, string approverCode, out string appliedText)
        {
            appliedText = null;
            var row = context.Database.SqlQuery<ApplyRow>(
                "EXEC dbo.usp_ApplyApprovedSkuRequest @TicketId, @ApproverCode",
                new SqlParameter("@TicketId", SqlDbType.Int) { Value = request.TicketId },
                new SqlParameter("@ApproverCode", SqlDbType.VarChar, 50) { Value = approverCode })
                .ToList()
                .FirstOrDefault();
            if (row == null)
            {
                return "The SKU master did not confirm the change. The approval was not saved.";
            }

            if (row.ResultCode != 0)
            {
                return row.Message + " The approval was not saved.";
            }

            appliedText = SkuRequestRules.AppliedText(
                request.RequestKind, request.SkuName, request.BrandName, row.SkuId,
                request.OldTareWeight, request.NewTareWeight);
            return null;
        }

        // ── Request details ───────────────────────────────────────────────

        private static string FillNewSku(SkuRequestInput input, SkuMasterRequest details)
        {
            decimal weight;
            string skuName;
            string error;
            if (!SkuRequestRules.TryParseSkuWeight(input.SkuName, out weight, out skuName, out error))
            {
                return error;
            }

            details.SkuName = skuName;
            details.SkuWeight = weight;
            details.SkuOrientation = Clip(input.Orientation, SkuRequestRules.OrientationMax);
            return SkuRequestRules.TareLighterThanPackError(details.NewTareWeight, weight);
        }

        private static string FillTareCorrection(
            ItsmDbContext context, SkuRequestInput input, SkuMasterRequest details)
        {
            var sku = LoadSku(context, input.BrandId, input.SkuId);
            if (sku == null)
            {
                return "Select an active SKU first.";
            }

            details.TargetSkuId = sku.SKUId;
            details.SkuName = sku.SKU_name;
            // Rounded as SQL Server rounds it, because the procedure compares the two on approval.
            details.OldTareWeight = decimal.Round(
                SkuRequestRules.ReadMasterWeight(sku.SKU_details1), 2, MidpointRounding.AwayFromZero);
            if (details.OldTareWeight == details.NewTareWeight)
            {
                return "The SKU master already has a tare weight of " + SkuRequestRules.Grams(details.NewTareWeight) + ".";
            }

            decimal packWeight;
            if (!SkuRequestRules.TryReadPackWeight(sku.SKU_name, out packWeight))
            {
                return "The SKU weight could not be read, so the tare weight cannot be checked.";
            }

            return SkuRequestRules.TareLighterThanPackError(details.NewTareWeight, packWeight);
        }

        /// <summary>
        /// Runs inside the ticket transaction. The lock makes two people who
        /// ask for the same SKU at the same moment wait for each other.
        /// </summary>
        private static void SaveDetails(ItsmDbContext context, Ticket ticket, SkuMasterRequest details)
        {
            var locked = context.Database.SqlQuery<int>(
                "DECLARE @r int; EXEC @r = sys.sp_getapplock @Resource = @name, @LockMode = 'Exclusive', "
                + "@LockOwner = 'Transaction', @LockTimeout = 15000; SELECT @r;",
                new SqlParameter("@name", SqlDbType.NVarChar, 255) { Value = SkuRequestRules.LockName })
                .ToList()
                .First();
            if (locked < 0)
            {
                throw new InvalidOperationException("The SKU master is busy. Please try again.");
            }

            var error = DuplicateError(context, details);
            if (error != null)
            {
                throw new InvalidOperationException(error);
            }

            details.TicketId = ticket.Id;
            details.RequestedOn = ticket.CreatedOn;
            context.SkuMasterRequests.Add(details);
            context.SaveChanges();
        }

        private static string DuplicateError(ItsmDbContext context, SkuMasterRequest details)
        {
            var brandId = details.BrandId;
            var open = OpenRequests(context, brandId);
            if (details.RequestKind == SkuRequestRules.KindTareCorrection)
            {
                var skuId = details.TargetSkuId;
                var waiting = open.Where(r => r.TargetSkuId == skuId)
                    .Select(r => r.Ticket.TicketNumber).FirstOrDefault();
                return waiting == null
                    ? null
                    : "Request " + waiting + " for the tare weight of this SKU is already waiting for approval.";
            }

            var weight = details.SkuWeight;
            var exists = context.Database.SqlQuery<int>(
                "SELECT COUNT(*) FROM dbo.MST_Brand_SKU WHERE brand_id = @brand AND ViewMode = 1 "
                + "AND TRY_CONVERT(decimal(18,4), SKU_name) = @weight",
                new SqlParameter("@brand", SqlDbType.Int) { Value = brandId },
                new SqlParameter("@weight", SqlDbType.Decimal) { Precision = 18, Scale = 4, Value = weight.Value })
                .ToList()
                .First() > 0;
            if (exists)
            {
                return "SKU " + details.SkuName + " g already exists for this brand. Close this window and select it in the SKU list.";
            }

            var pending = open.Where(r => r.SkuWeight == weight)
                .Select(r => r.Ticket.TicketNumber).FirstOrDefault();
            return pending == null
                ? null
                : "Request " + pending + " for SKU " + details.SkuName + " g is already waiting for approval.";
        }

        private static IQueryable<SkuMasterRequest> OpenRequests(ItsmDbContext context, int brandId)
        {
            return context.SkuMasterRequests.AsNoTracking()
                .Where(r => r.BrandId == brandId
                            && r.AppliedOn == null
                            && r.FinalActionOn == null
                            && !r.Ticket.Status.IsTerminal);
        }

        private static List<ExistingSku> LoadExistingSkus(ItsmDbContext context, int brandId)
        {
            var rows = context.Database.SqlQuery<SkuRow>(
                "SELECT SKUId, SKU_name, SKU_details1 FROM dbo.MST_Brand_SKU "
                + "WHERE brand_id = @brand AND ViewMode = 1 ORDER BY SKU_name, SKUId",
                new SqlParameter("@brand", SqlDbType.Int) { Value = brandId })
                .ToList();
            var list = new List<ExistingSku>();
            foreach (var row in rows)
            {
                list.Add(new ExistingSku
                {
                    SkuId = row.SKUId,
                    SkuName = row.SKU_name,
                    Tare = SkuRequestRules.Grams(SkuRequestRules.ReadMasterWeight(row.SKU_details1))
                });
            }

            return list;
        }

        /// <summary>
        /// Warning text for the ticket when the new weight is close to an
        /// active SKU on the same brand. Null when there is no near match.
        /// </summary>
        private static string NearMatchNote(ItsmDbContext context, int brandId, decimal requestedWeight)
        {
            var matches = new List<string>();
            foreach (var sku in LoadExistingSkus(context, brandId))
            {
                decimal existingWeight;
                if (SkuRequestRules.TryReadPackWeight(sku.SkuName, out existingWeight)
                    && SkuRequestRules.IsNearMatch(requestedWeight, existingWeight))
                {
                    matches.Add(sku.SkuId + ", " + sku.SkuName + " g, tare " + sku.Tare);
                }
            }

            if (matches.Count == 0)
            {
                return null;
            }

            return "Near match on this plant, line, category and brand: "
                + string.Join("; ", matches.ToArray())
                + ". The requested weight is within "
                + SkuRequestRules.NearMatchGrams.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                + " g of that SKU. The request was raised so the approvers can decide.";
        }

        private static List<OpenSkuRequest> LoadOpenRequests(ItsmDbContext context, int brandId)
        {
            var rows = OpenRequests(context, brandId)
                .OrderByDescending(r => r.Id)
                .Select(r => new
                {
                    r.TicketId,
                    r.Ticket.TicketNumber,
                    r.RequestKind,
                    r.TargetSkuId,
                    r.SkuName,
                    r.NewTareWeight,
                    r.RequestedOn,
                    r.RequestedByCode,
                    RequestedByName = r.Ticket.Requester.EmployeeName
                })
                .ToList();
            var ids = rows.Select(r => r.TicketId).ToList();
            var waiting = context.TicketApprovals.AsNoTracking()
                .Where(a => ids.Contains(a.TicketId) && a.ApprovalStatus == "Pending")
                .Select(a => new { a.TicketId, a.ApprovalLevel, a.ApproverCode, a.Approver.EmployeeName })
                .ToList();

            return rows.Select(r =>
            {
                var next = waiting
                    .Where(a => a.TicketId == r.TicketId)
                    .OrderBy(a => ApprovalHistoryDisplay.LevelRank(a.ApprovalLevel))
                    .FirstOrDefault();
                return new OpenSkuRequest
                {
                    TicketId = r.TicketId,
                    TicketNumber = r.TicketNumber,
                    Kind = r.RequestKind,
                    TargetSkuId = r.TargetSkuId,
                    SkuName = r.SkuName,
                    NewTareWeight = r.NewTareWeight,
                    RequestedOn = r.RequestedOn,
                    RequestedBy = r.RequestedByName ?? r.RequestedByCode,
                    WaitingFor = next == null
                        ? null
                        : (next.EmployeeName ?? next.ApproverCode) + " ("
                            + WorkflowRetriggerRules.LevelLabel(next.ApprovalLevel) + ")"
                };
            }).ToList();
        }

        // ── Lookups ───────────────────────────────────────────────────────

        /// <summary>
        /// Names for the selected Plant, Line, Category and Brand. Null when
        /// the brand is not actively mapped to that combination.
        /// </summary>
        private static Selection LoadSelection(ItsmDbContext context, SkuRequestInput input, out string error)
        {
            error = null;
            if (input == null || input.PlantId <= 0 || input.LineId <= 0
                || input.ProductCategoryId <= 0 || input.BrandId <= 0)
            {
                error = "Select Plant, Line, Category and Brand first.";
                return null;
            }

            var selection = context.Database.SqlQuery<Selection>(
                "SELECT TOP (1) b.brand_name AS BrandName, "
                + "(SELECT TOP (1) p.plant_name FROM dbo.MST_PlantDetails p WHERE p.plant_id = b.plant_id) AS PlantName, "
                + "(SELECT TOP (1) CAST(l.line_name AS nvarchar(255)) FROM dbo.MST_Plant_Lines l "
                + " WHERE l.plant_id = b.plant_id AND l.line_id = b.line_id) AS LineName, "
                + "(SELECT TOP (1) c.category_name FROM dbo.MST_LineCategory c "
                + " WHERE c.plant_id = b.plant_id AND c.line_id = b.line_id AND c.category_id = b.category_id) AS CategoryName "
                + "FROM dbo.MST_LineCatBrands b WHERE b.plant_id = @plant AND b.line_id = @line "
                + "AND b.category_id = @category AND b.brand_id = @brand AND b.view_status = 1 AND b.delete_status = 0",
                new SqlParameter("@plant", SqlDbType.Int) { Value = input.PlantId },
                new SqlParameter("@line", SqlDbType.Int) { Value = input.LineId },
                new SqlParameter("@category", SqlDbType.Int) { Value = input.ProductCategoryId },
                new SqlParameter("@brand", SqlDbType.Int) { Value = input.BrandId })
                .ToList()
                .FirstOrDefault();
            if (selection == null)
            {
                error = "This brand is not active for the selected Plant, Line and Category, so a SKU cannot be requested for it.";
            }

            return selection;
        }

        private static SkuRow LoadSku(ItsmDbContext context, int brandId, string skuId)
        {
            if (string.IsNullOrWhiteSpace(skuId) || skuId.Trim().Length > 50)
            {
                return null;
            }

            return context.Database.SqlQuery<SkuRow>(
                "SELECT SKUId, SKU_name, SKU_details1 FROM dbo.MST_Brand_SKU "
                + "WHERE SKUId = @sku AND brand_id = @brand AND ViewMode = 1",
                new SqlParameter("@sku", SqlDbType.VarChar, 50) { Value = skuId.Trim() },
                new SqlParameter("@brand", SqlDbType.Int) { Value = brandId })
                .ToList()
                .FirstOrDefault();
        }

        /// <summary>The refusal ticket creation would give for this requester's approvers, or null.</summary>
        private static string RouteRefusal(ItsmDbContext context, string requesterCode)
        {
            var plan = TicketCreationPlanner.BeginPlan(context, requesterCode);
            if (!plan.IsBlocked)
            {
                plan.RequestType = context.RequestTypes.AsNoTracking()
                    .FirstOrDefault(r => r.Code == MasterDataApprovalRules.RequestTypeCode && r.IsActive);
                if (plan.RequestType == null)
                {
                    return NotSetUpMessage;
                }

                TicketCreationPlanner.PlanApprovals(context, plan);
            }

            return plan.BlockMessage;
        }

        private static TicketFields LoadTicketFields(ItsmDbContext context, string requesterCode)
        {
            var categories = context.SubCategories.AsNoTracking()
                .Where(s => s.Name == SkuRequestRules.CategoryName && s.IsActive && s.Category.IsActive)
                .Select(s => new { s.Id, s.CategoryId })
                .Take(2)
                .ToList();
            var requestTypeId = context.RequestTypes.AsNoTracking()
                .Where(r => r.Code == MasterDataApprovalRules.RequestTypeCode && r.IsActive)
                .Select(r => r.Id)
                .FirstOrDefault();
            var impactId = context.Impacts.AsNoTracking()
                .Where(i => i.Code == "Low").Select(i => i.Id).FirstOrDefault();
            var urgencyId = context.Urgencies.AsNoTracking()
                .Where(u => u.Code == "Medium").Select(u => u.Id).FirstOrDefault();
            if (categories.Count != 1 || requestTypeId == 0 || impactId == 0 || urgencyId == 0)
            {
                return null;
            }

            return new TicketFields
            {
                RequestTypeId = requestTypeId,
                CategoryId = categories[0].CategoryId,
                SubCategoryId = categories[0].Id,
                ImpactId = impactId,
                UrgencyId = urgencyId,
                ServiceBranchId = HomeServiceBranch(context, requesterCode)
            };
        }

        /// <summary>
        /// The popup has no service branch field: the requester's home branch
        /// is used when it is enrolled, else the first enrolled branch. Null
        /// when the company has none, as on Create Ticket.
        /// </summary>
        private static int? HomeServiceBranch(ItsmDbContext context, string requesterCode)
        {
            var plan = TicketCreationPlanner.BeginPlan(context, requesterCode);
            if (plan.IsBlocked)
            {
                return null;
            }

            var enrolled = ServiceBranchData.LoadEnrolledBranchIds(context, plan.Requester.CompanyId.Value);
            return ServiceBranchRules.DefaultServiceBranch(plan.ResolvedBranchId, enrolled)
                ?? enrolled.OrderBy(id => id).Select(id => (int?)id).FirstOrDefault();
        }

        private static string Description(SkuMasterRequest d, string nearMatchNote)
        {
            var text = new StringBuilder();
            text.AppendLine(d.RequestKind == SkuRequestRules.KindNewSku
                ? "Add a SKU to the SKU master."
                : "Change the packet tare weight in the SKU master.");
            text.AppendLine();
            text.AppendLine("Plant: " + d.PlantName);
            text.AppendLine("Line: " + d.LineName);
            text.AppendLine("Category: " + d.ProductCategoryName);
            text.AppendLine("Brand: " + d.BrandName);
            text.AppendLine("SKU name (g): " + d.SkuName + (d.TargetSkuId == null ? string.Empty : " (" + d.TargetSkuId + ")"));
            if (d.RequestKind == SkuRequestRules.KindTareCorrection)
            {
                text.AppendLine("Current tare weight: " + SkuRequestRules.Grams(d.OldTareWeight));
            }

            text.AppendLine("Requested packet tare weight: " + SkuRequestRules.Grams(d.NewTareWeight));
            if (d.SkuOrientation != null)
            {
                text.AppendLine("Orientation: " + d.SkuOrientation);
            }

            if (d.Reason != null)
            {
                text.AppendLine("Reason: " + d.Reason);
            }

            text.AppendLine();
            text.AppendLine("Requested from: " + d.SourcePage);
            if (!string.IsNullOrEmpty(nearMatchNote))
            {
                text.AppendLine(nearMatchNote);
            }

            text.Append("The SKU master is per brand, so the change applies to every plant that uses this brand. "
                + "It is made automatically on final approval.");
            return text.ToString();
        }

        private static string Clip(string text, int max)
        {
            var value = text == null ? string.Empty : text.Trim();
            return value.Length == 0 ? null : value.Length <= max ? value : value.Substring(0, max);
        }

        private sealed class TicketFields
        {
            public int RequestTypeId { get; set; }
            public int CategoryId { get; set; }
            public int SubCategoryId { get; set; }
            public int ImpactId { get; set; }
            public int UrgencyId { get; set; }
            public int? ServiceBranchId { get; set; }
        }

        // Shapes for SqlQuery; property names match the selected columns.
        internal sealed class Selection
        {
            public string PlantName { get; set; }
            public string LineName { get; set; }
            public string CategoryName { get; set; }
            public string BrandName { get; set; }
        }

        internal sealed class SkuRow
        {
            public string SKUId { get; set; }
            public string SKU_name { get; set; }
            public string SKU_details1 { get; set; }
        }

        internal sealed class ApplyRow
        {
            public int ResultCode { get; set; }
            public string Message { get; set; }
            public string SkuId { get; set; }
            public decimal? OldTareWeight { get; set; }
            public decimal? NewTareWeight { get; set; }
            public bool AlreadyApplied { get; set; }
        }
    }
}
