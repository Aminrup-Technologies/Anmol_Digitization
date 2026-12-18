<%-- ========================================================================
     File:    VmsProcessingOverlay.ascx
     Layer:   UI - Shared VMS wait spinner
     When:    2026-12-18
     What:    Full-page spinner for every VMS page: full postbacks, UpdatePanel
              (async) requests and same-window navigation.
     Why:     Dristi.Master only shows its "Loading..." cover until the first
              page load finishes. Postbacks, partial refreshes and the move to
              the next page showed nothing, so users clicked twice.
     How:     Drop <vms:Processing runat="server" /> inside the page form.
              ShowUntilLoaded="true" is for pages that do not use Dristi.Master
              (no first-load cover of their own).
              Mark a control that returns a file (PDF, Excel) with
              data-vms-download="true": the page does not reload after a file
              download, so that spinner clears itself after a few seconds.
              Mark a link that must never show the spinner with
              data-vms-no-spinner="true".
     ======================================================================== --%>
<%@ Control Language="C#" AutoEventWireup="true" %>

<script runat="server">
    /// <summary>Show the spinner from first paint until the window load event (pages without Dristi.Master).</summary>
    public bool ShowUntilLoaded { get; set; }
</script>

<style type="text/css">
    .vms-processing {
        position: fixed;
        top: 0;
        right: 0;
        bottom: 0;
        left: 0;
        z-index: 20000;
        display: flex;
        align-items: center;
        justify-content: center;
        padding: 16px;
        background: rgba(255, 255, 255, 0.78);
    }
    .vms-processing[hidden] { display: none !important; }
    .vms-processing__panel {
        width: 100%;
        max-width: 280px;
        padding: 18px 22px;
        text-align: center;
        color: #2A3F54;
        background: #fff;
        border: 1px solid #E6E9ED;
        border-radius: 4px;
        font-family: "Helvetica Neue", Helvetica, Arial, sans-serif;
        font-size: 16px;
        box-shadow: 0 6px 22px rgba(42, 63, 84, 0.18);
    }
    .vms-processing__panel i { margin-right: 8px; }
</style>
<noscript><style type="text/css">.vms-processing { display: none !important; }</style></noscript>

<div id="vmsProcessing" class="vms-processing" role="status" aria-live="polite"
    <%= ShowUntilLoaded ? "aria-busy=\"true\"" : "hidden=\"hidden\" aria-busy=\"false\"" %>>
    <div class="vms-processing__panel">
        <i class="fa fa-spinner fa-spin" aria-hidden="true"></i>
        <span id="vmsProcessingLabel"><%= ShowUntilLoaded ? "Loading..." : "Processing..." %></span>
    </div>
</div>

<script type="text/javascript">
    (function () {
        if (window.__vmsProcessingBound) {
            return;
        }
        window.__vmsProcessingBound = true;

        var DOWNLOAD_SPINNER_MS = 4000;
        var overlay = document.getElementById('vmsProcessing');
        var label = document.getElementById('vmsProcessingLabel');
        var form = document.getElementById('form1') || document.forms[0];
        var pending = false;
        var downloadUntil = 0;
        var downloadTimer = null;
        var FILE_LINK = /\.(pdf|xlsx?|csv|docx?|zip|rar|txt)([?#]|$)/i;

        function setLabel(text) {
            if (label) {
                label.textContent = text;
            }
        }

        function showProcessing(text) {
            if (!overlay || pending) {
                return;
            }
            pending = true;
            overlay.hidden = false;
            overlay.setAttribute('aria-busy', 'true');

            if (Date.now() < downloadUntil) {
                // A file response never reloads the page, so clear the spinner ourselves.
                setLabel('Preparing download...');
                downloadUntil = 0;
                downloadTimer = window.setTimeout(hideProcessing, DOWNLOAD_SPINNER_MS);
            } else {
                setLabel(typeof text === 'string' ? text : 'Processing...');
            }
        }

        function hideProcessing() {
            pending = false;
            if (downloadTimer) {
                window.clearTimeout(downloadTimer);
                downloadTimer = null;
            }
            if (overlay) {
                overlay.hidden = true;
                overlay.setAttribute('aria-busy', 'false');
            }
        }

        function markDownloadIfNeeded(node) {
            while (node && node !== document) {
                if (node.getAttribute && node.getAttribute('data-vms-download')) {
                    downloadUntil = Date.now() + 2500;
                    return true;
                }
                node = node.parentNode;
            }
            return false;
        }

        function closestAnchor(node) {
            while (node && node !== document && node.tagName !== 'A') {
                node = node.parentNode;
            }
            return node && node.tagName === 'A' ? node : null;
        }

        function isPlainNavigation(anchor) {
            var href = (anchor.getAttribute('href') || '').replace(/^\s+/, '');
            if (!href || href.charAt(0) === '#' || /^(javascript|mailto|tel|sms|data|blob):/i.test(href)) {
                return false;
            }
            if (anchor.hasAttribute('download')
                || anchor.getAttribute('data-vms-no-spinner')
                || anchor.getAttribute('data-toggle')
                || anchor.getAttribute('data-bs-toggle')) {
                return false;
            }
            var target = (anchor.getAttribute('target') || '').toLowerCase();
            if (target === '_blank' || target === '_new') {
                return false;
            }
            // Same page, only the #fragment differs: no navigation happens.
            if (anchor.hash
                && anchor.pathname === window.location.pathname
                && anchor.search === window.location.search) {
                return false;
            }
            return true;
        }

        function bindProcessing() {
            if (form) {
                form.addEventListener('submit', function (event) {
                    if (event.defaultPrevented) {
                        hideProcessing();
                        return;
                    }
                    if (form.target && form.target.toLowerCase() !== '_self') {
                        return;
                    }
                    if (pending) {
                        event.preventDefault();
                        return;
                    }
                    showProcessing();
                });
            }

            // Record file-download triggers before the postback starts.
            document.addEventListener('click', function (event) {
                markDownloadIfNeeded(event.target);
            }, true);

            if (typeof window.__doPostBack === 'function' && !window.__doPostBack.__vmsProcessing) {
                var postBack = window.__doPostBack;
                var guarded = function (target, argument) {
                    if (pending) {
                        return;
                    }
                    showProcessing();
                    postBack(target, argument);
                };
                guarded.__vmsProcessing = true;
                window.__doPostBack = guarded;
            }

            if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
                var manager = Sys.WebForms.PageRequestManager.getInstance();
                if (manager && !manager.__vmsProcessingBound) {
                    manager.__vmsProcessingBound = true;
                    manager.add_beginRequest(function () { showProcessing(); });
                    manager.add_endRequest(hideProcessing);
                }
            }

            // Same-window links are plain navigations, not postbacks.
            document.addEventListener('click', function (event) {
                if (event.defaultPrevented
                    || event.button !== 0
                    || event.metaKey
                    || event.ctrlKey
                    || event.shiftKey
                    || event.altKey) {
                    return;
                }

                var anchor = closestAnchor(event.target);
                if (!anchor || !isPlainNavigation(anchor)) {
                    return;
                }

                if (FILE_LINK.test(anchor.getAttribute('href') || '')) {
                    downloadUntil = Date.now() + 2500;
                }
                showProcessing('Loading...');
            }, false);
        }

        window.vmsShowProcessing = showProcessing;
        window.vmsHideProcessing = hideProcessing;

        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', bindProcessing);
        } else {
            bindProcessing();
        }

        // Back/forward cache restores the page with its last state: never leave the spinner up.
        window.addEventListener('pageshow', hideProcessing);

        <% if (ShowUntilLoaded) { %>
        // Pages without Dristi.Master have no first-load cover: clear this one when loading ends.
        window.addEventListener('load', hideProcessing);
        window.setTimeout(hideProcessing, 20000);
        <% } %>
    })();
</script>
