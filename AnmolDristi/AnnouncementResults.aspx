<%@ Page Title="Announcement Results" Language="C#" MasterPageFile="~/Dristi.Master" AutoEventWireup="true" CodeBehind="AnnouncementResults.aspx.cs" Inherits="AnmolDristi.AnnouncementResults" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .ann-stat { text-align: center; padding: 12px; border: 1px solid #e6e9ed; border-radius: 4px; background: #fff; margin-bottom: 10px; }
        .ann-stat .num { font-size: 26px; font-weight: 700; color: #2A3F54; }
        .ann-stat .lbl { font-size: 12px; color: #73879C; }
        .ann-body { white-space: pre-wrap; word-wrap: break-word; }
        .ann-small { font-size: 11px; color: #73879C; }
        .ann-qres { margin-bottom: 18px; }
        .ann-bar-row { display: flex; align-items: center; margin: 4px 0; }
        .ann-bar-label { width: 35%; padding-right: 8px; }
        .ann-bar { flex: 1; height: 16px; background: #eee; border-radius: 3px; }
        .ann-bar div { height: 16px; background: #26B99A; border-radius: 3px; }
        .ann-bar-count { width: 110px; text-align: right; font-size: 12px; }
        .ann-text-answer { border-left: 3px solid #1ABB9C; padding: 4px 8px; margin: 6px 0; background: #fafbfc; white-space: pre-wrap; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="right_col" role="main">
        <div class="page-title">
            <div class="title_left">
                <h3><i class="fa fa-bar-chart"></i> Results</h3>
            </div>
        </div>
        <div class="clearfix"></div>

        <asp:Panel ID="pnlNotFound" runat="server" CssClass="alert alert-warning" Visible="false">
            This item was not found. <a href="AnnouncementList.aspx">Back to the list</a>
        </asp:Panel>

        <asp:Panel ID="pnlResults" runat="server">
            <div class="x_panel">
                <div class="x_title">
                    <h2><asp:Literal ID="litTitle" runat="server" Mode="Encode"></asp:Literal></h2>
                    <div class="pull-right float-right">
                        <asp:LinkButton ID="btnExport" runat="server" CssClass="btn btn-success btn-sm" OnClick="btnExport_Click">
                            <i class="fa fa-file-excel-o"></i> Export to Excel
                        </asp:LinkButton>
                        <a href="AnnouncementList.aspx" class="btn btn-secondary btn-sm">Back</a>
                    </div>
                    <div class="clearfix"></div>
                </div>
                <div class="x_content">
                    <div class="ann-small" style="margin-bottom: 8px;"><asp:Literal ID="litMeta" runat="server" Mode="Encode"></asp:Literal></div>
                    <div class="ann-small" style="margin-bottom: 10px;"><strong>Audience:</strong> <asp:Literal ID="litAudience" runat="server" Mode="Encode"></asp:Literal></div>
                    <div class="ann-body"><asp:Literal ID="litBody" runat="server" Mode="Encode"></asp:Literal></div>

                    <div class="row" style="margin-top: 15px;">
                        <div class="col-md-3 col-6"><div class="ann-stat"><div class="num"><asp:Literal ID="litRecipients" runat="server"></asp:Literal></div><div class="lbl">Recipients</div></div></div>
                        <div class="col-md-3 col-6"><div class="ann-stat"><div class="num"><asp:Literal ID="litSeen" runat="server"></asp:Literal></div><div class="lbl">Seen</div></div></div>
                        <div class="col-md-3 col-6"><div class="ann-stat"><div class="num"><asp:Literal ID="litCompleted" runat="server"></asp:Literal></div><div class="lbl"><asp:Literal ID="litCompletedLabel" runat="server"></asp:Literal></div></div></div>
                        <div class="col-md-3 col-6"><div class="ann-stat"><div class="num"><asp:Literal ID="litPending" runat="server"></asp:Literal></div><div class="lbl">Pending</div></div></div>
                    </div>
                </div>
            </div>

            <asp:Panel ID="pnlSurvey" runat="server" CssClass="x_panel">
                <div class="x_title"><h2>Answers</h2><div class="clearfix"></div></div>
                <div class="x_content">
                    <%-- Built in code-behind; every user-provided string is HTML-encoded there. --%>
                    <asp:Literal ID="litQuestions" runat="server" Mode="PassThrough"></asp:Literal>
                </div>
            </asp:Panel>

            <div class="x_panel">
                <div class="x_title"><h2>Recipients</h2><div class="clearfix"></div></div>
                <div class="x_content">
                    <div class="table-responsive">
                        <asp:GridView ID="gvRecipients" runat="server" AutoGenerateColumns="False" GridLines="None"
                            CssClass="table table-striped table-bordered jambo_table"
                            AllowPaging="True" PageSize="50" OnPageIndexChanging="gvRecipients_PageIndexChanging">
                            <HeaderStyle CssClass="headings" />
                            <Columns>
                                <asp:BoundField DataField="EmployeeCode" HeaderText="Emp Code" />
                                <asp:BoundField DataField="EmployeeName" HeaderText="Name" />
                                <asp:BoundField DataField="DepartmentName" HeaderText="Department" />
                                <asp:BoundField DataField="DesignationName" HeaderText="Designation" />
                                <asp:BoundField DataField="BranchName" HeaderText="Branch" />
                                <asp:TemplateField HeaderText="Status">
                                    <ItemTemplate>
                                        <span class='badge <%# StatusCss(Eval("DeliveryStatus")) %>'><%# Eval("DeliveryStatus") %></span>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="FirstShownOn" HeaderText="First seen" DataFormatString="{0:dd-MMM-yy HH:mm}" />
                                <asp:BoundField DataField="ShowCount" HeaderText="Times shown" />
                                <asp:BoundField DataField="CompletedOn" HeaderText="Completed" DataFormatString="{0:dd-MMM-yy HH:mm}" />
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>
            </div>
        </asp:Panel>
    </div>
</asp:Content>
