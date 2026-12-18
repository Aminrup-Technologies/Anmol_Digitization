<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="EmployeePicker.ascx.cs" Inherits="AnmolDristi.Controls.EmployeePicker" %>
<%--
  Reusable "search by name or employee code" picker.
  Usage: register Src="~/Controls/EmployeePicker.ascx" TagPrefix="uc" TagName="EmployeePicker", then
    uc:EmployeePicker ID="pickHost" runat="server" Multiple="true" RequireEmail="false" ActiveOnly="true"
  Server side: SelectedCodes / SelectedCode, SetSelectedCodes(...), Clear().
--%>
<asp:Literal ID="litStyle" runat="server" Mode="PassThrough" />
<div class="employee-picker">
    <asp:Literal ID="litPicker" runat="server" Mode="PassThrough" />
    <asp:HiddenField ID="hfSelectedCodes" runat="server" />
</div>
