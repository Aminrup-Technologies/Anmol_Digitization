<%-- ========================================================================
     File:    ItsmAdminHome.aspx
     Layer:   UI — Presentation
     When:    2026-12-22
     What:    ITSM Admin Home: every ITSM admin screen in build order, as
              tiles like datamastering_home.aspx, each with a read-only
              status badge.
     Why:     One entry point for ITSM configuration. Tiles link to the
              existing pages; a tile is greyed out when the admin lacks the
              Manage key that page demands. Reads only.
     ======================================================================== --%>
<%@ Page Title="ITSM | Admin Home" Language="C#" MasterPageFile="~/Dristi.Master"
    AutoEventWireup="true" CodeBehind="ItsmAdminHome.aspx.cs"
    Inherits="AnmolDristi.ITSM.UI.ItsmAdminHome" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style type="text/css">
        .itsm-admin-tile { min-width: 112px; height: auto; min-height: 60px; white-space: normal; }
        .itsm-admin-legend .badge { margin-right: 4px; }
        .itsm-admin-intro { min-height: 40px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="right_col" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">
                <div class="x_panel">
                    <div class="x_title">
                        <h2><i class="fa fa-cogs"></i> ITSM Admin Home</h2>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <p>
                            Configure ITSM in the order it is built: master data first, then who receives tickets,
                            SLA and TAT, routing, approvals and notifications. Finish by checking the result.
                            Each tile opens the existing page.
                        </p>
                        <p class="itsm-admin-legend">
                            <span class="badge bg-green">OK</span> configured
                            &nbsp; <span class="badge bg-orange">!</span> missing, tickets are affected
                            &nbsp; <span class="badge bg-blue">i</span> optional or information.
                            Hover a tile for details. Greyed-out tiles need a permission you do not have.
                        </p>
                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>
                    </div>
                </div>
            </div>
        </div>

        <div class="row">
            <asp:Repeater ID="rptSections" runat="server">
                <ItemTemplate>
                    <div class="col-md-6 col-sm-12 col-xs-12">
                        <div class="x_panel">
                            <div class="x_title">
                                <h2><i class="fa <%#: Eval("Icon") %>"></i> <%#: Eval("Number") %>. <%#: Eval("Title") %></h2>
                                <ul class="nav navbar-right panel_toolbox">
                                    <li><a class="collapse-link"><i class="fa fa-chevron-up"></i></a></li>
                                </ul>
                                <div class="clearfix"></div>
                            </div>
                            <div class="x_content">
                                <p class="text-muted itsm-admin-intro"><%#: Eval("Intro") %></p>
                                <asp:Repeater ID="rptTiles" runat="server" DataSource='<%# Eval("Tiles") %>'>
                                    <ItemTemplate><%# RenderTile(Container.DataItem) %></ItemTemplate>
                                </asp:Repeater>
                            </div>
                        </div>
                    </div>
                    <%# (bool)Eval("EndsRow") ? "<div class=\"clearfix visible-md-block visible-lg-block\"></div>" : string.Empty %>
                </ItemTemplate>
            </asp:Repeater>
        </div>
    </div>
</asp:Content>
