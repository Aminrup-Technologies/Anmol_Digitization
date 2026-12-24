<%-- ========================================================================
     File:    ItsmDialog.ascx
     Layer:   UI — Shared ITSM dialog
     When:    2026-12-19
     What:    In-page modal for ITSM messages, confirmations, and required
              input (reason text or a fixed choice). Replaces window.alert,
              window.confirm, and window.prompt on ITSM pages.
     Why:     Native browser dialogs cannot be styled, cannot offer a choice
              list, and block the page. One control keeps the same look and
              keyboard behaviour on every ITSM page.
     ======================================================================== --%>
<%@ Control Language="C#" AutoEventWireup="true" %>

<style type="text/css">
    .itsm-dialog {
        position: fixed;
        top: 0;
        right: 0;
        bottom: 0;
        left: 0;
        z-index: 19500;
        display: flex;
        align-items: center;
        justify-content: center;
        padding: 16px;
        background: rgba(15, 23, 42, 0.38);
    }
    .itsm-dialog[hidden] { display: none !important; }
    .itsm-dialog__panel {
        width: 100%;
        max-width: 460px;
        max-height: calc(100vh - 32px);
        overflow-y: auto;
        color: #0f172a;
        background: #fff;
        border: 1px solid #e2e8f0;
        border-radius: 8px;
        box-shadow: 0 12px 34px rgba(15, 23, 42, 0.22);
    }
    .itsm-dialog__head {
        display: flex;
        align-items: center;
        gap: 10px;
        padding: 14px 18px 6px;
    }
    .itsm-dialog__head i { font-size: 20px; }
    .itsm-dialog__head i.is-info,
    .itsm-dialog__head i.is-primary { color: #1e3a5f; }
    .itsm-dialog__head i.is-success { color: #148f77; }
    .itsm-dialog__head i.is-warning { color: #b9770e; }
    .itsm-dialog__head i.is-danger { color: #c0392b; }
    .itsm-dialog__title {
        margin: 0;
        font-size: 16px;
        font-weight: 600;
        line-height: 1.35;
    }
    .itsm-dialog__body { padding: 6px 18px 4px; }
    .itsm-dialog__message {
        margin: 0 0 10px;
        font-size: 14px;
        line-height: 1.5;
        white-space: pre-line;
        word-wrap: break-word;
    }
    .itsm-dialog__message:empty { display: none; }
    .itsm-dialog__field { margin-bottom: 10px; }
    .itsm-dialog__field[hidden] { display: none !important; }
    .itsm-dialog__field label {
        display: block;
        margin-bottom: 5px;
        font-weight: 600;
    }
    .itsm-dialog__field label.is-required:after {
        content: " *";
        color: #c0392b;
    }
    .itsm-dialog__field textarea,
    .itsm-dialog__field select {
        width: 100%;
        max-width: 100%;
    }
    .itsm-dialog__field textarea { min-height: 90px; resize: vertical; }
    .itsm-dialog__count {
        margin-top: 3px;
        color: #64748b;
        font-size: 11px;
        text-align: right;
    }
    .itsm-dialog__error {
        margin-top: 5px;
        color: #c0392b;
        font-size: 12px;
    }
    .itsm-dialog__error[hidden] { display: none !important; }
    .itsm-dialog__foot {
        display: flex;
        justify-content: flex-end;
        gap: 8px;
        padding: 10px 18px 16px;
    }
    .itsm-dialog__foot [hidden] { display: none !important; }
    @media (max-width: 480px) {
        .itsm-dialog { align-items: flex-end; padding: 0; }
        .itsm-dialog__panel { max-width: none; border-radius: 10px 10px 0 0; }
        .itsm-dialog__foot .btn { flex: 1 1 0; }
    }
</style>

<div id="itsmDialog" class="itsm-dialog" hidden="hidden">
    <div class="itsm-dialog__panel" role="dialog" aria-modal="true"
        aria-labelledby="itsmDialogTitle" aria-describedby="itsmDialogMessage">
        <div class="itsm-dialog__head">
            <i id="itsmDialogIcon" class="fa" aria-hidden="true"></i>
            <h4 id="itsmDialogTitle" class="itsm-dialog__title"></h4>
        </div>
        <div class="itsm-dialog__body">
            <p id="itsmDialogMessage" class="itsm-dialog__message"></p>
            <div id="itsmDialogField" class="itsm-dialog__field" hidden="hidden">
                <label id="itsmDialogLabel" for="itsmDialogText"></label>
                <textarea id="itsmDialogText" class="form-control input-sm" rows="4"></textarea>
                <select id="itsmDialogSelect" class="form-control input-sm"></select>
                <div id="itsmDialogCount" class="itsm-dialog__count" aria-live="polite"></div>
                <div id="itsmDialogError" class="itsm-dialog__error" role="alert" hidden="hidden"></div>
            </div>
        </div>
        <div class="itsm-dialog__foot">
            <button type="button" id="itsmDialogCancel" class="btn btn-default btn-sm">Cancel</button>
            <button type="button" id="itsmDialogOk" class="btn btn-primary btn-sm">OK</button>
        </div>
    </div>
</div>

<script type="text/javascript">
    // ItsmDialog.alert / confirm / input are asynchronous. A caller that used
    // to return the result of window.confirm now returns false and continues
    // in onOk. confirmClick replays the original click after Confirm so a
    // Web Forms postback control still posts with its own name.
    (function () {
        if (window.ItsmDialog) {
            return;
        }

        var tones = {
            info: { icon: 'fa-info-circle', button: 'btn-primary' },
            primary: { icon: 'fa-question-circle', button: 'btn-primary' },
            success: { icon: 'fa-check-circle', button: 'btn-success' },
            warning: { icon: 'fa-exclamation-triangle', button: 'btn-warning' },
            danger: { icon: 'fa-exclamation-circle', button: 'btn-danger' }
        };

        var root = document.getElementById('itsmDialog');
        var icon = document.getElementById('itsmDialogIcon');
        var title = document.getElementById('itsmDialogTitle');
        var message = document.getElementById('itsmDialogMessage');
        var field = document.getElementById('itsmDialogField');
        var label = document.getElementById('itsmDialogLabel');
        var text = document.getElementById('itsmDialogText');
        var select = document.getElementById('itsmDialogSelect');
        var count = document.getElementById('itsmDialogCount');
        var error = document.getElementById('itsmDialogError');
        var okButton = document.getElementById('itsmDialogOk');
        var cancelButton = document.getElementById('itsmDialogCancel');
        var current = null;
        var returnFocus = null;

        function toneOf(cfg) {
            return tones[cfg.tone] ? cfg.tone : (cfg.kind === 'alert' ? 'info' : 'primary');
        }

        function showError(textValue) {
            error.textContent = textValue || '';
            error.hidden = !textValue;
        }

        function updateCount() {
            var max = text.maxLength > 0 ? text.maxLength : 0;
            count.textContent = max ? (text.value.length + ' / ' + max) : '';
        }

        function fillSelect(spec) {
            while (select.options.length) {
                select.remove(0);
            }

            var placeholder = document.createElement('option');
            placeholder.value = '';
            placeholder.text = spec.placeholder || '-- Select --';
            select.appendChild(placeholder);

            var options = spec.options || [];
            for (var i = 0; i < options.length; i++) {
                var option = document.createElement('option');
                option.value = options[i].value;
                option.text = options[i].text || options[i].value;
                select.appendChild(option);
            }

            select.value = spec.value || '';
            if (select.selectedIndex < 0) {
                select.selectedIndex = 0;
            }
        }

        function prepareField(spec) {
            showError('');
            if (!spec) {
                field.hidden = true;
                return;
            }

            field.hidden = false;
            label.textContent = spec.label || '';
            label.className = spec.required ? 'is-required' : '';
            var isChoice = !!(spec.options && spec.options.length);
            text.style.display = isChoice ? 'none' : '';
            select.style.display = isChoice ? '' : 'none';
            count.style.display = isChoice ? 'none' : '';
            label.setAttribute('for', isChoice ? 'itsmDialogSelect' : 'itsmDialogText');

            if (isChoice) {
                fillSelect(spec);
            } else {
                text.value = spec.value || '';
                text.placeholder = spec.placeholder || '';
                text.rows = spec.rows > 0 ? spec.rows : 4;
                if (spec.maxLength > 0) {
                    text.maxLength = spec.maxLength;
                } else {
                    text.removeAttribute('maxlength');
                }
                updateCount();
            }
        }

        function fieldValue() {
            if (!current || !current.field) {
                return null;
            }

            if (current.field.options && current.field.options.length) {
                return select.value;
            }

            return text.value.replace(/^\s+|\s+$/g, '');
        }

        function focusFirst() {
            if (current && current.field) {
                var input = current.field.options && current.field.options.length ? select : text;
                input.focus();
                return;
            }

            okButton.focus();
        }

        function finish(confirmed) {
            var cfg = current;
            if (!cfg) {
                return;
            }

            var value = null;
            if (confirmed && cfg.field) {
                value = fieldValue();
                if (cfg.field.required && !value) {
                    showError(cfg.field.requiredMessage || 'This field is required.');
                    focusFirst();
                    return;
                }
            }

            current = null;
            root.hidden = true;
            if (returnFocus && returnFocus.focus) {
                try { returnFocus.focus(); } catch (e) { }
            }
            returnFocus = null;

            var callback = confirmed || cfg.kind === 'alert' ? cfg.onOk : cfg.onCancel;
            if (typeof callback === 'function') {
                callback(value);
            }
        }

        function open(cfg) {
            if (current) {
                finish(false);
            }

            current = cfg;
            returnFocus = document.activeElement;
            var tone = toneOf(cfg);

            icon.className = 'fa ' + tones[tone].icon + ' is-' + tone;
            title.textContent = cfg.title || (cfg.kind === 'alert' ? 'Notice' : 'Please confirm');
            message.textContent = cfg.message || '';
            prepareField(cfg.kind === 'input' ? cfg.field : null);

            okButton.className = 'btn btn-sm ' + tones[tone].button;
            okButton.textContent = cfg.okText || (cfg.kind === 'confirm' ? 'Confirm' : (cfg.kind === 'input' ? 'Submit' : 'OK'));
            cancelButton.textContent = cfg.cancelText || 'Cancel';
            cancelButton.hidden = cfg.kind === 'alert';

            root.hidden = false;
            focusFirst();
        }

        function isShown(node) {
            if (node.hidden || node.style.display === 'none') {
                return false;
            }

            return !((node === text || node === select) && field.hidden);
        }

        function focusables() {
            var list = [];
            var candidates = [text, select, cancelButton, okButton];
            for (var i = 0; i < candidates.length; i++) {
                if (isShown(candidates[i])) {
                    list.push(candidates[i]);
                }
            }

            return list;
        }

        okButton.addEventListener('click', function () { finish(true); });
        cancelButton.addEventListener('click', function () { finish(false); });
        text.addEventListener('input', function () {
            updateCount();
            showError('');
        });
        select.addEventListener('change', function () { showError(''); });

        root.addEventListener('click', function (event) {
            if (event.target === root && current && current.kind === 'alert') {
                finish(true);
            }
        });

        root.addEventListener('keydown', function (event) {
            if (!current) {
                return;
            }

            var key = event.key || event.keyCode;
            if (key === 'Escape' || key === 'Esc' || key === 27) {
                event.preventDefault();
                finish(current.kind === 'alert');
                return;
            }

            if ((key === 'Enter' || key === 13) && event.target !== text && event.target !== cancelButton) {
                event.preventDefault();
                finish(true);
                return;
            }

            if (key === 'Tab' || key === 9) {
                var list = focusables();
                if (!list.length) {
                    return;
                }

                var first = list[0];
                var last = list[list.length - 1];
                if (event.shiftKey && document.activeElement === first) {
                    event.preventDefault();
                    last.focus();
                } else if (!event.shiftKey && document.activeElement === last) {
                    event.preventDefault();
                    first.focus();
                }
            }
        });

        function withKind(kind, cfg) {
            cfg = cfg || {};
            cfg.kind = kind;
            open(cfg);
            return false;
        }

        window.ItsmDialog = {
            alert: function (cfg) { return withKind('alert', cfg); },
            confirm: function (cfg) { return withKind('confirm', cfg); },
            input: function (cfg) { return withKind('input', cfg); },
            confirmClick: function (element, cfg) {
                if (!element) {
                    return false;
                }

                if (element.__itsmDialogConfirmed) {
                    element.__itsmDialogConfirmed = false;
                    return true;
                }

                cfg = cfg || {};
                var onOk = cfg.onOk;
                cfg.onOk = function (value) {
                    if (typeof onOk === 'function') {
                        onOk(value);
                    }
                    element.__itsmDialogConfirmed = true;
                    element.click();
                };
                return withKind('confirm', cfg);
            }
        };
    })();
</script>
