<%-- ========================================================================
     File:    CompanyItTeamConfig.aspx
     Layer:   UI — Presentation
     When:    2026-12-14
     What:    Company-Wide IT Team membership for one company.
     Why:     C2 / C6. Reuses ITSM.CategoryConfig.Manage. No new permission key.
     ======================================================================== --%>
<%@ Page Title="ITSM | Company IT Team" Language="C#" MasterPageFile="~/Dristi.Master"
    AutoEventWireup="true" CodeBehind="CompanyItTeamConfig.aspx.cs"
    Inherits="AnmolDristi.ITSM.UI.CompanyItTeamConfig" %>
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
                        <h2><i class="fa fa-users"></i> Company IT Team</h2>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <p>
                            Active members of this company may raise a Change Request.
                            The Global IT Head still cannot. Change Request also needs
                            at least one parent category on Category Config.
                        </p>
                        <asp:Literal ID="litRoleHint" runat="server"></asp:Literal>
                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>
                        <div class="form-inline" style="margin-bottom: 12px;">
                            <asp:DropDownList ID="ddlEmployee" runat="server"
                                CssClass="form-control input-sm" Width="360px" />
                            <asp:Button ID="btnAdd" runat="server" Text="Add member"
                                CssClass="btn btn-primary btn-sm" OnClick="btnAdd_Click" />
                        </div>
                        <asp:GridView ID="gvMembers" runat="server" AutoGenerateColumns="false"
                            CssClass="table table-striped" GridLines="None"
                            EmptyDataText="No members yet."
                            OnRowCommand="gvMembers_RowCommand">
                            <Columns>
                                <asp:BoundField DataField="EmployeeCode" HeaderText="Employee" />
                                <asp:BoundField DataField="EmployeeName" HeaderText="Name" />
                                <asp:CheckBoxField DataField="IsActive" HeaderText="Active" ReadOnly="true" />
                                <asp:HyperLinkField Text="Edit employee"
                                    DataNavigateUrlFields="EmployeeCode"
                                    DataNavigateUrlFormatString="~/EditEmployee.aspx?EmployeeCode={0}"
                                    HeaderText="Roles" />
                                <asp:TemplateField>
                                    <ItemTemplate>
                                        <asp:LinkButton ID="lnkToggle" runat="server"
                                            CommandName='<%# (bool)Eval("IsActive") ? "Deactivate" : "Activate" %>'
                                            CommandArgument='<%# Eval("Id") %>'
                                            Text='<%# (bool)Eval("IsActive") ? "Deactivate" : "Activate" %>' />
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
