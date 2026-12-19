<%@ Page Title="Action required" Language="C#" MasterPageFile="~/Dristi.Master" AutoEventWireup="true" CodeBehind="AccountActionRequired.aspx.cs" Inherits="AnmolDristi.AccountActionRequired" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style type="text/css">
        .aar-card { max-width: 640px; margin: 0 auto 18px auto; }
        .aar-step { display: inline-block; min-width: 24px; height: 24px; line-height: 24px; text-align: center; border-radius: 12px; background: #1ABB9C; color: #fff; font-size: 13px; margin-right: 8px; }
        .aar-consent { background: #f8f9fa; border: 1px solid #dee2e6; border-radius: 5px; padding: 12px 14px; font-size: 13px; }
        .aar-contact { font-size: 13px; margin: 10px 0; }
        .aar-rules { font-size: 12px; color: #6c757d; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="right_col" role="main">
        <div class="container">
            <div class="page-title">
                <div class="title_left">
                    <h3>Action required</h3>
                </div>
            </div>
            <div class="clearfix"></div>

            <asp:Literal ID="lit_Message" runat="server"></asp:Literal>

            <asp:Panel ID="pnlPassword" runat="server" Visible="false" CssClass="x_panel aar-card">
                <div class="x_title">
                    <h2><span class="aar-step">1</span>Change your password</h2>
                    <div class="clearfix"></div>
                </div>
                <div class="x_content">
                    <p>An administrator has asked you to set a new password before you continue.</p>
                    <div class="form-group">
                        <label for="<%= txt_Current.ClientID %>">Current password</label>
                        <asp:TextBox ID="txt_Current" runat="server" TextMode="Password" CssClass="form-control form-control-sm" autocomplete="current-password" MaxLength="100"></asp:TextBox>
                        <asp:RequiredFieldValidator runat="server" ID="RFV_Current" ControlToValidate="txt_Current" ValidationGroup="Pwd" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" />
                    </div>
                    <div class="form-group">
                        <label for="<%= txt_New.ClientID %>">New password</label>
                        <asp:TextBox ID="txt_New" runat="server" TextMode="Password" CssClass="form-control form-control-sm" autocomplete="new-password" MaxLength="100"></asp:TextBox>
                        <asp:RequiredFieldValidator runat="server" ID="RFV_New" ControlToValidate="txt_New" ValidationGroup="Pwd" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" />
                    </div>
                    <div class="form-group">
                        <label for="<%= txt_Confirm.ClientID %>">Confirm new password</label>
                        <asp:TextBox ID="txt_Confirm" runat="server" TextMode="Password" CssClass="form-control form-control-sm" autocomplete="new-password" MaxLength="100"></asp:TextBox>
                        <asp:RequiredFieldValidator runat="server" ID="RFV_Confirm" ControlToValidate="txt_Confirm" ValidationGroup="Pwd" ErrorMessage="Required" ForeColor="Red" Display="Dynamic" />
                        <asp:CompareValidator runat="server" ID="CV_Confirm" ControlToValidate="txt_Confirm" ControlToCompare="txt_New" ValidationGroup="Pwd" ErrorMessage="Passwords do not match." ForeColor="Red" Display="Dynamic" />
                    </div>
                    <p class="aar-rules">At least 8 characters with an upper-case letter, a lower-case letter, a digit and one of ! * @ # $ % ^ &amp; + =. It must differ from your current password and your employee code.</p>
                    <asp:Button ID="Btn_ChangePassword" runat="server" Text="Change password" CssClass="btn btn-success btn-sm" ValidationGroup="Pwd" OnClick="Btn_ChangePassword_Click" />
                </div>
            </asp:Panel>

            <asp:Panel ID="pnlConsent" runat="server" Visible="false" CssClass="x_panel aar-card">
                <div class="x_title">
                    <h2><span class="aar-step"><asp:Literal ID="lit_ConsentStep" runat="server" Text="1"></asp:Literal></span>Confirm your DPDP consent</h2>
                    <div class="clearfix"></div>
                </div>
                <div class="x_content">
                    <p>An administrator has asked you to confirm your consent again.</p>
                    <div class="aar-contact">
                        <div><strong>Mobile:</strong> <asp:Literal ID="lit_Mobile" runat="server" Mode="Encode"></asp:Literal></div>
                        <div><strong>Email:</strong> <asp:Literal ID="lit_Email" runat="server" Mode="Encode"></asp:Literal></div>
                        <div class="text-muted">To correct these details, contact HR or the IT Helpdesk before consenting.</div>
                    </div>
                    <div class="aar-consent">
                        <asp:CheckBox ID="chk_Consent" runat="server" Text=" I explicitly consent to the collection, storage, and processing of my personal mobile number and email address for the purpose of system authentication and official communications in compliance with the DPDP Act." />
                    </div>
                    <div class="mt-3">
                        <asp:Button ID="Btn_Consent" runat="server" Text="I consent" CssClass="btn btn-success btn-sm" CausesValidation="false" OnClick="Btn_Consent_Click" />
                    </div>
                </div>
            </asp:Panel>

            <asp:Panel ID="pnlDone" runat="server" Visible="false" CssClass="aar-card">
                <div class="alert alert-success">Nothing further is required. <a href="<%= ResolveUrl("~/home.aspx") %>">Continue to the portal</a>.</div>
            </asp:Panel>
        </div>
    </div>

    <script type="text/javascript">
        // Reuse the portal's loader overlay while a postback is in flight.
        document.addEventListener('submit', function (e) {
            if (e.defaultPrevented) return;
            var mark = document.getElementById('loader');
            if (mark) { var label = mark.querySelector('.page-wait span'); if (label) label.textContent = 'Working...'; mark.style.display = 'flex'; }
        });
        window.addEventListener('pageshow', function () {
            var mark = document.getElementById('loader');
            if (mark) mark.style.display = 'none';
        });
    </script>
</asp:Content>
