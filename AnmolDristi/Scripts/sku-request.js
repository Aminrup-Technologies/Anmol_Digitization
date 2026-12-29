/*
 * SKU and tare weight request window for the QA forms (2026-12-28).
 * Markup: the link rendered by ~/Controls/SkuRequestPopup.ascx carries the
 * settings (data-sku-config). Any element with data-sku-request="NewSku" or
 * "TareCorrection" opens the window.
 * The window is added to <body>, outside the page form, so nothing in it is
 * posted with the page and the values already entered stay as they are.
 * jQuery is read when the window opens: the master page loads a second jQuery
 * with Bootstrap after the page content.
 */
(function (window, document) {
    'use strict';

    var TARE = 'TareCorrection';
    var dialog = null;
    var current = null;
    var loadNumber = 0;

    function el(tag, className, text) {
        var node = document.createElement(tag);
        if (className) { node.className = className; }
        if (text) { node.appendChild(document.createTextNode(text)); }
        return node;
    }

    function clear(node) {
        while (node.firstChild) { node.removeChild(node.firstChild); }
    }

    function field(label, id, placeholder, maxLength, hint) {
        var group = el('div', 'form-group');
        var caption = el('label', null, label);
        caption.setAttribute('for', id);
        var input = el('input', 'form-control');
        input.type = 'text';
        input.id = id;
        input.maxLength = maxLength;
        input.setAttribute('autocomplete', 'off');
        input.setAttribute('placeholder', placeholder);
        group.appendChild(caption);
        group.appendChild(input);
        if (hint) { group.appendChild(el('small', 'text-muted', hint)); }
        return { group: group, input: input };
    }

    function build() {
        var d = { root: el('div', 'modal fade') };
        d.root.setAttribute('role', 'dialog');
        d.root.setAttribute('tabindex', '-1');
        d.root.setAttribute('data-backdrop', 'static');
        d.root.setAttribute('aria-labelledby', 'skuRequestTitle');

        var box = el('div', 'modal-dialog');
        var content = el('div', 'modal-content');
        var header = el('div', 'modal-header');
        d.title = el('h4', 'modal-title');
        d.title.id = 'skuRequestTitle';
        header.appendChild(d.title);

        var body = el('div', 'modal-body');
        d.message = el('div');
        d.message.setAttribute('role', 'status');
        d.selection = el('div');
        d.open = el('div');
        d.near = el('div');
        d.form = el('div');
        d.sku = field('SKU name (weight in g)', 'skuReqName', 'e.g. 36.5', 20,
            'Numbers only, without the unit.');
        d.sku.input.oninput = showNearMatch;
        d.tare = field('Packet tare weight (g)', 'skuReqTare', 'e.g. 2.50', 20,
            'Up to 2 decimals. Must be less than the SKU weight.');
        d.orientation = field('Orientation (optional)', 'skuReqOrientation', '', 50);
        d.reason = field('Reason (optional)', 'skuReqReason', '', 500);
        d.form.appendChild(d.sku.group);
        d.form.appendChild(d.tare.group);
        d.form.appendChild(d.orientation.group);
        d.form.appendChild(d.reason.group);
        d.form.appendChild(el('p', 'text-muted',
            'The request goes to your Reporting Manager and then to the QA owner. '
            + 'The SKU master is updated on the last approval, for every plant that uses this brand.'));
        body.appendChild(d.message);
        body.appendChild(d.selection);
        body.appendChild(d.open);
        body.appendChild(d.near);
        body.appendChild(d.form);

        var footer = el('div', 'modal-footer');
        d.close = el('button', 'btn btn-default btn-sm', 'Close');
        d.close.type = 'button';
        d.close.setAttribute('data-dismiss', 'modal');
        d.send = el('button', 'btn btn-primary btn-sm', 'Raise request');
        d.send.type = 'button';
        d.send.onclick = submit;
        footer.appendChild(d.close);
        footer.appendChild(d.send);

        content.appendChild(header);
        content.appendChild(body);
        content.appendChild(footer);
        box.appendChild(content);
        d.root.appendChild(box);
        document.body.appendChild(d.root);
        return d;
    }

    function show(type, text, link) {
        clear(dialog.message);
        if (!text) { return; }
        var alertBox = el('div', 'alert alert-' + type, text);
        if (link) {
            var anchor = el('a', 'alert-link', ' Open ticket');
            anchor.href = link;
            anchor.target = '_blank';
            anchor.rel = 'noopener';
            alertBox.appendChild(anchor);
        }
        dialog.message.appendChild(alertBox);
    }

    function visible(node, on) {
        node.style.display = on ? '' : 'none';
    }

    function listValue(id) {
        var list = id ? document.getElementById(id) : null;
        var value = list ? list.value : '';
        return value === '0' ? '' : value;
    }

    function errorText(xhr, fallback) {
        try {
            return JSON.parse(xhr.responseText).error || fallback;
        } catch (e) {
            return fallback;
        }
    }

    function line(label, value) {
        var row = el('div');
        row.appendChild(el('strong', null, label + ': '));
        row.appendChild(document.createTextNode(value || '-'));
        return row;
    }

    function describe(info) {
        clear(dialog.selection);
        if (info.brand) {
            var box = el('div', 'well well-sm');
            box.appendChild(line('Plant', info.plant));
            box.appendChild(line('Line', info.line));
            box.appendChild(line('Category', info.category));
            box.appendChild(line('Brand', info.brand));
            if (current.kind === TARE && info.skuName) {
                box.appendChild(line('SKU', info.skuName + ' g'));
                box.appendChild(line('Current tare weight', info.currentTare));
            }
            dialog.selection.appendChild(box);
        }

        clear(dialog.open);
        clear(dialog.near);
        current.existingSkus = info.existingSkus || [];
        var i;
        if (current.kind !== TARE && current.existingSkus.length > 0) {
            var existing = el('div', 'well well-sm');
            existing.appendChild(el('strong', null, 'SKUs already on this plant, line, category and brand:'));
            var existingList = el('ul');
            for (i = 0; i < current.existingSkus.length; i++) {
                existingList.appendChild(el('li', null,
                    current.existingSkus[i].sku + ': ' + current.existingSkus[i].skuName
                    + ' g, tare ' + current.existingSkus[i].tare));
            }
            existing.appendChild(existingList);
            dialog.selection.appendChild(existing);
        }
        var shown = [];
        for (i = 0; i < info.openRequests.length; i++) {
            var r = info.openRequests[i];
            if (current.kind !== TARE || r.sku === current.data.sku) { shown.push(r); }
        }
        if (shown.length > 0) {
            var panel = el('div', 'alert alert-warning');
            panel.appendChild(el('strong', null, 'Already requested and waiting:'));
            var list = el('ul');
            for (i = 0; i < shown.length; i++) {
                list.appendChild(el('li', null,
                    shown[i].ticketNumber + ': '
                    + (shown[i].kind === TARE ? 'tare weight of SKU ' : 'new SKU ')
                    + shown[i].skuName + ' g, tare ' + shown[i].tare
                    + ', by ' + shown[i].requestedBy + ' on ' + shown[i].requestedOn
                    + (shown[i].waitingFor ? '. Waiting for ' + shown[i].waitingFor : '')));
            }
            panel.appendChild(list);
            dialog.open.appendChild(panel);
        }

        // A tare request for this SKU is already waiting: a second is refused.
        var canSend = !info.refusal && !(current.kind === TARE && shown.length > 0);
        show('danger', info.refusal);
        visible(dialog.form, canSend);
        visible(dialog.send, canSend);
        if (canSend) { (current.kind === TARE ? dialog.tare : dialog.sku).input.focus(); }
        showNearMatch();
    }

    function showNearMatch() {
        if (!dialog) { return; }
        clear(dialog.near);
        if (!current || current.kind === TARE || !current.existingSkus) { return; }
        var typed = parseFloat(dialog.sku.input.value);
        if (!isFinite(typed)) { return; }
        var matches = [];
        var i;
        for (i = 0; i < current.existingSkus.length; i++) {
            var existing = parseFloat(current.existingSkus[i].skuName);
            if (!isFinite(existing)) { continue; }
            var difference = Math.abs(typed - existing);
            if (difference > 0 && difference <= 0.10) {
                matches.push(current.existingSkus[i]);
            }
        }
        if (matches.length === 0) { return; }
        var panel = el('div', 'alert alert-warning');
        panel.appendChild(el('strong', null, 'A close SKU is already on this plant, line, category and brand. You can still raise the request.'));
        var list = el('ul');
        for (i = 0; i < matches.length; i++) {
            list.appendChild(el('li', null,
                matches[i].sku + ': ' + matches[i].skuName + ' g, tare ' + matches[i].tare));
        }
        panel.appendChild(list);
        dialog.near.appendChild(panel);
    }

    function open(kind) {
        var $ = window.jQuery;
        var config = document.querySelector('[data-sku-config]');
        if (!$ || !$.fn.modal || !config) { return; }

        var data = {
            kind: kind,
            source: config.getAttribute('data-source'),
            plant: listValue(config.getAttribute('data-plant')),
            line: listValue(config.getAttribute('data-line')),
            category: listValue(config.getAttribute('data-category')),
            brand: listValue(config.getAttribute('data-brand')),
            sku: kind === TARE ? listValue(config.getAttribute('data-sku')) : ''
        };
        current = { kind: kind, url: config.getAttribute('data-url'), data: data };
        dialog = dialog || build();

        clear(dialog.title);
        dialog.title.appendChild(document.createTextNode(
            kind === TARE ? 'Request a tare weight' : 'Request a new SKU'));
        clear(dialog.selection);
        clear(dialog.open);
        clear(dialog.near);
        dialog.sku.input.value = '';
        dialog.tare.input.value = '';
        dialog.orientation.input.value = '';
        dialog.reason.input.value = '';
        visible(dialog.sku.group, kind !== TARE);
        visible(dialog.orientation.group, kind !== TARE);
        visible(dialog.form, false);
        visible(dialog.send, false);
        dialog.send.disabled = false;

        var number = ++loadNumber;
        if (!data.plant || !data.line || !data.category || !data.brand) {
            show('info', 'Select Plant, Line, Category and Brand on the page first.');
        } else if (kind === TARE && !data.sku) {
            show('info', 'Select the SKU on the page first.');
        } else {
            show('info', 'Loading...');
            $.ajax({ url: current.url, type: 'GET', data: data, dataType: 'json', cache: false })
                .done(function (info) { if (number === loadNumber) { describe(info); } })
                .fail(function (xhr) {
                    if (number === loadNumber) {
                        show('danger', errorText(xhr, 'The SKU details could not be loaded.'));
                    }
                });
        }
        $(dialog.root).modal('show');
    }

    function submit() {
        var $ = window.jQuery;
        var number = loadNumber;
        var data = $.extend({}, current.data, {
            skuName: dialog.sku.input.value,
            tare: dialog.tare.input.value,
            orientation: dialog.orientation.input.value,
            reason: dialog.reason.input.value
        });
        dialog.send.disabled = true;
        show('info', 'Raising the request...');
        $.ajax({ url: current.url, type: 'POST', data: data, dataType: 'json' })
            .done(function (result) {
                if (number !== loadNumber) { return; }
                if (!result.success) {
                    dialog.send.disabled = false;
                    show('danger', result.error);
                    return;
                }
                visible(dialog.form, false);
                visible(dialog.send, false);
                clear(dialog.open);
                show('success', 'Request ' + result.ticketNumber + ' was raised. You will get a mail when it is decided. '
                    + (current.kind === TARE
                        ? 'After approval, select the SKU again to use the new tare weight.'
                        : 'After approval, select the Brand again to see the SKU in the list.'),
                    result.ticketUrl);
            })
            .fail(function (xhr) {
                if (number !== loadNumber) { return; }
                dialog.send.disabled = false;
                show('danger', errorText(xhr, 'The request could not be raised. Please try again.'));
            });
    }

    document.addEventListener('click', function (event) {
        var node = event.target;
        while (node && node !== document) {
            if (node.getAttribute && node.getAttribute('data-sku-request')) {
                event.preventDefault();
                open(node.getAttribute('data-sku-request'));
                return;
            }
            node = node.parentNode;
        }
    });
}(window, document));
