<%-- ========================================================================
     File:    SlaConfig.aspx
     Layer:   UI — Presentation
     When:    2026-11-26
     What:    R7 SLA calendar + policy admin. Permission ITSM.SlaConfig.Manage.
     Why:     Persist Response/Resolution policy configuration under company scope.
     ======================================================================== --%>
<%@ Page Title="ITSM SLA Configuration" Language="C#" MasterPageFile="~/Dristi.Master"
    AutoEventWireup="true" CodeBehind="SlaConfig.aspx.cs"
    Inherits="AnmolDristi.ITSM.UI.SlaConfig" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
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
                            Business hours are Monday–Friday, 09:00–18:00 IST. One active policy covers the whole company.
                            A generic example is 4h response, 24h resolution, 80% warning, pause on On Hold.
                        </p>
                        <asp:Button ID="btnCreateGeneric" runat="server" Text="Create generic example"
                            CssClass="btn btn-success" OnClick="btnCreateGeneric_Click" />
                    </div>
                </div>

                <div class="x_panel">
                    <div class="x_title">
                        <h3>Service calendars</h3>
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
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>

                <div class="x_panel">
                    <div class="x_title">
                        <h3>SLA policies</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:HiddenField ID="hfPolicyId" runat="server" />
                        <asp:Label ID="lblEditMode" runat="server"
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

            </div>
        </div>
    </div>
</asp:Content>
