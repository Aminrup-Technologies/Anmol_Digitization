<%-- ========================================================================
     File:    ItsmProcessingOverlay.ascx
     Layer:   UI — Shared ITSM postback spinner
     When:    2026-12-16
     What:    Full-page Processing overlay for every ITSM page postback.
     Why:     Ticket Detail, Category Config, and Approval Config each had a
              copy. One control keeps the same wait state on Create, Queue,
              and the remaining admin pages.
     ======================================================================== --%>
<%@ Control Language="C#" AutoEventWireup="true" %>

<style type="text/css">
    .itsm-processing {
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
        background: rgba(15, 23, 42, 0.28);
    }
    .itsm-processing[hidden] { display: none !important; }
    .itsm-processing__panel {
        width: 100%;
        max-width: 280px;
        padding: 18px 22px;
        text-align: center;
        color: #0f172a;
        background: #fff;
        border: 1px solid #e2e8f0;
        border-radius: 8px;
        font-size: 15px;
        font-weight: 600;
        box-shadow: 0 10px 30px rgba(15, 23, 42, 0.18);
    }
    .itsm-processing__panel i { margin-right: 8px; color: #1e3a5f; }
</style>

<div id="itsmProcessing" class="itsm-processing" hidden="hidden" role="status" aria-live="polite" aria-busy="false">
    <div class="itsm-processing__panel">
        <i class="fa fa-spinner fa-spin" aria-hidden="true"></i>
        <span>Processing...</span>
    </div>
</div>

<script type="text/javascript">
    // Show Processing while a full postback from an ITSM page is in flight,
    // and ignore a second submit. Optional .refresh-toggle icon spins too.
    (function () {
        if (window.__itsmProcessingBound) {
            return;
        }
        window.__itsmProcessingBound = true;
        var overlay = document.getElementById('itsmProcessing');
        var form = document.getElementById('form1') || document.forms[0];
        var refresh = document.querySelector('.refresh-toggle');
        var refreshIcon = refresh ? refresh.querySelector('i') : null;
        var pending = false;

        function showProcessing() {
            if (!overlay || pending) {
                return;
            }
            pending = true;
            overlay.hidden = false;
            overlay.setAttribute('aria-busy', 'true');
            if (refreshIcon) {
                refreshIcon.classList.add('fa-spin');
            }
        }

        function hideProcessing() {
            pending = false;
            if (overlay) {
                overlay.hidden = true;
                overlay.setAttribute('aria-busy', 'false');
            }
            if (refreshIcon) {
                refreshIcon.classList.remove('fa-spin');
            }
        }

        // A file-download postback never reloads the page. The server echoes
        // __itsmDownloadToken back as the itsmDownload cookie with the file.
        var downloadField = null;
        var downloadTimer = null;
        var downloadWaitMs = 30000;

        function readCookie(name) {
            var parts = document.cookie ? document.cookie.split(';') : [];
            for (var i = 0; i < parts.length; i++) {
                var pair = parts[i].replace(/^\s+/, '');
                if (pair.indexOf(name + '=') === 0) {
                    return decodeURIComponent(pair.substring(name.length + 1));
                }
            }
            return null;
        }

        function expireDownloadCookie() {
            document.cookie = 'itsmDownload=; Max-Age=0; path=/';
        }

        function stopDownloadWatch() {
            if (downloadTimer) {
                window.clearInterval(downloadTimer);
                downloadTimer = null;
            }
            if (downloadField) {
                downloadField.value = '';
            }
        }

        function watchDownload() {
            if (!form) {
                return;
            }
            stopDownloadWatch();
            if (!downloadField) {
                downloadField = document.createElement('input');
                downloadField.type = 'hidden';
                downloadField.name = '__itsmDownloadToken';
                form.appendChild(downloadField);
            }
            var token = (new Date().getTime().toString(36)
                + Math.random().toString(36).substring(2, 10)).replace(/[^a-z0-9]/gi, '');
            downloadField.value = token;
            expireDownloadCookie();
            var started = new Date().getTime();
            downloadTimer = window.setInterval(function () {
                if (readCookie('itsmDownload') === token
                    || new Date().getTime() - started > downloadWaitMs) {
                    stopDownloadWatch();
                    expireDownloadCookie();
                    hideProcessing();
                }
            }, 400);
        }

        function downloadTrigger(node) {
            while (node && node !== document) {
                if (node.getAttribute && node.getAttribute('data-itsm-download') === 'true') {
                    return node;
                }
                node = node.parentNode;
            }
            return null;
        }

        function isTicketDetailLink(anchor) {
            if (!anchor || !anchor.getAttribute) {
                return false;
            }
            if (anchor.classList && anchor.classList.contains('ticket-link')) {
                return true;
            }
            var href = anchor.getAttribute('href') || '';
            return /TicketDetail\.aspx/i.test(href);
        }

        function bindProcessing() {
            if (form) {
                form.addEventListener('submit', function (event) {
                    if (event.defaultPrevented) {
                        hideProcessing();
                        return;
                    }
                    if (pending) {
                        event.preventDefault();
                        return;
                    }
                    showProcessing();
                });
            }

            if (typeof window.__doPostBack === 'function' && !window.__doPostBack.__itsmProcessing) {
                var postBack = window.__doPostBack;
                var guarded = function (target, argument) {
                    if (pending) {
                        return;
                    }
                    showProcessing();
                    postBack(target, argument);
                };
                guarded.__itsmProcessing = true;
                window.__doPostBack = guarded;
            }

            if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
                var manager = Sys.WebForms.PageRequestManager.getInstance();
                if (manager && !manager.__itsmProcessingBound) {
                    manager.__itsmProcessingBound = true;
                    manager.add_beginRequest(showProcessing);
                    manager.add_endRequest(hideProcessing);
                }
            }

            // Queue ticket # and other same-window Ticket Detail links are
            // plain navigations, not postbacks — show the overlay on click.
            document.addEventListener('click', function (event) {
                if (event.defaultPrevented
                    || event.button !== 0
                    || event.metaKey
                    || event.ctrlKey
                    || event.shiftKey
                    || event.altKey) {
                    return;
                }

                if (downloadTrigger(event.target)) {
                    if (!pending) {
                        watchDownload();
                    }
                    return;
                }

                var node = event.target;
                while (node && node !== document && node.tagName !== 'A') {
                    node = node.parentNode;
                }
                if (!node || node.tagName !== 'A' || !isTicketDetailLink(node)) {
                    return;
                }

                var target = (node.getAttribute('target') || '').toLowerCase();
                if (target === '_blank' || target === '_new') {
                    return;
                }

                showProcessing();
            }, true);
        }

        window.itsmShowProcessing = showProcessing;
        window.itsmHideProcessing = hideProcessing;

        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', bindProcessing);
        } else {
            bindProcessing();
        }

        window.addEventListener('pageshow', hideProcessing);
    })();
</script>
