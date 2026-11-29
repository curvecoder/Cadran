// Modale de widget partagée entre l'ajout et la modification : elle est préremplie depuis le bouton
// « Modifier » d'une carte, remise à zéro par le bouton « Ajouter », et rouverte telle que rendue
// par le serveur après un rejet de validation.
(function () {
    'use strict';

    const defaults = {
        id: '',
        title: '',
        widgetType: 'ChartDoughnutExpenses',
        widthCols: 6,
        period: 'current_month',
        topCount: 5,
        accountIds: [],
        categoryIds: []
    };

    document.addEventListener('DOMContentLoaded', function () {
        const modal = document.getElementById('addWidgetModal');
        const form = document.getElementById('widgetForm');
        if (!modal || !form) return;

        const titleText = document.getElementById('widgetModalTitleText');

        function setHandler(handler) {
            const url = new URL(form.action, window.location.href);
            url.searchParams.set('handler', handler);
            form.action = url.toString();
        }

        function checkValues(name, values) {
            form.querySelectorAll('input[type="checkbox"][name="' + name + '"]').forEach(function (box) {
                box.checked = values.indexOf(box.value) !== -1;
            });
        }

        function fill(values, isEdit) {
            setHandler(isEdit ? 'UpdateWidget' : 'SaveWidget');
            document.getElementById('widgInputId').value = values.id;
            document.getElementById('widgInputTitle').value = values.title;
            document.getElementById('widgInputType').value = values.widgetType;
            document.getElementById('widgInputWidth').value = String(values.widthCols);
            document.getElementById('widgInputPeriod').value = values.period;
            document.getElementById('widgInputTopCount').value = String(values.topCount);
            checkValues('WidgInput.AccountIds', values.accountIds);
            checkValues('WidgInput.CategoryIds', values.categoryIds);
            if (titleText) titleText.textContent = isEdit ? titleText.dataset.editTitle : titleText.dataset.addTitle;

            // Les erreurs d'une saisie refusée ne concernent plus le widget qu'on ouvre ensuite.
            const summary = form.querySelector('[data-testid="widget-validation-summary"]');
            if (summary) summary.remove();
        }

        modal.addEventListener('show.bs.modal', function (evt) {
            const trigger = evt.relatedTarget;
            // Sans déclencheur, la modale est rouverte par le script ci-dessous : garder la saisie rendue par le serveur.
            if (!trigger) return;

            if (trigger.dataset.widgetEditor) {
                fill(Object.assign({}, defaults, JSON.parse(trigger.dataset.widgetEditor)), true);
            } else {
                fill(defaults, false);
            }
        });

        if (form.dataset.reopen === 'true') {
            new bootstrap.Modal(modal).show();
        }
    });
})();
