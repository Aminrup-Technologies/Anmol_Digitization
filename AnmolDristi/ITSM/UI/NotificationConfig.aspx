<%-- ========================================================================
     File:    NotificationConfig.aspx
     Layer:   UI — Presentation
     When:    2026-12-16
     What:    Company and request-type on/off matrix for ITSM lifecycle mail.
     Why:     Owner-confirmed setup circle. Uses ITSM.NotificationConfig.Manage.
     ======================================================================== --%>
<%@ Page Title="ITSM Notification Config" Language="C#" MasterPageFile="~/Dristi.Master" AutoEventWireup="true" CodeBehind="NotificationConfig.aspx.cs" Inherits="AnmolDristi.ITSM.UI.NotificationConfig" %>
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
                        <h2><i class="fa fa-envelope"></i> ITSM Notification Config</h2>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <p style="margin-bottom: 10px;">
                            Turn lifecycle emails on or off for your company. The request-type matrix is more specific than the company matrix.
                            Mail Resend still queues a stored notice even when that event is Off.
                        </p>
                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>
                    </div>
                </div>

                <div class="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-notify-company"><i class="fa fa-building"></i> Company matrix</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:GridView ID="gvCompany" runat="server" CssClass="table table-bordered table-striped"
                            AutoGenerateColumns="false" DataKeyNames="EventKey">
                            <Columns>
                                <asp:BoundField DataField="Label" HeaderText="Lifecycle event" />
                                <asp:TemplateField HeaderText="Email On" ItemStyle-Width="120px" ItemStyle-HorizontalAlign="Center">
                                    <ItemTemplate>
                                        <asp:CheckBox ID="chkEnabled" runat="server" Checked='<%# Eval("IsEnabled") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                        <asp:Button ID="btnSaveCompany" runat="server" Text="Save company matrix"
                            CssClass="btn btn-primary" OnClick="btnSaveCompany_Click" />
                    </div>
                </div>

                <div class="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-notify-request-type"><i class="fa fa-list"></i> Request-type matrix</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <div class="form-inline" style="margin-bottom: 12px;">
                            <label for="<%= ddlRequestType.ClientID %>" style="margin-right: 8px;">Request type</label>
                            <asp:DropDownList ID="ddlRequestType" runat="server" CssClass="form-control"
                                AutoPostBack="true" OnSelectedIndexChanged="ddlRequestType_SelectedIndexChanged" />
                        </div>
                        <asp:GridView ID="gvRequestType" runat="server" CssClass="table table-bordered table-striped"
                            AutoGenerateColumns="false" DataKeyNames="EventKey">
                            <Columns>
                                <asp:BoundField DataField="Label" HeaderText="Lifecycle event" />
                                <asp:TemplateField HeaderText="Email On" ItemStyle-Width="120px" ItemStyle-HorizontalAlign="Center">
                                    <ItemTemplate>
                                        <asp:CheckBox ID="chkEnabled" runat="server" Checked='<%# Eval("IsEnabled") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                        <asp:Button ID="btnSaveRequestType" runat="server" Text="Save request-type matrix"
                            CssClass="btn btn-primary" OnClick="btnSaveRequestType_Click" />
                    </div>
                </div>

            </div>
        </div>
    </div>
</asp:Content>
