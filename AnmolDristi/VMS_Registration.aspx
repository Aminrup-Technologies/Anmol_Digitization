<%@ Page Title="Visitor Registration" Language="C#" MasterPageFile="~/Dristi.Master" AutoEventWireup="true" CodeBehind="VMS_Registration.aspx.cs" Inherits="AnmolDristi.VMS_Registration" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .mobile-form { background: #fff; padding: 25px; border-radius: 10px; box-shadow: 0 4px 15px rgba(0,0,0,0.1); margin-top: 30px; }
        .form-label { font-weight: 600; color: #333; margin-top: 10px; }
        .btn-proceed { background-color: #1ABB9C; color: white; width: 100%; border-radius: 25px; padding: 12px; font-size: 16px; font-weight: bold; margin-top: 20px; }
        .camera-box { border: 2px dashed #1ABB9C; padding: 10px; border-radius: 8px; text-align: center; margin-bottom: 15px; }
        video, canvas { width: 100%; max-width: 300px; border-radius: 8px; }
        .ui-autocomplete { max-height: 200px; overflow-y: auto; overflow-x: hidden; z-index: 9999; }
        .quick-hosts-container .badge { display: inline-block; margin-bottom: 6px; font-size: 12px; font-weight: 600; }
        .quick-hosts-container .badge:hover { opacity: 0.85; }
        .internal-emp-lookup { display: flex; gap: 8px; align-items: stretch; }
        .internal-emp-lookup input { flex: 1; }
        .internal-emp-card {
            margin-top: 10px;
            padding: 12px 14px;
            border: 1px solid #1ABB9C;
            border-radius: 8px;
            background: #f6fffd;
        }
        .internal-emp-card h5 { margin: 0 0 8px 0; color: #1ABB9C; font-weight: 700; font-size: 13px; }
        .internal-emp-card dl { margin: 0 0 10px 0; }
        .internal-emp-card dt { font-size: 11px; color: #73879C; text-transform: uppercase; margin-top: 6px; }
        .internal-emp-card dd { margin: 0; font-weight: 600; color: #333; }
        .internal-emp-error { margin-top: 8px; color: #d9534f; font-size: 13px; font-weight: 600; }
        .internal-emp-confirmed { color: #1ABB9C; font-weight: 700; font-size: 12px; }
    </style>
    <link rel="stylesheet" href="https://code.jquery.com/ui/1.12.1/themes/base/jquery-ui.css">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="right_col" role="main" style="background-color: #f7f7f7; min-height: 100vh;">
        <div class="row">
            <div class="col-md-5 col-md-offset-3 col-sm-8 col-sm-offset-2 col-xs-12">

                <asp:Panel ID="pnlRegistrationForm" runat="server" CssClass="mobile-form">
                    <div class="text-center">
                        <asp:Image ID="imgLogo" runat="server" ImageUrl="~/WebData/anmol_logo_GPTW.jpg" style="max-height: 80px; margin-bottom: 15px;" AlternateText="Anmol Logo" />
                    </div>
                    
                    <h3 class="text-center" style="color: #1ABB9C; font-weight: bold;">Complete Registration</h3>
                    <p class="text-center text-muted">Please provide your details and a photo.</p>
                    <div class="ln_solid"></div>

                    <asp:HiddenField ID="hfBranchId" runat="server" />
                    <asp:HiddenField ID="hfSelfieBase64" runat="server" EnableViewState="false" />
                    <asp:HiddenField ID="hfSelectedHostCode" runat="server" />
                    <asp:HiddenField ID="hfIsFacilityOpen" runat="server" />
                    <asp:HiddenField ID="hfPlantTimingsJson" runat="server" />
                    <!-- 2026-08-22: Added hfCameraActive to track whether getUserMedia succeeded. Used by client+server validation to distinguish camera capture from manual POST. -->
                    <asp:HiddenField ID="hfCameraActive" runat="server" Value="false" />
                    <asp:HiddenField ID="hfInternalEmpConfirmed" runat="server" Value="false" />
                    <asp:HiddenField ID="hfConfirmedEmpCode" runat="server" Value="" />

                    <div class="form-group">
                        <label class="form-label">Visit Schedule *</label>
                        <asp:DropDownList ID="ddlScheduleType" runat="server" CssClass="form-control">
                            <asp:ListItem Text="Single Day" Value="SingleDay" Selected="True"></asp:ListItem>
                            <asp:ListItem Text="Multiple Days" Value="MultiDay"></asp:ListItem>
                        </asp:DropDownList>
                    </div>

                    <div class="row">
                        <div class="col-xs-6">
                            <label class="form-label">Visit From Date *</label>
                            <asp:TextBox ID="txtVisitFromDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                        </div>
                        <div class="col-xs-6" id="divVisitToDate">
                            <label class="form-label">Visit To Date *</label>
                            <asp:TextBox ID="txtVisitToDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                        </div>
                    </div>

                    <div class="row">
                        <div class="col-xs-6">
                            <label class="form-label">Expected Arrival *</label>
                            <asp:TextBox ID="txtTimeFrom" runat="server" CssClass="form-control" TextMode="Time"></asp:TextBox>
                        </div>
                        <div class="col-xs-6">
                            <label class="form-label">Expected Departure *</label>
                            <asp:TextBox ID="txtTimeTo" runat="server" CssClass="form-control" TextMode="Time"></asp:TextBox>
                        </div>
                    </div>
                    <p class="text-muted" style="font-size: 12px; margin-bottom: 15px;">You may register anytime. Your host will approve the dates and daily hours. Security will check you in and out on each approved visit day.</p>

                    <div class="form-group">
                        <label class="form-label">Visitor Photo *</label>
                        <div class="camera-box">
                            <video id="videoElement" autoplay playsinline></video>
                            <canvas id="canvasElement" style="display: none;"></canvas>
                            <small id="cameraStatus" class="text-muted" style="display: block;"></small>
                            <button type="button" id="btnSnap" class="btn btn-info btn-sm mt-2" disabled="disabled"><i class="fa fa-camera"></i>Take Photo</button>
                            <button type="button" id="btnRetake" class="btn btn-warning btn-sm mt-2" style="display: none;"><i class="fa fa-refresh"></i>Retake</button>
                        </div>
                    </div>

                    <div class="form-group">
                        <label class="form-label">Purpose of Visit *</label>
                        <asp:DropDownList ID="ddlPurpose" runat="server" CssClass="form-control">
                            <asp:ListItem Text="-- Select Purpose --" Value=""></asp:ListItem>
                            <asp:ListItem Text="Internal Employee (I Work Here)" Value="I Work Here"></asp:ListItem>
                            <asp:ListItem Text="Meeting / Appointment" Value="Meeting Appointment"></asp:ListItem>
                            <asp:ListItem Text="Delivery" Value="Delivery"></asp:ListItem>
                            <asp:ListItem Text="Service / Maintenance" Value="Service"></asp:ListItem>
                            <asp:ListItem Text="Interview" Value="Interview"></asp:ListItem>
                        </asp:DropDownList>
                    </div>

                    <div id="divInternalEmp" style="display: none;" class="form-group">
                        <label class="form-label">Your Employee Code *</label>
                        <div class="internal-emp-lookup">
                            <asp:TextBox ID="txtInternalEmpCode" runat="server" CssClass="form-control" placeholder="Enter your Emp Code (e.g., AIL0000)" autocomplete="off"></asp:TextBox>
                            <button type="button" id="btnLookupInternalEmp" class="btn btn-info">Look up</button>
                        </div>
                        <small class="text-muted">Enter your code to fetch your employee details for confirmation.</small>
                        <div id="divInternalEmpError" class="internal-emp-error" style="display: none;"></div>
                        <div id="divInternalEmpConfirm" class="internal-emp-card" style="display: none;">
                            <h5>Confirm your details</h5>
                            <p class="internal-emp-confirmed" id="lblInternalEmpConfirmed" style="display: none;"><i class="fa fa-check-circle"></i> Confirmed — you can continue.</p>
                            <dl>
                                <dt>Employee Code</dt>
                                <dd id="lblEmpConfirmCode"></dd>
                                <dt>Name</dt>
                                <dd id="lblEmpConfirmName"></dd>
                                <dt>Department</dt>
                                <dd id="lblEmpConfirmDept"></dd>
                                <dt>Designation</dt>
                                <dd id="lblEmpConfirmDesig"></dd>
                                <dt>Email</dt>
                                <dd id="lblEmpConfirmEmail"></dd>
                                <dt>Mobile (HR record)</dt>
                                <dd id="lblEmpConfirmMobile"></dd>
                            </dl>
                            <button type="button" id="btnConfirmInternalEmp" class="btn btn-success btn-sm">Yes, this is me</button>
                            <button type="button" id="btnChangeInternalEmp" class="btn btn-default btn-sm">Change code</button>
                        </div>
                    </div>

                    <div class="row">
                        <div class="col-xs-6">
                            <label class="form-label">Mobile Number *</label>
                            <asp:TextBox ID="txtMobile" runat="server" CssClass="form-control" ReadOnly="true"></asp:TextBox>
                        </div>
                        <div class="col-xs-6">
                            <label class="form-label">Email Address</label>
                            <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" TextMode="Email" MaxLength="100" placeholder="Optional — for gate pass link"></asp:TextBox>
                        </div>
                    </div>

                    <div class="row">
                        <div class="col-xs-6">
                            <label class="form-label">First Name *</label>
                            <asp:TextBox ID="txtFirstName" runat="server" CssClass="form-control" MaxLength="50" placeholder="First Name"></asp:TextBox>
                            <asp:RequiredFieldValidator ID="rfvFirstName" runat="server" ControlToValidate="txtFirstName"
                                ErrorMessage="First name is required." Display="Dynamic"
                                ForeColor="Red" Font-Size="Small" SetFocusOnError="true"
                                ValidationGroup="Registration" CssClass="text-danger" />
                        </div>
                        <div class="col-xs-6">
                            <label class="form-label">Last Name</label>
                            <asp:TextBox ID="txtLastName" runat="server" CssClass="form-control" MaxLength="50" placeholder="Last Name (optional)"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 2026-08-22: Company Name validation — RequiredFieldValidator added. Mandatory administrative data. -->
                    <div class="form-group">
                        <label class="form-label">Company Name <span style="color: red;">*</span></label>
                        <asp:TextBox ID="txtCompany" runat="server" CssClass="form-control" placeholder="Where are you from?"></asp:TextBox>
                        <asp:RequiredFieldValidator ID="rfvCompany" runat="server" ControlToValidate="txtCompany"
                            ErrorMessage="Company Name is required." Display="Dynamic"
                            ForeColor="Red" Font-Size="Small" SetFocusOnError="true"
                            ValidationGroup="Registration" CssClass="text-danger" />
                    </div>

                    <!-- 2026-08-22: Designation validation — label updated with *, RequiredFieldValidator added. Mandatory administrative data. -->
                    <div class="form-group">
                        <label class="form-label">Designation <span style="color: red;">*</span></label>
                        <asp:TextBox ID="txtDesignation" runat="server" CssClass="form-control" placeholder="Your Job Title"></asp:TextBox>
                        <asp:RequiredFieldValidator ID="rfvDesignation" runat="server" ControlToValidate="txtDesignation"
                            ErrorMessage="Designation is required." Display="Dynamic"
                            ForeColor="Red" Font-Size="Small" SetFocusOnError="true"
                            ValidationGroup="Registration" CssClass="text-danger" />
                    </div>

                    <div class="form-group">
                        <label class="form-label">Whom to Meet *</label>
                        <input type="text" id="txtHostSearch" class="form-control" placeholder="Search employee name..." />
                        <small id="hostHelpText" class="text-muted">Select an active employee from the dropdown.</small>
                        <div id="divQuickHosts" runat="server" class="quick-hosts-container" style="margin-top: 10px;" visible="false">
                            <small class="text-muted">Or select a frequent host:</small><br />
                            <asp:Repeater ID="rptQuickHosts" runat="server">
                                <ItemTemplate>
                                    <span class="badge badge-info" style="cursor:pointer; margin-right:5px; padding:8px;"
                                        onclick="selectQuickHost('<%# Eval("EmpCode") %>', '<%# System.Web.HttpUtility.JavaScriptStringEncode(Convert.ToString(Eval("DisplayText"))) %>');">
                                        <%# Eval("DisplayText") %>
                                    </span>
                                </ItemTemplate>
                            </asp:Repeater>
                        </div>
                    </div>

                    <!-- 2026-08-22: ValidationGroup="Registration" added to coordinate ASP.NET validators. -->
                    <asp:Button ID="btnSubmit" runat="server" CssClass="btn btn-proceed" Text="Submit Registration" OnClientClick="return validateForm();" OnClick="btnSubmit_Click" ValidationGroup="Registration" />
                </asp:Panel>

                <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="mobile-form text-center">
                    <i class="fa fa-check-circle" style="font-size: 60px; color: #1ABB9C;"></i>
                    <h2>Pass Generated!</h2>
                    <p class="text-muted" id="pnlSuccessText" runat="server">Your pass has been generated. Please view it in 'My Visits'.</p>
                </asp:Panel>

                <div class="text-center" style="margin-top: 15px;">
                    <asp:Label ID="lblMessage" runat="server" Font-Bold="true"></asp:Label>
                </div>

            </div>
        </div>
    </div>

    <script type="text/javascript">
        $(document).ready(function () {
            function toggleScheduleFields() {
                if ($("#<%= ddlScheduleType.ClientID %>").val() === "MultiDay") {
                    $("#divVisitToDate").show();
                } else {
                    $("#divVisitToDate").hide();
                    $("#<%= txtVisitToDate.ClientID %>").val($("#<%= txtVisitFromDate.ClientID %>").val());
                }
            }

            $("#<%= ddlScheduleType.ClientID %>").change(toggleScheduleFields);
            $("#<%= txtVisitFromDate.ClientID %>").change(function () {
                if ($("#<%= ddlScheduleType.ClientID %>").val() !== "MultiDay") {
                    $("#<%= txtVisitToDate.ClientID %>").val($(this).val());
                }
            });
            toggleScheduleFields();

            // --- 0. UI Interaction: Internal Employee Logic ---
            var lastLookedUpEmpCode = "";

            function resetInternalEmpConfirmation(clearFields, focusCode) {
                $("#<%= hfInternalEmpConfirmed.ClientID %>").val("false");
                $("#<%= hfConfirmedEmpCode.ClientID %>").val("");
                $("#divInternalEmpConfirm").hide();
                $("#lblInternalEmpConfirmed").hide();
                $("#btnConfirmInternalEmp").show();
                $("#divInternalEmpError").hide().text("");
                lastLookedUpEmpCode = "";
                $("#<%= txtFirstName.ClientID %>, #<%= txtLastName.ClientID %>, #<%= txtCompany.ClientID %>, #<%= txtDesignation.ClientID %>, #<%= txtEmail.ClientID %>")
                    .prop("readonly", false);
                if (clearFields) {
                    $("#<%= txtInternalEmpCode.ClientID %>").val("");
                    $("#<%= txtInternalEmpCode.ClientID %>").prop("readonly", false);
                    if (focusCode)
                        $("#<%= txtInternalEmpCode.ClientID %>").focus();
                }
            }

            function setInternalEmpReadonly(isReadonly) {
                $("#<%= txtFirstName.ClientID %>, #<%= txtLastName.ClientID %>, #<%= txtCompany.ClientID %>")
                    .prop("readonly", isReadonly);
                if ($("#<%= txtDesignation.ClientID %>").val())
                    $("#<%= txtDesignation.ClientID %>").prop("readonly", isReadonly);
                if ($("#<%= txtEmail.ClientID %>").val())
                    $("#<%= txtEmail.ClientID %>").prop("readonly", isReadonly);
            }

            function renderInternalEmployee(emp, confirmed) {
                $("#lblEmpConfirmCode").text(emp.EmpCode || "");
                $("#lblEmpConfirmName").text(emp.EmployeeName || "");
                $("#lblEmpConfirmDept").text(emp.DepartmentName || "—");
                $("#lblEmpConfirmDesig").text(emp.DesignationName || "—");
                $("#lblEmpConfirmEmail").text(emp.Email || "—");
                $("#lblEmpConfirmMobile").text(emp.Mobile || "—");
                $("#divInternalEmpConfirm").show();
                $("#divInternalEmpError").hide().text("");
                if (confirmed) {
                    $("#lblInternalEmpConfirmed").show();
                    $("#btnConfirmInternalEmp").hide();
                } else {
                    $("#lblInternalEmpConfirmed").hide();
                    $("#btnConfirmInternalEmp").show();
                }
            }

            function applyInternalEmployeeToForm(emp) {
                $("#<%= txtFirstName.ClientID %>").val(emp.FirstName || "");
                $("#<%= txtLastName.ClientID %>").val(emp.LastName || "");
                $("#<%= txtCompany.ClientID %>").val(emp.CompanyName || "Anmol Industries Ltd.");
                if (emp.DesignationName)
                    $("#<%= txtDesignation.ClientID %>").val(emp.DesignationName);
                if (emp.Email)
                    $("#<%= txtEmail.ClientID %>").val(emp.Email);
                $("#<%= hfInternalEmpConfirmed.ClientID %>").val("true");
                $("#<%= hfConfirmedEmpCode.ClientID %>").val(emp.EmpCode || "");
                setInternalEmpReadonly(true);
                renderInternalEmployee(emp, true);
            }

            function lookupInternalEmployee(autoConfirmIfMatched) {
                var empCode = $("#<%= txtInternalEmpCode.ClientID %>").val().trim();
                if (!empCode) {
                    $("#divInternalEmpError").text("Please enter your Employee Code.").show();
                    $("#divInternalEmpConfirm").hide();
                    return;
                }

                if (empCode === lastLookedUpEmpCode && $("#divInternalEmpConfirm").is(":visible"))
                    return;

                $("#divInternalEmpError").hide().text("");
                $("#btnLookupInternalEmp").prop("disabled", true).text("Looking up…");

                $.ajax({
                    url: "VMS_Registration.aspx/LookupInternalEmployee",
                    data: JSON.stringify({ empCode: empCode }),
                    dataType: "json",
                    type: "POST",
                    contentType: "application/json; charset=utf-8",
                    success: function (data) {
                        var emp = data && data.d ? data.d : null;
                        lastLookedUpEmpCode = empCode;
                        if (!emp || !emp.Found) {
                            resetInternalEmpConfirmation(false);
                            lastLookedUpEmpCode = empCode;
                            $("#divInternalEmpError").text((emp && emp.Message) ? emp.Message : "Employee code not found or inactive.").show();
                            return;
                        }
                        var alreadyConfirmed = $("#<%= hfInternalEmpConfirmed.ClientID %>").val() === "true"
                            && ($("#<%= hfConfirmedEmpCode.ClientID %>").val() || "").toLowerCase() === empCode.toLowerCase();
                        if (autoConfirmIfMatched && alreadyConfirmed) {
                            applyInternalEmployeeToForm(emp);
                        } else {
                            $("#<%= hfInternalEmpConfirmed.ClientID %>").val("false");
                            renderInternalEmployee(emp, false);
                            $("#btnConfirmInternalEmp").data("emp", emp);
                        }
                    },
                    error: function () {
                        resetInternalEmpConfirmation(false);
                        $("#divInternalEmpError").text("Unable to look up this employee code. Please try again.").show();
                    },
                    complete: function () {
                        $("#btnLookupInternalEmp").prop("disabled", false).text("Look up");
                    }
                });
            }

            $("#<%= ddlPurpose.ClientID %>").change(function () {
                if ($(this).val() === "I Work Here") {
                    $("#divInternalEmp").slideDown();
                    if ($("#<%= txtCompany.ClientID %>").val() === "") {
                        $("#<%= txtCompany.ClientID %>").val("Anmol Industries Ltd.");
                    }
                } else {
                    $("#divInternalEmp").slideUp();
                    resetInternalEmpConfirmation(true, false);
                }
            });

            $("#btnLookupInternalEmp").on("click", function () {
                lastLookedUpEmpCode = "";
                lookupInternalEmployee(false);
            });

            $("#<%= txtInternalEmpCode.ClientID %>").on("blur", function () {
                if ($("#<%= ddlPurpose.ClientID %>").val() !== "I Work Here")
                    return;
                if ($(this).val().trim() === "")
                    return;
                lookupInternalEmployee(false);
            });

            $("#<%= txtInternalEmpCode.ClientID %>").on("input", function () {
                var current = $(this).val().trim();
                var confirmed = $("#<%= hfConfirmedEmpCode.ClientID %>").val() || "";
                if (confirmed && current.toLowerCase() !== confirmed.toLowerCase()) {
                    $("#<%= hfInternalEmpConfirmed.ClientID %>").val("false");
                    $("#lblInternalEmpConfirmed").hide();
                    $("#btnConfirmInternalEmp").show();
                    setInternalEmpReadonly(false);
                }
            });

            $("#<%= txtInternalEmpCode.ClientID %>").on("keydown", function (e) {
                if (e.which === 13) {
                    e.preventDefault();
                    lastLookedUpEmpCode = "";
                    lookupInternalEmployee(false);
                }
            });

            $("#btnConfirmInternalEmp").on("click", function () {
                var emp = $(this).data("emp");
                if (!emp || !emp.Found) {
                    lastLookedUpEmpCode = "";
                    lookupInternalEmployee(false);
                    return;
                }
                applyInternalEmployeeToForm(emp);
            });

            $("#btnChangeInternalEmp").on("click", function () {
                resetInternalEmpConfirmation(true, true);
            });

            if ($("#<%= ddlPurpose.ClientID %>").val() === "I Work Here") {
                $("#divInternalEmp").show();
                if ($("#<%= txtInternalEmpCode.ClientID %>").val().trim() !== "") {
                    lookupInternalEmployee(true);
                }
            }

            // --- 1. HTML5 Camera Logic ---
            const video = document.getElementById('videoElement');
            const canvas = document.getElementById('canvasElement');
            const snap = document.getElementById('btnSnap');
            const retake = document.getElementById('btnRetake');
            const hfSelfie = document.getElementById('<%= hfSelfieBase64.ClientID %>');
            const hfCameraActive = document.getElementById('<%= hfCameraActive.ClientID %>');
            const cameraStatus = document.getElementById('cameraStatus');
            // Long-edge cap keeps the posted JPEG small while staying above the server's 240px minimum.
            const MaxCaptureEdge = 1280;
            let cameraStream = null;
            let cameraRequestId = 0;

            // hfCameraActive is "true" only once a real video frame is available (or a photo was captured
            // from one); validateForm() and btnSubmit_Click both require it.
            function setCameraReady(isReady) {
                hfCameraActive.value = isReady ? "true" : "false";
                snap.disabled = !isReady;
            }

            function setCameraStatus(message, isError) {
                cameraStatus.textContent = message || "";
                cameraStatus.style.color = isError ? "#d9534f" : "";
            }

            function isVideoFrameReady() {
                return video.readyState >= 2 && video.videoWidth > 0 && video.videoHeight > 0;
            }

            function isImageDataUrl(value) {
                return /^data:image\/(jpeg|png);base64,[A-Za-z0-9+\/]/i.test(value || "");
            }

            function showLiveState() {
                video.style.display = 'inline-block';
                canvas.style.display = 'none';
                snap.style.display = 'inline-block';
                retake.style.display = 'none';
            }

            function showCapturedState() {
                video.style.display = 'none';
                canvas.style.display = 'inline-block';
                snap.style.display = 'none';
                retake.style.display = 'inline-block';
            }

            function stopCamera() {
                cameraRequestId++;
                if (cameraStream) {
                    cameraStream.getTracks().forEach(function (track) {
                        track.removeEventListener("ended", onCameraTrackEnded);
                        track.stop();
                    });
                    cameraStream = null;
                }
                video.srcObject = null;
            }

            function onCameraTrackEnded() {
                if (!cameraStream) return;
                stopCamera();
                setCameraReady(false);
                retake.style.display = 'inline-block';
                setCameraStatus("The camera was interrupted. Tap Retake to restart it.", true);
            }

            function showCameraError(errorName) {
                let message;
                let canRetry = true;
                switch (errorName) {
                    case "NotAllowedError":
                    case "PermissionDeniedError":
                        message = "Camera permission was denied. Please allow camera access for this site in your browser settings, then tap Retake.";
                        break;
                    case "NotFoundError":
                    case "DevicesNotFoundError":
                        message = "No camera was found on this device. Please use a device with a working camera.";
                        canRetry = false;
                        break;
                    case "NotReadableError":
                    case "TrackStartError":
                    case "AbortError":
                        message = "The camera is busy or unavailable. Please close other apps or tabs using the camera, then tap Retake.";
                        break;
                    case "OverconstrainedError":
                    case "ConstraintNotSatisfiedError":
                        message = "This camera does not support the required settings. Please try a different device or browser.";
                        canRetry = false;
                        break;
                    case "SecurityError":
                        message = "The browser blocked camera access for this page. Please open the registration link over HTTPS in Chrome, Edge or Safari.";
                        canRetry = false;
                        break;
                    default:
                        message = "The camera could not be started. Please tap Retake to try again, or use a different browser.";
                        break;
                }
                setCameraReady(false);
                retake.style.display = canRetry ? 'inline-block' : 'none';
                setCameraStatus(message, true);
                alert(message);
            }

            function requestCameraStream(constraints, allowConstraintFallback, requestId) {
                navigator.mediaDevices.getUserMedia(constraints)
                    .then(function (stream) {
                        if (requestId !== cameraRequestId) {
                            stream.getTracks().forEach(function (track) { track.stop(); });
                            return;
                        }
                        cameraStream = stream;
                        stream.getVideoTracks().forEach(function (track) {
                            track.addEventListener("ended", onCameraTrackEnded);
                        });
                        video.srcObject = stream;
                        const playPromise = video.play();
                        if (playPromise && typeof playPromise.catch === "function") {
                            playPromise.catch(function (error) {
                                if (stream !== cameraStream || isVideoFrameReady()) return;
                                console.error("Camera Playback Error:", error);
                                setCameraStatus("The camera preview did not start. Tap the preview to start it.", true);
                            });
                        }
                    })
                    .catch(function (error) {
                        if (requestId !== cameraRequestId) return;
                        const errorName = error && error.name ? error.name : "";
                        if (allowConstraintFallback &&
                            (errorName === "OverconstrainedError" || errorName === "ConstraintNotSatisfiedError")) {
                            requestCameraStream({ video: true }, false, requestId);
                            return;
                        }
                        console.error("Camera Error:", error);
                        showCameraError(errorName);
                    });
            }

            function startCamera() {
                stopCamera();
                setCameraReady(false);
                if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
                    retake.style.display = 'none';
                    setCameraStatus("This browser cannot access the camera. Please open the registration link over HTTPS in Chrome, Edge or Safari.", true);
                    return;
                }
                setCameraStatus("Starting camera...", false);
                requestCameraStream({ video: { facingMode: "user" } }, true, cameraRequestId);
            }

            function onVideoFrameAvailable() {
                if (!cameraStream || video.srcObject !== cameraStream || !isVideoFrameReady()) return;
                setCameraReady(true);
                setCameraStatus("", false);
            }

            video.addEventListener("loadeddata", onVideoFrameAvailable);
            video.addEventListener("playing", onVideoFrameAvailable);
            video.addEventListener("resize", onVideoFrameAvailable);

            video.addEventListener("click", function () {
                if (cameraStream && video.paused) {
                    video.play().catch(function (error) { console.error("Camera Playback Error:", error); });
                }
            });

            snap.addEventListener("click", function () {
                if (!cameraStream || !isVideoFrameReady()) {
                    setCameraStatus("The camera is still starting. Please wait a moment and try again.", true);
                    return;
                }

                const scale = Math.min(1, MaxCaptureEdge / Math.max(video.videoWidth, video.videoHeight));
                canvas.width = Math.round(video.videoWidth * scale);
                canvas.height = Math.round(video.videoHeight * scale);
                canvas.getContext('2d').drawImage(video, 0, 0, canvas.width, canvas.height);

                const dataUrl = canvas.toDataURL('image/jpeg', 0.85);
                if (!isImageDataUrl(dataUrl)) {
                    setCameraStatus("The photo could not be captured. Please try again.", true);
                    return;
                }

                hfSelfie.value = dataUrl;
                stopCamera();
                setCameraStatus("", false);
                showCapturedState();
            });

            retake.addEventListener("click", function () {
                hfSelfie.value = "";
                showLiveState();
                startCamera();
            });

            window.addEventListener("pagehide", stopCamera);
            window.addEventListener("pageshow", function (e) {
                if (e.persisted && !isImageDataUrl(hfSelfie.value)) {
                    showLiveState();
                    startCamera();
                }
            });

            // A server-side rejection re-renders the page with the posted photo still in hfSelfieBase64;
            // show that photo instead of a live preview that hides it.
            if (isImageDataUrl(hfSelfie.value)) {
                const postedPhoto = new Image();
                postedPhoto.onload = function () {
                    canvas.width = postedPhoto.naturalWidth;
                    canvas.height = postedPhoto.naturalHeight;
                    canvas.getContext('2d').drawImage(postedPhoto, 0, 0);
                    showCapturedState();
                };
                postedPhoto.onerror = function () {
                    hfSelfie.value = "";
                    showLiveState();
                    startCamera();
                };
                postedPhoto.src = hfSelfie.value;
            } else {
                hfSelfie.value = "";
                showLiveState();
                startCamera();
            }

            // --- 2. Safe Host Search Autocomplete Logic ---
            function initializeAutocomplete() {
                var branchId = $("#<%= hfBranchId.ClientID %>").val();

                $("#txtHostSearch").autocomplete({
                    source: function (request, response) {
                        $.ajax({
                            url: "VMS_Registration.aspx/SearchHost",
                            data: JSON.stringify({ prefixText: request.term, branchId: parseInt(branchId) }),
                            dataType: "json",
                            type: "POST",
                            contentType: "application/json; charset=utf-8",
                            success: function (data) {
                                response($.map(data.d, function (item) {
                                    return { label: item.DisplayText, val: item.EmpCode }
                                }));
                            },
                            error: function (err) {
                                console.error("Autocomplete Error:", err);
                            }
                        });
                    },
                    select: function (e, i) {
                        $("#<%= hfSelectedHostCode.ClientID %>").val(i.item.val);
                        $("#txtHostSearch").val(i.item.label);
                        $("#txtHostSearch").css("border-color", "#1ABB9C");
                        $("#hostHelpText").text("Host Selected.").css("color", "#1ABB9C");
                        return false;
                    },
                    minLength: 2
                });
            }

            if (typeof $.ui === 'undefined' || typeof $.ui.autocomplete === 'undefined') {
                $.getScript("https://code.jquery.com/ui/1.12.1/jquery-ui.min.js")
                    .done(function () { initializeAutocomplete(); })
                    .fail(function () { console.error("Failed to load jQuery UI."); });
            } else {
                initializeAutocomplete();
            }
        });

        function selectQuickHost(empCode, displayText) {
            $("#<%= hfSelectedHostCode.ClientID %>").val(empCode);
            $("#txtHostSearch").val(displayText);
            $("#txtHostSearch").css("border-color", "#1ABB9C");
            $("#hostHelpText").text("Host Selected.").css("color", "#1ABB9C");
        }

        // Mirrors the server-side checks in VMS_Registration.aspx.cs; the server remains authoritative.
        // Name/email columns are varchar in code page 1252: Latin-1 plus these 27 characters.
        var Cp1252ExtraCharacters = "\u20AC\u201A\u0192\u201E\u2026\u2020\u2021\u02C6\u2030\u0160\u2039\u0152\u017D"
            + "\u2018\u2019\u201C\u201D\u2022\u2013\u2014\u02DC\u2122\u0161\u203A\u0153\u017E\u0178";
        var MaxVisitorNamePartLength = 50;
        var MaxVisitorNameLength = 100;
        var MaxVisitorEmailLength = 100;

        function hasControlCharacters(value) {
            return /[\u0000-\u001F\u007F-\u009F]/.test(value || "");
        }

        function normalizeVisitorText(value) {
            return (value || "").replace(/\s+/g, " ").trim();
        }

        function isSqlCodePageText(value) {
            for (var i = 0; i < value.length; i++) {
                if (value.charCodeAt(i) > 0xFF && Cp1252ExtraCharacters.indexOf(value.charAt(i)) < 0)
                    return false;
            }
            return true;
        }

        function checkVisitorText(rawValue, label, maxLength) {
            if (hasControlCharacters(rawValue))
                return label + " contains invalid characters such as tabs or line breaks.";
            var value = normalizeVisitorText(rawValue);
            if (!isSqlCodePageText(value))
                return label + " contains characters that cannot be saved (for example Devanagari script or emoji). Please use Latin letters; accented letters such as é or ö are allowed.";
            if (value.length > maxLength)
                return label + " must be " + maxLength + " characters or fewer.";
            return "";
        }

        function checkVisitorName(firstNameBox, lastNameBox) {
            var firstName = normalizeVisitorText(firstNameBox.val());
            var lastName = normalizeVisitorText(lastNameBox.val());
            if (firstName === "")
                return { message: "Please enter your first name.", field: firstNameBox };
            var error = checkVisitorText(firstNameBox.val(), "First name", MaxVisitorNamePartLength);
            if (error)
                return { message: error, field: firstNameBox };
            error = checkVisitorText(lastNameBox.val(), "Last name", MaxVisitorNamePartLength);
            if (error)
                return { message: error, field: lastNameBox };
            if ((lastName ? firstName + " " + lastName : firstName).length > MaxVisitorNameLength)
                return { message: "First and last name together must be " + MaxVisitorNameLength + " characters or fewer.", field: lastNameBox };
            return null;
        }

        function checkVisitorEmail(emailBox) {
            var value = (emailBox.value || "").trim();
            if (value === "")
                return "";
            if (hasControlCharacters(value))
                return "Email address contains invalid characters.";
            if (/\s/.test(value))
                return "Email address must not contain spaces.";
            if (!isSqlCodePageText(value))
                return "Email address contains characters that cannot be saved (for example Devanagari script or emoji). Please use Latin letters; accented letters such as é or ö are allowed.";
            if (value.length > MaxVisitorEmailLength)
                return "Email address must be " + MaxVisitorEmailLength + " characters or fewer.";
            // checkValidity() covers the browser's type="email" rule, which would otherwise block the
            // submit after validateForm() has already hidden the button.
            if (!/^[^@]+@[^@]+\.[^@]+$/.test(value) || (emailBox.checkValidity && !emailBox.checkValidity()))
                return "Please enter a valid email address (for example name@company.com), or leave it blank.";
            return "";
        }

        // Basic Client-Side Validation
        // 2026-08-22: validateForm() updated — Company Name, Designation mandatory checks added.
        // Camera activation check added to require live camera capture.
        function validateForm() {
            // Company Name mandatory
            var companyVal = $("#<%= txtCompany.ClientID %>").val();
            if (!companyVal || companyVal.trim() === "") {
                alert("Please enter your Company Name.");
                $("#<%= txtCompany.ClientID %>").focus();
                return false;
            }

            // Designation mandatory
            var designationVal = $("#<%= txtDesignation.ClientID %>").val();
            if (!designationVal || designationVal.trim() === "") {
                alert("Please enter your Designation.");
                $("#<%= txtDesignation.ClientID %>").focus();
                return false;
            }

            // Photo mandatory — requires camera activation and capture
            if ($("#<%= hfCameraActive.ClientID %>").val() !== "true") {
                alert($("#cameraStatus").text() || "A camera photo is required. Please wait for the camera to start and take a photo.");
                return false;
            }
            if ($("#<%= hfSelfieBase64.ClientID %>").val() === "") {
                alert("Please take a photo using the camera before submitting.");
                return false;
            }

            if ($("#<%= ddlPurpose.ClientID %>").val() === "") {
                alert("Please select the purpose of your visit.");
                return false;
            }
            if ($("#<%= ddlPurpose.ClientID %>").val() === "I Work Here" && $("#<%= txtInternalEmpCode.ClientID %>").val().trim() === "") {
                alert("Please enter your Employee Code to self-approve your pass.");
                $("#<%= txtInternalEmpCode.ClientID %>").focus();
                return false;
            }
            if ($("#<%= ddlPurpose.ClientID %>").val() === "I Work Here") {
                var confirmed = $("#<%= hfInternalEmpConfirmed.ClientID %>").val() === "true";
                var codeNow = $("#<%= txtInternalEmpCode.ClientID %>").val().trim();
                var confirmedCode = ($("#<%= hfConfirmedEmpCode.ClientID %>").val() || "").trim();
                if (!confirmed || codeNow.toLowerCase() !== confirmedCode.toLowerCase()) {
                    alert("Please look up your Employee Code and confirm that the details shown are yours before submitting.");
                    $("#<%= txtInternalEmpCode.ClientID %>").focus();
                    return false;
                }
            }

            // Internal employees use their HR record, so visitor name/email checks do not apply.
            if ($("#<%= ddlPurpose.ClientID %>").val() !== "I Work Here") {
                var nameIssue = checkVisitorName($("#<%= txtFirstName.ClientID %>"), $("#<%= txtLastName.ClientID %>"));
                if (nameIssue) {
                    alert(nameIssue.message);
                    nameIssue.field.focus();
                    return false;
                }

                var emailBox = document.getElementById("<%= txtEmail.ClientID %>");
                var emailError = checkVisitorEmail(emailBox);
                if (emailError) {
                    alert(emailError);
                    emailBox.focus();
                    return false;
                }
            }

            if ($("#<%= hfSelectedHostCode.ClientID %>").val() === "") {
                alert("Please search and select a valid Host Employee.");
                return false;
            }
            if ($("#<%= txtVisitFromDate.ClientID %>").val() === "") {
                alert("Please select your visit date.");
                return false;
            }
            if ($("#<%= ddlScheduleType.ClientID %>").val() === "MultiDay" && $("#<%= txtVisitToDate.ClientID %>").val() === "") {
                alert("Please select your visit end date.");
                return false;
            }
            if ($("#<%= txtTimeFrom.ClientID %>").val() === "" || $("#<%= txtTimeTo.ClientID %>").val() === "") {
                alert("Please select your expected arrival and departure times.");
                return false;
            }

            // Off-Hours Soft Warning — current time and/or scheduled window (one notice)
            var hoursNotice = buildVisitorHoursNotice();
            if (hoursNotice) {
                var proceed = confirm(hoursNotice);
                if (!proceed) {
                    return false;
                }
            }
            
            // 🌟 ANTI-SPAM FIX: Hide button instantly and show 'Processing...'
            var submitBtn = $("#<%= btnSubmit.ClientID %>");
            submitBtn.hide(); 
            submitBtn.after('<button type="button" class="btn btn-proceed" disabled><i class="fa fa-spinner fa-spin"></i> Processing...</button>');
            
            return true;
        }

        function parseTimeSpan(value) {
            if (!value) return null;
            var parts = value.split(":");
            if (parts.length < 2) return null;
            var h = parseInt(parts[0], 10);
            var m = parseInt(parts[1], 10);
            if (isNaN(h) || isNaN(m)) return null;
            return (h * 60) + m;
        }

        function weekdayName(dateValue) {
            var names = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
            var d = new Date(dateValue + "T00:00:00");
            return names[d.getDay()];
        }

        function formatClock(minutes) {
            if (minutes === null || minutes === undefined) return "";
            var h = Math.floor(minutes / 60);
            var m = minutes % 60;
            var suffix = h >= 12 ? "PM" : "AM";
            var hour12 = h % 12;
            if (hour12 === 0) hour12 = 12;
            return (hour12 < 10 ? "0" : "") + hour12 + ":" + (m < 10 ? "0" : "") + m + " " + suffix;
        }

        function formatNoticeDate(dateValue) {
            var d = new Date(dateValue + "T00:00:00");
            var months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
            return weekdayName(dateValue) + " " + ("0" + d.getDate()).slice(-2) + " " + months[d.getMonth()];
        }

        function classifyPlantHourWindow(startMin, endMin, timing) {
            var result = { plantClosed: false, arrivalBeforeOpen: false, arrivalAfterClose: false, departureAfterClose: false, openMin: null, closeMin: null, hasViolation: false };
            if (!timing) return result;
            result.openMin = parseTimeSpan(timing.open);
            result.closeMin = parseTimeSpan(timing.close);
            if (!timing.open && !timing.close) {
                result.plantClosed = true;
                result.hasViolation = true;
                return result;
            }
            if (result.openMin !== null && startMin < result.openMin) result.arrivalBeforeOpen = true;
            if (result.closeMin !== null) {
                if (startMin >= result.closeMin) result.arrivalAfterClose = true;
                if (endMin > result.closeMin) result.departureAfterClose = true;
            }
            result.hasViolation = result.plantClosed || result.arrivalBeforeOpen || result.arrivalAfterClose || result.departureAfterClose;
            return result;
        }

        function describeCurrentTimeViolation(nowMin, timing, context) {
            if (!timing) return "";
            var leadIn = context === "approval"
                ? "Current approval is outside today's working hours."
                : "Current registration is outside today's working hours.";
            if (!timing.open && !timing.close)
                return leadIn + " The plant is closed today.";
            var openMin = parseTimeSpan(timing.open);
            var closeMin = parseTimeSpan(timing.close);
            if (openMin !== null && nowMin < openMin)
                return leadIn + " The plant opens at " + formatClock(openMin) + ".";
            if (closeMin !== null && nowMin >= closeMin)
                return leadIn + " The plant closed at " + formatClock(closeMin) + ".";
            return "";
        }

        function formatDayViolationBlock(dateValue, startMin, endMin, classification) {
            var block = formatNoticeDate(dateValue);
            if (classification.plantClosed) {
                block += "\n• The plant is closed this day.";
                return block;
            }
            if (classification.arrivalBeforeOpen)
                block += "\n• Arrival time (" + formatClock(startMin) + ") is before plant opening (" + formatClock(classification.openMin) + ").";
            if (classification.arrivalAfterClose)
                block += "\n• Arrival time (" + formatClock(startMin) + ") is after plant closing (" + formatClock(classification.closeMin) + ").";
            if (classification.departureAfterClose)
                block += "\n• Departure time (" + formatClock(endMin) + ") is after plant closing (" + formatClock(classification.closeMin) + ").";
            return block;
        }

        function buildVisitorHoursNotice() {
            var timings = {};
            try {
                var raw = $("#<%= hfPlantTimingsJson.ClientID %>").val();
                if (raw) timings = JSON.parse(raw);
            } catch (e) {
                timings = {};
            }

            var now = new Date();
            var todayName = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"][now.getDay()];
            var nowMin = now.getHours() * 60 + now.getMinutes();
            var currentViolation = describeCurrentTimeViolation(nowMin, timings[todayName], "registration");

            var fromDate = $("#<%= txtVisitFromDate.ClientID %>").val();
            var toDate = $("#<%= ddlScheduleType.ClientID %>").val() === "MultiDay"
                ? $("#<%= txtVisitToDate.ClientID %>").val()
                : fromDate;
            var timeFrom = parseTimeSpan($("#<%= txtTimeFrom.ClientID %>").val());
            var timeTo = parseTimeSpan($("#<%= txtTimeTo.ClientID %>").val());

            var dayBlocks = [];
            if (fromDate && timeFrom !== null && timeTo !== null) {
                var cursor = new Date(fromDate + "T00:00:00");
                var end = new Date((toDate || fromDate) + "T00:00:00");
                if (end < cursor) end = cursor;
                while (cursor <= end) {
                    var iso = cursor.getFullYear() + "-" +
                        ("0" + (cursor.getMonth() + 1)).slice(-2) + "-" +
                        ("0" + cursor.getDate()).slice(-2);
                    var classification = classifyPlantHourWindow(timeFrom, timeTo, timings[weekdayName(iso)]);
                    if (classification.hasViolation)
                        dayBlocks.push(formatDayViolationBlock(iso, timeFrom, timeTo, classification));
                    cursor.setDate(cursor.getDate() + 1);
                }
            }

            if (!currentViolation && dayBlocks.length === 0)
                return "";

            var msg = "Notice: Your visit falls outside the organization's normal working hours.\n\nYour host may still approve this request as an exception.";
            if (currentViolation)
                msg += "\n\n" + currentViolation;
            if (dayBlocks.length)
                msg += "\n\n" + dayBlocks.join("\n\n");
            return msg;
        }
    </script>
</asp:Content>