<%@ Page Title="New Announcement" Language="C#" MasterPageFile="~/Dristi.Master" AutoEventWireup="true" CodeBehind="AnnouncementCompose.aspx.cs" Inherits="AnmolDristi.AnnouncementCompose" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .ann-dim select { width: 100%; }
        .ann-dim label { font-weight: 600; font-size: 12px; display: block; margin-bottom: 4px; }
        .ann-dim .ann-list-tools { float: right; font-weight: normal; }
        .ann-dim .ann-list-tools button { background: none; border: 0; padding: 0 0 0 8px; color: #1ABB9C; font-size: 11px; cursor: pointer; }
        .ann-dim .ann-list-tools button:hover { text-decoration: underline; }
        .ann-dim .ann-list-count { font-size: 11px; color: #73879C; }
        .ann-q { border: 1px solid #e6e9ed; border-radius: 4px; padding: 10px; margin-bottom: 10px; background: #fafbfc; }
        .ann-q .ann-q-head { display: flex; align-items: center; margin-bottom: 6px; }
        .ann-q .ann-q-head strong { flex: 1; }
        .ann-hint { font-size: 11px; color: #73879C; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="right_col" role="main">
        <div class="page-title">
            <div class="title_left">
                <h3><i class="fa fa-bullhorn"></i> New Announcement / Survey</h3>
            </div>
        </div>
        <div class="clearfix"></div>

        <asp:Panel ID="pnlError" runat="server" CssClass="alert alert-danger" Visible="false">
            <asp:Literal ID="litError" runat="server" Mode="Encode"></asp:Literal>
        </asp:Panel>

        <!-- 1. Content -->
        <div class="x_panel">
            <div class="x_title"><h2>1. Content</h2><div class="clearfix"></div></div>
            <div class="x_content">
                <div class="row">
                    <div class="col-md-8 form-group">
                        <label>Title <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtTitle" runat="server" CssClass="form-control" MaxLength="200" ValidateRequestMode="Disabled"></asp:TextBox>
                    </div>
                    <div class="col-md-4 form-group">
                        <label>Type</label>
                        <asp:RadioButtonList ID="rblType" runat="server" ClientIDMode="Static" RepeatDirection="Horizontal" RepeatLayout="Flow" CssClass="d-block" style="padding-top: 6px;">
                            <asp:ListItem Text="&nbsp;Announcement&nbsp;&nbsp;&nbsp;" Value="ANNOUNCEMENT" Selected="True"></asp:ListItem>
                            <asp:ListItem Text="&nbsp;Survey" Value="SURVEY"></asp:ListItem>
                        </asp:RadioButtonList>
                    </div>
                </div>
                <div class="form-group">
                    <label>Message <span class="ann-hint">(required for announcements; optional introduction for surveys; plain text)</span></label>
                    <asp:TextBox ID="txtBody" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="6" MaxLength="4000" ValidateRequestMode="Disabled"></asp:TextBox>
                </div>
                <div class="form-group">
                    <asp:CheckBox ID="chkMandatory" runat="server" Text="&nbsp;Mandatory &mdash; the user must acknowledge or answer before continuing (no &quot;Remind me later&quot;)" />
                </div>
            </div>
        </div>

        <!-- 2. Survey questions -->
        <div class="x_panel" id="surveyPanel" style="display: none;">
            <div class="x_title"><h2>2. Survey Questions</h2><div class="clearfix"></div></div>
            <div class="x_content">
                <div id="qBuilder"></div>
                <button type="button" class="btn btn-secondary btn-sm" onclick="annAddQuestion();"><i class="fa fa-plus"></i> Add question</button>
                <span class="ann-hint">Up to <%= AnmolDristi.DAL.AnnouncementRepository.MaxQuestions %> questions. Choice questions need at least 2 options, one per line.</span>
                <asp:HiddenField ID="hfQuestions" runat="server" ClientIDMode="Static" ValidateRequestMode="Disabled" />
            </div>
        </div>

        <!-- 3. Audience -->
        <div class="x_panel">
            <div class="x_title"><h2>3. Audience</h2><div class="clearfix"></div></div>
            <div class="x_content">
                <p class="ann-hint">
                    Only <strong>Active</strong> users are included. Leave a list empty to include everyone for that level.
                    Several values in one list match any of them; different lists must all match.
                    Hold <kbd>Ctrl</kbd> to select more than one value, or use <strong>Select all</strong> / <strong>Clear</strong> above each list.
                </p>
                <div class="row">
                    <div class="col-md-3 col-sm-6 form-group ann-dim"><label>Company</label><asp:ListBox ID="lbCompany" runat="server" SelectionMode="Multiple" Rows="5" CssClass="form-control"></asp:ListBox></div>
                    <div class="col-md-3 col-sm-6 form-group ann-dim"><label>Region</label><asp:ListBox ID="lbRegion" runat="server" SelectionMode="Multiple" Rows="5" CssClass="form-control"></asp:ListBox></div>
                    <div class="col-md-3 col-sm-6 form-group ann-dim"><label>Branch</label><asp:ListBox ID="lbBranch" runat="server" SelectionMode="Multiple" Rows="5" CssClass="form-control"></asp:ListBox></div>
                    <div class="col-md-3 col-sm-6 form-group ann-dim"><label>Plant</label><asp:ListBox ID="lbPlant" runat="server" SelectionMode="Multiple" Rows="5" CssClass="form-control"></asp:ListBox></div>
                    <div class="col-md-3 col-sm-6 form-group ann-dim"><label>Division</label><asp:ListBox ID="lbDivision" runat="server" SelectionMode="Multiple" Rows="5" CssClass="form-control"></asp:ListBox></div>
                    <div class="col-md-3 col-sm-6 form-group ann-dim"><label>Department</label><asp:ListBox ID="lbDepartment" runat="server" SelectionMode="Multiple" Rows="5" CssClass="form-control"></asp:ListBox></div>
                    <div class="col-md-3 col-sm-6 form-group ann-dim"><label>Sub-Department</label><asp:ListBox ID="lbSubDepartment" runat="server" SelectionMode="Multiple" Rows="5" CssClass="form-control"></asp:ListBox></div>
                    <div class="col-md-3 col-sm-6 form-group ann-dim"><label>Category</label><asp:ListBox ID="lbCategory" runat="server" SelectionMode="Multiple" Rows="5" CssClass="form-control"></asp:ListBox></div>
                    <div class="col-md-3 col-sm-6 form-group ann-dim"><label>Grade</label><asp:ListBox ID="lbGrade" runat="server" SelectionMode="Multiple" Rows="5" CssClass="form-control"></asp:ListBox></div>
                    <div class="col-md-3 col-sm-6 form-group ann-dim"><label>Designation</label><asp:ListBox ID="lbDesignation" runat="server" SelectionMode="Multiple" Rows="5" CssClass="form-control"></asp:ListBox></div>
                    <div class="col-md-6 col-sm-12 form-group">
                        <label>Reporting line <span class="ann-hint">(manager's employee code)</span></label>
                        <asp:TextBox ID="txtManagerCode" runat="server" CssClass="form-control" MaxLength="50" placeholder="e.g. S126"></asp:TextBox>
                        <asp:CheckBox ID="chkIndirect" runat="server" Checked="true" Text="&nbsp;Include all levels below (not only direct reports)" />
                    </div>
                </div>

                <div class="alert alert-info" style="margin-bottom: 10px;">
                    <asp:CheckBox ID="chkOnlineOnly" runat="server" Text="&nbsp;&lt;strong&gt;Online users only&lt;/strong&gt; &mdash; limit to people with a live portal session right now (use this while testing)" />
                </div>

                <asp:LinkButton ID="btnPreview" runat="server" CssClass="btn btn-info" OnClick="btnPreview_Click" OnClientClick="return annSerialize();">
                    <i class="fa fa-eye"></i> Preview audience
                </asp:LinkButton>
                <asp:Label ID="lblMatch" runat="server" CssClass="ann-hint" style="margin-left: 10px; font-size: 13px;"></asp:Label>

                <div class="table-responsive" style="margin-top: 10px;">
                    <asp:GridView ID="gvPreview" runat="server" AutoGenerateColumns="False" GridLines="None"
                        CssClass="table table-striped table-bordered jambo_table" Visible="false">
                        <HeaderStyle CssClass="headings" />
                        <Columns>
                            <asp:BoundField DataField="EmployeeCode" HeaderText="Emp Code" />
                            <asp:BoundField DataField="EmployeeName" HeaderText="Name" />
                            <asp:BoundField DataField="DepartmentName" HeaderText="Department" />
                            <asp:BoundField DataField="DesignationName" HeaderText="Designation" />
                            <asp:BoundField DataField="BranchName" HeaderText="Branch" />
                            <asp:BoundField DataField="ReportingManager" HeaderText="Reporting Manager" />
                        </Columns>
                    </asp:GridView>
                </div>
            </div>
        </div>

        <div class="x_panel">
            <div class="x_content">
                <asp:LinkButton ID="btnPublish" runat="server" CssClass="btn btn-success" OnClick="btnPublish_Click"
                    OnClientClick="return annSerialize() && confirm('Publish now? The audience is fixed at this moment and cannot be changed later.');">
                    <i class="fa fa-paper-plane"></i> Publish
                </asp:LinkButton>
                <a href="AnnouncementList.aspx" class="btn btn-secondary">Cancel</a>
            </div>
        </div>
    </div>

    <script type="text/javascript">
        var ANN_MAX_QUESTIONS = <%= AnmolDristi.DAL.AnnouncementRepository.MaxQuestions %>;
        var ANN_TYPES = [
            { value: 'SINGLE', text: 'Single choice' },
            { value: 'MULTI', text: 'Multiple choice' },
            { value: 'RATING', text: 'Rating 1-5' },
            { value: 'TEXT', text: 'Free text' }
        ];

        function annIsSurvey() {
            var checked = document.querySelector('#rblType input:checked');
            return checked && checked.value === 'SURVEY';
        }

        function annToggleSurvey() {
            document.getElementById('surveyPanel').style.display = annIsSurvey() ? '' : 'none';
            if (annIsSurvey() && !document.querySelector('#qBuilder .ann-q')) annAddQuestion();
        }

        function annRenumber() {
            var blocks = document.querySelectorAll('#qBuilder .ann-q');
            for (var i = 0; i < blocks.length; i++) {
                blocks[i].querySelector('.ann-q-no').textContent = 'Question ' + (i + 1);
            }
        }

        function annAddQuestion(data) {
            var builder = document.getElementById('qBuilder');
            if (builder.querySelectorAll('.ann-q').length >= ANN_MAX_QUESTIONS) {
                alert('You can add at most ' + ANN_MAX_QUESTIONS + ' questions.');
                return;
            }
            data = data || { text: '', type: 'SINGLE', required: true, options: [] };

            var block = document.createElement('div');
            block.className = 'ann-q';

            var head = document.createElement('div');
            head.className = 'ann-q-head';
            var no = document.createElement('strong');
            no.className = 'ann-q-no';
            head.appendChild(no);
            var remove = document.createElement('button');
            remove.type = 'button';
            remove.className = 'btn btn-danger btn-xs';
            remove.innerHTML = '<i class="fa fa-trash"></i>';
            remove.title = 'Remove question';
            remove.onclick = function () { builder.removeChild(block); annRenumber(); };
            head.appendChild(remove);
            block.appendChild(head);

            var row = document.createElement('div');
            row.className = 'row';

            var textCol = document.createElement('div');
            textCol.className = 'col-md-7 form-group';
            var text = document.createElement('input');
            text.type = 'text';
            text.maxLength = 500;
            text.className = 'form-control ann-q-text';
            text.placeholder = 'Question text';
            text.value = data.text || '';
            textCol.appendChild(text);
            row.appendChild(textCol);

            var typeCol = document.createElement('div');
            typeCol.className = 'col-md-3 form-group';
            var type = document.createElement('select');
            type.className = 'form-control ann-q-type';
            for (var i = 0; i < ANN_TYPES.length; i++) {
                var opt = document.createElement('option');
                opt.value = ANN_TYPES[i].value;
                opt.textContent = ANN_TYPES[i].text;
                type.appendChild(opt);
            }
            type.value = data.type || 'SINGLE';
            typeCol.appendChild(type);
            row.appendChild(typeCol);

            var reqCol = document.createElement('div');
            reqCol.className = 'col-md-2 form-group';
            var reqLabel = document.createElement('label');
            reqLabel.style.paddingTop = '8px';
            var req = document.createElement('input');
            req.type = 'checkbox';
            req.className = 'ann-q-required';
            req.checked = data.required !== false;
            reqLabel.appendChild(req);
            reqLabel.appendChild(document.createTextNode(' Required'));
            reqCol.appendChild(reqLabel);
            row.appendChild(reqCol);
            block.appendChild(row);

            var options = document.createElement('textarea');
            options.className = 'form-control ann-q-options';
            options.rows = 3;
            options.placeholder = 'Options, one per line';
            options.value = (data.options || []).join('\n');
            block.appendChild(options);

            function syncOptions() {
                options.style.display = (type.value === 'SINGLE' || type.value === 'MULTI') ? '' : 'none';
            }
            type.onchange = syncOptions;
            syncOptions();

            builder.appendChild(block);
            annRenumber();
        }

        function annSerialize() {
            var questions = [];
            var blocks = document.querySelectorAll('#qBuilder .ann-q');
            for (var i = 0; i < blocks.length; i++) {
                var b = blocks[i];
                var type = b.querySelector('.ann-q-type').value;
                var lines = b.querySelector('.ann-q-options').value.split('\n')
                    .map(function (s) { return s.trim(); })
                    .filter(function (s) { return s.length > 0; });
                questions.push({
                    text: b.querySelector('.ann-q-text').value.trim(),
                    type: type,
                    required: b.querySelector('.ann-q-required').checked,
                    options: (type === 'SINGLE' || type === 'MULTI') ? lines : []
                });
            }
            document.getElementById('hfQuestions').value = JSON.stringify(questions);
            return true;
        }

        // Adds "Select all | Clear" and a selected count above every audience list.
        function annAddListTools() {
            var boxes = document.querySelectorAll('.ann-dim');
            for (var i = 0; i < boxes.length; i++) {
                (function (box) {
                    var select = box.querySelector('select');
                    var label = box.querySelector('label');
                    if (!select || !label) return;

                    var count = document.createElement('span');
                    count.className = 'ann-list-count';

                    function refresh() {
                        var n = 0;
                        for (var k = 0; k < select.options.length; k++) if (select.options[k].selected) n++;
                        count.textContent = n > 0 ? ' (' + n + ' of ' + select.options.length + ' selected)' : '';
                    }

                    function setAll(state) {
                        for (var k = 0; k < select.options.length; k++) select.options[k].selected = state;
                        refresh();
                    }

                    function makeButton(text, state) {
                        var b = document.createElement('button');
                        b.type = 'button';
                        b.textContent = text;
                        b.onclick = function () { setAll(state); };
                        return b;
                    }

                    var tools = document.createElement('span');
                    tools.className = 'ann-list-tools';
                    tools.appendChild(makeButton('Select all', true));
                    tools.appendChild(makeButton('Clear', false));

                    label.appendChild(count);
                    label.appendChild(tools);
                    select.addEventListener('change', refresh);
                    refresh();
                })(boxes[i]);
            }
        }

        document.addEventListener('DOMContentLoaded', function () {
            annAddListTools();
            var saved = [];
            try { saved = JSON.parse(document.getElementById('hfQuestions').value || '[]') || []; } catch (e) { saved = []; }
            for (var i = 0; i < saved.length; i++) annAddQuestion(saved[i]);

            var radios = document.querySelectorAll('#rblType input');
            for (var r = 0; r < radios.length; r++) radios[r].addEventListener('change', annToggleSurvey);
            annToggleSurvey();
        });
    </script>
</asp:Content>
