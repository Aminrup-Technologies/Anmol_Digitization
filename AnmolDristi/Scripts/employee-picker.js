/*
 * Employee picker: Select2 AJAX search over ~/EmployeeLookup.ashx.
 * Markup contract (rendered by ~/Controls/EmployeePicker.ascx):
 *   <select data-employee-picker="1"
 *           data-lookup-url="..." data-select2-js="..." data-select2-css="..."
 *           data-target="<hidden field id>"
 *           data-active-only="1" data-require-email="0" data-branch-id="0"
 *           data-placeholder="..." [multiple]>
 * Selected employee codes are written to the hidden field as a comma-separated list.
 */
(function (window, document) {
    'use strict';

    var select2State = 'idle';
    var select2Waiters = [];

    function withSelect2($, jsUrl, cssUrl, callback) {
        if ($.fn.select2) {
            callback();
            return;
        }

        select2Waiters.push(callback);
        if (select2State === 'loading') {
            return;
        }
        select2State = 'loading';

        if (cssUrl && !document.querySelector('link[data-employee-picker-css]')) {
            var link = document.createElement('link');
            link.rel = 'stylesheet';
            link.href = cssUrl;
            link.setAttribute('data-employee-picker-css', '1');
            document.head.appendChild(link);
        }

        var script = document.createElement('script');
        script.src = jsUrl;
        script.onload = function () {
            select2State = 'loaded';
            var waiters = select2Waiters.splice(0, select2Waiters.length);
            for (var i = 0; i < waiters.length; i++) {
                waiters[i]();
            }
        };
        script.onerror = function () {
            select2State = 'idle';
            select2Waiters.length = 0;
            if (window.console) {
                window.console.error('Employee picker: failed to load Select2 from ' + jsUrl);
            }
        };
        document.body.appendChild(script);
    }

    function syncTarget($, $select) {
        var target = document.getElementById($select.attr('data-target'));
        if (!target) {
            return;
        }
        var value = $select.val();
        if (value === null || value === undefined) {
            value = [];
        } else if (!$.isArray(value)) {
            value = value ? [value] : [];
        }
        target.value = value.join(',');
    }

    function renderResult($, item) {
        if (item.loading || !item.id) {
            return item.text;
        }
        var $row = $('<div class="employee-picker-result"></div>');
        $('<div class="employee-picker-name"></div>')
            .text((item.name || item.id) + ' (' + item.id + ')')
            .appendTo($row);

        var meta = [];
        if (item.department) { meta.push(item.department); }
        if (item.branch) { meta.push(item.branch); }
        if (item.email) { meta.push(item.email); }
        if (item.active === false) { meta.push('Inactive'); }
        if (meta.length) {
            $('<div class="employee-picker-meta"></div>').text(meta.join(' | ')).appendTo($row);
        }
        return $row;
    }

    function initOne($, select) {
        var $select = $(select);
        if ($select.data('select2')) {
            return;
        }

        var lookupUrl = $select.attr('data-lookup-url');
        var activeOnly = $select.attr('data-active-only') || '1';
        var requireEmail = $select.attr('data-require-email') || '0';
        var branchId = $select.attr('data-branch-id') || '0';
        var isMultiple = $select.prop('multiple');

        $select.select2({
            width: '100%',
            placeholder: $select.attr('data-placeholder') || 'Search by name or employee code',
            allowClear: !isMultiple,
            minimumInputLength: 2,
            ajax: {
                url: lookupUrl,
                type: 'GET',
                dataType: 'json',
                delay: 250,
                cache: false,
                data: function (params) {
                    return {
                        q: params.term || '',
                        activeOnly: activeOnly,
                        requireEmail: requireEmail,
                        branchId: branchId
                    };
                },
                processResults: function (data) {
                    return { results: (data && data.results) || [] };
                }
            },
            templateResult: function (item) { return renderResult($, item); }
        });

        $select.on('change', function () { syncTarget($, $select); });
        syncTarget($, $select);
    }

    function initAll(root) {
        var $ = window.jQuery;
        if (!$) {
            return;
        }
        var $pickers = $(root || document).find('select[data-employee-picker]');
        if (!$pickers.length) {
            return;
        }
        var first = $pickers.first();
        withSelect2($, first.attr('data-select2-js'), first.attr('data-select2-css'), function () {
            $pickers.each(function () { initOne($, this); });
        });
    }

    window.AnmolEmployeePicker = { init: initAll };

    if (document.readyState === 'complete') {
        initAll();
    } else {
        window.addEventListener('load', function () { initAll(); });
    }
})(window, document);
