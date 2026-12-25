// ========================================================================
// When: 2026-08-24
// What: Post/Redirect/Get after successful ticket creation; session
//       gatekeeping now validates WORKMAN+USERID+BRANCH on every request.
// Why: The post-success BindInitialLookups() rebind caused the POST to
//      hang indefinitely. PRG eliminates the unnecessary re-render and
//      navigates the user directly to the new ticket detail page.
// ========================================================================
// When: 2026-08-26 (UX refactor)
// What: Eliminated postbacks for Category/SubCategory/Item selection.
//       All category hierarchy data is loaded once as strongly typed DTOs,
//       serialized via JavaScriptSerializer for client-side filtering.
//       Impact/Urgency rendered as button groups. Client-side JS filters
//       subcategories and items without postbacks.
// Why:  Product decision — faster ticket creation (5 fewer postbacks),
//       better UX with clear category cards, zero unnecessary DB
//       round-trips for dependent selections.
// ========================================================================
// When: 2026-08-26 (submit reliability)
// What: Recreate dynamic master-data controls on every request (including
//       postback). Never disable btnSubmit. Restore selected card/button
//       classes from HiddenFields after a failed POST.
// Why:  HtmlGenericControl children are not rebuilt from ViewState. A
//       disabled submit input is omitted from the POST, so Click never
//       fires. Enabled=false at the start of Click left the button stuck
//       after any server-side validation or exception.
// ========================================================================
// When: 2026-12-21 (branch routing layer)
// What: Service branch dropdown above step 1, shown only when the company
//       has enrolled branches; the home branch is pre-selected when
//       enrolled. The choice is passed to TicketService.CreateTicket.
// Why:  docs/itsm_branch_routing_layer_design.md §3.1 (O-8). The planner
//       validates the choice again, so a tampered value is refused.
// ========================================================================

// ========================================================================
// When: 2026-12-25 (Change Request drafts)
// What: Save as Draft for the Company IT Team / Global IT Head, a planned
//       submit date, and opening a saved draft (?draft=id) on this form.
//       Create Ticket on a draft submits it through the unchanged
//       TicketService.CreateTicket and then deletes the draft.
// Why:  The team keeps CRs unfinished and raises only the finalized ones.
//       See docs/itsm-cr-drafts-as-is-to-be-20261225.md.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    /// <summary>
    /// Presentation-only New Ticket form. All master-data queries are
    /// delegated to <see cref="TicketMasterDataService"/>. Client-side JS
    /// filters dependent selections without postbacks. Ticket creation is
    /// delegated entirely to <see cref="TicketService"/>.
    /// </summary>
    public partial class CreateTicket : BasePage
    {
        /// <summary>
        /// Per-request serializer instance. JavaScriptSerializer is safe for
        /// concurrent use, but an instance avoids any shared-state concern.
        /// </summary>
        private readonly JavaScriptSerializer _serializer =
            new JavaScriptSerializer();

        /// <summary>
        /// Id of the Change Request type; 0 when drafts are not offered. Emitted to
        /// the page script so Save as Draft shows only for that type.
        /// </summary>
        protected int CrRequestTypeId { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            // Session gatekeeping on every request (not only !IsPostBack).
            if (Session["WORKMAN"] == null
                || Session["USERID"] == null
                || Session["BRANCH"] == null)
            {
                Response.Redirect("~/login.aspx?app=itsm");
                return;
            }

            RestoreSubmitButton();
            if (Page.Form != null)
            {
                Page.Form.Enctype = "multipart/form-data";
            }

            // Dynamic HtmlGenericControl cards/buttons are not restored from
            // ViewState. Recreate them on every request, including postback,
            // so a failed submit does not render an empty form.
            EnsureMasterDataControls();

            // Rebind while hidden: a branch enrolled after this form opened
            // must appear, or the planner's "select a branch" block would
            // leave the requester with nothing to select.
            if (!IsPostBack || !pnlServiceBranch.Visible)
            {
                BindServiceBranches();
            }

            InitDraftSupport();
        }

        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            var diag = new CreateTicketDiagnostics();

            // Do not disable the submit control. A failed request must leave
            // it usable. Page.Trace is TraceContext — use System.Diagnostics.Trace.
            RestoreSubmitButton();

            try
            {
                diag.BeginStage("Request received");
                ClearMessage();

                if (!Page.IsValid)
                {
                    diag.EndStage();
                    System.Diagnostics.Trace.TraceInformation(diag.GetSummary());
                    RestoreSubmitButton();
                    return;
                }

                if (Session["WORKMAN"] == null)
                {
                    diag.EndStage();
                    Response.Redirect("~/login.aspx?app=itsm");
                    return;
                }

                var requesterCode = Session["WORKMAN"].ToString();
                diag.EndStage();

                // ── Parse hidden fields ──────────────────────────────────────
                diag.BeginStage("Field parsing");
                int categoryId;
                int subCategoryId;
                int impactId;
                int urgencyId;

                if (!int.TryParse(hfSelectedCategoryId.Value, out categoryId)
                    || !int.TryParse(hfSelectedSubCategoryId.Value, out subCategoryId)
                    || !int.TryParse(hfSelectedImpactId.Value, out impactId)
                    || !int.TryParse(hfSelectedUrgencyId.Value, out urgencyId))
                {
                    diag.FailStage(new InvalidOperationException("Required field parse failed"));
                    System.Diagnostics.Trace.TraceWarning(diag.GetSummary());
                    RestoreSubmitButton();
                    ShowMessage("Please complete all required fields.", false);
                    return;
                }
                diag.EndStage();

                // ── Hierarchy validation ─────────────────────────────────────
                diag.BeginStage("ValidateHierarchy");
                int? itemId = null;
                int itemIdParsed;
                if (int.TryParse(hfSelectedItemId.Value, out itemIdParsed))
                {
                    itemId = itemIdParsed;
                }

                int requestTypeId;
                if (!int.TryParse(hfSelectedRequestTypeId.Value, out requestTypeId))
                {
                    diag.FailStage(new InvalidOperationException("RequestType parse failed"));
                    System.Diagnostics.Trace.TraceWarning(diag.GetSummary());
                    RestoreSubmitButton();
                    ShowMessage("Please select a valid request type.", false);
                    return;
                }

                var masterService = new TicketMasterDataService();
                var hierarchyResult = masterService.ValidateHierarchy(
                    categoryId, subCategoryId, itemId, requestTypeId);

                if (!hierarchyResult.IsValid)
                {
                    diag.FailStage(new InvalidOperationException(hierarchyResult.Error));
                    System.Diagnostics.Trace.TraceWarning(diag.GetSummary());
                    RestoreSubmitButton();
                    ShowMessage(hierarchyResult.Error, false);
                    return;
                }
                diag.EndStage();

                // ── Master-data validation ───────────────────────────────────
                diag.BeginStage("ValidateMasterDataIds");
                var masterDataResult = masterService.ValidateMasterDataIds(
                    impactId, urgencyId, requestTypeId, requesterCode);

                if (!masterDataResult.IsValid)
                {
                    diag.FailStage(new InvalidOperationException(masterDataResult.Error));
                    System.Diagnostics.Trace.TraceWarning(diag.GetSummary());
                    RestoreSubmitButton();
                    ShowMessage(masterDataResult.Error, false);
                    return;
                }
                diag.EndStage();

                // A draft being submitted must still be this user's and still exist.
                // A second tab that already submitted it must not create a duplicate.
                var submittedDraftId = ParseDraftId();
                if (submittedDraftId.HasValue
                    && new CrDraftService().Get(requesterCode, submittedDraftId.Value) == null)
                {
                    diag.FailStage(new InvalidOperationException(CrDraftRules.DraftNotFound));
                    RestoreSubmitButton();
                    ShowMessage(CrDraftRules.DraftNotFound, false);
                    return;
                }

                // ── TicketService.CreateTicket ────────────────────────────────
                diag.BeginStage("TicketService.CreateTicket");
                var ticketService = new TicketService();

                Action<string> onBllBegin = stage => diag.BeginStage(stage);
                Action<string, long> onBllEnd = (stage, ms) => diag.EndStage();

                int newTicketId = ticketService.CreateTicket(
                    requesterCode,
                    requestTypeId,
                    txtTitle.Text.Trim(),
                    txtDescription.Text.Trim(),
                    categoryId,
                    subCategoryId,
                    itemId,
                    impactId,
                    urgencyId,
                    onBllBegin,
                    onBllEnd,
                    SelectedServiceBranchId());

                diag.EndStage();

                var attachmentFailures = new TicketAttachmentService().SaveAfterCreate(
                    newTicketId,
                    requesterCode,
                    Server.MapPath("~/UploadedFiles/ITSM"),
                    ReadIncomingAttachments());
                if (submittedDraftId.HasValue)
                {
                    attachmentFailures.AddRange(CompleteDraftSubmit(
                        requesterCode, submittedDraftId.Value, newTicketId));
                }

                if (attachmentFailures.Count > 0)
                {
                    Session[ItsmAttachmentFeedback.FailureSessionKey] =
                        new AttachmentFailureNotice
                        {
                            TicketId = newTicketId,
                            Failures = attachmentFailures
                        };
                }

                diag.Complete();
                System.Diagnostics.Trace.TraceInformation(diag.GetSummary());

                string redirectUrl = ResolveUrl("~/ITSM/UI/TicketDetail.aspx?id="
                    + newTicketId.ToString(CultureInfo.InvariantCulture));
                Response.Redirect(redirectUrl, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            catch (InvalidOperationException ex)
            {
                RestoreSubmitButton();
                diag.FailStage(ex);
                System.Diagnostics.Trace.TraceWarning(diag.GetSummary());
                ShowMessage(ex.Message + " Reference: " + diag.CorrelationId, false);
            }
            catch (ArgumentException ex)
            {
                RestoreSubmitButton();
                diag.FailStage(ex);
                System.Diagnostics.Trace.TraceWarning(diag.GetSummary());
                ShowMessage(ex.Message + " Reference: " + diag.CorrelationId, false);
            }
            catch (Exception ex)
            {
                RestoreSubmitButton();
                diag.FailStage(ex);
                System.Diagnostics.Trace.TraceError(diag.GetSummary());
                ShowMessage(diag.GetUserFacingMessage(), false);
            }
        }

        protected void btnReset_Click(object sender, EventArgs e)
        {
            ClearMessage();
            ResetFormInputs();
            // Reset hidden fields — master data is already on the page,
            // no DB reload needed. Client-side JS resets visual state.
            hfSelectedCategoryId.Value = string.Empty;
            hfSelectedSubCategoryId.Value = string.Empty;
            hfSelectedItemId.Value = string.Empty;
            hfSelectedImpactId.Value = string.Empty;
            hfSelectedUrgencyId.Value = string.Empty;
        }

        // ====================================================================
        // Master-data controls — recreated on GET and POST.
        // ====================================================================

        /// <summary>
        /// Rebuilds Request Type / Category / Impact / Urgency controls.
        /// Category hierarchy JSON is reused from <see cref="hfCategoryData"/>
        /// on postback to avoid repeating the nested master-data query.
        /// Lookup lists (request types, impacts, urgencies) are small and
        /// re-read via BLL. HiddenField values remain the selection source.
        /// </summary>
        private void EnsureMasterDataControls()
        {
            var masterService = new TicketMasterDataService();
            var workman = Session["WORKMAN"] != null
                ? Session["WORKMAN"].ToString()
                : string.Empty;

            List<TicketCategoryDto> categories = TryReadPostedCategoryData();
            if (categories == null)
            {
                int companyId = masterService.ResolveCompanyId(workman);
                categories = masterService.GetCategoryHierarchy(companyId);
                hfCategoryData.Value = _serializer.Serialize(categories);
            }

            int selectedCategoryId = ParseHiddenId(hfSelectedCategoryId.Value);
            int selectedRequestTypeId = ParseHiddenId(hfSelectedRequestTypeId.Value);
            int selectedImpactId = ParseHiddenId(hfSelectedImpactId.Value);
            int selectedUrgencyId = ParseHiddenId(hfSelectedUrgencyId.Value);

            RenderCategoryCards(categories, selectedCategoryId);
            RenderRequestTypeCards(masterService.GetRequestTypes(workman), selectedRequestTypeId);
            var availability = masterService.GetEnforcedParentCategoriesByRequestType();
            hfTaxonomyAvailability.Value = availability == null
                ? string.Empty
                : _serializer.Serialize(availability);
            BindImpacts(masterService.GetImpacts(), selectedImpactId);
            BindUrgencies(masterService.GetUrgencies(), selectedUrgencyId);
        }

        private List<TicketCategoryDto> TryReadPostedCategoryData()
        {
            if (!IsPostBack || string.IsNullOrEmpty(hfCategoryData.Value))
            {
                return null;
            }

            try
            {
                var parsed = _serializer.Deserialize<List<TicketCategoryDto>>(
                    hfCategoryData.Value);
                if (parsed == null || parsed.Count == 0)
                {
                    return null;
                }

                return parsed;
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
            catch (Exception)
            {
                // Malformed posted JSON — reload hierarchy from BLL.
                return null;
            }
        }

        private static int ParseHiddenId(string value)
        {
            int id;
            if (int.TryParse(value, out id) && id > 0)
            {
                return id;
            }

            return 0;
        }

        private void BindImpacts(List<TicketLookupItemDto> impacts, int selectedId)
        {
            impactButtons.Controls.Clear();
            foreach (var impact in impacts)
            {
                var btn = new HtmlGenericControl("span");
                btn.Attributes["class"] = ButtonClass(impact.Id, selectedId);
                btn.Attributes["data-id"] = impact.Id.ToString(CultureInfo.InvariantCulture);
                btn.Attributes["tabindex"] = "0";
                btn.Attributes["role"] = "button";
                btn.Attributes["aria-label"] = "Select impact: " + impact.Name;
                btn.InnerText = impact.Name;
                btn.Attributes["onclick"] = "ITSM.CreateTicket.onImpactSelect(" + impact.Id + ")";
                btn.Attributes["onkeydown"] =
                    "if(event.key==='Enter'||event.key===' '){event.preventDefault();ITSM.CreateTicket.onImpactSelect(" + impact.Id + ");}";
                impactButtons.Controls.Add(btn);
            }
        }

        private void BindUrgencies(List<TicketLookupItemDto> urgencies, int selectedId)
        {
            urgencyButtons.Controls.Clear();
            foreach (var urgency in urgencies)
            {
                var btn = new HtmlGenericControl("span");
                btn.Attributes["class"] = ButtonClass(urgency.Id, selectedId);
                btn.Attributes["data-id"] = urgency.Id.ToString(CultureInfo.InvariantCulture);
                btn.Attributes["tabindex"] = "0";
                btn.Attributes["role"] = "button";
                btn.Attributes["aria-label"] = "Select urgency: " + urgency.Name;
                btn.InnerText = urgency.Name;
                btn.Attributes["onclick"] = "ITSM.CreateTicket.onUrgencySelect(" + urgency.Id + ")";
                btn.Attributes["onkeydown"] =
                    "if(event.key==='Enter'||event.key===' '){event.preventDefault();ITSM.CreateTicket.onUrgencySelect(" + urgency.Id + ");}";
                urgencyButtons.Controls.Add(btn);
            }
        }

        private void RenderCategoryCards(List<TicketCategoryDto> categories, int selectedId)
        {
            categoryCards.Controls.Clear();
            // When: 2026-11-26
            // What: Cards stay in the hierarchy list order.
            // Why:  That order is SortOrder, then Id, from TicketMasterDataService.
            foreach (var cat in categories)
            {
                var card = new HtmlGenericControl("div");
                card.Attributes["class"] = OptionClass(cat.Id, selectedId);
                card.Attributes["tabindex"] = "0";
                card.Attributes["role"] = "button";
                card.Attributes["aria-label"] = "Select category: " + cat.Name;
                card.Attributes["data-id"] = cat.Id.ToString(CultureInfo.InvariantCulture);

                var icon = new HtmlGenericControl("span");
                icon.Attributes["class"] = "itsm-ct__option-icon";
                icon.InnerHtml = "<i class='fa fa-folder'></i>";

                var name = new HtmlGenericControl("span");
                name.Attributes["class"] = "itsm-ct__option-name";
                name.InnerText = cat.Name;

                card.Controls.Add(icon);
                card.Controls.Add(name);
                categoryCards.Controls.Add(card);
            }
        }

        // ====================================================================
        // Form helpers.
        // ====================================================================

        private void RenderRequestTypeCards(List<TicketLookupItemDto> types, int selectedId)
        {
            requestTypeCards.Controls.Clear();
            foreach (var rt in types)
            {
                var card = new HtmlGenericControl("div");
                card.Attributes["class"] = OptionClass(rt.Id, selectedId);
                card.Attributes["tabindex"] = "0";
                card.Attributes["role"] = "button";
                card.Attributes["aria-label"] = "Select request type: " + rt.Name;
                card.Attributes["data-id"] = rt.Id.ToString(CultureInfo.InvariantCulture);

                var icon = new HtmlGenericControl("span");
                icon.Attributes["class"] = "itsm-ct__option-icon";
                icon.InnerHtml = "<i class='fa fa-file-text-o'></i>";

                var name = new HtmlGenericControl("span");
                name.Attributes["class"] = "itsm-ct__option-name";
                name.InnerText = rt.Name;

                card.Controls.Add(icon);
                card.Controls.Add(name);
                requestTypeCards.Controls.Add(card);
            }
        }

        private static string OptionClass(int id, int selectedId)
        {
            if (selectedId > 0 && id == selectedId)
            {
                return "itsm-ct__option itsm-ct__option--selected";
            }

            return "itsm-ct__option";
        }

        private static string ButtonClass(int id, int selectedId)
        {
            if (selectedId > 0 && id == selectedId)
            {
                return "itsm-ct__btn itsm-ct__btn--selected";
            }

            return "itsm-ct__btn";
        }

        /// <summary>
        /// Service branch dropdown: enrolled branches, the home branch
        /// pre-selected when enrolled. Hidden when none are enrolled (O-8).
        /// TicketService validates the posted value again.
        /// </summary>
        private void BindServiceBranches()
        {
            var workman = Session["WORKMAN"] != null
                ? Session["WORKMAN"].ToString()
                : string.Empty;
            var options = new ServiceBranchLookupService().GetCreateOptions(workman);
            pnlServiceBranch.Visible = options.Offered;
            ddlServiceBranch.Items.Clear();
            if (!options.Offered)
            {
                return;
            }

            ddlServiceBranch.Items.Add(new ListItem("-- Select service branch --", string.Empty));
            foreach (var branch in options.Branches)
            {
                var item = new ListItem(branch.Name, branch.BranchId.ToString(CultureInfo.InvariantCulture));
                if (options.DefaultBranchId.HasValue && options.DefaultBranchId.Value == branch.BranchId)
                {
                    item.Text = branch.Name + " (your branch)";
                    item.Selected = true;
                }

                ddlServiceBranch.Items.Add(item);
            }
        }

        private int? SelectedServiceBranchId()
        {
            int branchId;
            if (pnlServiceBranch.Visible
                && int.TryParse(ddlServiceBranch.SelectedValue, out branchId)
                && branchId > 0)
            {
                return branchId;
            }

            return null;
        }

        private void RestoreSubmitButton()
        {
            btnSubmit.Enabled = true;
            btnSubmit.Text = "Create Ticket";
        }

        private void ResetFormInputs()
        {
            txtTitle.Text = string.Empty;
            txtDescription.Text = string.Empty;
            hfSelectedRequestTypeId.Value = string.Empty;
        }

        private List<IncomingAttachment> ReadIncomingAttachments()
        {
            var incoming = new List<IncomingAttachment>();
            foreach (HttpPostedFile posted in fuAttachments.PostedFiles)
            {
                if (posted == null)
                {
                    continue;
                }

                incoming.Add(new IncomingAttachment
                {
                    FileName = posted.FileName,
                    DeclaredLength = posted.ContentLength,
                    Content = posted.InputStream
                });
            }

            return incoming;
        }

        // ====================================================================
        // Change Request drafts.
        // ====================================================================

        /// <summary>
        /// Offers drafts only to a Company IT Team member or the Global IT Head
        /// and only once the draft tables exist. Otherwise the form is unchanged.
        /// </summary>
        private void InitDraftSupport()
        {
            CrRequestTypeId = 0;
            pnlDraftTools.Visible = false;
            pnlDraftActions.Visible = false;

            var owner = Convert.ToString(Session["WORKMAN"]);
            var drafts = new CrDraftService();
            if (string.IsNullOrWhiteSpace(owner)
                || !drafts.IsInstalled()
                || drafts.EligibilityBlock(owner) != null)
            {
                hfDraftId.Value = string.Empty;
                return;
            }

            CrRequestTypeId = drafts.ChangeRequestTypeId();
            if (CrRequestTypeId <= 0)
            {
                hfDraftId.Value = string.Empty;
                return;
            }

            pnlDraftTools.Visible = true;
            pnlDraftActions.Visible = true;
            if (!IsPostBack)
            {
                var count = drafts.CountFor(owner);
                // HyperLink.Text is rendered as markup, so the icon stays; only
                // the count is dynamic (an integer, nothing user-supplied).
                lnkMyDrafts.Text = "<i class=\"fa fa-pencil-square-o\" aria-hidden=\"true\"></i> "
                    + (count > 0
                        ? "My CR Drafts (" + count.ToString(CultureInfo.InvariantCulture) + ")"
                        : "My CR Drafts");
                LoadRequestedDraft(drafts, owner);
            }
        }

        private void LoadRequestedDraft(CrDraftService drafts, string owner)
        {
            int requested;
            if (!int.TryParse(Request.QueryString["draft"], NumberStyles.None,
                    CultureInfo.InvariantCulture, out requested) || requested <= 0)
            {
                return;
            }

            var draft = drafts.Get(owner, requested);
            if (draft == null)
            {
                ShowMessage(CrDraftRules.DraftNotFound, false);
                return;
            }

            hfDraftId.Value = draft.Id.ToString(CultureInfo.InvariantCulture);
            hfSelectedRequestTypeId.Value = draft.RequestTypeId.ToString(CultureInfo.InvariantCulture);
            hfSelectedCategoryId.Value = IdText(draft.CategoryId);
            hfSelectedSubCategoryId.Value = IdText(draft.SubCategoryId);
            hfSelectedItemId.Value = IdText(draft.ItemId);
            hfSelectedImpactId.Value = IdText(draft.ImpactId);
            hfSelectedUrgencyId.Value = IdText(draft.UrgencyId);
            txtTitle.Text = draft.Title;
            txtDescription.Text = draft.Description ?? string.Empty;
            txtPlannedDate.Text = draft.PlannedSubmitDate.HasValue
                ? draft.PlannedSubmitDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : string.Empty;

            if (pnlServiceBranch.Visible && draft.ServiceBranchId.HasValue)
            {
                var branch = ddlServiceBranch.Items.FindByValue(
                    draft.ServiceBranchId.Value.ToString(CultureInfo.InvariantCulture));
                if (branch != null)
                {
                    ddlServiceBranch.ClearSelection();
                    branch.Selected = true;
                }
            }

            rptDraftFiles.DataSource = draft.Files;
            rptDraftFiles.DataBind();
            pnlDraftFiles.Visible = draft.Files.Count > 0;

            litDraftBanner.Text = "You are editing a saved draft (last saved "
                + draft.UpdatedOn.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture)
                + "). <strong>Create Ticket</strong> submits it as a Change Request now; "
                + "<strong>Save as Draft</strong> keeps it for later.";
            pnlDraftBanner.Visible = true;
        }

        private static string IdText(int? id)
        {
            return id.HasValue ? id.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;
        }

        private int? ParseDraftId()
        {
            int id;
            if (int.TryParse(hfDraftId.Value, NumberStyles.None, CultureInfo.InvariantCulture, out id)
                && id > 0)
            {
                return id;
            }

            return null;
        }

        private static int? ParseOptionalId(string value)
        {
            int id;
            if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out id) && id > 0)
            {
                return id;
            }

            return null;
        }

        /// <summary>Ids of draft files the owner ticked for removal.</summary>
        private List<int> RemovedDraftFileIds()
        {
            var removed = new List<int>();
            foreach (RepeaterItem item in rptDraftFiles.Items)
            {
                var chk = item.FindControl("chkRemoveFile") as CheckBox;
                var hf = item.FindControl("hfFileId") as HiddenField;
                int id;
                if (chk != null && chk.Checked && hf != null
                    && int.TryParse(hf.Value, NumberStyles.None, CultureInfo.InvariantCulture, out id))
                {
                    removed.Add(id);
                }
            }

            return removed;
        }

        protected void btnSaveDraft_Click(object sender, EventArgs e)
        {
            RestoreSubmitButton();
            ClearMessage();

            var owner = Convert.ToString(Session["WORKMAN"]);
            if (string.IsNullOrWhiteSpace(owner))
            {
                Response.Redirect("~/login.aspx?app=itsm");
                return;
            }

            try
            {
                int requestTypeId;
                if (!int.TryParse(hfSelectedRequestTypeId.Value, NumberStyles.None,
                        CultureInfo.InvariantCulture, out requestTypeId))
                {
                    ShowMessage("Select the Change Request type before saving the draft.", false);
                    return;
                }

                DateTime? planned;
                if (!CrDraftRules.TryParsePlannedDate(txtPlannedDate.Text, out planned))
                {
                    ShowMessage(CrDraftRules.PlannedDateInvalid, false);
                    return;
                }

                var input = new CrDraftInput
                {
                    RequestTypeId = requestTypeId,
                    CategoryId = ParseOptionalId(hfSelectedCategoryId.Value),
                    SubCategoryId = ParseOptionalId(hfSelectedSubCategoryId.Value),
                    ItemId = ParseOptionalId(hfSelectedItemId.Value),
                    ImpactId = ParseOptionalId(hfSelectedImpactId.Value),
                    UrgencyId = ParseOptionalId(hfSelectedUrgencyId.Value),
                    ServiceBranchId = SelectedServiceBranchId(),
                    Title = txtTitle.Text,
                    Description = txtDescription.Text,
                    PlannedSubmitDate = planned
                };

                var drafts = new CrDraftService();
                var root = Server.MapPath("~/UploadedFiles/ITSM");
                var draftId = drafts.Save(owner, ParseDraftId(), input, DateTime.Now);
                drafts.RemoveFiles(owner, draftId, RemovedDraftFileIds(), root);
                var failures = drafts.AddFiles(owner, draftId, root, ReadIncomingAttachments());
                if (failures.Count > 0)
                {
                    Session[CrDraftNoticeKey] = failures;
                }

                Response.Redirect(
                    ResolveUrl("~/ITSM/UI/CrDrafts.aspx?saved="
                        + draftId.ToString(CultureInfo.InvariantCulture)),
                    false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (InvalidOperationException ex)
            {
                ShowMessage(ex.Message, false);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "ITSM draft save failed: " + ex.GetType().Name);
                ShowMessage("The draft could not be saved. Please try again.", false);
            }
        }

        /// <summary>Session key for files a draft save could not store.</summary>
        internal const string CrDraftNoticeKey = "ITSM.CrDraft.FileFailures";

        /// <summary>
        /// Moves the draft's kept files to the new ticket and deletes the draft.
        /// A problem here never undoes the ticket; it is reported on the ticket page.
        /// </summary>
        private List<AttachmentFailure> CompleteDraftSubmit(
            string owner,
            int draftId,
            int ticketId)
        {
            try
            {
                return new CrDraftService().CompleteSubmit(
                    owner,
                    draftId,
                    ticketId,
                    RemovedDraftFileIds(),
                    Server.MapPath("~/UploadedFiles/ITSM"));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "ITSM draft submit follow-up failed: " + ex.GetType().Name);
                return new List<AttachmentFailure>
                {
                    new AttachmentFailure
                    {
                        FileName = "Saved draft",
                        Reason = "The ticket was created, but the draft could not be closed out. Delete it from My CR Drafts."
                    }
                };
            }
        }

        private void ClearMessage()
        {
            lblMessage.Text = string.Empty;
        }

        private void ShowMessage(string message, bool success)
        {
            lblMessage.Text = message;
            lblMessage.ForeColor = success ? System.Drawing.Color.Green : System.Drawing.Color.Red;
        }
    }
}
