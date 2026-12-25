<%-- ========================================================================
     File:    CrDrafts.aspx
     Layer:   UI - Presentation
     When:    2026-12-25
     What:    "My CR Drafts": the Change Requests the signed-in IT Team member
              has saved but not submitted. Open one to finish and submit it on
              the Create Ticket form, or delete it.
     Why:     The team keeps CRs drafted and raises only the finalized ones, on
              the requirement or the schedule. A draft is not a ticket and is
              visible only to its owner.
     ======================================================================== --%>
<%@ Page Title="ITSM | My CR Drafts" Language="C#" MasterPageFile="~/Dristi.Master"
    AutoEventWireup="true" CodeBehind="CrDrafts.aspx.cs"
    Inherits="AnmolDristi.ITSM.UI.CrDrafts" %>
<%@ Register Src="~/ITSM/UI/ItsmDialog.ascx" TagPrefix="itsm" TagName="Dialog" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .crd__summary { margin-bottom: 14px; color: #555; font-size: 13px; }
        .crd__table th { white-space: nowrap; }
        .crd__title { font-weight: 600; }
        .crd__sub { color: #777; font-size: 12px; }
        .crd__due { display: inline-block; padding: 2px 8px; border-radius: 10px; font-size: 12px; background: #eef1f4; color: #455; }
        .crd__due--overdue { background: #f8d7da; color: #721c24; font-weight: 600; }
        .crd__due--today { background: #fff3cd; color: #7a5b00; font-weight: 600; }
        .crd__actions .btn { margin-right: 4px; }
        .crd__empty { padding: 24px; text-align: center; color: #777; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <itsm:Dialog runat="server" />
    <div class="right_col" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">
                <div class="x_panel">
                    <div class="x_title">
                        <h2><i class="fa fa-pencil-square-o"></i> My Change Request Drafts</h2>
                        <div class="pull-right">
                            <a href="CreateTicket.aspx" class="btn btn-success btn-sm">
                                <i class="fa fa-plus"></i> New Ticket
                            </a>
                            <a href="TicketList.aspx" class="btn btn-default btn-sm">
                                <i class="fa fa-list"></i> Ticket Queue
                            </a>
                        </div>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>

                        <asp:Panel ID="pnlList" runat="server">
                            <div class="crd__summary">
                                <asp:Literal ID="litSummary" runat="server" />
                                Drafts are private to you. They have no ticket number and start no approval or SLA
                                until you submit them.
                            </div>

                            <asp:Panel ID="pnlEmpty" runat="server" Visible="false" CssClass="crd__empty">
                                You have no saved drafts. Open <strong>Create Ticket</strong>, choose the Change Request
                                type and use <strong>Save as Draft</strong>.
                            </asp:Panel>

                            <asp:Repeater ID="rptDrafts" runat="server" OnItemCommand="rptDrafts_ItemCommand">
                                <HeaderTemplate>
                                    <div class="table-responsive">
                                        <table class="table table-striped table-bordered crd__table">
                                            <thead>
                                                <tr>
                                                    <th>Draft</th>
                                                    <th>Category</th>
                                                    <th>Impact / Urgency</th>
                                                    <th>Planned submit</th>
                                                    <th>Files</th>
                                                    <th>Last saved</th>
                                                    <th>Actions</th>
                                                </tr>
                                            </thead>
                                            <tbody>
                                </HeaderTemplate>
                                <ItemTemplate>
                                    <tr>
                                        <td>
                                            <div class="crd__title"><%# Server.HtmlEncode(Convert.ToString(Eval("Title"))) %></div>
                                            <div class="crd__sub">Draft #<%# Eval("Id") %></div>
                                        </td>
                                        <td>
                                            <%# Server.HtmlEncode(Convert.ToString(Eval("ParentCategory"))) %>
                                            <div class="crd__sub"><%# Server.HtmlEncode(Convert.ToString(Eval("Category"))) %></div>
                                        </td>
                                        <td>
                                            <%# Server.HtmlEncode(Convert.ToString(Eval("Impact"))) %>
                                            <div class="crd__sub"><%# Server.HtmlEncode(Convert.ToString(Eval("Urgency"))) %></div>
                                        </td>
                                        <td>
                                            <%# PlannedDateText(Eval("PlannedSubmitDate")) %>
                                            <div><span class="crd__due <%# DueCssClass((bool)Eval("IsOverdue"), (bool)Eval("IsDueToday")) %>"><%# Server.HtmlEncode(Convert.ToString(Eval("DueLabel"))) %></span></div>
                                        </td>
                                        <td><%# Eval("FileCount") %></td>
                                        <td><%# ((DateTime)Eval("UpdatedOn")).ToString("dd MMM yyyy HH:mm") %></td>
                                        <td class="crd__actions">
                                            <a class="btn btn-success btn-xs" href="CreateTicket.aspx?draft=<%# Eval("Id") %>">
                                                <i class="fa fa-pencil"></i> Open / Submit
                                            </a>
                                            <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-danger btn-xs"
                                                CommandName="DeleteDraft" CommandArgument='<%# Eval("Id") %>'
                                                CausesValidation="false"
                                                OnClientClick="return ItsmDialog.confirmClick(this, { title: 'Delete draft', message: 'Delete this draft and its saved files? This cannot be undone.', okText: 'Delete', tone: 'danger' });">
                                                <i class="fa fa-trash"></i> Delete
                                            </asp:LinkButton>
                                        </td>
                                    </tr>
                                </ItemTemplate>
                                <FooterTemplate>
                                            </tbody>
                                        </table>
                                    </div>
                                </FooterTemplate>
                            </asp:Repeater>
                        </asp:Panel>
                    </div>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
