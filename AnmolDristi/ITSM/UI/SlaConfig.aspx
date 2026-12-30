<%-- ========================================================================
     File:    SlaConfig.aspx
     Layer:   UI — Presentation
     When:    2026-11-26 / 2026-11-29
     What:    R7 SLA calendar + policy admin. Permission ITSM.SlaConfig.Manage.
     Why:     Persist Response/Resolution policy configuration under company scope.
     ======================================================================== --%>
<%@ Page Title="ITSM SLA Configuration" Language="C#" MasterPageFile="~/Dristi.Master"
    AutoEventWireup="true" CodeBehind="SlaConfig.aspx.cs"
    Inherits="AnmolDristi.ITSM.UI.SlaConfig" %>
<%@ Register Src="~/ITSM/UI/ItsmProcessingOverlay.ascx" TagPrefix="itsm" TagName="Processing" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <itsm:Processing runat="server" />
    <div class="right_col" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">

                <div class="x_panel">
                    <div class="x_title">
                        <h2><i class="fa fa-clock-o"></i> ITSM SLA Configuration</h2>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>
                        <p class="text-muted">
                            New clocks use the ticket service branch when it has one, otherwise the home branch.
                            Each enrolled, active Company Branch can keep its own calendar, working hours,
                            holidays, and TAT policy. Company default is the fallback when a branch has no
                            calendar or no branch TAT rule. New calendars default to Monday–Friday, 09:00–18:00 IST.
                        </p>
                        <asp:Label ID="lblBranchSchema" runat="server" CssClass="text-warning"
                            Style="display: block; margin-bottom: 8px;"></asp:Label>
                        <div class="form-inline" style="margin-bottom: 12px;">
                            <label for="<%= ddlBranchScope.ClientID %>">Branch scope</label>
                            <asp:DropDownList ID="ddlBranchScope" runat="server" CssClass="form-control"
                                AutoPostBack="true" OnSelectedIndexChanged="ddlBranchScope_SelectedIndexChanged" />
                        </div>
                        <asp:Button ID="btnCreateGeneric" runat="server" Text="Create generic example"
                            CssClass="btn btn-success" OnClick="btnCreateGeneric_Click" />
                        <asp:Button ID="btnEnsureBranchCalendar" runat="server" Text="Create calendar for this branch"
                            CssClass="btn btn-default" OnClick="btnEnsureBranchCalendar_Click" />
                    </div>
                </div>

                <div class="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-sla-calendars">Service calendars</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <p class="text-muted">New calendars use Monday–Friday 09:00–18:00 IST. Save updates the name or active flag.</p>
                        <div class="form-inline" style="margin-bottom: 12px;">
                            <asp:TextBox ID="txtCalendarName" runat="server" CssClass="form-control"
                                placeholder="Calendar name" MaxLength="100" />
                            <asp:Button ID="btnCreateCalendar" runat="server" Text="Create calendar"
                                CssClass="btn btn-primary" OnClick="btnCreateCalendar_Click" />
                        </div>
                        <asp:GridView ID="gvCalendars" runat="server" CssClass="table table-bordered table-striped"
                            AutoGenerateColumns="false" EmptyDataText="No calendars yet."
                            DataKeyNames="Id" OnRowCommand="gvCalendars_RowCommand">
                            <Columns>
                                <asp:TemplateField HeaderText="Name">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtRowCalendarName" runat="server" CssClass="form-control"
                                            MaxLength="100" Text='<%# Eval("Name") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="TimeZoneId" HeaderText="Time zone" />
                                <asp:BoundField DataField="LatestVersionNumber" HeaderText="Version" />
                                <asp:TemplateField HeaderText="Active">
                                    <ItemTemplate>
                                        <asp:CheckBox ID="chkCalendarActive" runat="server"
                                            Checked='<%# (bool)Eval("IsActive") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField>
                                    <ItemTemplate>
                                        <asp:Button ID="btnSaveCalendar" runat="server" Text="Save"
                                            CssClass="btn btn-default btn-xs"
                                            CommandName="SaveCalendar"
                                            CommandArgument='<%# Eval("Id") %>' />
                                        <asp:Button ID="btnSelectCalendar" runat="server" Text="Hours / Holidays"
                                            CssClass="btn btn-default btn-xs"
                                            CommandName="SelectCalendar"
                                            CommandArgument='<%# Eval("Id") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>

                <div class="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-sla-hours">Working hours</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:HiddenField ID="hfHoursCalendarId" runat="server" />
                        <asp:Label ID="lblHoursCalendar" runat="server"
                            Style="display: block; margin-bottom: 8px;"></asp:Label>
                        <div class="form-inline" style="margin-bottom: 12px;">
                            <asp:DropDownList ID="ddlHourDay" runat="server" CssClass="form-control" />
                            <asp:TextBox ID="txtHourOpen" runat="server" CssClass="form-control"
                                placeholder="09:00" MaxLength="5" Width="80px" />
                            <asp:TextBox ID="txtHourClose" runat="server" CssClass="form-control"
                                placeholder="18:00" MaxLength="5" Width="80px" />
                            <asp:Button ID="btnAddHourRow" runat="server" Text="Add interval"
                                CssClass="btn btn-default" OnClick="btnAddHourRow_Click" />
                            <asp:Button ID="btnSaveHours" runat="server" Text="Save working hours"
                                CssClass="btn btn-primary" OnClick="btnSaveHours_Click" />
                        </div>
                        <asp:GridView ID="gvHours" runat="server" CssClass="table table-bordered table-striped"
                            AutoGenerateColumns="false" EmptyDataText="Select a calendar, then add intervals."
                            OnRowCommand="gvHours_RowCommand">
                            <Columns>
                                <asp:BoundField DataField="DayName" HeaderText="Day" />
                                <asp:BoundField DataField="OpenTime" HeaderText="Open" />
                                <asp:BoundField DataField="CloseTime" HeaderText="Close" />
                                <asp:TemplateField>
                                    <ItemTemplate>
                                        <asp:Button ID="btnRemoveHour" runat="server" Text="Remove"
                                            CssClass="btn btn-default btn-xs"
                                            CommandName="RemoveHour"
                                            CommandArgument='<%# Container.DataItemIndex %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>

                <div class="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-sla-holidays">Holidays</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <p class="text-muted">Holidays apply to the latest version of the selected calendar.</p>
                        <div class="form-inline" style="margin-bottom: 12px;">
                            <asp:TextBox ID="txtHolidayDate" runat="server" CssClass="form-control"
                                placeholder="yyyy-MM-dd" MaxLength="10" Width="120px" />
                            <asp:TextBox ID="txtHolidayName" runat="server" CssClass="form-control"
                                placeholder="Holiday name" MaxLength="100" />
                            <asp:Button ID="btnAddHoliday" runat="server" Text="Add holiday"
                                CssClass="btn btn-primary" OnClick="btnAddHoliday_Click" />
                        </div>
                        <asp:GridView ID="gvHolidays" runat="server" CssClass="table table-bordered table-striped"
                            AutoGenerateColumns="false" EmptyDataText="No holidays on the latest version."
                            DataKeyNames="Id" OnRowCommand="gvHolidays_RowCommand">
                            <Columns>
                                <asp:BoundField DataField="HolidayDate" HeaderText="Date" DataFormatString="{0:yyyy-MM-dd}" />
                                <asp:BoundField DataField="Name" HeaderText="Name" />
                                <asp:TemplateField>
                                    <ItemTemplate>
                                        <asp:Button ID="btnRemoveHoliday" runat="server" Text="Remove"
                                            CssClass="btn btn-default btn-xs"
                                            CommandName="RemoveHoliday"
                                            CommandArgument='<%# Eval("Id") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>

                <div class="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-sla-policies">SLA policies</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:HiddenField ID="hfPolicyId" runat="server" />
                        <asp:Label ID="lblEditMode" runat="server"
                            Style="display: block; margin-bottom: 8px;"></asp:Label>
                        <asp:Label ID="lblPolicyFallback" runat="server" CssClass="text-muted"
                            Style="display: block; margin-bottom: 8px;"></asp:Label>
                        <div class="row" style="margin-bottom: 12px;">
                            <div class="col-md-2">
                                <label>Name</label>
                                <asp:TextBox ID="txtPolicyName" runat="server" CssClass="form-control" MaxLength="100" />
                            </div>
                            <div class="col-md-2">
                                <label>Calendar</label>
                                <asp:DropDownList ID="ddlCalendar" runat="server" CssClass="form-control" />
                            </div>
                            <div class="col-md-2">
                                <label>Response TAT</label>
                                <asp:TextBox ID="txtResponseHours" runat="server" CssClass="form-control" Text="4" />
                            </div>
                            <div class="col-md-2">
                                <label>Resolution TAT</label>
                                <asp:TextBox ID="txtResolutionHours" runat="server" CssClass="form-control" Text="24" />
                            </div>
                            <div class="col-md-1">
                                <label>Warning %</label>
                                <asp:TextBox ID="txtWarningPercent" runat="server" CssClass="form-control" Text="80" />
                            </div>
                            <div class="col-md-3" style="padding-top: 24px;">
                                <asp:CheckBox ID="chkPolicyActive" runat="server" Text="Active" Checked="true" />
                                <asp:Button ID="btnCreatePolicy" runat="server" Text="Save"
                                    CssClass="btn btn-primary" OnClick="btnCreatePolicy_Click" />
                                <asp:Button ID="btnCancelEdit" runat="server" Text="Clear"
                                    CssClass="btn btn-default" OnClick="btnCancelEdit_Click" />
                            </div>
                        </div>
                        <asp:GridView ID="gvPolicies" runat="server" CssClass="table table-bordered table-striped"
                            AutoGenerateColumns="false" EmptyDataText="No policies yet."
                            DataKeyNames="Id" OnRowCommand="gvPolicies_RowCommand"
                            OnRowDataBound="gvPolicies_RowDataBound">
                            <Columns>
                                <asp:BoundField DataField="Name" HeaderText="Policy" />
                                <asp:BoundField DataField="CalendarName" HeaderText="Calendar" />
                                <asp:BoundField DataField="ResponseHours" HeaderText="Response h" />
                                <asp:BoundField DataField="ResolutionHours" HeaderText="Resolution h" />
                                <asp:BoundField DataField="WarningPercent" HeaderText="Warn %" />
                                <asp:BoundField DataField="ApplicabilityCount" HeaderText="Rules" />
                                <asp:BoundField DataField="IsActive" HeaderText="Active" />
                                <asp:TemplateField>
                                    <ItemTemplate>
                                        <asp:Button ID="btnModifyPolicy" runat="server" Text="Modify"
                                            CssClass="btn btn-default btn-xs"
                                            CommandName="EditPolicy"
                                            CommandArgument='<%# Eval("Id") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Pause statuses">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtPauseStatuses" runat="server" CssClass="form-control"
                                            placeholder="On Hold" />
                                        <asp:Button ID="btnSavePause" runat="server" Text="Save pauses"
                                            CssClass="btn btn-default btn-xs"
                                            CommandName="SavePause"
                                            CommandArgument='<%# Eval("Id") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>

                <div class="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-sla-applicability">Applicability rules</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <p class="text-muted">
                            Leave a dimension blank for “any”. Runtime matching uses the same specificity
                            rules as ticket bind. Item-level rules are not edited here.
                            Branch rules use enrolled, active Company Branches only. A blank-branch
                            company rule still applies when no branch rule wins.
                        </p>
                        <asp:Label ID="lblApplicabilityFallback" runat="server" CssClass="text-muted"
                            Style="display: block; margin-bottom: 8px;"></asp:Label>
                        <div class="row" style="margin-bottom: 12px;">
                            <div class="col-md-2">
                                <label>Policy</label>
                                <asp:DropDownList ID="ddlApplicabilityPolicy" runat="server" CssClass="form-control" />
                            </div>
                            <div class="col-md-2">
                                <label>Priority</label>
                                <asp:DropDownList ID="ddlApplicabilityPriority" runat="server" CssClass="form-control" />
                            </div>
                            <div class="col-md-2">
                                <label>Category</label>
                                <asp:DropDownList ID="ddlApplicabilityCategory" runat="server" CssClass="form-control" />
                            </div>
                            <div class="col-md-2">
                                <label>Sub-category</label>
                                <asp:DropDownList ID="ddlApplicabilitySubCategory" runat="server" CssClass="form-control" />
                            </div>
                            <div class="col-md-2">
                                <label>Request type</label>
                                <asp:DropDownList ID="ddlApplicabilityRequestType" runat="server" CssClass="form-control" />
                            </div>
                            <div class="col-md-2">
                                <label>Branch</label>
                                <asp:DropDownList ID="ddlApplicabilityBranch" runat="server" CssClass="form-control" />
                            </div>
                        </div>
                        <div class="row" style="margin-bottom: 12px;">
                            <div class="col-md-3">
                                <label>Support group</label>
                                <asp:DropDownList ID="ddlApplicabilitySupportGroup" runat="server" CssClass="form-control" />
                            </div>
                            <div class="col-md-3" style="padding-top: 24px;">
                                <asp:Button ID="btnAddApplicability" runat="server" Text="Add rule"
                                    CssClass="btn btn-primary" OnClick="btnAddApplicability_Click" />
                            </div>
                        </div>
                        <asp:GridView ID="gvApplicabilities" runat="server" CssClass="table table-bordered table-striped"
                            AutoGenerateColumns="false" EmptyDataText="No dimension rules yet (company-wide only)."
                            DataKeyNames="Id" OnRowCommand="gvApplicabilities_RowCommand">
                            <Columns>
                                <asp:BoundField DataField="PolicyName" HeaderText="Policy" />
                                <asp:BoundField DataField="Summary" HeaderText="Match" />
                                <asp:BoundField DataField="SpecificityScore" HeaderText="Score" />
                                <asp:TemplateField>
                                    <ItemTemplate>
                                        <asp:Button ID="btnRemoveApplicability" runat="server" Text="Remove"
                                            CssClass="btn btn-default btn-xs"
                                            Visible='<%# Eval("CanRemove") %>'
                                            CommandName="RemoveApplicability"
                                            CommandArgument='<%# Eval("Id") %>' />
                                        <asp:Label ID="lblItemLocked" runat="server"
                                            Visible='<%# !(bool)Eval("CanRemove") %>'
                                            Text="Item-scoped (read-only here)" CssClass="text-muted" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>

            </div>
        </div>
    </div>
</asp:Content>
