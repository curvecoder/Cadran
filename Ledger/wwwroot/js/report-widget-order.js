// Réordonnancement des widgets d'un tableau de bord sans rechargement :
// glisser-déposer par la poignée (souris et tactile) ou boutons « Monter » / « Descendre » du menu de la carte.
(function () {
    'use strict';

    document.addEventListener('DOMContentLoaded', function () {
        const grid = document.getElementById('widgetGrid');
        if (!grid || !grid.dataset.dashboardId) return;

        const errorBox = document.getElementById('widgetOrderError');
        const saveUrl = window.location.pathname + '?handler=ReorderWidgets';

        function widgetItems() {
            return Array.from(grid.children).filter(function (el) { return el.hasAttribute('data-widget-id'); });
        }

        function refreshMoveButtons() {
            const items = widgetItems();
            items.forEach(function (item, index) {
                const up = item.querySelector('[data-widget-move="up"]');
                const down = item.querySelector('[data-widget-move="down"]');
                if (up) up.disabled = index === 0;
                if (down) down.disabled = index === items.length - 1;
            });
        }

        function restoreOrder(previousItems) {
            previousItems.forEach(function (item) { grid.appendChild(item); });
            refreshMoveButtons();
        }

        function saveOrder(previousItems) {
            if (errorBox) errorBox.classList.add('d-none');
            const tokenInput = document.querySelector('#widgetOrderToken input[name="__RequestVerificationToken"]');

            fetch(saveUrl, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': tokenInput ? tokenInput.value : ''
                },
                body: JSON.stringify({
                    dashboardId: grid.dataset.dashboardId,
                    widgetIds: widgetItems().map(function (item) { return item.dataset.widgetId; })
                })
            }).then(function (response) {
                if (!response.ok) throw new Error('HTTP ' + response.status);
            }).catch(function () {
                // L'ordre affiché doit rester celui qui est enregistré : en cas d'échec, revenir à l'état d'avant le déplacement.
                restoreOrder(previousItems);
                if (errorBox) errorBox.classList.remove('d-none');
            });
        }

        let itemsBeforeDrag = [];
        Sortable.create(grid, {
            handle: '.widget-drag-handle',
            draggable: '[data-widget-id]',
            ghostClass: 'widget-drag-ghost',
            animation: 150,
            // Le mode de repli par événements pointeur se comporte de la même façon à la souris et au doigt.
            forceFallback: true,
            onStart: function () {
                itemsBeforeDrag = widgetItems();
            },
            onEnd: function (evt) {
                if (evt.oldIndex === evt.newIndex) return;
                refreshMoveButtons();
                saveOrder(itemsBeforeDrag);
            }
        });

        grid.addEventListener('click', function (evt) {
            const button = evt.target.closest('[data-widget-move]');
            if (!button) return;
            evt.preventDefault();

            const item = button.closest('[data-widget-id]');
            const previousItems = widgetItems();
            if (button.dataset.widgetMove === 'up' && item.previousElementSibling) {
                grid.insertBefore(item, item.previousElementSibling);
            } else if (button.dataset.widgetMove === 'down' && item.nextElementSibling) {
                grid.insertBefore(item.nextElementSibling, item);
            } else {
                return;
            }

            refreshMoveButtons();
            // Déplacer le nœud fait perdre le focus : le rendre au bouton, ou au menu si le bouton vient d'être désactivé.
            const focusTarget = button.disabled ? item.querySelector('[data-bs-toggle="dropdown"]') : button;
            if (focusTarget) focusTarget.focus();
            saveOrder(previousItems);
        });
    });
})();
