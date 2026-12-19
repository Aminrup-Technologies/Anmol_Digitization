<%@ Page Title="Announcements & Surveys" Language="C#" MasterPageFile="~/Dristi.Master" AutoEventWireup="true" CodeBehind="AnnouncementList.aspx.cs" Inherits="AnmolDristi.AnnouncementList" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .ann-progress { height: 6px; background: #eee; border-radius: 3px; margin-top: 4px; }
        .ann-progress div { height: 6px; background: #1ABB9C; border-radius: 3px; }
        .ann-small { font-size: 11px; color: #73879C; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="right_col" role="main">
        <div class="page-title">
            <div class="title_left">
                <h3><i class="fa fa-bullhorn"></i> Announcements &amp; Surveys</h3>
            </div>
        </div>
        <div class="clearfix"></div>

        <asp:Panel ID="pnlMessage" runat="server" CssClass="alert alert-success" Visible="false">
            <asp:Literal ID="litMessage" runat="server" Mode="Encode"></asp:Literal>
        </asp:Panel>

        <div class="x_panel">
            <div class="x_title">
                <h2>Published items</h2>
                <a href="AnnouncementCompose.aspx" class="btn btn-success btn-sm pull-right float-right"><i class="fa fa-plus"></i> New announcement / survey</a>
                <div class="clearfix"></div>
            </div>
            <div class="x_content">
                <div class="table-responsive">
                    <asp:GridView ID="gvAnnouncements" runat="server" AutoGenerateColumns="False" GridLines="None"
                        CssClass="table table-striped table-bordered jambo_table"
                        AllowPaging="True" PageSize="25" OnPageIndexChanging="gvAnnouncements_PageIndexChanging"
                        OnRowCommand="gvAnnouncements_RowCommand" EmptyDataText="Nothing has been published yet.">
                        <HeaderStyle CssClass="headings" />
                        <Columns>
                            <asp:BoundField DataField="AnnouncementId" HeaderText="#" />
                            <asp:TemplateField HeaderText="Title">
                                <ItemTemplate>
                                    <strong><%# HttpUtility.HtmlEncode(Convert.ToString(Eval("Title"))) %></strong>
                                    <div class="ann-small">
                                        <%# Convert.ToString(Eval("ItemType")) == "SURVEY" ? "Survey" : "Announcement" %>
                                        <%# Convert.ToBoolean(Eval("IsMandatory")) ? " &middot; <span class='text-danger'>Mandatory</span>" : " &middot; Dismissible" %>
                                    </div>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Audience">
                                <ItemTemplate>
                                    <span class="ann-small"><%# HttpUtility.HtmlEncode(Convert.ToString(Eval("TargetSummary"))) %></span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Progress">
                                <ItemTemplate>
                                    <%# Eval("CompletedCount") %> / <%# Eval("RecipientCount") %> completed
                                    <span class="ann-small">(<%# Eval("SeenCount") %> seen)</span>
                                    <div class="ann-progress"><div style='width: <%# Percent(Eval("CompletedCount"), Eval("RecipientCount")) %>%;'></div></div>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Published">
                                <ItemTemplate>
                                    <%# Convert.ToDateTime(Eval("CreatedOn")).ToString("dd-MMM-yy HH:mm") %>
                                    <div class="ann-small"><%# HttpUtility.HtmlEncode(Convert.ToString(Eval("CreatedByName") == DBNull.Value ? Eval("CreatedBy") : Eval("CreatedByName"))) %></div>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Status">
                                <ItemTemplate>
                                    <span class='badge <%# Convert.ToString(Eval("Status")) == "PUBLISHED" ? "badge-success" : "badge-secondary" %>'>
                                        <%# Convert.ToString(Eval("Status")) == "PUBLISHED" ? "Open" : "Closed" %>
                                    </span>
                                    <%# Eval("ClosedOn") != DBNull.Value ? "<div class='ann-small'>" + Convert.ToDateTime(Eval("ClosedOn")).ToString("dd-MMM-yy HH:mm") + "</div>" : "" %>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Action">
                                <ItemTemplate>
                                    <a class="btn btn-info btn-xs" href='AnnouncementResults.aspx?id=<%# Eval("AnnouncementId") %>' title="Results"><i class="fa fa-bar-chart"></i> Results</a>
                                    <asp:LinkButton ID="btnClose" runat="server" CssClass="btn btn-danger btn-xs"
                                        CommandName="CloseItem" CommandArgument='<%# Eval("AnnouncementId") %>'
                                        Visible='<%# Convert.ToString(Eval("Status")) == "PUBLISHED" %>'
                                        OnClientClick="return confirm('Close this item? Users who have not responded will no longer see it.');"
                                        ToolTip="Close">
                                        <i class="fa fa-stop-circle"></i> Close
                                    </asp:LinkButton>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
