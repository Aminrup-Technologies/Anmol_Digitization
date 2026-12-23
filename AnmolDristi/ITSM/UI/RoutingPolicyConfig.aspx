<%-- ========================================================================
     File:    RoutingPolicyConfig.aspx
     Layer:   UI — Presentation
     When:    2026-12-21
     What:    Routing order per request type (12 steps) and where branch
              routing applies (request type × Parent Category).
     Why:     Branch routing layer, design §3.3, §4.3, §4.5 (O-4 option B).
              Reuses ITSM.ApprovalConfig.Manage (O-5).
     ======================================================================== --%>
<%@ Page Title="ITSM | Routing Policy" Language="C#" MasterPageFile="~/Dristi.Master"
    AutoEventWireup="true" CodeBehind="RoutingPolicyConfig.aspx.cs"
    Inherits="AnmolDristi.ITSM.UI.RoutingPolicyConfig" %>
<%@ Register Src="~/ITSM/UI/ItsmProcessingOverlay.ascx" TagPrefix="itsm" TagName="Processing" %>
<%@ Register Src="~/ITSM/UI/ItsmDialog.ascx" TagPrefix="itsm" TagName="Dialog" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style type="text/css">
        .rp-steps td, .rp-steps th { vertical-align: middle !important; }
        .rp-steps tr.rp-fixed td { background: #f5f7fa; color: #5a6470; font-style: italic; }
        .rp-steps tr.rp-off td { color: #9aa3ad; }
        .rp-branch { color: #1a6fb5; font-weight: 600; }
        .rp-applicability select { min-width: 150px; }
        .rp-source { display: block; margin: 6px 0 12px 0; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <itsm:Processing runat="server" />
    <itsm:Dialog runat="server" />
    <div class="right_col" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">
                <div class="x_panel">
                    <div class="x_title">
                        <h2><i class="fa fa-random"></i> Routing Policy</h2>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <p>
                            New tickets are routed by trying these steps in order. The first step with an eligible
                            mapping decides the support agent or support group. Service branch steps use mappings made
                            for the ticket's service branch; company-wide steps use company-wide mappings.
                            Service branch steps are skipped when a ticket has no service branch, or when branch
                            routing is off for its request type and Parent Category (see the grid below).
                        </p>
                        <p>
                            A request type without its own order uses the "All types" order. With no saved order the
                            built-in default applies: service branch first, then company-wide.
                            Changes apply to new tickets only.
                        </p>
                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>
                        <div class="form-inline" style="margin-bottom: 6px;">
                            <label for="<%= ddlScope.ClientID %>">Order for</label>
                            <asp:DropDownList ID="ddlScope" runat="server" CssClass="form-control input-sm"
                                AutoPostBack="true" OnSelectedIndexChanged="ddlScope_SelectedIndexChanged"
                                Style="margin-left: 6px; min-width: 260px;" />
                        </div>
                        <asp:Label ID="lblSource" runat="server" CssClass="rp-source" />
                        <table class="table table-bordered rp-steps">
                            <thead>
                                <tr>
                                    <th style="width: 50px;">#</th>
                                    <th>Mapping</th>
                                    <th>Scope</th>
                                    <th>Level</th>
                                    <th style="width: 80px; text-align: center;">Active</th>
                                    <th style="width: 120px;">Move</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="rptSteps" runat="server" OnItemCommand="rptSteps_ItemCommand">
                                    <ItemTemplate>
                                        <tr class='<%# (bool)Eval("IsActive") ? "" : "rp-off" %>'>
                                            <td><%# Container.ItemIndex + 1 %></td>
                                            <td><%#: Eval("KindText") %></td>
                                            <td class='<%# (string)Eval("Scope") == "Branch" ? "rp-branch" : "" %>'><%#: Eval("ScopeText") %></td>
                                            <td><%#: Eval("LevelText") %></td>
                                            <td style="text-align: center;">
                                                <asp:CheckBox ID="chkActive" runat="server" Checked='<%# Eval("IsActive") %>' />
                                            </td>
                                            <td>
                                                <asp:LinkButton ID="lnkUp" runat="server" CommandName="Up"
                                                    CommandArgument='<%# Container.ItemIndex %>' CssClass="btn btn-default btn-xs"
                                                    CausesValidation="false" ToolTip="Move up"
                                                    Visible='<%# Container.ItemIndex > 0 %>'><i class="fa fa-arrow-up"></i></asp:LinkButton>
                                                <asp:LinkButton ID="lnkDown" runat="server" CommandName="Down"
                                                    CommandArgument='<%# Container.ItemIndex %>' CssClass="btn btn-default btn-xs"
                                                    CausesValidation="false" ToolTip="Move down"
                                                    Visible='<%# Container.ItemIndex < 11 %>'><i class="fa fa-arrow-down"></i></asp:LinkButton>
                                            </td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                                <tr class="rp-fixed">
                                    <td>&mdash;</td>
                                    <td colspan="5">Then the company default support group (always last; set on the Support Groups page).</td>
                                </tr>
                                <tr class="rp-fixed">
                                    <td>&mdash;</td>
                                    <td colspan="5">If nothing above applies, the ticket is not created and the requester is told routing is not configured.</td>
                                </tr>
                            </tbody>
                        </table>
                        <p class="text-muted">
                            Moving a step or changing Active changes this editor only. Select Save order to apply it.
                        </p>
                        <div class="form-inline">
                            <asp:Button ID="btnSavePolicy" runat="server" Text="Save order"
                                CssClass="btn btn-primary btn-sm" CausesValidation="false"
                                OnClick="btnSavePolicy_Click" />
                            <asp:Button ID="btnResetDefault" runat="server" Text="Reset editor to built-in default"
                                CssClass="btn btn-default btn-sm" CausesValidation="false"
                                OnClick="btnResetDefault_Click" />
                            <asp:Button ID="btnDeletePolicy" runat="server" Text="Remove saved order"
                                CssClass="btn btn-warning btn-sm" CausesValidation="false"
                                OnClick="btnDeletePolicy_Click"
                                OnClientClick="return ItsmDialog.confirmClick(this, { title: 'Remove saved order', message: 'New tickets will use the next order in line: the All types order for a request type, or the built-in default.', okText: 'Remove', tone: 'danger' });" />
                        </div>
                    </div>
                </div>

                <div class="x_panel">
                    <div class="x_title">
                        <h2 id="itsm-branch-applicability"><i class="fa fa-th"></i> Where branch routing applies</h2>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <p>
                            Turn branch routing off for a request type and Parent Category to route those tickets
                            company-wide even when they have a service branch. A request type set to
                            "Same as All types" follows the All types column; with no setting, branch routing applies.
                        </p>
                        <asp:Label ID="lblApplicabilityMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>
                        <div class="table-responsive rp-applicability">
                            <asp:Literal ID="litApplicability" runat="server" />
                        </div>
                        <asp:Button ID="btnSaveApplicability" runat="server" Text="Save applicability"
                            CssClass="btn btn-primary btn-sm" CausesValidation="false"
                            OnClick="btnSaveApplicability_Click" />
                    </div>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
