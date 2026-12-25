<%-- ========================================================================
     File:    CreateTicket.aspx
     Layer:   UI — Presentation
     When:    2026-08-26 (submit reliability)
     What:    onSubmit() must not disable the ASP.NET submit input. A disabled
              submit control is omitted from the POST, so btnSubmit_Click never
              runs and the page stays on "Creating...". Busy state is the
              non-submit #submitSpinner plus a JS _submitting flag.
     Why:     Web Forms postback requires the clicked submit control to remain
              a successful form control until the request is sent.
     When:    2026-08-26 (semantic colour UX)
     What:    Request Type = blue, Root Category = Dristi green, Impact =
              green/amber/red, Urgency = blue/amber/red. Selected state uses
              a stronger semantic border + checkmark badge. SubCategory/Item
              stay neutral Dristi dropdowns. Visual-only CSS/JS.
     Why:     Product UX — colour encodes meaning without changing postback,
              validation, HiddenFields, or server rendering of card IDs.
     When:    2026-11-25
     What:    Visible labels now say Parent Category, Category, and optional
              Sub-Category. Selection still uses the same cards, selects,
              and hidden fields: hfSelectedCategoryId, hfSelectedSubCategoryId,
              hfSelectedItemId, categoryCards, ddlSubCategoryClient, ddlItemClient.
     Why:     Phase 1B R1 names. The stored columns and control IDs do not change,
              so existing tickets and the current selection script keep working.
     When:    2026-11-25 (R2 automatic title)
     What:    The title textbox is filled in the browser from the displayed
              Request Type, Parent Category, Category, and — only when
              chosen — Sub-Category, joined by " / " and capped at 200
              characters. A later selection replaces a manual edit. Submit
              still posts txtTitle; the server does not rebuild the title.
     Why:     Phase 1B R2. Existing tickets are not rewritten.
     When:    2026-11-25 (R3 optional attachments)
     What:    Optional multi-file input. The form posts multipart. A bad
              file does not cancel submit; the server reports it after
              the ticket exists.
     Why:     Attachments are optional and must not block ticket creation.
     When:    2026-12-02
     What:    Expanded CSS media queries for phone/tablet option cards,
              fields, and submit row. Server-control IDs unchanged.
     Why:     Tester Finding 3 — create flow needed denser-friendly layout
              on 360–430px widths beyond the prior 767px card tweak.
     ======================================================================== --%>
<%@ Page Title="ITSM | Create Ticket" Language="C#" MasterPageFile="~/Dristi.Master"
    AutoEventWireup="true" CodeBehind="CreateTicket.aspx.cs"
    Inherits="AnmolDristi.ITSM.UI.CreateTicket" %>
<%@ Register Src="~/ITSM/UI/ItsmProcessingOverlay.ascx" TagPrefix="itsm" TagName="Processing" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        /* ================================================================
           CreateTicket — scoped BEM CSS (.itsm-ct)
           Semantic colours: Dristi/Gentelella tokens with hex fallbacks.
           ================================================================ */
        .itsm-ct {
            --itsm-blue: #3498DB;
            --itsm-blue-dark: #2471A3;
            --itsm-green: #1ABB9C;
            --itsm-green-dark: #148F77;
            --itsm-amber: #F39C12;
            --itsm-amber-dark: #B9770E;
            --itsm-red: #E74C3C;
            --itsm-red-dark: #C0392B;
            --itsm-text: #333333;
        }

        /* --- Section layout --- */
        .itsm-ct__section { margin-bottom: 24px; }
        .itsm-ct__section--disabled { opacity: 0.45; pointer-events: none; }
        .itsm-ct__heading {
            display: flex; align-items: center; gap: 8px;
            font-size: 14px; font-weight: 700; color: #333;
            margin-bottom: 10px; padding-bottom: 6px;
            border-bottom: 2px solid #e8e8e8;
        }
        .itsm-ct__step {
            display: inline-flex; align-items: center; justify-content: center;
            width: 22px; height: 22px; border-radius: 50%;
            background: #1ABB9C; background: var(--itsm-green); color: #fff;
            font-size: 12px; font-weight: 700; flex-shrink: 0;
        }
        .itsm-ct__step--active { background: #1ABB9C; background: var(--itsm-green); }
        .itsm-ct__step--done { background: #26b99a; }
        .itsm-ct__label { font-size: 12px; color: #999; margin-left: 4px; }

        /* --- Selectable option cards --- */
        .itsm-ct__options {
            display: grid; gap: 10px;
            grid-template-columns: repeat(auto-fill, minmax(160px, 1fr));
        }
        .itsm-ct__option {
            position: relative;
            display: flex; flex-direction: column; align-items: center;
            gap: 6px; padding: 14px 16px 14px 12px;
            border: 2px solid #d9d9d9; border-radius: 8px;
            background: #fafafa; cursor: pointer;
            transition: border-color 0.15s, background 0.15s, box-shadow 0.15s, transform 0.15s;
            text-align: center; user-select: none;
            min-height: 72px; justify-content: center;
        }
        .itsm-ct__option-icon { font-size: 22px; color: #6c757d; }
        .itsm-ct__option-name {
            font-size: 13px; font-weight: 600; color: #333; color: var(--itsm-text);
            line-height: 1.2;
        }
        .itsm-ct__option--selected::after,
        .itsm-ct__btn--selected::after {
            content: "\f00c";
            font-family: FontAwesome;
            position: absolute;
            top: 4px; right: 6px;
            width: 16px; height: 16px; line-height: 16px;
            font-size: 10px; text-align: center;
            border-radius: 50%;
            color: #fff;
        }

        /* Request Type — blue */
        .itsm-ct__options--request-type .itsm-ct__option-icon { color: #3498DB; color: var(--itsm-blue); }
        .itsm-ct__options--request-type .itsm-ct__option:hover {
            border-color: #3498DB; border-color: var(--itsm-blue);
            background: rgba(52, 152, 219, 0.08);
            transform: scale(1.02);
            box-shadow: 0 4px 12px rgba(52, 152, 219, 0.22);
        }
        .itsm-ct__options--request-type .itsm-ct__option:focus {
            outline: 2px solid #3498DB; outline: 2px solid var(--itsm-blue); outline-offset: 2px;
        }
        .itsm-ct__options--request-type .itsm-ct__option--selected {
            border-width: 3px;
            border-color: #2471A3; border-color: var(--itsm-blue-dark);
            background: rgba(52, 152, 219, 0.10);
            box-shadow: 0 0 0 1px rgba(52, 152, 219, 0.25);
        }
        .itsm-ct__options--request-type .itsm-ct__option--selected .itsm-ct__option-icon,
        .itsm-ct__options--request-type .itsm-ct__option--selected .itsm-ct__option-name {
            color: #2471A3; color: var(--itsm-blue-dark); font-weight: 700;
        }
        .itsm-ct__options--request-type .itsm-ct__option--selected::after {
            background: #3498DB; background: var(--itsm-blue);
        }

        /* Parent Category — Dristi green */
        .itsm-ct__options--category .itsm-ct__option-icon { color: #1ABB9C; color: var(--itsm-green); }
        .itsm-ct__options--category .itsm-ct__option:hover {
            border-color: #1ABB9C; border-color: var(--itsm-green);
            background: rgba(26, 187, 156, 0.08);
            transform: scale(1.02);
            box-shadow: 0 4px 12px rgba(26, 187, 156, 0.22);
        }
        .itsm-ct__options--category .itsm-ct__option:focus {
            outline: 2px solid #1ABB9C; outline: 2px solid var(--itsm-green); outline-offset: 2px;
        }
        .itsm-ct__options--category .itsm-ct__option--selected {
            border-width: 3px;
            border-color: #148F77; border-color: var(--itsm-green-dark);
            background: rgba(26, 187, 156, 0.10);
            box-shadow: 0 0 0 1px rgba(26, 187, 156, 0.25);
        }
        .itsm-ct__options--category .itsm-ct__option--selected .itsm-ct__option-icon,
        .itsm-ct__options--category .itsm-ct__option--selected .itsm-ct__option-name {
            color: #148F77; color: var(--itsm-green-dark); font-weight: 700;
        }
        .itsm-ct__options--category .itsm-ct__option--selected::after {
            background: #1ABB9C; background: var(--itsm-green);
        }

        /* --- Impact / Urgency button groups --- */
        .itsm-ct__btn-group { display: flex; flex-wrap: wrap; gap: 8px; }
        .itsm-ct__btn {
            position: relative;
            display: inline-flex; align-items: center; gap: 6px;
            padding: 8px 22px 8px 12px; border: 2px solid #d9d9d9; border-radius: 6px;
            background: #fafafa; cursor: pointer; font-size: 13px; font-weight: 500;
            color: #555;
            transition: border-color 0.15s, background 0.15s, color 0.15s, box-shadow 0.15s, transform 0.15s;
            user-select: none;
        }
        .itsm-ct__btn-icon { font-size: 14px; }
        .itsm-ct__btn:hover { transform: scale(1.02); }
        .itsm-ct__btn:focus { outline: 2px solid #1ABB9C; outline-offset: 2px; }

        /* Impact Low / Urgency Medium-High share level tokens */
        .itsm-ct__btn-group--impact .itsm-ct__btn--low {
            border-color: rgba(26, 187, 156, 0.55); color: #148F77; color: var(--itsm-green-dark);
            background: rgba(26, 187, 156, 0.08);
        }
        .itsm-ct__btn-group--impact .itsm-ct__btn--low .itsm-ct__btn-icon { color: #1ABB9C; color: var(--itsm-green); }
        .itsm-ct__btn-group--impact .itsm-ct__btn--low:hover {
            border-color: #1ABB9C; border-color: var(--itsm-green);
            box-shadow: 0 4px 10px rgba(26, 187, 156, 0.22);
        }
        .itsm-ct__btn-group--impact .itsm-ct__btn--low:focus { outline-color: #1ABB9C; }
        .itsm-ct__btn-group--impact .itsm-ct__btn--low.itsm-ct__btn--selected {
            border-width: 3px; border-color: #148F77; border-color: var(--itsm-green-dark);
            background: rgba(26, 187, 156, 0.14); color: #0E5C4C;
        }
        .itsm-ct__btn-group--impact .itsm-ct__btn--low.itsm-ct__btn--selected::after {
            background: #1ABB9C; background: var(--itsm-green);
        }

        .itsm-ct__btn-group--urgency .itsm-ct__btn--low {
            border-color: rgba(52, 152, 219, 0.55); color: #2471A3; color: var(--itsm-blue-dark);
            background: rgba(52, 152, 219, 0.08);
        }
        .itsm-ct__btn-group--urgency .itsm-ct__btn--low .itsm-ct__btn-icon { color: #3498DB; color: var(--itsm-blue); }
        .itsm-ct__btn-group--urgency .itsm-ct__btn--low:hover {
            border-color: #3498DB; border-color: var(--itsm-blue);
            box-shadow: 0 4px 10px rgba(52, 152, 219, 0.22);
        }
        .itsm-ct__btn-group--urgency .itsm-ct__btn--low:focus { outline-color: #3498DB; }
        .itsm-ct__btn-group--urgency .itsm-ct__btn--low.itsm-ct__btn--selected {
            border-width: 3px; border-color: #2471A3; border-color: var(--itsm-blue-dark);
            background: rgba(52, 152, 219, 0.14); color: #1A5276;
        }
        .itsm-ct__btn-group--urgency .itsm-ct__btn--low.itsm-ct__btn--selected::after {
            background: #3498DB; background: var(--itsm-blue);
        }

        .itsm-ct__btn--medium {
            border-color: rgba(243, 156, 18, 0.55); color: #B9770E; color: var(--itsm-amber-dark);
            background: rgba(243, 156, 18, 0.08);
        }
        .itsm-ct__btn--medium .itsm-ct__btn-icon { color: #F39C12; color: var(--itsm-amber); }
        .itsm-ct__btn--medium:hover {
            border-color: #F39C12; border-color: var(--itsm-amber);
            box-shadow: 0 4px 10px rgba(243, 156, 18, 0.22);
        }
        .itsm-ct__btn--medium:focus { outline-color: #F39C12; }
        .itsm-ct__btn--medium.itsm-ct__btn--selected {
            border-width: 3px; border-color: #B9770E; border-color: var(--itsm-amber-dark);
            background: rgba(243, 156, 18, 0.14); color: #7D6608;
        }
        .itsm-ct__btn--medium.itsm-ct__btn--selected::after {
            background: #F39C12; background: var(--itsm-amber);
        }

        .itsm-ct__btn--high {
            border-color: rgba(231, 76, 60, 0.55); color: #C0392B; color: var(--itsm-red-dark);
            background: rgba(231, 76, 60, 0.08);
        }
        .itsm-ct__btn--high .itsm-ct__btn-icon { color: #E74C3C; color: var(--itsm-red); }
        .itsm-ct__btn--high:hover {
            border-color: #E74C3C; border-color: var(--itsm-red);
            box-shadow: 0 4px 10px rgba(231, 76, 60, 0.22);
        }
        .itsm-ct__btn--high:focus { outline-color: #E74C3C; }
        .itsm-ct__btn--high.itsm-ct__btn--selected {
            border-width: 3px; border-color: #C0392B; border-color: var(--itsm-red-dark);
            background: rgba(231, 76, 60, 0.14); color: #922B21;
        }
        .itsm-ct__btn--high.itsm-ct__btn--selected::after {
            background: #E74C3C; background: var(--itsm-red);
        }

        /* --- Form elements (SubCategory / Item stay Dristi-neutral) --- */
        .itsm-ct__field { margin-bottom: 14px; }
        .itsm-ct__field-label {
            display: block; font-size: 13px; font-weight: 600;
            color: #555; margin-bottom: 4px;
        }
        .itsm-ct__field-label .itsm-ct__required { color: #dc3545; margin-left: 2px; }
        .itsm-ct__field-input {
            width: 100%; max-width: 480px;
        }

        /* --- Error banner --- */
        .itsm-ct__error {
            background: #f8d7da; border: 1px solid #f5c6cb; color: #721c24;
            padding: 8px 14px; border-radius: 4px; font-size: 13px;
            margin-bottom: 14px; display: none;
        }

        /* --- Submit area --- */
        .itsm-ct__actions {
            display: flex; gap: 12px; align-items: center; padding-top: 8px;
        }
        .itsm-ct__draft-actions { display: inline-flex; gap: 12px; align-items: center; }
        .itsm-ct__draft-actions .btn { padding: 10px 20px; font-size: 14px; }
        /* Draft buttons: amber, so "keep for later" reads differently from the
           green Create Ticket and the neutral Cancel. */
        .itsm-draft-btn, .itsm-draft-btn:visited {
            background: #D97706; border: 1px solid #D97706; color: #fff; font-weight: 600;
        }
        .itsm-draft-btn:hover, .itsm-draft-btn:focus, .itsm-draft-btn:active {
            background: #B45309; border-color: #B45309; color: #fff; text-decoration: none;
        }
        .itsm-draft-btn .fa { margin-right: 4px; }
        .itsm-draft-btn--outline, .itsm-draft-btn--outline:visited {
            background: #fff; color: #B45309;
        }
        .itsm-ct__draft-banner {
            background: #eaf3fb; border: 1px solid #b9d7ee; color: #1f4e79;
            padding: 8px 14px; border-radius: 4px; font-size: 13px; margin-bottom: 14px;
        }
        .itsm-ct__draft-file { margin: 2px 0; }
        .itsm-ct__draft-file label { font-weight: normal; margin-left: 4px; }
        .itsm-ct__hint { margin-top: 6px; color: #666; font-size: 12px; }
        .itsm-ct__submit { padding: 10px 28px; font-size: 15px; font-weight: 600; }
        .itsm-ct__cancel { padding: 10px 20px; font-size: 14px; }
        .itsm-ct__spinner {
            display: none; margin-left: 12px; color: #666; font-size: 13px;
        }

        /* --- Dependent section states --- */
        .itsm-ct__dependent--locked .itsm-ct__field { display: none; }
        .itsm-ct__dependent--locked .itsm-ct__lock-msg { display: flex; }
        .itsm-ct__dependent--locked .itsm-ct__heading { opacity: 0.45; }
        .itsm-ct__dependent--unlocked .itsm-ct__lock-msg { display: none; }
        .itsm-ct__lock-msg {
            display: none; align-items: center; gap: 6px;
            padding: 8px 12px; margin-top: 4px;
            background: #f8f9fa; border: 1px dashed #ccc; border-radius: 4px;
            font-size: 12px; color: #888;
        }
        .itsm-ct__lock-msg i { font-size: 11px; }

        /* Narrow phones first (360–430 class widths) */
        @media (max-width: 430px) {
            .itsm-ct__options {
                grid-template-columns: repeat(2, minmax(0, 1fr));
            }
            .itsm-ct__option {
                min-height: 64px;
                padding: 10px 8px;
            }
            .itsm-ct__option-name {
                font-size: 12px;
            }
            .itsm-ct__field-input {
                max-width: 100%;
            }
            .itsm-ct__actions {
                flex-direction: column;
                align-items: stretch;
            }
            .itsm-ct__submit,
            .itsm-ct__cancel {
                width: 100%;
                text-align: center;
            }
        }

        /* Phone + phablet through 767 */
        @media (max-width: 767px) {
            .itsm-ct__options {
                grid-template-columns: repeat(auto-fill, minmax(130px, 1fr));
            }
            .itsm-ct__btn {
                width: 100%;
                justify-content: flex-start;
            }
            .itsm-ct__field-input {
                max-width: 100%;
            }
            .itsm-ct__actions {
                flex-wrap: wrap;
            }
            .itsm-ct__heading {
                font-size: 13px;
            }
        }

        /* Tablet (covers 768×1024) */
        @media (min-width: 768px) and (max-width: 1024px) {
            .itsm-ct__options {
                grid-template-columns: repeat(auto-fill, minmax(150px, 1fr));
            }
            .itsm-ct__field-input {
                max-width: 100%;
            }
        }

        @media (prefers-reduced-motion: reduce) {
            .itsm-ct__option, .itsm-ct__btn {
                transition: none;
            }
            .itsm-ct__option:hover, .itsm-ct__btn:hover {
                transform: none;
            }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <itsm:Processing runat="server" />
    <div class="right_col" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">
                <div class="x_panel">
                    <div class="x_title">
                        <h2><i class="fa fa-ticket"></i> Create ITSM Ticket</h2>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content itsm-ct">
                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 15px;"></asp:Label>

                        <div id="clientError" class="itsm-ct__error"></div>

                        <%-- Shown only when this form was opened from a saved Change Request draft. --%>
                        <asp:Panel ID="pnlDraftBanner" runat="server" Visible="false" CssClass="itsm-ct__draft-banner">
                            <i class="fa fa-pencil-square-o"></i>
                            <asp:Literal ID="litDraftBanner" runat="server" />
                        </asp:Panel>

                        <%-- ============================================================
                             SERVICE BRANCH — only when the company has enrolled branches
                             ============================================================ --%>
                        <asp:Panel ID="pnlServiceBranch" runat="server" Visible="false"
                            CssClass="itsm-ct__section">
                            <div class="itsm-ct__heading">
                                <i class="fa fa-building"></i> Service branch
                                <span class="itsm-ct__label">* required</span>
                            </div>
                            <div class="itsm-ct__field">
                                <label class="itsm-ct__field-label" for="<%= ddlServiceBranch.ClientID %>">
                                    Branch where the work is needed
                                </label>
                                <asp:DropDownList ID="ddlServiceBranch" runat="server"
                                    CssClass="form-control itsm-ct__field-input" />
                                <asp:RequiredFieldValidator ID="rfvServiceBranch" runat="server"
                                    ControlToValidate="ddlServiceBranch" InitialValue=""
                                    ErrorMessage="Select the service branch for this ticket."
                                    Display="Dynamic" CssClass="validation-msg"
                                    ValidationGroup="CreateTicket" />
                            </div>
                        </asp:Panel>

                        <%-- ============================================================
                             STEP 1 — Request Type (segmented cards)
                             ============================================================ --%>
                        <div class="itsm-ct__section" id="secRequestType">
                            <div class="itsm-ct__heading">
                                <span class="itsm-ct__step">1</span> Request Type
                                <span class="itsm-ct__label">* required</span>
                            </div>
                            <div class="itsm-ct__options itsm-ct__options--request-type" id="requestTypeCards" runat="server">
                                <%-- Server-rendered request-type cards --%>
                            </div>
                            <asp:HiddenField ID="hfSelectedRequestTypeId" runat="server" />
                        </div>

                        <%-- ============================================================
                             STEP 2 — Parent Category (clickable cards)
                             ============================================================ --%>
                        <div class="itsm-ct__section" id="secCategory">
                            <div class="itsm-ct__heading">
                                <span class="itsm-ct__step">2</span> Parent Category
                                <span class="itsm-ct__label">* required</span>
                            </div>
                            <div class="itsm-ct__options itsm-ct__options--category" id="categoryCards" runat="server">
                                <%-- Server-rendered category cards --%>
                            </div>
                            <asp:HiddenField ID="hfSelectedCategoryId" runat="server" />
                            <asp:HiddenField ID="hfSelectedSubCategoryId" runat="server" />
                            <asp:HiddenField ID="hfSelectedItemId" runat="server" />
                        </div>

                        <%-- ============================================================
                             STEP 3 — Category (client-side filtered dropdown)
                             ============================================================ --%>
                        <div class="itsm-ct__section itsm-ct__dependent itsm-ct__dependent--locked" id="secSubCategory">
                            <div class="itsm-ct__heading">
                                <span class="itsm-ct__step">3</span> Category
                                <span class="itsm-ct__label">* required</span>
                            </div>
                            <div class="itsm-ct__lock-msg"><i class="fa fa-lock"></i> Select a parent category first</div>
                            <div class="itsm-ct__field">
                                <select id="ddlSubCategoryClient"
                                    class="form-control itsm-ct__field-input"
                                    onchange="ITSM.CreateTicket.onSubCategoryChange(this.value)">
                                    <option value="">-- Select Category --</option>
                                </select>
                            </div>
                        </div>

                        <%-- ============================================================
                             STEP 4 — Sub-Category (client-side filtered, optional)
                             ============================================================ --%>
                        <div class="itsm-ct__section itsm-ct__dependent itsm-ct__dependent--locked" id="secItem">
                            <div class="itsm-ct__heading">
                                <span class="itsm-ct__step">4</span> Sub-Category
                                <span class="itsm-ct__label">optional</span>
                            </div>
                            <div class="itsm-ct__lock-msg"><i class="fa fa-lock"></i> Select a category first</div>
                            <div class="itsm-ct__field">
                                <select id="ddlItemClient"
                                    class="form-control itsm-ct__field-input"
                                    onchange="ITSM.CreateTicket.onItemChange(this.value)">
                                    <option value="">-- Select Sub-Category (optional) --</option>
                                </select>
                            </div>
                        </div>

                        <%-- ============================================================
                             STEP 5 — Impact & Urgency (button groups)
                             ============================================================ --%>
                        <div class="itsm-ct__section" id="secImpactUrgency">
                            <div class="itsm-ct__heading">
                                <span class="itsm-ct__step">5</span> Impact &amp; Urgency
                                <span class="itsm-ct__label">* required</span>
                            </div>
                            <div class="row">
                                <div class="col-md-6 col-sm-6 col-xs-12" style="margin-bottom: 12px;">
                                    <div class="itsm-ct__field-label">Impact <span class="itsm-ct__required">*</span></div>
                                    <div class="itsm-ct__btn-group itsm-ct__btn-group--impact" id="impactButtons" runat="server"></div>
                                    <asp:HiddenField ID="hfSelectedImpactId" runat="server" />
                                </div>
                                <div class="col-md-6 col-sm-6 col-xs-12" style="margin-bottom: 12px;">
                                    <div class="itsm-ct__field-label">Urgency <span class="itsm-ct__required">*</span></div>
                                    <div class="itsm-ct__btn-group itsm-ct__btn-group--urgency" id="urgencyButtons" runat="server"></div>
                                    <asp:HiddenField ID="hfSelectedUrgencyId" runat="server" />
                                </div>
                            </div>
                        </div>

                        <%-- ============================================================
                             STEP 6 — Ticket Details
                             ============================================================ --%>
                        <div class="itsm-ct__section" id="secDetails">
                            <div class="itsm-ct__heading">
                                <span class="itsm-ct__step">6</span> Ticket Details
                                <span class="itsm-ct__label">* Title required</span>
                            </div>
                            <div class="itsm-ct__field">
                                <label class="itsm-ct__field-label" for="<%= txtTitle.ClientID %>">
                                    Title <span class="itsm-ct__required">*</span>
                                </label>
                                <asp:TextBox ID="txtTitle" runat="server"
                                    CssClass="form-control itsm-ct__field-input"
                                    MaxLength="200" placeholder="Brief summary of the issue" />
                                <asp:RequiredFieldValidator ID="rfvTitle" runat="server"
                                    ControlToValidate="txtTitle"
                                    ErrorMessage="Title is required."
                                    Display="Dynamic" CssClass="validation-msg"
                                    ValidationGroup="CreateTicket" />
                            </div>
                            <div class="itsm-ct__field">
                                <label class="itsm-ct__field-label" for="<%= txtDescription.ClientID %>">Description</label>
                                <asp:TextBox ID="txtDescription" runat="server"
                                    CssClass="form-control itsm-ct__field-input"
                                    TextMode="MultiLine" Rows="5"
                                    placeholder="Describe the issue, steps to reproduce, and impact" />
                            </div>
                            <div class="itsm-ct__field">
                                <label class="itsm-ct__field-label" for="<%= fuAttachments.ClientID %>">
                                    Attachments <span class="itsm-ct__label">optional, 20 MB each</span>
                                </label>
                                <asp:FileUpload ID="fuAttachments" runat="server" AllowMultiple="true"
                                    CssClass="form-control itsm-ct__field-input"
                                    accept=".pdf,.doc,.docx,.xls,.xlsx,.txt,.csv,.png,.jpg,.jpeg,.gif,.zip" />
                            </div>

                            <%-- Change Request drafts: only for the Company IT Team / Global IT Head. --%>
                            <asp:Panel ID="pnlDraftTools" runat="server" Visible="false">
                                <asp:Panel ID="pnlDraftFiles" runat="server" Visible="false" CssClass="itsm-ct__field">
                                    <div class="itsm-ct__field-label">
                                        Files already saved on this draft
                                        <span class="itsm-ct__label">tick to remove</span>
                                    </div>
                                    <asp:Repeater ID="rptDraftFiles" runat="server">
                                        <ItemTemplate>
                                            <div class="itsm-ct__draft-file">
                                                <asp:HiddenField ID="hfFileId" runat="server" Value='<%# Eval("Id") %>' />
                                                <asp:CheckBox ID="chkRemoveFile" runat="server"
                                                    Text='<%# Server.HtmlEncode(Convert.ToString(Eval("FileName"))) %>' />
                                            </div>
                                        </ItemTemplate>
                                    </asp:Repeater>
                                </asp:Panel>
                                <div class="itsm-ct__field" id="draftDateBox" style="display: none;">
                                    <label class="itsm-ct__field-label" for="<%= txtPlannedDate.ClientID %>">
                                        Planned submit date <span class="itsm-ct__label">optional, used for drafts</span>
                                    </label>
                                    <asp:TextBox ID="txtPlannedDate" runat="server" TextMode="Date"
                                        CssClass="form-control itsm-ct__field-input" />
                                    <div class="itsm-ct__hint">
                                        Save as Draft keeps this Change Request private to you with no ticket number.
                                        Create Ticket submits it for approval now.
                                    </div>
                                </div>
                            </asp:Panel>
                        </div>

                        <%-- ============================================================
                             SUBMIT
                             ============================================================ --%>
                        <div class="itsm-ct__section">
                            <div class="ln_solid"></div>
                            <div class="itsm-ct__actions">
                                <asp:Button ID="btnSubmit" runat="server" Text="Create Ticket"
                                    CssClass="btn btn-success itsm-ct__submit"
                                    ValidationGroup="CreateTicket"
                                    OnClientClick="return ITSM.CreateTicket.onSubmit();"
                                    OnClick="btnSubmit_Click" />
                                <asp:Panel ID="pnlDraftActions" runat="server" Visible="false" CssClass="itsm-ct__draft-actions">
                                    <asp:LinkButton ID="btnSaveDraft" runat="server"
                                        CssClass="btn itsm-draft-btn" style="display: none;"
                                        CausesValidation="false"
                                        OnClientClick="return ITSM.CreateTicket.onSaveDraft();"
                                        OnClick="btnSaveDraft_Click"><i class="fa fa-floppy-o" aria-hidden="true"></i> Save as Draft</asp:LinkButton>
                                    <asp:HyperLink ID="lnkMyDrafts" runat="server"
                                        NavigateUrl="~/ITSM/UI/CrDrafts.aspx"
                                        CssClass="btn itsm-draft-btn itsm-draft-btn--outline"><i class="fa fa-pencil-square-o" aria-hidden="true"></i> My CR Drafts</asp:HyperLink>
                                </asp:Panel>
                                <asp:Button ID="btnReset" runat="server" Text="Cancel"
                                    CssClass="btn btn-default itsm-ct__cancel"
                                    CausesValidation="false"
                                    OnClientClick="ITSM.CreateTicket.onReset(); return false;" />
                                <span id="submitSpinner" class="itsm-ct__spinner">
                                    <i class="fa fa-spinner fa-spin"></i> Creating ticket...
                                </span>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <asp:HiddenField ID="hfCategoryData" runat="server" />
    <asp:HiddenField ID="hfTaxonomyAvailability" runat="server" />
    <asp:HiddenField ID="hfDraftId" runat="server" />

    <script type="text/javascript">
        var ITSM = ITSM || {};
        ITSM.CreateTicket = (function () {
            var _catData = [];
            var _availability = null;
            var _submitting = false;
            var _el = {
                catCards: '<%= categoryCards.ClientID %>',
                rtCards: '<%= requestTypeCards.ClientID %>',
                hfCat: '<%= hfSelectedCategoryId.ClientID %>',
                hfSub: '<%= hfSelectedSubCategoryId.ClientID %>',
                hfItem: '<%= hfSelectedItemId.ClientID %>',
                hfImpact: '<%= hfSelectedImpactId.ClientID %>',
                hfUrgency: '<%= hfSelectedUrgencyId.ClientID %>',
                hfRt: '<%= hfSelectedRequestTypeId.ClientID %>',
                hfTaxonomy: '<%= hfTaxonomyAvailability.ClientID %>',
                title: '<%= txtTitle.ClientID %>',
                impactBtns: '<%= impactButtons.ClientID %>',
                urgencyBtns: '<%= urgencyButtons.ClientID %>',
                btnSubmit: '<%= btnSubmit.ClientID %>',
                btnSaveDraft: '<%= btnSaveDraft.ClientID %>',
                hfDraft: '<%= hfDraftId.ClientID %>'
            };
            var _crTypeId = <%= CrRequestTypeId %>;

            function init() {
                var raw = document.getElementById('<%= hfCategoryData.ClientID %>');
                if (raw && raw.value) {
                    try { _catData = JSON.parse(raw.value); } catch (e) { _catData = []; }
                }
                var tax = document.getElementById(_el.hfTaxonomy);
                if (tax && tax.value) {
                    try { _availability = JSON.parse(tax.value); } catch (e) { _availability = null; }
                }
                attachHandlers();
                applySemanticStyles();
                restoreFromHidden();
            }

            function attachHandlers() {
                // Request Type cards — event delegation
                var rtContainer = document.getElementById(_el.rtCards);
                if (rtContainer) {
                    rtContainer.addEventListener('click', function (e) {
                        var card = e.target.closest('.itsm-ct__option');
                        if (card) onRequestTypeSelect(parseInt(card.getAttribute('data-id'), 10));
                    });
                    rtContainer.addEventListener('keydown', function (e) {
                        if (e.key === 'Enter' || e.key === ' ') {
                            var card = e.target.closest('.itsm-ct__option');
                            if (card) { e.preventDefault(); onRequestTypeSelect(parseInt(card.getAttribute('data-id'), 10)); }
                        }
                    });
                }
                // Category cards — event delegation
                var catContainer = document.getElementById(_el.catCards);
                if (catContainer) {
                    catContainer.addEventListener('click', function (e) {
                        var card = e.target.closest('.itsm-ct__option');
                        if (card) onCategoryClick(parseInt(card.getAttribute('data-id'), 10));
                    });
                    catContainer.addEventListener('keydown', function (e) {
                        if (e.key === 'Enter' || e.key === ' ') {
                            var card = e.target.closest('.itsm-ct__option');
                            if (card) { e.preventDefault(); onCategoryClick(parseInt(card.getAttribute('data-id'), 10)); }
                        }
                    });
                }
            }

            function lockSection(id) {
                var el = document.getElementById(id);
                if (!el) return;
                el.classList.add('itsm-ct__dependent--locked');
                el.classList.remove('itsm-ct__dependent--unlocked');
            }
            function unlockSection(id) {
                var el = document.getElementById(id);
                if (!el) return;
                el.classList.remove('itsm-ct__dependent--locked');
                el.classList.add('itsm-ct__dependent--unlocked');
            }

            function onRequestTypeSelect(id) {
                document.getElementById(_el.hfRt).value = id;
                selectOptionCards(_el.rtCards, id);
                applyAvailability(id);
                refreshTitle();
                refreshDraftTools();
            }

            function availabilityFor(requestTypeId) {
                if (!_availability || !_availability.length) return null;
                for (var i = 0; i < _availability.length; i++) {
                    if (parseInt(_availability[i].RequestTypeId, 10) === requestTypeId) {
                        return _availability[i];
                    }
                }
                return null;
            }

            function scopeRows(requestTypeId, parentId) {
                var entry = availabilityFor(requestTypeId);
                if (!entry || !entry.Scope) return null;
                var rows = [];
                for (var i = 0; i < entry.Scope.length; i++) {
                    if (entry.Scope[i].ParentId === parentId) rows.push(entry.Scope[i]);
                }
                return rows.length === 0 ? null : rows;
            }

            function categoryAllowed(requestTypeId, parentId, categoryId) {
                var rows = scopeRows(requestTypeId, parentId);
                if (!rows) return true;
                for (var i = 0; i < rows.length; i++) {
                    if (rows[i].CategoryId === categoryId) return true;
                }
                return false;
            }

            function itemAllowed(requestTypeId, parentId, categoryId, itemId) {
                var rows = scopeRows(requestTypeId, parentId);
                if (!rows) return true;
                var listed = false;
                for (var i = 0; i < rows.length; i++) {
                    if (rows[i].CategoryId !== categoryId) continue;
                    if (!rows[i].ItemId) return true;
                    listed = true;
                    if (rows[i].ItemId === itemId) return true;
                }
                return !listed;
            }

            function clearCategorySelection() {
                document.getElementById(_el.hfCat).value = '';
                document.getElementById(_el.hfSub).value = '';
                document.getElementById(_el.hfItem).value = '';
                selectOptionCards(_el.catCards, 0);
                var subDdl = document.getElementById('ddlSubCategoryClient');
                if (subDdl) subDdl.innerHTML = '<option value="">-- Select Category --</option>';
                var itemDdl = document.getElementById('ddlItemClient');
                if (itemDdl) itemDdl.innerHTML = '<option value="">-- Select Sub-Category (optional) --</option>';
                lockSection('secSubCategory');
                lockSection('secItem');
            }

            function applyAvailability(id) {
                var entry = availabilityFor(id);
                if (!_availability) return;
                var allowed = entry && entry.Parents ? entry.Parents : [];
                var allowedSet = {};
                for (var i = 0; i < allowed.length; i++) allowedSet[String(allowed[i])] = true;
                var container = document.getElementById(_el.catCards);
                if (!container) return;
                var cards = container.querySelectorAll('.itsm-ct__option');
                var current = document.getElementById(_el.hfCat).value;
                var currentOk = false;
                for (var j = 0; j < cards.length; j++) {
                    var cid = cards[j].getAttribute('data-id');
                    var show = !!allowedSet[cid];
                    cards[j].style.display = show ? '' : 'none';
                    if (show && cid === current) currentOk = true;
                }
                if (current && !currentOk) {
                    clearCategorySelection();
                    return;
                }
                if (!current || !currentOk) return;
                var parentId = parseInt(current, 10);
                var subVal = document.getElementById(_el.hfSub).value;
                var subId = subVal ? parseInt(subVal, 10) : 0;
                if (subId && !categoryAllowed(id, parentId, subId)) {
                    document.getElementById(_el.hfSub).value = '';
                    document.getElementById(_el.hfItem).value = '';
                    subId = 0;
                }
                populateSubCategories(parentId);
                var subDdl = document.getElementById('ddlSubCategoryClient');
                if (subId && subDdl) subDdl.value = String(subId);
                if (!subId) {
                    document.getElementById(_el.hfItem).value = '';
                    lockSection('secItem');
                    return;
                }
                var itemVal = document.getElementById(_el.hfItem).value;
                var itemId = itemVal ? parseInt(itemVal, 10) : 0;
                if (itemId && !itemAllowed(id, parentId, subId, itemId)) {
                    document.getElementById(_el.hfItem).value = '';
                    itemId = 0;
                }
                unlockSection('secItem');
                populateItems(subId);
                var itemDdl = document.getElementById('ddlItemClient');
                if (itemId && itemDdl) itemDdl.value = String(itemId);
            }

            function onCategoryClick(categoryId) {
                document.getElementById(_el.hfCat).value = categoryId;
                document.getElementById(_el.hfSub).value = '';
                document.getElementById(_el.hfItem).value = '';
                selectOptionCards(_el.catCards, categoryId);
                unlockSection('secSubCategory');
                populateSubCategories(categoryId);
                lockSection('secItem');
                refreshTitle();
            }

            // Display order is the array order from the server: SortOrder, then Id.
            function populateSubCategories(catId) {
                var ddl = document.getElementById('ddlSubCategoryClient');
                ddl.innerHTML = '<option value="">-- Select Category --</option>';
                var requestTypeId = parseInt(document.getElementById(_el.hfRt).value, 10) || 0;
                for (var i = 0; i < _catData.length; i++) {
                    if (_catData[i].Id === catId) {
                        var subs = _catData[i].SubCategories || [];
                        for (var j = 0; j < subs.length; j++) {
                            if (!categoryAllowed(requestTypeId, catId, subs[j].Id)) continue;
                            var o = document.createElement('option');
                            o.value = subs[j].Id; o.text = subs[j].Name;
                            ddl.appendChild(o);
                        }
                        break;
                    }
                }
            }

            function onSubCategoryChange(val) {
                document.getElementById(_el.hfSub).value = val;
                document.getElementById(_el.hfItem).value = '';
                if (val) {
                    unlockSection('secItem');
                    populateItems(parseInt(val, 10));
                } else {
                    lockSection('secItem');
                }
                refreshTitle();
            }

            // Item order is the array order from the server: SortOrder, then Id.
            function populateItems(subId) {
                var ddl = document.getElementById('ddlItemClient');
                ddl.innerHTML = '<option value="">-- Select Sub-Category (optional) --</option>';
                var catId = parseInt(document.getElementById(_el.hfCat).value, 10);
                for (var i = 0; i < _catData.length; i++) {
                    if (_catData[i].Id === catId) {
                        var subs = _catData[i].SubCategories || [];
                        for (var j = 0; j < subs.length; j++) {
                            if (subs[j].Id === subId) {
                                var items = subs[j].Items || [];
                                var requestTypeId = parseInt(document.getElementById(_el.hfRt).value, 10) || 0;
                                var parentId = parseInt(document.getElementById(_el.hfCat).value, 10) || 0;
                                for (var k = 0; k < items.length; k++) {
                                    if (!itemAllowed(requestTypeId, parentId, subId, items[k].Id)) continue;
                                    var o = document.createElement('option');
                                    o.value = items[k].Id; o.text = items[k].Name;
                                    ddl.appendChild(o);
                                }
                                break;
                            }
                        }
                        break;
                    }
                }
            }

            function onItemChange(val) {
                document.getElementById(_el.hfItem).value = val;
                refreshTitle();
            }

            function semanticLevel(text, index) {
                var t = (text || '').toLowerCase();
                if (t.indexOf('high') !== -1) return 'high';
                if (t.indexOf('medium') !== -1) return 'medium';
                if (t.indexOf('low') !== -1) return 'low';
                if (index === 0) return 'low';
                if (index === 1) return 'medium';
                return 'high';
            }

            function ensureBtnIcon(el, faClass) {
                if (!el || el.querySelector('.itsm-ct__btn-icon')) return;
                var icon = document.createElement('i');
                icon.className = 'fa ' + faClass + ' itsm-ct__btn-icon';
                icon.setAttribute('aria-hidden', 'true');
                el.insertBefore(icon, el.firstChild);
            }

            function applySemanticGroup(containerId, kind) {
                var icons = kind === 'impact'
                    ? { low: 'fa-user', medium: 'fa-users', high: 'fa-building' }
                    : { low: 'fa-clock-o', medium: 'fa-line-chart', high: 'fa-hand-paper-o' };
                var btns = document.querySelectorAll('#' + containerId + ' .itsm-ct__btn');
                for (var i = 0; i < btns.length; i++) {
                    var level = semanticLevel(btns[i].textContent, i);
                    btns[i].classList.add('itsm-ct__btn--' + level);
                    ensureBtnIcon(btns[i], icons[level]);
                }
            }

            function applySemanticStyles() {
                applySemanticGroup(_el.impactBtns, 'impact');
                applySemanticGroup(_el.urgencyBtns, 'urgency');
            }

            function selectBtnGroup(containerId, hfId, id) {
                document.getElementById(hfId).value = id;
                var btns = document.querySelectorAll('#' + containerId + ' .itsm-ct__btn');
                for (var i = 0; i < btns.length; i++) {
                    if (parseInt(btns[i].getAttribute('data-id'), 10) === id)
                        btns[i].classList.add('itsm-ct__btn--selected');
                    else btns[i].classList.remove('itsm-ct__btn--selected');
                }
            }

            function showError(msg) {
                var el = document.getElementById('clientError');
                el.textContent = msg; el.style.display = 'block';
            }
            function hideError() {
                var el = document.getElementById('clientError');
                el.textContent = ''; el.style.display = 'none';
            }

            function restoreFromHidden() {
                var rtVal = document.getElementById(_el.hfRt).value;
                if (rtVal) {
                    selectOptionCards(_el.rtCards, parseInt(rtVal, 10));
                }

                var catVal = document.getElementById(_el.hfCat).value;
                if (catVal) {
                    var catId = parseInt(catVal, 10);
                    selectOptionCards(_el.catCards, catId);
                    unlockSection('secSubCategory');
                    populateSubCategories(catId);
                    var subVal = document.getElementById(_el.hfSub).value;
                    if (subVal) {
                        var subDdl = document.getElementById('ddlSubCategoryClient');
                        if (subDdl) subDdl.value = subVal;
                        unlockSection('secItem');
                        populateItems(parseInt(subVal, 10));
                        var itemVal = document.getElementById(_el.hfItem).value;
                        var itemDdl = document.getElementById('ddlItemClient');
                        if (itemVal && itemDdl) itemDdl.value = itemVal;
                    }
                }

                var impactVal = document.getElementById(_el.hfImpact).value;
                if (impactVal) {
                    selectBtnGroup(_el.impactBtns, _el.hfImpact, parseInt(impactVal, 10));
                }
                var urgencyVal = document.getElementById(_el.hfUrgency).value;
                if (urgencyVal) {
                    selectBtnGroup(_el.urgencyBtns, _el.hfUrgency, parseInt(urgencyVal, 10));
                }

                if (rtVal) applyAvailability(parseInt(rtVal, 10));
                refreshDraftTools();
            }

            // Change Request drafts: the Save as Draft button and the planned date
            // appear only while the Change Request type is selected.
            function refreshDraftTools() {
                var rt = parseInt(document.getElementById(_el.hfRt).value, 10) || 0;
                var isCr = _crTypeId > 0 && rt === _crTypeId;
                var btn = document.getElementById(_el.btnSaveDraft);
                if (btn) btn.style.display = isCr ? '' : 'none';
                var box = document.getElementById('draftDateBox');
                if (box) box.style.display = isCr ? '' : 'none';
            }

            function onSaveDraft() {
                hideError();
                var rt = parseInt(document.getElementById(_el.hfRt).value, 10) || 0;
                if (!(_crTypeId > 0 && rt === _crTypeId)) {
                    showError('Only a Change Request can be saved as a draft.');
                    return false;
                }
                var title = document.getElementById(_el.title);
                if (!title || !trimText(title.value)) {
                    showError('Enter a title before saving the draft.');
                    return false;
                }
                return true;
            }

            function selectOptionCards(containerId, id) {
                var cards = document.querySelectorAll('#' + containerId + ' .itsm-ct__option');
                for (var i = 0; i < cards.length; i++) {
                    var cid = parseInt(cards[i].getAttribute('data-id'), 10);
                    if (cid === id) cards[i].classList.add('itsm-ct__option--selected');
                    else cards[i].classList.remove('itsm-ct__option--selected');
                }
            }

            // R2: title is the displayed labels, in selection order.
            // Sub-Category is omitted unless one is selected. Segments that
            // do not fit in 200 characters are dropped from the right as
            // whole segments, so the value never ends with " / " or a cut
            // category name. A single label longer than 200 is clipped to
            // 200 UTF-16 code units without splitting a surrogate pair.
            var TITLE_MAX = 200;
            var TITLE_SEP = ' / ';

            function trimText(value) {
                return (value || '').replace(/^\s+|\s+$/g, '');
            }

            function selectedCardName(containerId) {
                var container = document.getElementById(containerId);
                if (!container) return '';
                var name = container.querySelector('.itsm-ct__option--selected .itsm-ct__option-name');
                return name ? trimText(name.textContent) : '';
            }

            function selectedListName(selectId, hiddenId) {
                var hidden = document.getElementById(hiddenId);
                if (!hidden || !trimText(hidden.value)) return '';
                var ddl = document.getElementById(selectId);
                if (!ddl || ddl.selectedIndex < 0) return '';
                var opt = ddl.options[ddl.selectedIndex];
                if (!opt || !opt.value) return '';
                return trimText(opt.text);
            }

            function clipTitle(text) {
                if (text.length <= TITLE_MAX) return text;
                var end = TITLE_MAX;
                var code = text.charCodeAt(end - 1);
                if (code >= 0xD800 && code <= 0xDBFF) end -= 1;
                return text.substring(0, end);
            }

            function joinTitle(parts) {
                var kept = [];
                for (var i = 0; i < parts.length; i++) {
                    if (parts[i]) kept.push(parts[i]);
                }
                while (kept.length > 1 && kept.join(TITLE_SEP).length > TITLE_MAX) {
                    kept.pop();
                }
                return clipTitle(kept.join(TITLE_SEP));
            }

            function refreshTitle() {
                var box = document.getElementById(_el.title);
                if (!box) return;
                box.value = joinTitle([
                    selectedCardName(_el.rtCards),
                    selectedCardName(_el.catCards),
                    selectedListName('ddlSubCategoryClient', _el.hfSub),
                    selectedListName('ddlItemClient', _el.hfItem)
                ]);
            }

            function onSubmit() {
                hideError();
                if (_submitting) {
                    return false;
                }

                var rt = document.getElementById(_el.hfRt).value;
                var cat = document.getElementById(_el.hfCat).value;
                var sub = document.getElementById(_el.hfSub).value;
                var impact = document.getElementById(_el.hfImpact).value;
                var urgency = document.getElementById(_el.hfUrgency).value;

                if (!rt) { showError('Please select a request type.'); return false; }
                if (!cat) { showError('Please select a parent category.'); return false; }
                if (!sub) { showError('Please select a category.'); return false; }
                if (!impact) { showError('Please select an impact level.'); return false; }
                if (!urgency) { showError('Please select an urgency level.'); return false; }

                // ASP.NET client validators (rfvTitle) must run BEFORE any busy
                // state. Failure: no POST, button stays a successful submit control.
                if (typeof Page_ClientValidate === 'function' &&
                    !Page_ClientValidate('CreateTicket')) {
                    return false;
                }

                // Do NOT disable the submit input before the postback. A
                // disabled submit is omitted from the POST, so ASP.NET never
                // raises btnSubmit_Click. After this handler returns true the
                // current submit is already in progress; delay-disable only
                // to block a second click on the still-visible page.
                _submitting = true;
                var sp = document.getElementById('submitSpinner');
                if (sp) sp.style.display = 'inline';
                var btn = document.getElementById(_el.btnSubmit);
                if (btn) {
                    window.setTimeout(function () { btn.disabled = true; }, 0);
                }
                return true;
            }

            function onReset() {
                _submitting = false;
                hideError();
                var draft = document.getElementById(_el.hfDraft);
                if (draft && draft.value) {
                    // Editing a saved draft: Cancel leaves the form; the draft stays as saved.
                    window.location.href = 'CrDrafts.aspx';
                    return;
                }
                // Clear hidden fields
                var hfs = [_el.hfRt, _el.hfCat, _el.hfSub, _el.hfItem, _el.hfImpact, _el.hfUrgency];
                for (var i = 0; i < hfs.length; i++) document.getElementById(hfs[i]).value = '';
                // Remove active from all option cards
                var opts = document.querySelectorAll('.itsm-ct__option--selected');
                for (var j = 0; j < opts.length; j++) opts[j].classList.remove('itsm-ct__option--selected');
                // Remove active from btn groups
                var btns = document.querySelectorAll('.itsm-ct__btn--selected');
                for (var k = 0; k < btns.length; k++) btns[k].classList.remove('itsm-ct__btn--selected');
                // Lock dependent sections
                lockSection('secSubCategory');
                lockSection('secItem');
                var files = document.getElementById('<%= fuAttachments.ClientID %>');
                if (files) files.value = '';
                // Reset selects
                var subDdl = document.getElementById('ddlSubCategoryClient');
                if (subDdl) subDdl.innerHTML = '<option value="">-- Select Category --</option>';
                var itemDdl = document.getElementById('ddlItemClient');
                if (itemDdl) itemDdl.innerHTML = '<option value="">-- Select Sub-Category (optional) --</option>';
                refreshTitle();
                refreshDraftTools();
            }

            return {
                init: init,
                onSaveDraft: onSaveDraft,
                onSubCategoryChange: onSubCategoryChange,
                onItemChange: onItemChange,
                onSubmit: onSubmit,
                onReset: onReset,
                onImpactSelect: function (id) { selectBtnGroup(_el.impactBtns, _el.hfImpact, id); },
                onUrgencySelect: function (id) { selectBtnGroup(_el.urgencyBtns, _el.hfUrgency, id); }
            };
        })();

        if (document.readyState === 'loading')
            document.addEventListener('DOMContentLoaded', ITSM.CreateTicket.init);
        else ITSM.CreateTicket.init();
    </script>
</asp:Content>
