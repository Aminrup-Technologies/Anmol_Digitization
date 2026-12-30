<%-- ========================================================================
     File:    CompanyBranchConfig.aspx
     Layer:   UI — Presentation
     When:    2026-12-21
     What:    Service branches the signed-in company serves for ITSM.
     Why:     Branch routing layer, decision O-1. Reuses
              ITSM.CategoryConfig.Manage (O-5). dbo.MST_Branch is read only.
     ======================================================================== --%>
<%@ Page Title="ITSM | Company Branches" Language="C#" MasterPageFile="~/Dristi.Master"
    AutoEventWireup="true" CodeBehind="CompanyBranchConfig.aspx.cs"
    Inherits="AnmolDristi.ITSM.UI.CompanyBranchConfig" %>
<%@ Register Src="~/ITSM/UI/ItsmProcessingOverlay.ascx" TagPrefix="itsm" TagName="Processing" %>
<%@ Register Src="~/ITSM/UI/ItsmDialog.ascx" TagPrefix="itsm" TagName="Dialog" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <itsm:Processing runat="server" />
    <itsm:Dialog runat="server" />
    <div class="right_col" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">
                <div class="x_panel">
                    <div class="x_title">
                        <h2><i class="fa fa-building"></i> Company Branches</h2>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <p>
                            Enrol the branches your company serves. When at least one branch is enrolled,
                            Create Ticket asks for a service branch (the requester's own branch when it is enrolled),
                            and support agent and support group mappings can be made for one branch.
                            With no branch enrolled, nothing changes: tickets have no service branch and routing is company-wide.
                        </p>
                        <p>
                            Deactivating a branch hides it from new tickets and new mappings. Existing tickets keep their
                            service branch, and existing branch mappings stay as they are until you deactivate them.
                            Enrol creates that branch's SLA calendar when the calendar branch column is installed.
                            New SLA clocks use the ticket service branch when it has one, otherwise the home branch.
                            Ticket lists and reports still use the requester's home branch.
                        </p>
                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>
                        <div class="form-inline" style="margin-bottom: 8px;">
                            <label for="txtBranchFilter">Find branch</label>
                            <input type="text" id="txtBranchFilter" class="form-control input-sm" maxlength="100"
                                placeholder="Name or code" autocomplete="off" style="margin: 0 12px 8px 6px;" />
                            <label>
                                <input type="checkbox" id="chkEnrolledOnly" /> Enrolled only
                            </label>
                        </div>
                        <asp:GridView ID="gvBranches" runat="server" AutoGenerateColumns="false"
                            CssClass="table table-striped table-bordered" GridLines="None"
                            EmptyDataText="No branches were found."
                            OnRowCommand="gvBranches_RowCommand"
                            OnRowDataBound="gvBranches_RowDataBound">
                            <Columns>
                                <asp:BoundField DataField="BranchName" HeaderText="Branch" />
                                <asp:BoundField DataField="BranchCode" HeaderText="Branch code" />
                                <asp:BoundField DataField="BranchId" HeaderText="Id" />
                                <asp:BoundField DataField="ActiveEmployees" HeaderText="Active employees" />
                                <asp:BoundField DataField="Status" HeaderText="Status" />
                                <asp:TemplateField HeaderText="Action" ItemStyle-Width="110px">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="lnkEnrol" runat="server" CommandName="Enrol"
                                            CommandArgument='<%# Eval("BranchId") %>' CssClass="btn btn-primary btn-xs"
                                            Text="Enrol" Visible='<%# !(bool)Eval("IsEnrolled") %>' />
                                        <asp:LinkButton ID="lnkDeactivate" runat="server" CommandName="Deactivate"
                                            CommandArgument='<%# Eval("BranchId") %>' CssClass="btn btn-warning btn-xs"
                                            Text="Deactivate" Visible='<%# (bool)Eval("IsEnrolled") %>'
                                            OnClientClick="return ItsmDialog.confirmClick(this, { title: 'Deactivate branch', message: 'New tickets and new mappings will no longer offer this branch. Existing tickets and mappings keep it.', okText: 'Deactivate', tone: 'danger' });" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                        <p id="branchEmpty" style="display: none; margin-top: 8px;">No branches match this filter.</p>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <script type="text/javascript">
        (function () {
            var table = document.getElementById('<%= gvBranches.ClientID %>');
            var text = document.getElementById('txtBranchFilter');
            var enrolledOnly = document.getElementById('chkEnrolledOnly');
            var empty = document.getElementById('branchEmpty');
            if (!table || !text || !enrolledOnly) {
                return;
            }

            function refresh() {
                var term = (text.value || '').toLowerCase();
                var shown = 0;
                var rows = table.querySelectorAll('tr[data-branch]');
                for (var i = 0; i < rows.length; i++) {
                    var row = rows[i];
                    var match = row.getAttribute('data-branch').indexOf(term) >= 0
                        && (!enrolledOnly.checked || row.getAttribute('data-enrolled') === '1');
                    row.style.display = match ? '' : 'none';
                    if (match) {
                        shown++;
                    }
                }

                if (empty) {
                    empty.style.display = rows.length > 0 && shown === 0 ? '' : 'none';
                }
            }

            text.addEventListener('input', refresh);
            enrolledOnly.addEventListener('change', refresh);
        })();
    </script>
</asp:Content>
