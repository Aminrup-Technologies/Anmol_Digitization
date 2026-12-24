<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="login.aspx.cs" Inherits="AnmolDristi.login" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml" lang="en">
<head runat="server">
    <title>Apps - Anmol Industries</title>
    <meta http-equiv="Content-Type" content="text/html; charset=UTF-8" />
    <link rel="icon" type="image/x-icon" href="WebData/Anmol_Logo.png" />
    <meta charset="utf-8" />
    <meta http-equiv="X-UA-Compatible" content="IE=edge" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <link href="Resources/bootstrap/dist/css/bootstrap.min.css" rel="stylesheet" />
    <link href="Resources/font-awesome/css/font-awesome.min.css" rel="stylesheet" />
    <link href="Resources/custom/custom.min.css" rel="stylesheet" />
    <link href="css/login.css?v=20261224a" rel="stylesheet" />
    <script type="text/javascript">
        try {
            sessionStorage.removeItem('ActiveLoginToken');
            sessionStorage.removeItem('ActiveSessionId');
        } catch (e) { }
    </script>
</head>
<body class="login <%= ThemeCssClass %>">
    <form id="form1" runat="server">
        <asp:ScriptManager ID="ScriptManager1" runat="server"></asp:ScriptManager>
        <div id="loginSpinner" class="login-wait" hidden="hidden" role="status" aria-live="polite" aria-busy="false">
            <div class="login-wait__panel">
                <i class="fa fa-spinner fa-spin" aria-hidden="true"></i>
                <span>Signing in...</span>
            </div>
        </div>

        <asp:UpdatePanel ID="upLogin" runat="server">
            <ContentTemplate>
                <div class="login-stage">
                    <asp:Panel ID="pnlThemeShowcase" runat="server" CssClass="login-showcase">
                        <asp:Image ID="imgThemeIcon" runat="server" CssClass="login-showcase__icon" AlternateText="" />
                        <h2><asp:Label ID="lblThemeShowcaseTitle" runat="server" Text="Anmol Industries" /></h2>
                        <p><asp:Label ID="lblThemeShowcaseSubtitle" runat="server" Text="One Technology Platform" /></p>
                    </asp:Panel>
                    <div class="login_wrapper">
                        <div class="login_form">
                            <section class="login_content">
                                <div class="login-brand">
                                    <asp:Image ID="Img_CpLogo" runat="server" ImageUrl="#" Height="72" />
                                    <h1>
                                        <asp:Label ID="lbl_companyname" runat="server" Text="NA"></asp:Label></h1>
                                </div>

                                <asp:Panel ID="pnlLoginMessage" runat="server" Visible="false" CssClass="alert mb-3" role="alert">
                                    <asp:Label ID="lblLoginMessage" runat="server" />
                                </asp:Panel>

                                <asp:Panel ID="pnlLogin" runat="server" CssClass="login-panel">
                                    <div class="login-hero">
                                        <div class="login-hero__icon" aria-hidden="true"><i id="iPortalIcon" runat="server" class="fa fa-th"></i></div>
                                        <h2><asp:Label ID="lblPortalTitle" runat="server" Text="Anmol Portal" /></h2>
                                        <p><asp:Label ID="lblPortalSubtitle" runat="server" Text="Sign in to access your applications" /></p>
                                    </div>
                                    <div class="form-horizontal">
                                        <asp:Label ID="Label1" runat="server" AssociatedControlID="txt_loginid" CssClass="login-sr-only" Text="LOGIN ID/ EMP CODE"></asp:Label>
                                        <div class="login-field">
                                            <i class="fa fa-user login-field__icon" aria-hidden="true"></i>
                                            <asp:TextBox ID="txt_loginid" runat="server" CssClass="form-control" placeholder="Employee ID" autocomplete="username"></asp:TextBox>
                                            <asp:RequiredFieldValidator ID="RequiredFieldValidator1" runat="server" ErrorMessage="Required" ForeColor="Red" ControlToValidate="txt_loginid" ValidationGroup="vgLogin" Display="Dynamic"></asp:RequiredFieldValidator>
                                        </div>
                                        <asp:Label ID="Label2" runat="server" AssociatedControlID="txt_password" CssClass="login-sr-only" Text="Password"></asp:Label>
                                        <div class="login-field">
                                            <i class="fa fa-lock login-field__icon" aria-hidden="true"></i>
                                            <asp:TextBox ID="txt_password" runat="server" CssClass="form-control" placeholder="Password" TextMode="Password" autocomplete="current-password"></asp:TextBox>
                                            <button type="button" class="login-eye" data-target="<%= txt_password.ClientID %>" onclick="toggleLoginPassword(this)" aria-label="Show password">
                                                <i class="fa fa-eye-slash" aria-hidden="true"></i>
                                            </button>
                                            <asp:RequiredFieldValidator ID="RequiredFieldValidator2" runat="server" ErrorMessage="Required" ForeColor="Red" ControlToValidate="txt_password" ValidationGroup="vgLogin" Display="Dynamic"></asp:RequiredFieldValidator>
                                        </div>
                                        <div class="login-help">
                                            <button type="button" class="login-help-btn" onclick="openLoginModal('First-time user', 'loginFirstHint')" title="First-time user help">
                                                <i class="fa fa-info-circle" aria-hidden="true"></i>
                                                <span>First-time user</span>
                                            </button>
                                            <p id="loginFirstHint" class="login-sr-only">All employees who have not signed in yet: use your employee code as both the login id and the password. The first-time screen opens next.</p>
                                        </div>
                                        <div>
                                            <asp:Button ID="btn_signin" runat="server" Text="Sign In" CssClass="btn btn-success submit login-btn-primary" ValidationGroup="vgLogin" OnClick="btn_signin_Click" OnClientClick="if (!loginWait()) return false;" />
                                        </div>
                                        <div class="login-meta">
                                            <span></span>
                                            <asp:LinkButton ID="lnkForgotPassword" runat="server" OnClick="lnkForgotPassword_Click" CausesValidation="false">Forgot Password?</asp:LinkButton>
                                        </div>
                                        <div class="login-support">
                                            <strong><i class="fa fa-info-circle" aria-hidden="true"></i> Need help? Contact IT Support</strong>
                                            <a href="mailto:apps.support@anmolindustries.com"><i class="fa fa-envelope" aria-hidden="true"></i> apps.support@anmolindustries.com</a>
                                        </div>
                                    </div>
                                </asp:Panel>

                                <asp:Panel ID="pnlRequestOTP" runat="server" Visible="false" CssClass="login-panel">
                                    <h4>Account Setup / Recovery</h4>
                                    <p>Enter your Employee Code to receive an OTP.</p>
                                    <div class="form-group row">
                                        <div class="col-md-12">
                                            <asp:TextBox ID="txtResetEmpCode" runat="server" CssClass="form-control" placeholder="Enter Employee Code (e.g. AHO__)"></asp:TextBox>
                                            <asp:RequiredFieldValidator ID="reqResetEmpCode" runat="server" ControlToValidate="txtResetEmpCode" ErrorMessage="Required." ForeColor="Red" ValidationGroup="vgOtpRequest" Display="Dynamic"></asp:RequiredFieldValidator>
                                        </div>
                                    </div>
                                    <div class="login-actions">
                                        <asp:Button ID="btnSendOTP" runat="server" Text="Send OTP" CssClass="btn login-btn login-btn-primary" ValidationGroup="vgOtpRequest" OnClick="btnSendOTP_Click" />
                                        <asp:LinkButton ID="lnkBackToLogin1" runat="server" OnClick="lnkBackToLogin_Click" CssClass="btn login-btn login-btn-secondary" CausesValidation="false">Back</asp:LinkButton>
                                    </div>
                                    <div class="login-alt-action">
                                        <asp:LinkButton ID="lnkNeedToUpdateContact" runat="server" OnClick="lnkNeedToUpdateContact_Click" CssClass="login-text-link" CausesValidation="false">First Time Login</asp:LinkButton>
                                    </div>
                                </asp:Panel>

                                <!-- PANEL 2.5: Self-Verification & Contact Update -->
                                <asp:Panel ID="pnlSelfVerify" runat="server" Visible="false" CssClass="login-panel">
                                    <h4>First Time Login</h4>
                                    <div class="login-help">
                                        <button type="button" id="btnFirstLoginHelp" class="login-help-btn" onclick="openLoginModal('First Time Login', '<%= lblFirstLoginHint.ClientID %>')" title="Read first-time login details">
                                            <i class="fa fa-info-circle" aria-hidden="true"></i>
                                            <span>Read details</span>
                                        </button>
                                    </div>
                                    <asp:Label ID="lblFirstLoginHint" runat="server" CssClass="login-sr-only" Text="Please confirm the details fetched from your HR record. If a detail is wrong, choose Modify details."></asp:Label>

                                    <div class="form-group row">
                                        <!-- Employee Code with AutoPostBack -->
                                        <div class="col-md-12 mb-2">
                                            <label class="small text-muted mb-0">Your Employee Code</label>
                                            <asp:TextBox ID="txtVerifyEmpCode" runat="server" CssClass="form-control" placeholder="Your Employee Code" AutoPostBack="true" OnTextChanged="txtVerifyEmpCode_TextChanged"></asp:TextBox>
                                            <asp:Label ID="lblFetchedEmpName" runat="server" CssClass="small mt-1 d-block"></asp:Label>
                                            <asp:RequiredFieldValidator ID="RequiredFieldValidator3" runat="server" ControlToValidate="txtVerifyEmpCode" ErrorMessage="Required" ForeColor="Red" ValidationGroup="vgSelfVerify" Display="Dynamic"></asp:RequiredFieldValidator>
                                        </div>

                                        <!-- Manager Code with AutoPostBack -->
                                        <div class="col-md-12 mb-2">
                                            <label class="small text-muted mb-0">Reporting Manager Code</label>
                                            <asp:TextBox ID="txtVerifyManagerCode" runat="server" CssClass="form-control" placeholder="Your Reporting Manager Code (e.g. AHO___)" AutoPostBack="true" OnTextChanged="txtVerifyManagerCode_TextChanged"></asp:TextBox>
                                            <asp:Label ID="lblFetchedManagerName" runat="server" CssClass="small mt-1 d-block"></asp:Label>
                                            <asp:RequiredFieldValidator ID="RequiredFieldValidator4" runat="server" ControlToValidate="txtVerifyManagerCode" ErrorMessage="Required" ForeColor="Red" ValidationGroup="vgSelfVerify" Display="Dynamic"></asp:RequiredFieldValidator>
                                        </div>

                                        <!-- Changed to Date of Joining (DOJ) -->
                                        <div class="col-md-12 mb-4">
                                            <label class="small text-muted mb-0">Date of Joining (YYYY-MM-DD)</label>
                                            <asp:TextBox ID="txtVerifyDOB" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                                            <asp:RequiredFieldValidator ID="RequiredFieldValidator5" runat="server" ControlToValidate="txtVerifyDOB" ErrorMessage="Required" ForeColor="Red" ValidationGroup="vgSelfVerify" Display="Dynamic"></asp:RequiredFieldValidator>
                                        </div>

                                        <h5 class="col-md-12 border-top pt-2">Contact Details</h5>
                                        <div class="col-md-12 mb-2">
                                            <label class="small text-muted mb-0">Mobile No</label>
                                            <asp:TextBox ID="txtNewMobile" runat="server" CssClass="form-control" placeholder="10-digit Mobile No" MaxLength="10"></asp:TextBox>
                                            <asp:RequiredFieldValidator ID="RequiredFieldValidator6" runat="server" ControlToValidate="txtNewMobile" ErrorMessage="Required" ForeColor="Red" ValidationGroup="vgSelfVerify" Display="Dynamic"></asp:RequiredFieldValidator>
                                        </div>
                                        <div class="col-md-12 mb-2">
                                            <label class="small text-muted mb-0">Official Email Address</label>
                                            <asp:TextBox ID="txtNewEmail" runat="server" CssClass="form-control" placeholder="Official Email Address" TextMode="Email"></asp:TextBox>
                                            <asp:Label ID="lblOfficialEmailHint" runat="server" CssClass="login-sr-only" Visible="false" Text="Official email is not on the HR record. Enter your official email address, or choose Email not available."></asp:Label>
                                            <button type="button" id="btnOfficialEmailHelp" class="login-help-btn login-help-btn--warn" hidden="hidden" onclick="openLoginModal('Official email', '<%= lblOfficialEmailHint.ClientID %>')" title="Read official email details">
                                                <i class="fa fa-info-circle" aria-hidden="true"></i>
                                                <span>Read details</span>
                                            </button>
                                        </div>

                                        <!-- NEW: DPDP Consent Checkbox (Visually Aligned) -->
                                        <div class="col-md-12 mb-3 mt-2">
                                            <div class="p-3 login-consent">
                                                <div class="d-flex align-items-start">
                                                    <asp:CheckBox ID="chkDPDPConsent" runat="server" CssClass="mt-1 mr-2" />
                                                    <div>
                                                        <label for="<%= chkDPDPConsent.ClientID %>" class="small text-muted font-weight-bold mb-0" style="cursor: pointer;">
                                                            I consent to the DPDP terms
                                                        </label>
                                                        <button type="button" class="login-help-btn" onclick="openLoginModal('DPDP consent', 'dpdpConsentText')" title="Read DPDP consent details">
                                                            <i class="fa fa-info-circle" aria-hidden="true"></i>
                                                            <span>Read details</span>
                                                        </button>
                                                        <p id="dpdpConsentText" class="login-sr-only">I explicitly consent to the collection, storage, and processing of my personal mobile number and email address for the purpose of system authentication and official communications in compliance with the DPDP Act.</p>
                                                    </div>
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                    <div class="login-actions">
                                        <asp:Button ID="btnVerifyAndUpdate" runat="server" Text="Confirm &amp; Send OTP" CssClass="btn login-btn login-btn-primary" ValidationGroup="vgSelfVerify" OnClick="btnVerifyAndUpdate_Click" />
                                        <asp:LinkButton ID="lnkModifyFirstLoginDetails" runat="server" OnClick="lnkModifyFirstLoginDetails_Click" CssClass="btn login-btn login-btn-ghost" CausesValidation="false">Modify details</asp:LinkButton>
                                        <asp:LinkButton ID="lnkKeepFetchedDetails" runat="server" OnClick="lnkKeepFetchedDetails_Click" CssClass="btn login-btn login-btn-ghost" CausesValidation="false" Visible="false">Keep fetched details</asp:LinkButton>
                                        <asp:LinkButton ID="lnkSkipOfficialEmail" runat="server" OnClick="lnkSkipOfficialEmail_Click" CssClass="btn login-btn login-btn-ghost" CausesValidation="false" Visible="false">Email not available</asp:LinkButton>
                                        <asp:LinkButton ID="lnkBackToLogin3" runat="server" OnClick="lnkBackToLogin_Click" CssClass="btn login-btn login-btn-secondary" CausesValidation="false">Cancel</asp:LinkButton>
                                    </div>
                                </asp:Panel>

                                <asp:Panel ID="pnlVerifyEmailOTP" runat="server" Visible="false" CssClass="login-panel">
                                    <h4>Verify Email</h4>
                                    <p class="small mb-1">
                                        <asp:Label ID="lblVerifyEmailIdentity" runat="server"></asp:Label>
                                    </p>
                                    <p class="text-success">
                                        <asp:Label ID="lblMaskedEmail" runat="server"></asp:Label>
                                    </p>
                                    <div class="form-group row">
                                        <div class="col-md-12">
                                            <asp:TextBox ID="txtEmailOTP" runat="server" CssClass="form-control" placeholder="Enter 6-digit email OTP" MaxLength="6"></asp:TextBox>
                                            <asp:RequiredFieldValidator ID="reqEmailOTP" runat="server" ControlToValidate="txtEmailOTP" ErrorMessage="OTP is required." ForeColor="Red" ValidationGroup="vgEmailOtpVerify" Display="Dynamic"></asp:RequiredFieldValidator>
                                        </div>
                                    </div>
                                    <div class="login-actions">
                                        <asp:Button ID="btnVerifyEmailOTP" runat="server" Text="Verify Email OTP" CssClass="btn login-btn login-btn-primary" ValidationGroup="vgEmailOtpVerify" OnClick="btnVerifyEmailOTP_Click" />
                                        <asp:LinkButton ID="lnkResendEmailOTP" runat="server" OnClick="lnkResendEmailOTP_Click" CssClass="btn login-btn login-btn-ghost" CausesValidation="false">Resend Email OTP</asp:LinkButton>
                                        <asp:LinkButton ID="lnkBackToLoginEmail" runat="server" OnClick="lnkBackToLogin_Click" CssClass="btn login-btn login-btn-secondary" CausesValidation="false">Cancel</asp:LinkButton>
                                    </div>
                                </asp:Panel>

                                <asp:Panel ID="pnlVerifyOTP" runat="server" Visible="false" CssClass="login-panel">
                                    <h4>Verify Identity</h4>
                                    <p class="small mb-1">
                                        <asp:Label ID="lblVerifyMobileIdentity" runat="server"></asp:Label>
                                    </p>
                                    <p class="text-success">
                                        <asp:Label ID="lblMaskedContact" runat="server"></asp:Label>
                                    </p>
                                    <div class="form-group row">
                                        <div class="col-md-12">
                                            <asp:TextBox ID="txtOTP" runat="server" CssClass="form-control" placeholder="Enter 6-digit OTP" MaxLength="6"></asp:TextBox>
                                            <asp:RequiredFieldValidator ID="reqOTP" runat="server" ControlToValidate="txtOTP" ErrorMessage="OTP is required." ForeColor="Red" ValidationGroup="vgOtpVerify" Display="Dynamic"></asp:RequiredFieldValidator>
                                        </div>
                                    </div>
                                    <div class="login-actions">
                                        <asp:Button ID="btnVerifyOTP" runat="server" Text="Verify OTP" CssClass="btn login-btn login-btn-primary" ValidationGroup="vgOtpVerify" OnClick="btnVerifyOTP_Click" />
                                        <asp:LinkButton ID="lnkBackToLogin2" runat="server" OnClick="lnkBackToLogin_Click" CssClass="btn login-btn login-btn-secondary" CausesValidation="false">Cancel</asp:LinkButton>
                                    </div>
                                </asp:Panel>

                                <asp:Panel ID="pnlSetPassword" runat="server" Visible="false" CssClass="login-panel">
                                    <h4>Set New Password</h4>
                                    <div class="login-help">
                                        <button type="button" class="login-help-btn" onclick="openLoginModal('Set New Password', 'setPasswordHint')" title="Read password details">
                                            <i class="fa fa-info-circle" aria-hidden="true"></i>
                                            <span>Read details</span>
                                        </button>
                                        <p id="setPasswordHint" class="login-sr-only">Use a password that is not your employee code.</p>
                                    </div>
                                    <div class="form-group row">
                                        <div class="col-md-12 mb-2">
                                            <asp:TextBox ID="txtNewPassword" runat="server" CssClass="form-control" placeholder="New Password" TextMode="Password"></asp:TextBox>
                                            <asp:RequiredFieldValidator ID="reqNewPass" runat="server" ControlToValidate="txtNewPassword" ErrorMessage="Required" ForeColor="Red" ValidationGroup="vgSetPass" Display="Dynamic"></asp:RequiredFieldValidator>
                                        </div>
                                        <div class="col-md-12">
                                            <asp:TextBox ID="txtConfirmPassword" runat="server" CssClass="form-control" placeholder="Confirm Password" TextMode="Password"></asp:TextBox>
                                            <asp:CompareValidator ID="cmpPass" runat="server" ControlToCompare="txtNewPassword" ControlToValidate="txtConfirmPassword" ErrorMessage="Passwords do not match." ForeColor="Red" ValidationGroup="vgSetPass" Display="Dynamic"></asp:CompareValidator>
                                        </div>
                                    </div>
                                    <div class="login-actions">
                                        <asp:Button ID="btnSavePassword" runat="server" Text="Save &amp; Login" CssClass="btn login-btn login-btn-primary" ValidationGroup="vgSetPass" OnClick="btnSavePassword_Click" />
                                    </div>
                                </asp:Panel>

                                <div class="login-footer separator mt-4">
                                    <p>
                                        ©
                                        <asp:Label ID="lbl_currentyr" runat="server"></asp:Label>
                                        All Rights Reserved.
                                        <br />
                                        <span class="login-footer__company">
                                            <asp:Label ID="lbl_compfooter" runat="server"></asp:Label></span><br />
                                        Powered by
                                        <asp:Label ID="lbl_owner" runat="server"></asp:Label>
                                    </p>
                                </div>
                            </section>
                        </div>
                    </div>
                </div>
            </ContentTemplate>
        </asp:UpdatePanel>
        <div id="loginReadModal" class="login-modal" hidden="hidden">
            <div class="login-modal__backdrop" onclick="closeLoginModal()"></div>
            <div class="login-modal__panel" role="dialog" aria-modal="true" aria-labelledby="loginModalTitle">
                <div class="login-modal__head">
                    <h3 id="loginModalTitle">Details</h3>
                    <button type="button" class="login-modal__close" onclick="closeLoginModal()" aria-label="Close details">
                        <i class="fa fa-times" aria-hidden="true"></i>
                    </button>
                </div>
                <div id="loginModalBody" class="login-modal__body"></div>
                <button type="button" class="btn login-btn login-btn-primary" onclick="closeLoginModal()">Close</button>
            </div>
        </div>
        <script type="text/javascript">
            function loginWait() {
                if (typeof Page_ClientValidate === 'function' && !Page_ClientValidate('vgLogin')) return false;
                var el = document.getElementById('loginSpinner');
                if (el) {
                    el.hidden = false;
                    el.setAttribute('aria-busy', 'true');
                }
                return true;
            }

            function openLoginModal(title, sourceId) {
                var modal = document.getElementById('loginReadModal');
                var titleEl = document.getElementById('loginModalTitle');
                var bodyEl = document.getElementById('loginModalBody');
                var source = document.getElementById(sourceId);
                if (!modal || !titleEl || !bodyEl || !source) return;
                titleEl.textContent = title || 'Details';
                bodyEl.textContent = (source.textContent || source.innerText || '').replace(/\s+/g, ' ').trim();
                modal.hidden = false;
                var closeBtn = modal.querySelector('.login-modal__close');
                if (closeBtn) closeBtn.focus();
            }

            function closeLoginModal() {
                var modal = document.getElementById('loginReadModal');
                if (modal) modal.hidden = true;
            }

            function syncOfficialEmailHelp() {
                var hint = document.getElementById('<%= lblOfficialEmailHint.ClientID %>');
                var btn = document.getElementById('btnOfficialEmailHelp');
                if (btn) btn.hidden = !hint;
                var firstHint = document.getElementById('<%= lblFirstLoginHint.ClientID %>');
                var firstBtn = document.getElementById('btnFirstLoginHelp');
                if (firstBtn) {
                    var warn = firstHint && firstHint.getAttribute('data-warn') === '1';
                    firstBtn.className = warn ? 'login-help-btn login-help-btn--warn' : 'login-help-btn';
                }
            }

            document.addEventListener('keydown', function (e) {
                if (e.key === 'Escape') closeLoginModal();
            });

            function toggleLoginPassword(btn) {
                if (!btn) return;
                var input = document.getElementById(btn.getAttribute('data-target'));
                if (!input) return;
                var icon = btn.getElementsByTagName('i')[0];
                var show = input.type === 'password';
                input.type = show ? 'text' : 'password';
                btn.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
                if (icon) {
                    icon.className = show ? 'fa fa-eye' : 'fa fa-eye-slash';
                }
            }

            window.pageLoad = function () {
                syncOfficialEmailHelp();
                if (!window.Sys || !Sys.WebForms || !Sys.WebForms.PageRequestManager) return;
                var prm = Sys.WebForms.PageRequestManager.getInstance();
                if (prm.__loginSpinner) return;
                prm.__loginSpinner = true;
                prm.add_endRequest(function (sender, args) {
                    var data = '';
                    try {
                        var response = args.get_response();
                        data = response && response.get_responseData ? response.get_responseData() : '';
                    } catch (ex) { }
                    if (data.indexOf('pageRedirect') !== -1) return;
                    closeLoginModal();
                    syncOfficialEmailHelp();
                    var el = document.getElementById('loginSpinner');
                    if (!el) return;
                    el.hidden = true;
                    el.setAttribute('aria-busy', 'false');
                });
            };
        </script>

    </form>
</body>
</html>
