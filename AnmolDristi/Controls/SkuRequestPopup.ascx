<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="SkuRequestPopup.ascx.cs" Inherits="AnmolDristi.Controls.SkuRequestPopup" %>
<%--
  When: 2026-12-28
  What: "SKU not listed? Request it" link and request window for QA forms.
        Raises an ITSM request (Reporting Manager, then QA owner) without
        leaving the page or posting it back.
  Usage: register Src="~/Controls/SkuRequestPopup.ascx" TagPrefix="uc" TagName="SkuRequestPopup", then place
           uc:SkuRequestPopup ID="skuRequest" runat="server"
         beside the Brand SKU list, once per page. It reads the page's DDL_Plant,
         DDL_PlantLine, DDL_ProductCategory, DDL_ProductBrand and DDL_BrandSKU.
         Any element with data-sku-request="TareCorrection" opens the tare weight request.
  Script: ~/Scripts/sku-request.js. Server: ~/SkuRequest.ashx.
--%>
<asp:Literal ID="litLink" runat="server" Mode="PassThrough" />
