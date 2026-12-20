// Comportements des listes d'opérations (pages Opérations et Détail d'un compte) : catégorie, statut, règles, charges,
// ventilation, sélection multiple et colonnes. Servi comme fichier statique pour être mis en cache par le navigateur ;
// les données propres à la page arrivent par window.transactionOperationsConfig, écrit par _TransactionOperationsScripts.cshtml.
var bsModalInstance = null;

function toggleTreeNode(parentId) {
    var children = document.getElementById('children-' + parentId);
    var chevron = document.getElementById('chevron-' + parentId);
    if (children.style.display === 'none') {
        children.style.display = 'block';
        chevron.className = 'bi bi-chevron-down';
    } else {
        children.style.display = 'none';
        chevron.className = 'bi bi-chevron-right';
    }
}

var modalCurrentTxType = 'Debit';

function selectCategoryNode(catId, catName, icon, color) {
    document.getElementById('modalNewCategoryId').value = catId;

    // Retirer la classe sélectionnée précédente
    document.querySelectorAll('.tree-selected').forEach(function(el) {
        el.classList.remove('tree-selected');
    });

    // Ajouter la classe à l'élément cliqué
    var selectedItem = catId ? document.getElementById('tree-item-' + catId) : document.getElementById('tree-item-none');
    if (selectedItem) {
        selectedItem.classList.add('tree-selected');
    }

    // Mettre à jour l'aperçu
    var preview = document.getElementById('modalSelectedCategoryPreview');
    if (catId) {
        preview.innerHTML = '<span class="badge rounded-pill border" style="background-color: ' + color + '20; color: ' + color + '; border-color: ' + color + '40 !important;"><i class="bi ' + icon + ' me-1"></i> ' + catName + '</span>';
    } else {
        preview.innerHTML = '<span class="badge bg-light text-muted border"><i class="bi bi-tag me-1"></i> ' + escapeHtml(scriptText('Uncategorized')) + '</span>';
    }

    showCategoryAnomaly(selectedItem);
}

function filterCategoryTree(term) {
    var search = (term || '').trim().toLowerCase();
    var nodes = document.querySelectorAll('#categoryTreeContainer .tree-node');

    nodes.forEach(function(node) {
        var parentName = node.getAttribute('data-cat-name') || '';
        var children = node.querySelectorAll('.tree-child-item');
        var matchCount = 0;

        children.forEach(function(child) {
            var childName = child.getAttribute('data-cat-name') || '';
            if (!search || childName.indexOf(search) !== -1 || parentName.indexOf(search) !== -1) {
                child.style.display = 'flex';
                matchCount++;
            } else {
                child.style.display = 'none';
            }
        });

        var parentMatches = parentName.indexOf(search) !== -1;
        if (!search || parentMatches || matchCount > 0) {
            node.style.display = 'block';
            // Déplier automatiquement si recherche active
            if (search) {
                var childContainer = node.querySelector('.tree-children');
                var chevron = node.querySelector('.bi-chevron-right, .bi-chevron-down');
                if (childContainer) childContainer.style.display = 'block';
                if (chevron) chevron.className = 'bi bi-chevron-down';
            }
        } else {
            node.style.display = 'none';
        }
    });
}

var modalCurrentTxDate = '';

// Le serveur affiche l'infobulle avec le nom du mois (« janvier 2027 ») : la réécriture après modification de la ligne doit
// produire le même texte, dans la culture de la page, et non la forme numérique « 01/2027 » réservée à la pastille.
function formatBudgetMonthName(budgetDateStr, fallbackText) {
    var parts = /^(\d{4})-(\d{2})-(\d{2})/.exec(budgetDateStr || '');
    if (!parts) return fallbackText;
    var monthStart = new Date(Number(parts[1]), Number(parts[2]) - 1, 1);
    return monthStart.toLocaleDateString(transactionOperationsConfig.numberCulture || undefined, { month: 'long', year: 'numeric' });
}

function updateModalBudgetDateBadge() {
    var bInput = document.getElementById('modalBudgetDateInput');
    var badge = document.getElementById('modalBudgetDateBadge');
    if (!bInput || !badge) return;
    if (modalCurrentTxDate && bInput.value) {
        var txMonth = modalCurrentTxDate.substring(0, 7);
        var bMonth = bInput.value.substring(0, 7);
        if (txMonth !== bMonth) {
            badge.className = 'badge bg-primary text-white';
            badge.textContent = scriptText('BudgetShiftedTo', [bMonth]);
            return;
        }
    }
    badge.className = 'badge bg-secondary-subtle text-secondary';
    badge.textContent = scriptText('BudgetActualDate');
}

var btnShift = document.getElementById('btnModalShiftNextMonth');
if (btnShift) {
    btnShift.addEventListener('click', function () {
        if (!modalCurrentTxDate) return;
        var parts = modalCurrentTxDate.split('-');
        var y = Number.parseInt(parts[0], 10);
        var m = Number.parseInt(parts[1], 10);
        m++;
        if (m > 12) {
            m = 1;
            y++;
        }
        var nextMonthStr = y + '-' + String(m).padStart(2, '0') + '-01';
        var bInput = document.getElementById('modalBudgetDateInput');
        if (bInput) {
            bInput.value = nextMonthStr;
            updateModalBudgetDateBadge();
        }
    });
}

var btnReset = document.getElementById('btnModalResetBudgetDate');
if (btnReset) {
    btnReset.addEventListener('click', function () {
        if (!modalCurrentTxDate) return;
        var bInput = document.getElementById('modalBudgetDateInput');
        if (bInput) {
            bInput.value = modalCurrentTxDate;
            updateModalBudgetDateBadge();
        }
    });
}

var bInputEl = document.getElementById('modalBudgetDateInput');
if (bInputEl) {
    bInputEl.addEventListener('change', updateModalBudgetDateBadge);
}

var availableMerchants = transactionOperationsConfig.availableMerchants;

function renderMerchantList(filterTerm) {
    var listEl = document.getElementById('modalMerchantList');
    if (!listEl) return;
    var term = (filterTerm || '').trim().toLowerCase();
    var matches = availableMerchants.filter(function(m) {
        return !term || m.name.toLowerCase().indexOf(term) !== -1;
    });

    var exactMatch = availableMerchants.some(function(m) {
        return m.name.toLowerCase() === term;
    });

    var html = '';
    matches.slice(0, 30).forEach(function(m) {
        var safeName = m.name.replace(/"/g, '&quot;');
        html += '<button type="button" class="dropdown-item d-flex align-items-center justify-content-between py-1" onclick="selectMerchant(\'' + m.id + '\', \'' + safeName + '\', \'' + (m.defaultCategoryId || '') + '\')">'
             + '<span class="fw-semibold text-truncate">' + m.name + '</span>'
             + '<i class="bi bi-chevron-right text-muted small" style="font-size: 0.7rem;"></i>'
             + '</button>';
    });

    if (term && !exactMatch) {
        var safeTerm = filterTerm.trim().replace(/"/g, '&quot;');
        html = '<button type="button" class="dropdown-item text-primary fw-semibold py-1 bg-primary-subtle border-bottom mb-1" onclick="selectNewMerchant(\'' + safeTerm + '\')">'
             + '<i class="bi bi-plus-circle me-1"></i> ' + escapeHtml(scriptText('CreateMerchant', [filterTerm.trim()]))
             + '</button>' + html;
    }

    if (!html) {
        html = '<div class="p-2 text-muted small text-center">' + escapeHtml(scriptText('NoMerchantFound')) + '</div>';
    }

    listEl.innerHTML = html;
    listEl.style.display = 'block';
}

function onMerchantSearchInput(val) {
    document.getElementById('modalMerchantId').value = '';
    document.getElementById('modalNewMerchantName').value = val.trim();
    renderMerchantList(val);
}

function onMerchantSearchFocus() {
    renderMerchantList(document.getElementById('modalMerchantSearch').value);
}

function selectMerchant(id, name, defaultCatId) {
    document.getElementById('modalMerchantId').value = id;
    document.getElementById('modalNewMerchantName').value = '';
    document.getElementById('modalMerchantSearch').value = name;
    hideMerchantDropdown();

    if (!defaultCatId) return;
    // L'arbre peut être encore en cours de chargement à la première ouverture : la catégorie par défaut du tiers
    // est appliquée une fois qu'il est là, si aucune catégorie n'a été choisie entre-temps.
    loadCategoryTree().then(function () {
        if (document.getElementById('modalNewCategoryId').value) return;
        var targetNode = document.getElementById('tree-item-' + defaultCatId);
        if (targetNode) {
            targetNode.click();
        }
    });
}

function selectNewMerchant(name) {
    document.getElementById('modalMerchantId').value = '';
    document.getElementById('modalNewMerchantName').value = name;
    document.getElementById('modalMerchantSearch').value = name;
    hideMerchantDropdown();
}

function clearSelectedMerchant() {
    document.getElementById('modalMerchantId').value = '';
    document.getElementById('modalNewMerchantName').value = '';
    document.getElementById('modalMerchantSearch').value = '';
    hideMerchantDropdown();
}

function hideMerchantDropdown() {
    var listEl = document.getElementById('modalMerchantList');
    if (listEl) listEl.style.display = 'none';
}

document.addEventListener('click', function(e) {
    var container = document.getElementById('merchantComboboxContainer');
    if (container && !container.contains(e.target)) {
        hideMerchantDropdown();
    }
});

// L'arbre des catégories n'est demandé au serveur qu'à la première ouverture de la modale (voir _CategoryTreeNodes.cshtml),
// puis gardé pour les ouvertures suivantes de la même page.
var categoryTreeRequest = null;

function loadCategoryTree() {
    if (categoryTreeRequest) return categoryTreeRequest;
    var placeholder = document.querySelector('[data-category-tree-nodes]');
    if (!placeholder) return Promise.resolve();

    categoryTreeRequest = fetch(window.location.pathname + '?handler=CategoryTree', { headers: { 'X-Requested-With': 'XMLHttpRequest' } })
        .then(function (res) {
            if (!res.ok) throw new Error('HTTP ' + res.status);
            return res.text();
        })
        .then(function (html) {
            placeholder.outerHTML = html;
        })
        .catch(function (err) {
            // La modale reste utilisable pour les autres champs ; le lien « Réessayer » relance la demande.
            categoryTreeRequest = null;
            console.warn("L'arbre des catégories n'a pas pu être chargé.", err);
            showCategoryTreeError(placeholder);
        });
    return categoryTreeRequest;
}

// Prévient quand la catégorie choisie ne va pas avec le sens de l'opération (catégorie de revenu sur une dépense, ou l'inverse).
function showCategoryAnomaly(selectedItem) {
    var alertEl = document.getElementById('modalCategoryAnomalyAlert');
    if (!alertEl) return;
    var incomeFlag = selectedItem ? selectedItem.getAttribute('data-is-income') : null;
    var isAnomaly = false;
    if (incomeFlag !== null && incomeFlag !== '') {
        var isIncome = incomeFlag === 'true';
        isAnomaly = (modalCurrentTxType === 'Debit' && isIncome) || (modalCurrentTxType === 'Credit' && !isIncome);
    }
    alertEl.classList.toggle('d-flex', isAnomaly);
    alertEl.classList.toggle('d-none', !isAnomaly);
}

function showCategoryTreeError(placeholder) {
    var strings = transactionOperationsConfig.strings;
    placeholder.textContent = strings.categoryTreeLoadError + ' ';
    var retry = document.createElement('button');
    retry.type = 'button';
    retry.className = 'btn btn-link btn-sm p-0 align-baseline';
    retry.textContent = strings.categoryTreeRetry;
    retry.addEventListener('click', function () {
        placeholder.textContent = '…';
        loadCategoryTree().then(function () {
            filterCategoryTree(document.getElementById('categoryTreeSearch').value);
            highlightCurrentCategory(document.getElementById('modalNewCategoryId').value);
            showCategoryAnomaly(document.querySelector('#categoryTreeContainer .tree-selected'));
        });
    });
    placeholder.appendChild(retry);
}

function highlightCurrentCategory(currentCatId) {
    var selectedItem = currentCatId ? document.getElementById('tree-item-' + currentCatId) : document.getElementById('tree-item-none');
    document.querySelectorAll('.tree-selected').forEach(function(el) { el.classList.remove('tree-selected'); });
    if (selectedItem) {
        selectedItem.classList.add('tree-selected');
        selectedItem.scrollIntoView({ block: 'nearest' });
    }
}

function openCategoryModal(txId, currentCatId, label, amount, type, txDate, budgetDate, notes) {
    var row = document.getElementById('tx-row-' + txId);
    if (row) {
        currentCatId = row.dataset.catId || currentCatId || '';
        label = row.dataset.label || label || '';
        amount = row.dataset.amount || amount || '';
        type = row.dataset.type || type || 'Debit';
        txDate = row.dataset.date || txDate || '';
        budgetDate = row.dataset.budgetDate || budgetDate || '';
        notes = row.dataset.notes || notes || '';
    }

    document.getElementById('modalTransactionId').value = txId;
    document.getElementById('modalTransactionLabel').textContent = label;
    document.getElementById('modalTransactionAmount').textContent = (type === 'Credit' ? '+' : '-') + amount;
    document.getElementById('modalTransactionAmount').className = 'small fw-semibold mt-1 ' + (type === 'Credit' ? 'text-success' : 'text-dark');
    document.getElementById('modalTransactionNotes').value = notes || '';
    document.getElementById('modalApplySimilar').checked = false;
    document.getElementById('categoryTreeSearch').value = '';
    filterCategoryTree('');

    var merchantId = row ? (row.dataset.merchantId || '') : '';
    var merchantName = row ? (row.dataset.merchantName || '') : '';
    document.getElementById('modalMerchantId').value = merchantId;
    document.getElementById('modalNewMerchantName').value = '';
    document.getElementById('modalMerchantSearch').value = merchantName;
    hideMerchantDropdown();

    modalCurrentTxDate = txDate || '';
    var bInput = document.getElementById('modalBudgetDateInput');
    if (bInput) {
        bInput.value = budgetDate || txDate || '';
        updateModalBudgetDateBadge();
    }

    highlightCurrentCategory(currentCatId);
    loadCategoryTree().then(function () {
        if (document.getElementById('modalTransactionId').value !== txId) return;
        filterCategoryTree(document.getElementById('categoryTreeSearch').value);
        highlightCurrentCategory(document.getElementById('modalNewCategoryId').value);
        showCategoryAnomaly(document.querySelector('#categoryTreeContainer .tree-selected'));
    });

    // Initialiser la valeur dans le champ
    document.getElementById('modalNewCategoryId').value = currentCatId || '';

    modalCurrentTxType = type || 'Debit';

    // Aperçu actuel
    var preview = document.getElementById('modalSelectedCategoryPreview');
    var existingBadge = document.querySelector('.category-pill-' + txId);
    if (existingBadge && currentCatId) {
        preview.innerHTML = existingBadge.outerHTML;
    } else {
        preview.innerHTML = '<span class="badge bg-light text-muted border"><i class="bi bi-tag me-1"></i> ' + escapeHtml(scriptText('Uncategorized')) + '</span>';
    }

    showCategoryAnomaly(document.querySelector('#categoryTreeContainer .tree-selected'));

    var statusSelect = document.getElementById('modalTransactionStatus');
    if (statusSelect) {
        statusSelect.value = (row ? row.dataset.statusId : '') || '';
    }

    var modalEl = document.getElementById('categoryModal');
    bsModalInstance = bootstrap.Modal.getInstance(modalEl) || new bootstrap.Modal(modalEl);
    bsModalInstance.show();
}

function applyStatusToRow(txId, statusId, colorHex, iconClass, displayName) {
    var row = document.getElementById('tx-row-' + txId);
    if (row) {
        row.dataset.statusId = statusId;
    }
    var btn = document.querySelector('.status-btn-' + txId);
    if (btn) {
        btn.style.backgroundColor = colorHex + '15';
        btn.style.color = colorHex;
        btn.style.borderColor = colorHex + '40';
    }
    var icon = document.querySelector('.status-icon-' + txId);
    if (icon) {
        icon.className = 'bi ' + iconClass + ' status-icon-' + txId;
    }
    var label = document.querySelector('.status-label-' + txId);
    if (label) {
        label.textContent = displayName;
    }
    var dropdownMenu = document.querySelector('#status-dropdown-' + txId + ' .dropdown-menu');
    if (dropdownMenu) {
        dropdownMenu.querySelectorAll('.dropdown-item').forEach(function(item) {
            item.classList.remove('active', 'fw-bold');
        });
        var activeItem = dropdownMenu.querySelector('.item-status-' + statusId);
        if (activeItem) {
            activeItem.classList.add('active', 'fw-bold');
        }
    }
}

// Le menu des statuts n'est écrit qu'une fois par page (#statusMenuTemplate) et recopié dans la ligne à sa première ouverture :
// sur 250 lignes, le recopier dans chaque ligne alourdissait la page d'environ 400 Ko et de milliers de nœuds.
function markActiveStatus(menu, row) {
    var statusId = row.dataset.statusId || '';
    menu.querySelectorAll('[data-status-id]').forEach(function (item) {
        var isActive = statusId
            ? item.dataset.statusId === statusId
            : item.dataset.statusCode === row.dataset.status;
        item.classList.toggle('active', isActive);
        item.classList.toggle('fw-bold', isActive);
    });
}

// Menu « ⋯ » d'une ligne : recopié depuis le modèle partagé à la première ouverture, état relu sur la ligne à chaque ouverture.
var rowActionHandlers = {
    edit: function (txId) { openCategoryModal(txId); },
    rule: function (txId) { openQuickRuleModal(txId); },
    recurring: function (txId) { openQuickRecurringModal(txId); },
    split: function (txId) { openSplitModal(txId); },
    delete: function (txId) { deleteSingleTransaction(txId); }
};

document.addEventListener('show.bs.dropdown', function (event) {
    var dropdown = event.target.closest('.dropdown');
    var menu = dropdown ? dropdown.querySelector('[data-row-actions-menu]') : null;
    var row = dropdown ? dropdown.closest('tr[data-tx-id]') : null;
    var template = document.getElementById('rowActionsMenuTemplate');
    if (!menu || !row || !template) return;

    if (!menu.childElementCount) {
        menu.appendChild(template.content.cloneNode(true));
        menu.addEventListener('click', function (clickEvent) {
            var item = clickEvent.target.closest('[data-row-action]');
            var handler = item ? rowActionHandlers[item.dataset.rowAction] : null;
            if (handler) {
                handler(row.dataset.txId);
            }
        });
    }
    showRowActionStates(menu, row);
});

// Les noms arrivent en liste JSON : un nom de règle ou de charge peut contenir une virgule.
function readNames(value) {
    try {
        var names = JSON.parse(value || '[]');
        return Array.isArray(names) ? names : [];
    } catch (e) {
        console.error(e);
        return [];
    }
}

function scriptText(key, values) {
    var template = transactionOperationsConfig.scriptTexts[key];
    return values ? formatText(template, values) : template;
}

function escapeHtml(value) {
    return String(value).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
}

// Remplacement par fonction : avec une chaîne, « $& » ou « $' » dans un libellé seraient interprétés par replace().
function formatText(template, values) {
    return values.reduce(function (text, value, index) {
        return text.replace('{' + index + '}', function () { return String(value); });
    }, template);
}

function setRowActionState(menu, action, names) {
    var item = menu.querySelector('[data-row-action="' + action + '"]');
    if (!item) return;
    var strings = transactionOperationsConfig.strings;
    var state = item.querySelector('[data-action-state]');
    var icon = item.querySelector('[data-action-icon]');
    var text = strings.actionNoMatch;
    if (names.length === 1) {
        text = names[0];
    } else if (names.length > 1) {
        text = formatText(strings.actionMatchMany, [names.length, names.join(', ')]);
    }
    state.textContent = text;
    icon.classList.toggle('text-success', names.length === 1);
    icon.classList.toggle('text-warning', names.length > 1);
    icon.classList.toggle('text-muted', names.length === 0);
}

function showRowActionStates(menu, row) {
    setRowActionState(menu, 'rule', readNames(row.dataset.ruleNames));
    setRowActionState(menu, 'recurring', readNames(row.dataset.recNames));

    var splitItem = menu.querySelector('[data-row-action="split"]');
    var splitCount = Number.parseInt(row.dataset.splitCount || '0', 10);
    if (splitItem) {
        splitItem.querySelector('[data-action-state]').textContent = splitCount > 0
            ? formatText(transactionOperationsConfig.strings.actionSplitParts, [splitCount])
            : '';
        splitItem.querySelector('[data-action-icon]').classList.toggle('text-primary', splitCount > 0);
    }
}

// Envoi d'un vrai formulaire : le serveur supprime puis redirige vers la page d'origine, filtres compris, avec soldes et totaux à jour.
function submitDeleteForm(handler, fields) {
    var form = document.createElement('form');
    form.method = 'post';
    form.action = window.location.pathname + '?handler=' + handler;
    fields.concat([['__RequestVerificationToken', document.querySelector('input[name="__RequestVerificationToken"]')?.value || '']]).forEach(function (field) {
        var input = document.createElement('input');
        input.type = 'hidden';
        input.name = field[0];
        input.value = field[1];
        form.appendChild(input);
    });
    document.body.appendChild(form);
    form.submit();
}

function deleteSingleTransaction(txId) {
    var row = document.getElementById('tx-row-' + txId);
    var label = row ? row.dataset.label : '';
    if (!confirm(formatText(transactionOperationsConfig.strings.actionDeleteConfirm, [label]))) return;

    submitDeleteForm('DeleteTransaction', [['transactionId', txId]]);
}

function deleteBulkTransactions() {
    var ids = Array.from(document.querySelectorAll('.tx-select-check:checked')).map(function (cb) { return cb.value; });
    if (ids.length === 0) return;
    var strings = transactionOperationsConfig.strings;
    var question = ids.length === 1 ? strings.bulkDeleteConfirmSingle : formatText(strings.bulkDeleteConfirm, [ids.length]);
    if (!confirm(question)) return;

    submitDeleteForm('BulkDeleteTransactions', ids.map(function (id) { return ['transactionIds', id]; }));
}

document.addEventListener('show.bs.dropdown', function (event) {
    var dropdown = event.target.closest('.dropdown');
    var menu = dropdown ? dropdown.querySelector('[data-status-menu]') : null;
    var row = dropdown ? dropdown.closest('tr[data-tx-id]') : null;
    var template = document.getElementById('statusMenuTemplate');
    if (!menu || !row || !template) return;

    if (!menu.childElementCount) {
        menu.appendChild(template.content.cloneNode(true));
        menu.addEventListener('click', function (clickEvent) {
            var item = clickEvent.target.closest('[data-status-id]');
            if (item) {
                updateTransactionStatus(row.dataset.txId, item.dataset.statusId);
            }
        });
    }
    markActiveStatus(menu, row);
});

function updateTransactionStatus(txId, statusId) {
    var token = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
    var formData = new FormData();
    formData.append('transactionId', txId);
    formData.append('statusId', statusId);

    fetch(window.location.pathname + '?handler=UpdateStatus', {
        method: 'POST',
        headers: {
            'RequestVerificationToken': token,
            'X-Requested-With': 'XMLHttpRequest'
        },
        body: formData
    })
    .then(function(res) { return res.json(); })
    .then(function(data) {
        if (data.success) {
            applyStatusToRow(txId, data.statusId, data.colorHex, data.iconClass, data.displayName);
        } else {
            alert(scriptText('StatusChangeError'));
        }
    })
    .catch(function(err) {
        console.error(err);
        alert(scriptText('NetworkError'));
    });
}

function toggleSelectAll(checked) {
    var checkboxes = document.querySelectorAll('.tx-select-check');
    checkboxes.forEach(function(cb) {
        cb.checked = checked;
    });
    updateBulkActionBar();
}

function onTransactionSelectChange() {
    var all = document.querySelectorAll('.tx-select-check');
    var checked = document.querySelectorAll('.tx-select-check:checked');
    var selectAll = document.getElementById('selectAllCheckbox');
    if (selectAll) {
        selectAll.checked = (all.length > 0 && all.length === checked.length);
        selectAll.indeterminate = (checked.length > 0 && checked.length < all.length);
    }
    updateBulkActionBar();
}

function updateBulkActionBar() {
    var checked = document.querySelectorAll('.tx-select-check:checked');
    var bar = document.getElementById('bulkActionsBar');
    var badge = document.getElementById('selectedCountBadge');
    if (!bar) return;
    if (checked.length > 0) {
        bar.classList.remove('d-none');
        if (badge) badge.textContent = checked.length;
    } else {
        bar.classList.add('d-none');
        if (badge) badge.textContent = '0';
    }
}

function clearSelection() {
    var checkboxes = document.querySelectorAll('.tx-select-check');
    checkboxes.forEach(function(cb) { cb.checked = false; });
    var selectAll = document.getElementById('selectAllCheckbox');
    if (selectAll) {
        selectAll.checked = false;
        selectAll.indeterminate = false;
    }
    updateBulkActionBar();
}

function applyBulkStatus(statusId) {
    var checked = document.querySelectorAll('.tx-select-check:checked');
    if (checked.length === 0) return;

    var ids = Array.from(checked).map(function(cb) { return cb.value; });
    var token = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';

    var formData = new FormData();
    ids.forEach(function(id) {
        formData.append('transactionIds', id);
    });
    formData.append('statusId', statusId);

    fetch(window.location.pathname + '?handler=BulkUpdateStatus', {
        method: 'POST',
        headers: {
            'RequestVerificationToken': token,
            'X-Requested-With': 'XMLHttpRequest'
        },
        body: formData
    })
    .then(function(res) { return res.json(); })
    .then(function(data) {
        if (data.success && data.updatedIds) {
            data.updatedIds.forEach(function(id) {
                applyStatusToRow(id, data.statusId, data.colorHex, data.iconClass, data.displayName);
            });
            clearSelection();
        } else {
            alert(scriptText('StatusBulkError'));
        }
    })
    .catch(function(err) {
        console.error(err);
        alert(scriptText('NetworkError'));
    });
}

var updateCatForm = document.getElementById('updateCategoryForm');
if (updateCatForm) {
    updateCatForm.addEventListener('submit', function (e) {
        var mSearch = (document.getElementById('modalMerchantSearch')?.value || '').trim();
        var mId = document.getElementById('modalMerchantId')?.value;
        var hiddenNew = document.getElementById('modalNewMerchantName');
    if (!mId && mSearch) {
        var found = availableMerchants.find(function(m) {
            return m.name.toLowerCase() === mSearch.toLowerCase();
        });
        if (found) {
            document.getElementById('modalMerchantId').value = found.id;
            hiddenNew.value = '';
        } else {
            hiddenNew.value = mSearch;
        }
    } else if (!mSearch) {
        document.getElementById('modalMerchantId').value = '';
        hiddenNew.value = '';
    }

    var applySimilar = document.getElementById('modalApplySimilar').checked;
    if (applySimilar) {
        return;
    }

    e.preventDefault();
    var form = this;
    var formData = new FormData(form);
    var txId = document.getElementById('modalTransactionId').value;
    var submitBtn = document.getElementById('modalSubmitBtn');
    submitBtn.disabled = true;

    fetch(form.action || window.location.pathname + '?handler=UpdateCategory', {
        method: 'POST',
        body: formData,
        headers: {
            'X-Requested-With': 'XMLHttpRequest'
        }
    })
    .then(function(res) { return res.json(); })
    .then(function(data) {
        if (data.success) {
            var row = document.getElementById('tx-row-' + txId);
            if (row) {
                row.dataset.catId = data.categoryId || '';
                row.dataset.budgetDate = data.budgetDateStr || '';
                row.dataset.notes = data.notes || '';
                row.dataset.merchantId = data.merchantId || '';
                row.dataset.merchantName = data.merchantName || '';
            }

            var mBadge = document.querySelector('.tx-merchant-badge-' + txId);
            if (mBadge) {
                if (data.merchantName) {
                    mBadge.classList.remove('d-none');
                    mBadge.innerHTML = '<i class="bi bi-shop me-1"></i>' + data.merchantName;
                } else {
                    mBadge.classList.add('d-none');
                    mBadge.innerHTML = '';
                }
            }

            if (data.merchantId && !availableMerchants.some(function(m) { return m.id === data.merchantId; })) {
                availableMerchants.push({ id: data.merchantId, name: data.merchantName, defaultCategoryId: data.categoryId });
            }

            var badges = document.querySelectorAll('.category-pill-' + txId);
            badges.forEach(function(badge) {
                if (data.categoryId) {
                    badge.className = 'badge rounded-pill border category-pill-' + txId;
                    badge.style.backgroundColor = data.categoryColor + '20';
                    badge.style.color = data.categoryColor;
                    badge.style.borderColor = data.categoryColor + '40';
                    badge.innerHTML = '<i class="bi ' + escapeHtml(data.categoryIcon) + ' me-1"></i> ' + escapeHtml(data.categoryName) + ' <i class="bi bi-pencil-fill ms-1 opacity-50" style="font-size: 0.7em;"></i>';
                } else {
                    badge.className = 'badge bg-light text-muted border category-pill-' + txId;
                    badge.style = 'cursor: pointer;';
                    badge.innerHTML = '<i class="bi bi-tag me-1"></i> ' + escapeHtml(scriptText('Uncategorized')) + ' <i class="bi bi-pencil-fill ms-1 opacity-50" style="font-size: 0.7em;"></i>';
                }
            });

            // Mise à jour du statut
            if (data.statusId) {
                applyStatusToRow(txId, data.statusId, data.statusColorHex, data.statusIconClass, data.statusDisplayName);
            }

            // Mise à jour du badge budgétaire
            var budgetBadge = document.getElementById('budget-badge-' + txId);
            if (budgetBadge) {
                if (data.isShifted && data.budgetBadgeText) {
                    budgetBadge.innerHTML = '<span class="badge bg-primary-subtle text-primary border border-primary-subtle" style="font-size: 0.65rem;" title="' + escapeHtml(scriptText('BudgetShiftedTitle', [formatBudgetMonthName(data.budgetDateStr, data.budgetBadgeText)])) + '"><i class="bi bi-calendar-event me-1"></i> ' + escapeHtml(scriptText('BudgetBadge', [data.budgetBadgeText])) + '</span>';
                } else {
                    budgetBadge.innerHTML = '';
                }
            }

            // Mise à jour de la note
            var notesBadge = document.getElementById('notes-badge-' + txId);
            if (notesBadge) {
                if (data.notes && data.notes.trim()) {
                    var escDiv = document.createElement('div');
                    escDiv.textContent = data.notes;
                    notesBadge.innerHTML = '<div class="small text-dark bg-warning-subtle border border-warning-subtle rounded px-2 py-1 d-inline-flex align-items-center gap-1 cursor-pointer" onclick="openCategoryModal(\'' + txId + '\')" title="' + escapeHtml(scriptText('ClickToEditNote')) + '" style="font-size: 0.78rem;"><i class="bi bi-sticky-fill text-warning"></i><span class="note-text">' + escDiv.innerHTML + '</span></div>';
                } else {
                    notesBadge.innerHTML = '';
                }
            }

            if (bsModalInstance) {
                bsModalInstance.hide();
            }
        } else {
            form.submit();
        }
    })
    .catch(function(err) {
        form.submit();
    })
    .finally(function() {
        submitBtn.disabled = false;
    });
});
}

// Gestion de la liste déroulante de filtre de période
const periodSelect = document.getElementById('periodSelect');
if (periodSelect) {
    periodSelect.addEventListener('change', function () {
        const period = this.value;
        const form = document.getElementById('filterForm');
        const startInput = document.getElementById('startDateInput');
        const endInput = document.getElementById('endDateInput');

        const now = new Date();
        const formatDate = (d) => {
            const year = d.getFullYear();
            const month = String(d.getMonth() + 1).padStart(2, '0');
            const day = String(d.getDate()).padStart(2, '0');
            return `${year}-${month}-${day}`;
        };

        if (period === 'all') {
            if (startInput) startInput.value = '';
            if (endInput) endInput.value = '';
        } else if (period === 'current-month') {
            const start = new Date(now.getFullYear(), now.getMonth(), 1);
            const end = new Date(now.getFullYear(), now.getMonth() + 1, 0);
            if (startInput) startInput.value = formatDate(start);
            if (endInput) endInput.value = formatDate(end);
        } else if (period === 'two-weeks') {
            const start = new Date(now.getFullYear(), now.getMonth(), now.getDate() - 14);
            if (startInput) startInput.value = formatDate(start);
            if (endInput) endInput.value = formatDate(now);
        } else if (period === 'last-month') {
            const start = new Date(now.getFullYear(), now.getMonth() - 1, 1);
            const end = new Date(now.getFullYear(), now.getMonth(), 0);
            if (startInput) startInput.value = formatDate(start);
            if (endInput) endInput.value = formatDate(end);
        } else if (period === 'three-months') {
            const start = new Date(now.getFullYear(), now.getMonth() - 3, now.getDate());
            if (startInput) startInput.value = formatDate(start);
            if (endInput) endInput.value = formatDate(now);
        } else if (period === 'six-months') {
            const start = new Date(now.getFullYear(), now.getMonth() - 6, now.getDate());
            if (startInput) startInput.value = formatDate(start);
            if (endInput) endInput.value = formatDate(now);
        }

        if (period !== 'custom') {
            if (form) form.submit();
        }
    });
}

// Détection de modification manuelle des dates
const handleManualDateChange = function () {
    if (periodSelect) periodSelect.value = 'custom';
};
const sInput = document.getElementById('startDateInput');
const eInput = document.getElementById('endDateInput');
if (sInput) sInput.addEventListener('change', handleManualDateChange);
if (eInput) eInput.addEventListener('change', handleManualDateChange);

function setDisplayMode(mode) {
    var table = document.getElementById('transactionsTable');
    var btnCompact = document.getElementById('btnModeCompact');
    var btnComfort = document.getElementById('btnModeComfort');

    if (!table) return;

    if (mode === 'comfort') {
        table.classList.remove('table-compact');
        table.classList.add('table-comfort');
        if (btnCompact) { btnCompact.classList.remove('btn-primary', 'text-white'); btnCompact.classList.add('btn-outline-secondary'); }
        if (btnComfort) { btnComfort.classList.remove('btn-outline-secondary'); btnComfort.classList.add('btn-primary', 'text-white'); }
    } else {
        table.classList.remove('table-comfort');
        table.classList.add('table-compact');
        if (btnComfort) { btnComfort.classList.remove('btn-primary', 'text-white'); btnComfort.classList.add('btn-outline-secondary'); }
        if (btnCompact) { btnCompact.classList.remove('btn-outline-secondary'); btnCompact.classList.add('btn-primary', 'text-white'); }
    }
    try { localStorage.setItem('tx_display_mode', mode); } catch(e){}
}

function toggleTxDetails(txId) {
    var panel = document.getElementById('tx-details-panel-' + txId);
    var icon = document.querySelector('.tx-detail-icon-' + txId);
    var btn = document.getElementById('btn-toggle-' + txId);
    if (!panel) return;
    if (panel.style.display === 'none' || !panel.style.display) {
        panel.style.display = 'block';
        if (icon) icon.className = 'bi bi-caret-up-fill tx-detail-icon-' + txId;
        if (btn) btn.classList.add('active');
    } else {
        panel.style.display = 'none';
        if (icon) icon.className = 'bi bi-caret-down-fill tx-detail-icon-' + txId;
        if (btn) btn.classList.remove('active');
    }
}

// --- Gestion de la création rapide de règle depuis une opération ---
var bsQuickRuleModalInstance = null;

function convertKeywordToRegex(keyword, matchType) {
    if (!keyword) return '';
    if (matchType === 'regex') return keyword;
    var escaped = keyword.split(/([*%?])/).map(function(part) {
        if (part === '*' || part === '%') return '.*';
        if (part === '?') return '.';
        return part.replace(/[\\^$.|+()[\]{}]/g, '\\$&');
    }).join('');

    if (matchType === 'startsWith') {
        return '(?i)^' + escaped;
    } else if (matchType === 'endsWith') {
        return '(?i)' + escaped + '$';
    } else if (matchType === 'exact') {
        return '(?i)^' + escaped + '$';
    } else {
        return '(?i)' + escaped;
    }
}

function updateQuickRulePattern() {
    var keyword = document.getElementById('qrKeyword').value.trim();
    var matchType = document.getElementById('qrMatchType').value;
    var pattern = convertKeywordToRegex(keyword, matchType);
    var previewEl = document.getElementById('qrPatternPreview');
    if (previewEl) {
        previewEl.textContent = pattern || scriptText('NoKeyword');
    }
    return pattern;
}

var qrMerchantCombobox = null;
function initQrMerchantCombobox() {
    if (qrMerchantCombobox) return qrMerchantCombobox;
    var searchInput = document.getElementById('qrMerchantSearch');
    var idInput = document.getElementById('qrTargetMerchantId');
    var newNameInput = document.getElementById('qrNewMerchantName');
    var listEl = document.getElementById('qrMerchantList');
    var clearBtn = document.getElementById('btnQrClearMerchant');
    var container = document.getElementById('qrMerchantComboboxContainer');

    if (!searchInput || !idInput || !newNameInput || !listEl) return null;

    function renderList(filterTerm) {
        var term = (filterTerm || '').trim().toLowerCase();
        var matches = availableMerchants.filter(function (m) {
            return !term || m.name.toLowerCase().indexOf(term) !== -1;
        });
        var exactMatch = availableMerchants.some(function (m) {
            return m.name.toLowerCase() === term;
        });

        var html = '';
        if (term && !exactMatch) {
            var safeTerm = filterTerm.trim().replace(/"/g, '&quot;').replace(/'/g, '&#39;');
            html += '<button type="button" class="dropdown-item text-primary fw-semibold py-1 bg-primary-subtle border-bottom mb-1 btn-create-merchant-item" data-name="' + safeTerm + '">'
                  + '<i class="bi bi-plus-circle me-1"></i> ' + escapeHtml(scriptText('CreateMerchant', [filterTerm.trim()]))
                  + '</button>';
        }

        matches.slice(0, 30).forEach(function (m) {
            var safeName = m.name.replace(/"/g, '&quot;').replace(/'/g, '&#39;');
            html += '<button type="button" class="dropdown-item d-flex align-items-center justify-content-between py-1 btn-select-merchant-item" data-id="' + m.id + '" data-name="' + safeName + '" data-cat-id="' + (m.defaultCategoryId || '') + '">'
                  + '<span class="fw-semibold text-truncate">' + m.name + '</span>'
                  + '<i class="bi bi-chevron-right text-muted small" style="font-size: 0.7rem;"></i>'
                  + '</button>';
        });

        if (!html) {
            html = '<div class="p-2 text-muted small text-center">' + escapeHtml(scriptText('NoMerchantFound')) + '</div>';
        }

        listEl.innerHTML = html;
        listEl.style.display = 'block';

        listEl.querySelectorAll('.btn-create-merchant-item').forEach(function (btn) {
            btn.addEventListener('click', function (e) {
                e.preventDefault();
                e.stopPropagation();
                var name = this.getAttribute('data-name');
                idInput.value = '';
                newNameInput.value = name;
                searchInput.value = name;
                hideList();
            });
        });

        listEl.querySelectorAll('.btn-select-merchant-item').forEach(function (btn) {
            btn.addEventListener('click', function (e) {
                e.preventDefault();
                e.stopPropagation();
                var id = this.getAttribute('data-id');
                var name = this.getAttribute('data-name');
                var catId = this.getAttribute('data-cat-id');
                idInput.value = id;
                newNameInput.value = '';
                searchInput.value = name;
                hideList();
                if (catId && !document.getElementById('qrTargetCategoryId').value) {
                    document.getElementById('qrTargetCategoryId').value = catId;
                }
            });
        });
    }

    function hideList() {
        listEl.style.display = 'none';
    }

    searchInput.addEventListener('input', function () {
        var val = this.value.trim();
        var exact = availableMerchants.find(function (m) {
            return m.name.toLowerCase() === val.toLowerCase();
        });
        if (exact) {
            idInput.value = exact.id;
            newNameInput.value = '';
        } else if (val) {
            idInput.value = '';
            newNameInput.value = val;
        } else {
            idInput.value = '';
            newNameInput.value = '';
        }
        renderList(this.value);
    });

    searchInput.addEventListener('focus', function () {
        renderList(this.value);
    });

    if (clearBtn) {
        clearBtn.addEventListener('click', function (e) {
            e.preventDefault();
            idInput.value = '';
            newNameInput.value = '';
            searchInput.value = '';
            hideList();
        });
    }

    document.addEventListener('click', function (e) {
        if (container && !container.contains(e.target)) {
            hideList();
        }
    });

    qrMerchantCombobox = {
        setValue: function (id, name) {
            idInput.value = id || '';
            newNameInput.value = '';
            searchInput.value = name || '';
            hideList();
        },
        clear: function () {
            idInput.value = '';
            newNameInput.value = '';
            searchInput.value = '';
            hideList();
        }
    };
    return qrMerchantCombobox;
}

// Ordre de l'énumération serveur QuickRuleMatchType, sérialisée en nombre.
var quickRuleMatchTypes = ['contains', 'startsWith', 'endsWith', 'exact', 'regex'];
var quickRuleSourceTxId = null;
var quickRuleMatches = [];

function setQuickModalMode(modalEl, isEdit, titleId, subtitleId, submitLabelId) {
    document.getElementById(titleId).textContent = isEdit ? modalEl.dataset.titleEdit : modalEl.dataset.titleNew;
    document.getElementById(subtitleId).textContent = isEdit ? modalEl.dataset.subtitleEdit : modalEl.dataset.subtitleNew;
    if (submitLabelId) {
        document.getElementById(submitLabelId).textContent = isEdit ? modalEl.dataset.submitEdit : modalEl.dataset.submitNew;
    }
}

function fillMatchSelector(selectorId, selectId, items) {
    var select = document.getElementById(selectId);
    while (select.options.length > 1) select.remove(1);
    items.forEach(function (item) {
        var option = document.createElement('option');
        option.value = item.id;
        option.textContent = item.name;
        select.appendChild(option);
    });
    select.value = items.length > 0 ? items[0].id : '';
    document.getElementById(selectorId).classList.toggle('d-none', items.length === 0);
}

// Une opération déjà couverte ouvre la règle qui la catégorise, en modification ;
// « Nouvelle règle » dans la liste revient au formulaire pré-rempli depuis l'opération.
function openQuickRuleModal(txId) {
    var row = document.getElementById('tx-row-' + txId);
    if (!row) return;

    quickRuleSourceTxId = txId;
    quickRuleMatches = [];
    fillMatchSelector('qrRuleSelector', 'qrRuleSelect', []);
    fillQuickRuleFromTransaction(row);

    var modalEl = document.getElementById('quickRuleModal');
    bsQuickRuleModalInstance = bootstrap.Modal.getInstance(modalEl) || new bootstrap.Modal(modalEl);
    bsQuickRuleModalInstance.show();

    if (Number.parseInt(row.dataset.ruleCount || '0', 10) === 0) return;

    fetch(window.location.pathname + '?handler=MatchingRules&transactionId=' + encodeURIComponent(txId), {
        headers: { 'Accept': 'application/json', 'X-Requested-With': 'XMLHttpRequest' }
    })
    .then(function (res) {
        if (!res.ok) throw new Error('Erreur HTTP ' + res.status);
        return res.json();
    })
    .then(function (rules) {
        if (quickRuleSourceTxId !== txId || !rules || rules.length === 0) return;
        quickRuleMatches = rules;
        fillMatchSelector('qrRuleSelector', 'qrRuleSelect', rules);
        fillQuickRuleFromRule(rules[0]);
    })
    .catch(function (err) {
        // La modale reste utilisable en création : seule la modification de la règle existante est indisponible.
        console.error(err);
    });
}

function onQuickRuleSelectionChange() {
    var ruleId = document.getElementById('qrRuleSelect').value;
    var rule = quickRuleMatches.find(function (r) { return r.id === ruleId; });
    if (rule) {
        fillQuickRuleFromRule(rule);
        return;
    }
    var row = document.getElementById('tx-row-' + quickRuleSourceTxId);
    if (row) fillQuickRuleFromTransaction(row);
}

function fillQuickRuleFromRule(rule) {
    document.getElementById('qrRuleId').value = rule.id;
    document.getElementById('qrRuleName').value = rule.name;
    document.getElementById('qrPriority').value = String(rule.priority);
    document.getElementById('qrMatchType').value = typeof rule.matchType === 'number'
        ? quickRuleMatchTypes[rule.matchType]
        : String(rule.matchType).charAt(0).toLowerCase() + String(rule.matchType).slice(1);
    document.getElementById('qrKeyword').value = rule.keyword;
    document.getElementById('qrTargetCategoryId').value = rule.targetCategoryId;
    document.getElementById('qrTargetBankAccountId').value = rule.targetBankAccountId || '';
    var cb = initQrMerchantCombobox();
    if (cb) cb.setValue(rule.targetMerchantId || '', rule.targetMerchantName || '');
    document.getElementById('qrShiftToNextMonth').checked = !!rule.shiftToNextMonth;
    document.getElementById('qrApplyImmediately').checked = true;
    document.getElementById('qrOverwriteExisting').checked = false;
    updateQuickRulePattern();
    setQuickModalMode(document.getElementById('quickRuleModal'), true, 'qrModalTitle', 'qrModalSubtitle', 'qrSubmitLabel');
}

function fillQuickRuleFromTransaction(row) {
    document.getElementById('qrRuleId').value = '';
    setQuickModalMode(document.getElementById('quickRuleModal'), false, 'qrModalTitle', 'qrModalSubtitle', 'qrSubmitLabel');

    var label = row.dataset.label || '';
    var rawLabel = row.dataset.rawLabel || '';
    var amount = row.dataset.amount || '';
    var type = row.dataset.type || 'Debit';
    var catId = row.dataset.catId || '';
    var accountId = row.dataset.accountId || '';

    document.getElementById('qrSourceLabel').textContent = label;
    document.getElementById('qrSourceAmount').textContent = (type === 'Credit' ? '+' : '-') + amount;
    document.getElementById('qrSourceAmount').className = 'fw-bold ' + (type === 'Credit' ? 'text-success' : 'text-danger');

    var rawEl = document.getElementById('qrSourceRawLabel');
    if (rawLabel && rawLabel !== label) {
        rawEl.textContent = scriptText('RawLabel', [rawLabel]);
        rawEl.style.display = 'block';
    } else {
        rawEl.style.display = 'none';
    }

    document.getElementById('qrTargetBankAccountId').value = accountId || '';
    document.getElementById('qrRuleName').value = label;
    document.getElementById('qrKeyword').value = label;
    document.getElementById('qrMatchType').value = 'contains';
    document.getElementById('qrPriority').value = '10';
    document.getElementById('qrTargetCategoryId').value = catId;

    var cb = initQrMerchantCombobox();
    if (cb) {
        var mId = row.dataset.merchantId || '';
        var mName = row.dataset.merchantName || '';
        cb.setValue(mId, mName);
    }

    document.getElementById('qrShiftToNextMonth').checked = false;
    document.getElementById('qrApplyImmediately').checked = true;
    document.getElementById('qrOverwriteExisting').checked = false;

    // Alerte sur les règles existantes
    var ruleCount = Number.parseInt(row.dataset.ruleCount || '0', 10);
    var ruleFirst = row.dataset.ruleFirst || '';
    var ruleAll = row.dataset.ruleAll || '';
    var alertEl = document.getElementById('qrExistingRuleAlert');
    var alertText = document.getElementById('qrExistingRuleText');
    var alertIcon = document.getElementById('qrExistingRuleIcon');

    if (alertEl && alertText) {
        if (ruleCount === 0) {
            alertEl.className = 'alert alert-light py-2 px-3 small mb-3 border rounded-3 text-muted';
            alertIcon.className = 'bi bi-info-circle text-muted fs-6';
            alertText.textContent = scriptText('RuleNoneMatches');
            alertEl.classList.remove('d-none');
        } else if (ruleCount === 1) {
            alertEl.className = 'alert alert-success py-2 px-3 small mb-3 border-0 rounded-3 text-success';
            alertIcon.className = 'bi bi-check-circle-fill text-success fs-6';
            alertText.innerHTML = '<strong>' + escapeHtml(scriptText('RuleOneMatchesTitle')) + '</strong> ' + escapeHtml(scriptText('RuleOneMatchesDetail', [ruleFirst]));
            alertEl.classList.remove('d-none');
        } else {
            alertEl.className = 'alert alert-warning py-2 px-3 small mb-3 border-0 rounded-3 text-dark';
            alertIcon.className = 'bi bi-exclamation-triangle-fill text-warning fs-6';
            alertText.innerHTML = '<strong>' + escapeHtml(scriptText('RuleManyMatchesTitle', [ruleCount])) + '</strong> (' + escapeHtml(ruleAll) + ')<br>' + escapeHtml(scriptText('RuleManyMatchesPriority', [ruleFirst]));
            alertEl.classList.remove('d-none');
        }
    }

    updateQuickRulePattern();
}

function submitQuickRule(event) {
    event.preventDefault();
    var name = document.getElementById('qrRuleName').value.trim();
    var catId = document.getElementById('qrTargetCategoryId').value;
    var keyword = document.getElementById('qrKeyword').value.trim();
    var matchType = document.getElementById('qrMatchType').value;
    var pattern = convertKeywordToRegex(keyword, matchType);

    if (!name) {
        alert(scriptText('RuleNameRequired'));
        return;
    }
    if (!keyword) {
        alert(scriptText('RuleKeywordRequired'));
        return;
    }
    if (!catId) {
        alert(scriptText('RuleCategoryRequired'));
        return;
    }

    var btn = document.getElementById('btnSubmitQuickRule');
    var originalText = btn.innerHTML;
    btn.disabled = true;
    btn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span> ' + escapeHtml(scriptText('Creating'));

    var qrMerchantVal = document.getElementById('qrTargetMerchantId') ? document.getElementById('qrTargetMerchantId').value : null;
    var qrNewMerchant = document.getElementById('qrNewMerchantName') ? document.getElementById('qrNewMerchantName').value : null;
    var ruleId = document.getElementById('qrRuleId').value || null;
    var payload = {
        RuleId: ruleId,
        Name: name,
        Pattern: pattern,
        TargetCategoryId: catId,
        TargetMerchantId: qrMerchantVal || null,
        NewMerchantName: qrNewMerchant || null,
        TargetBankAccountId: document.getElementById('qrTargetBankAccountId').value || null,
        Priority: Number.parseInt(document.getElementById('qrPriority').value, 10) || 10,
        ShiftToNextMonth: document.getElementById('qrShiftToNextMonth').checked,
        ApplyImmediately: document.getElementById('qrApplyImmediately').checked,
        OverwriteExisting: document.getElementById('qrOverwriteExisting').checked
    };

    var token = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';

    fetch(window.location.pathname + '?handler=' + (ruleId ? 'UpdateRuleFromTransaction' : 'CreateRuleFromTransaction'), {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': token,
            'X-Requested-With': 'XMLHttpRequest'
        },
        body: JSON.stringify(payload)
    })
    .then(function(res) {
        if (!res.ok) throw new Error('Erreur HTTP ' + res.status);
        return res.json();
    })
    .then(function(data) {
        btn.disabled = false;
        btn.innerHTML = originalText;
        if (data.success) {
            if (bsQuickRuleModalInstance) bsQuickRuleModalInstance.hide();
            var msg = scriptText(ruleId ? 'RuleUpdated' : 'RuleCreated', [data.ruleName]);
            if (ruleId) {
                // Le nom, la couleur et l'info-bulle de l'éclair dépendent de la règle : la page est rechargée pour les recalculer.
                if (data.appliedCount > 0) msg += '\n' + scriptText('RuleRecategorized', [data.appliedCount]);
                alert(msg);
                window.location.reload();
            } else if (data.appliedCount > 0) {
                msg += '\n' + scriptText('RuleAppliedReload', [data.appliedCount]);
                alert(msg);
                window.location.reload();
            } else {
                msg += '\n' + scriptText('RuleAppliedNone');
                alert(msg);
            }
        } else {
            alert(scriptText('RuleSaveError'));
        }
    })
    .catch(function(err) {
        btn.disabled = false;
        btn.innerHTML = originalText;
        console.error(err);
        alert(scriptText('NetworkError'));
    });
}

function toggleAmountMaxInput() {
    var op = document.getElementById('amountOperatorSelect')?.value;
    var maxCol = document.getElementById('amountMaxCol');
    if (maxCol) {
        if (op === 'between') {
            maxCol.classList.remove('d-none');
        } else {
            maxCol.classList.add('d-none');
        }
    }
}

var bsQuickRecurringModalInstance = null;
var currentQuickRecurringTxId = null;

var quickRecurringMatches = [];

// Même principe que la règle rapide : une opération déjà rattachée ouvre sa charge en modification.
function openQuickRecurringModal(txId) {
    var row = document.getElementById('tx-row-' + txId);
    if (!row) return;

    currentQuickRecurringTxId = txId;
    quickRecurringMatches = [];
    fillMatchSelector('qrecSelector', 'qrecSelect', []);
    fillQuickRecurringFromTransaction(row);

    var modalEl = document.getElementById('quickRecurringModal');
    bsQuickRecurringModalInstance = bootstrap.Modal.getInstance(modalEl) || new bootstrap.Modal(modalEl);
    bsQuickRecurringModalInstance.show();

    if (Number.parseInt(row.dataset.recCount || '0', 10) === 0) return;

    fetch(window.location.pathname + '?handler=MatchingRecurring&transactionId=' + encodeURIComponent(txId), {
        headers: { 'Accept': 'application/json', 'X-Requested-With': 'XMLHttpRequest' }
    })
    .then(function (res) {
        if (!res.ok) throw new Error('Erreur HTTP ' + res.status);
        return res.json();
    })
    .then(function (expenses) {
        if (currentQuickRecurringTxId !== txId || !expenses || expenses.length === 0) return;
        quickRecurringMatches = expenses;
        fillMatchSelector('qrecSelector', 'qrecSelect', expenses);
        fillQuickRecurringFromExpense(expenses[0]);
    })
    .catch(function (err) {
        // La modale reste utilisable en création : seule la modification de la charge existante est indisponible.
        console.error(err);
    });
}

function onQuickRecurringSelectionChange() {
    var expenseId = document.getElementById('qrecSelect').value;
    var expense = quickRecurringMatches.find(function (e) { return e.id === expenseId; });
    if (expense) {
        fillQuickRecurringFromExpense(expense);
        return;
    }
    var row = document.getElementById('tx-row-' + currentQuickRecurringTxId);
    if (row) fillQuickRecurringFromTransaction(row);
}

// Le serveur envoie 0.1 alors que les options valent "0.10" : la comparaison se fait sur le nombre,
// et une tolérance saisie ailleurs (ex. 15 %) est ajoutée à la liste pour ne pas être perdue à l'enregistrement.
function selectQuickRecurringTolerance(value) {
    var select = document.getElementById('qrecTolerance');
    var tolerance = Number(value);
    if (Number.isNaN(tolerance)) { select.value = '0.05'; return; }
    var match = Array.from(select.options).find(function (o) { return Number(o.value) === tolerance; });
    if (!match) {
        match = new Option('± ' + Math.round(tolerance * 1000) / 10 + '%', String(tolerance));
        select.add(match);
    }
    select.value = match.value;
}

function fillQuickRecurringFromExpense(expense) {
    document.getElementById('qrecExpenseId').value = expense.id;
    document.getElementById('qrecName').value = expense.name;
    document.getElementById('qrecPattern').value = expense.pattern;
    document.getElementById('qrecAmount').value = Number(expense.expectedAmount).toFixed(2);
    document.getElementById('qrecDay').value = expense.expectedDayOfMonth || '';
    document.getElementById('qrecFrequency').value = String(expense.frequency);
    selectQuickRecurringTolerance(expense.amountTolerancePercentage);
    document.getElementById('qrecCategory').value = expense.targetCategoryId || '';
    document.getElementById('qrecAccount').value = expense.targetBankAccountId || '';
    document.getElementById('qrecNotes').value = expense.notes || '';
    setQuickModalMode(document.getElementById('quickRecurringModal'), true, 'qrecModalTitle', 'qrecModalSubtitle', null);
}

function fillQuickRecurringFromTransaction(row) {
    document.getElementById('qrecExpenseId').value = '';
    setQuickModalMode(document.getElementById('quickRecurringModal'), false, 'qrecModalTitle', 'qrecModalSubtitle', null);

    var label = row.dataset.label || '';
    var rawLabel = row.dataset.rawLabel || '';
    var amountStr = row.dataset.amount || '';
    var amountRaw = Number.parseFloat(row.dataset.amountRaw || '0');
    var day = Number.parseInt(row.dataset.day || '', 10) || null;
    var catId = row.dataset.catId || '';
    var accountId = row.dataset.accountId || '';

    // Remplir la section d'origine
    document.getElementById('qrecSourceLabel').textContent = label;
    document.getElementById('qrecSourceAmount').textContent = amountStr;

    var rawEl = document.getElementById('qrecSourceRawLabel');
    if (rawLabel && rawLabel !== label) {
        rawEl.textContent = scriptText('RawLabel', [rawLabel]);
        rawEl.style.display = 'block';
    } else {
        rawEl.style.display = 'none';
    }

    // Nettoyage intelligent du libellé pour extraire le marchand (ex: "PRLV SEPA NETFLIX COM" -> "NETFLIX")
    var cleanedPattern = cleanTransactionLabelJs(label, rawLabel);
    var suggestedName = formatSuggestedNameJs(cleanedPattern);

    document.getElementById('qrecName').value = suggestedName || label;
    document.getElementById('qrecPattern').value = cleanedPattern || label;
    document.getElementById('qrecAmount').value = amountRaw > 0 ? amountRaw.toFixed(2) : '';
    document.getElementById('qrecDay').value = day || '';
    document.getElementById('qrecFrequency').value = '1';
    document.getElementById('qrecTolerance').value = '0.05';
    document.getElementById('qrecCategory').value = catId;
    document.getElementById('qrecAccount').value = accountId;
    document.getElementById('qrecNotes').value = '';
}

function cleanTransactionLabelJs(label, rawLabel) {
    var target = label || rawLabel || '';
    if (!target) return '';
    var text = target.toUpperCase();
    text = text.replace(/^(PRLV|PRELEVEMENT|PRLV SEPA|VIR|VIREMENT|VIR SEPA|PAIEMENT PAR CARTE|CARTE|CB|COTIS|COTISATION)\s+/g, ' ');
    text = text.replace(/^(DE|DU|POUR)\s+/g, ' ');
    text = text.replace(/\b\d{1,2}[\/\.\-]\d{1,2}([\/\.\-]\d{2,4})?\b/g, ' ');
    text = text.replace(/\b\d{4,}\b/g, ' ');
    text = text.replace(/\b(FACTURE|REF|EMETTEUR|MANDAT|ID|NUM|NO)\b/g, ' ');
    text = text.replace(/[_\*#:\(\)\[\]]/g, ' ');
    text = text.replace(/\s+/g, ' ').trim();

    var words = text.split(' ').filter(function(w){ return w.length > 0; });
    if (words.length === 0) return '';
    if (words.length >= 2) return words[0] + ' ' + words[1];
    return words[0];
}

function formatSuggestedNameJs(pattern) {
    if (!pattern) return '';
    var parts = pattern.toLowerCase().split(' ').filter(function(p){ return p.length > 0; });
    for (var i = 0; i < parts.length; i++) {
        if (parts[i].length > 0) {
            parts[i] = parts[i].charAt(0).toUpperCase() + parts[i].slice(1);
        }
    }
    return parts.join(' ');
}

// Ajoute la charge enregistrée aux correspondances de la ligne ; le menu « ⋯ » l'affiche à sa prochaine ouverture.
function recordRecurringMatchOnRow(txId, newExpenseName) {
    var row = document.getElementById('tx-row-' + txId);
    if (!row) return;

    var names = readNames(row.dataset.recNames);
    if (!names.includes(newExpenseName)) {
        names.push(newExpenseName);
    }
    row.dataset.recCount = names.length;
    row.dataset.recNames = JSON.stringify(names);
}

function submitQuickRecurring(event) {
    event.preventDefault();
    var name = document.getElementById('qrecName').value.trim();
    var pattern = document.getElementById('qrecPattern').value.trim();
    var amount = Number.parseFloat(document.getElementById('qrecAmount').value);
    var day = Number.parseInt(document.getElementById('qrecDay').value, 10) || null;
    var freq = Number.parseInt(document.getElementById('qrecFrequency').value, 10) || 1;
    var tolerance = Number.parseFloat(document.getElementById('qrecTolerance').value);
    if (Number.isNaN(tolerance)) tolerance = 0.05;
    var catId = document.getElementById('qrecCategory').value || null;
    var accountId = document.getElementById('qrecAccount').value || null;
    var notes = document.getElementById('qrecNotes').value.trim() || null;

    if (!name) {
        alert(scriptText('RecurringNameRequired'));
        return;
    }
    if (!pattern) {
        alert(scriptText('RecurringPatternRequired'));
        return;
    }
    if (!amount || amount <= 0) {
        alert(scriptText('RecurringAmountRequired'));
        return;
    }

    var btn = document.getElementById('btnSubmitQuickRecurring');
    var originalText = btn.innerHTML;
    btn.disabled = true;
    btn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span> ' + escapeHtml(scriptText('Saving'));

    var expenseId = document.getElementById('qrecExpenseId').value || null;
    var payload = {
        ExpenseId: expenseId,
        Name: name,
        Pattern: pattern,
        ExpectedAmount: amount,
        ExpectedDayOfMonth: day,
        Frequency: freq,
        AmountTolerancePercentage: tolerance,
        TargetCategoryId: catId,
        TargetBankAccountId: accountId,
        Notes: notes
    };

    var token = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';

    fetch(window.location.pathname + '?handler=' + (expenseId ? 'UpdateRecurringFromTransaction' : 'CreateRecurringFromTransaction'), {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': token,
            'X-Requested-With': 'XMLHttpRequest'
        },
        body: JSON.stringify(payload)
    })
    .then(function(res) {
        if (!res.ok) throw new Error('Erreur HTTP ' + res.status);
        return res.json();
    })
    .then(function(data) {
        btn.disabled = false;
        btn.innerHTML = originalText;
        if (data.success) {
            if (bsQuickRecurringModalInstance) bsQuickRecurringModalInstance.hide();

            if (expenseId) {
                // Une charge modifiée peut cesser de correspondre à l'opération : la page est rechargée pour recalculer les correspondances de la ligne.
                alert(scriptText('RecurringUpdated', [data.expenseName]));
                window.location.reload();
                return;
            }

            // Mise à jour visuelle immédiate du bouton de l'opération
            if (currentQuickRecurringTxId) {
                recordRecurringMatchOnRow(currentQuickRecurringTxId, data.expenseName);
            }

            alert(scriptText('RecurringCreated', [data.expenseName]));
        } else {
            alert(scriptText('RecurringSaveError'));
        }
    })
    .catch(function(err) {
        btn.disabled = false;
        btn.innerHTML = originalText;
        console.error(err);
        alert(scriptText('NetworkError'));
    });
}


var splitCategoryOptionsHtml = transactionOperationsConfig.splitCategoryOptionsHtml;

var splitMerchantOptionsHtml = '<option value="">-- ' + transactionOperationsConfig.strings.noMerchant.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;') + ' --</option>' +
    availableMerchants.map(function(m) {
        return '<option value="' + m.id + '">' + m.name.replace(/</g, '&lt;').replace(/>/g, '&gt;') + '</option>';
    }).join('');

var bsSplitModalInstance = null;
var currentSplitTotalAmount = 0;
var currentSplitTxId = null;
var splitCurrencySymbol = '€';

// Même règle que les montants rendus par le serveur : la culture de la page fixe les séparateurs et la place du symbole,
// le symbole reste celui du compte et les centimes sont toujours affichés. EUR ne sert qu'à obtenir ce modèle :
// le code du compte n'est pas transmis à Intl, qui afficherait « $US » ou refuserait un code mal formé.
function formatSplitCurrency(amount) {
    var culture = transactionOperationsConfig.numberCulture || undefined;
    var parts = new Intl.NumberFormat(culture, { style: 'currency', currency: 'EUR', minimumFractionDigits: 2, maximumFractionDigits: 2 }).formatToParts(amount || 0);
    return parts.map(function (part) { return part.type === 'currency' ? splitCurrencySymbol : part.value; }).join('');
}

function openSplitModal(txId) {
    currentSplitTxId = txId;
    document.getElementById('splitModalTxId').value = txId;
    var container = document.getElementById('splitLinesContainer');
    container.innerHTML = '<tr><td colspan="5" class="text-center py-3 text-muted"><span class="spinner-border spinner-border-sm me-1"></span> ' + escapeHtml(scriptText('Loading')) + '</td></tr>';

    var modalEl = document.getElementById('splitTransactionModal');
    bsSplitModalInstance = bootstrap.Modal.getInstance(modalEl) || new bootstrap.Modal(modalEl);
    bsSplitModalInstance.show();

    var baseUrl = window.location.pathname;
    fetch(baseUrl + '?handler=TransactionSplits&transactionId=' + encodeURIComponent(txId), {
        headers: { 'X-Requested-With': 'XMLHttpRequest' }
    })
    .then(function(res) {
        if (!res.ok) throw new Error('Erreur HTTP ' + res.status);
        return res.json();
    })
    .then(function(data) {
        if (!data.success) {
            alert(data.message || scriptText('OperationLoadError'));
            bsSplitModalInstance.hide();
            return;
        }

        currentSplitTotalAmount = data.totalAmount;
        if (data.currencySymbol) splitCurrencySymbol = data.currencySymbol;
        var thCur = document.getElementById('splitModalThCurrency');
        if (thCur) thCur.textContent = splitCurrencySymbol;

        document.getElementById('splitModalTxLabel').textContent = data.label;
        document.getElementById('splitModalTxDate').textContent = data.date ? data.date.substring(0, 10) : '';
        var typeSign = (data.type === 1 || data.type === 'Credit' ? '+' : '-');
        document.getElementById('splitModalTxTotalAmount').textContent = typeSign + formatSplitCurrency(data.totalAmount);
        document.getElementById('splitModalTxTotalAmount').className = 'fs-5 fw-bold ' + (data.type === 1 || data.type === 'Credit' ? 'text-success' : 'text-dark');

        var btnDelete = document.getElementById('btnDeleteSplits');
        if (btnDelete) {
            btnDelete.style.display = data.isSplit ? 'inline-block' : 'none';
        }

        container.innerHTML = '';
        if (data.splits && data.splits.length > 0) {
            data.splits.forEach(function(s) {
                addSplitLine(s.amount, s.categoryId, s.merchantId, s.notes);
            });
        } else {
            var half1 = Math.round((data.totalAmount / 2) * 100) / 100;
            var half2 = Math.round((data.totalAmount - half1) * 100) / 100;
            var row = document.getElementById('tx-row-' + txId);
            var initialCatId = row ? (row.dataset.catId || '') : '';
            var initialMerchId = row ? (row.dataset.merchantId || '') : '';
            addSplitLine(half1, initialCatId, initialMerchId, '');
            addSplitLine(half2, '', '', '');
        }

        recalculateSplitBalance();
    })
    .catch(function(err) {
        console.error(err);
        alert(scriptText('OperationLoadError'));
        bsSplitModalInstance.hide();
    });
}

var strSplitRemove = transactionOperationsConfig.strings.splitRemove;

function addSplitLine(amount, categoryId, merchantId, notes) {
    var container = document.getElementById('splitLinesContainer');
    var tr = document.createElement('tr');
    tr.className = 'split-line-row';

    var valAmount = amount !== undefined && amount !== null ? Number.parseFloat(amount).toFixed(2) : '';
    var valNotes = notes ? notes.replace(/"/g, '&quot;') : '';

    tr.innerHTML = '<td>' +
        '<input type="number" step="0.01" min="0.01" class="form-control form-control-sm split-line-amount text-end fw-semibold" value="' + valAmount + '" oninput="recalculateSplitBalance()" placeholder="0.00" required />' +
        '</td>' +
        '<td>' +
        '<select class="form-select form-select-sm split-line-category">' + splitCategoryOptionsHtml + '</select>' +
        '</td>' +
        '<td>' +
        '<select class="form-select form-select-sm split-line-merchant">' + splitMerchantOptionsHtml + '</select>' +
        '</td>' +
        '<td>' +
        '<input type="text" class="form-control form-control-sm split-line-notes" placeholder="Note (optionnelle)..." value="' + valNotes + '" />' +
        '</td>' +
        '<td class="text-center">' +
        '<button type="button" class="btn btn-outline-danger btn-sm p-1" onclick="removeSplitLine(this)" title="' + strSplitRemove + '">' +
        '<i class="bi bi-trash"></i>' +
        '</button>' +
        '</td>';

    container.appendChild(tr);

    if (categoryId) {
        tr.querySelector('.split-line-category').value = categoryId;
    }
    if (merchantId) {
        tr.querySelector('.split-line-merchant').value = merchantId;
    }

    recalculateSplitBalance();
}

function removeSplitLine(btn) {
    var rows = document.querySelectorAll('.split-line-row');
    if (rows.length <= 2) {
        alert(transactionOperationsConfig.strings.splitMinPartsError);
        return;
    }
    btn.closest('tr').remove();
    recalculateSplitBalance();
}

function recalculateSplitBalance() {
    var rows = document.querySelectorAll('.split-line-row');
    var allocated = 0;
    rows.forEach(function(row) {
        var amtInput = row.querySelector('.split-line-amount');
        var val = Number.parseFloat(amtInput?.value) || 0;
        allocated += val;
    });

    allocated = Math.round(allocated * 100) / 100;
    var remaining = Math.round((currentSplitTotalAmount - allocated) * 100) / 100;

    var allocEl = document.getElementById('splitModalAllocatedAmount');
    if (allocEl) allocEl.textContent = formatSplitCurrency(allocated);

    var remBadge = document.getElementById('splitModalRemainingBadge');
    var alertEl = document.getElementById('splitBalanceAlert');
    var saveBtn = document.getElementById('btnSaveSplits');

    var isBalanced = Math.abs(remaining) < 0.005 && rows.length >= 2;

    if (remBadge) {
        if (Math.abs(remaining) < 0.005) {
            remBadge.className = 'badge bg-success text-white px-2 py-1 fs-6';
            remBadge.textContent = scriptText('SplitBalanced', [formatSplitCurrency(0)]);
        } else if (remaining > 0) {
            remBadge.className = 'badge bg-warning text-dark px-2 py-1 fs-6';
            remBadge.textContent = scriptText('SplitRemaining', [formatSplitCurrency(remaining)]);
        } else {
            remBadge.className = 'badge bg-danger text-white px-2 py-1 fs-6';
            remBadge.textContent = scriptText('SplitExceeded', [formatSplitCurrency(remaining)]);
        }
    }

    if (alertEl) {
        alertEl.style.display = isBalanced ? 'none' : 'block';
    }

    if (saveBtn) {
        saveBtn.disabled = !isBalanced;
    }
}

function saveSplits() {
    var rows = document.querySelectorAll('.split-line-row');
    if (rows.length < 2) {
        alert(transactionOperationsConfig.strings.splitMinPartsError);
        return;
    }

    var splits = [];
    var total = 0;
    var hasInvalidAmount = false;

    rows.forEach(function(r) {
        var amt = Number.parseFloat(r.querySelector('.split-line-amount')?.value);
        if (!amt || amt <= 0) {
            hasInvalidAmount = true;
        }
        var catVal = r.querySelector('.split-line-category')?.value || null;
        var merchVal = r.querySelector('.split-line-merchant')?.value || null;
        var noteVal = r.querySelector('.split-line-notes')?.value?.trim() || null;

        total += amt || 0;
        splits.push({
            amount: amt,
            categoryId: catVal ? catVal : null,
            merchantId: merchVal ? merchVal : null,
            notes: noteVal
        });
    });

    if (hasInvalidAmount) {
        alert(scriptText('SplitPartPositive'));
        return;
    }

    total = Math.round(total * 100) / 100;
    if (Math.abs(total - currentSplitTotalAmount) > 0.01) {
        alert(transactionOperationsConfig.strings.splitBalanceError);
        return;
    }

    var saveBtn = document.getElementById('btnSaveSplits');
    var origText = saveBtn.innerHTML;
    saveBtn.disabled = true;
    saveBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span> ' + escapeHtml(scriptText('Saving'));

    try {
        var token = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
        var baseUrl = window.location.pathname;
        fetch(baseUrl + '?handler=SaveTransactionSplits', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': token,
                'X-Requested-With': 'XMLHttpRequest'
            },
            body: JSON.stringify({
                transactionId: currentSplitTxId,
                splits: splits
            })
        })
        .then(function(res) {
            if (!res.ok) {
                return res.json().then(function(errData) {
                    throw new Error(errData.message || ('Erreur HTTP ' + res.status));
                }).catch(function(jsonErr) {
                    if (jsonErr && jsonErr.message && !jsonErr.message.startsWith('Erreur HTTP')) {
                        throw jsonErr;
                    }
                    throw new Error('Erreur HTTP ' + res.status);
                });
            }
            return res.json();
        })
        .then(function(data) {
            saveBtn.disabled = false;
            saveBtn.innerHTML = origText;
            if (data.success) {
                bsSplitModalInstance.hide();
                window.location.reload();
            } else {
                alert(data.message || scriptText('SplitSaveError'));
            }
        })
        .catch(function(err) {
            saveBtn.disabled = false;
            saveBtn.innerHTML = origText;
            console.error(err);
            alert(err.message || scriptText('SplitSaveError'));
        });
    } catch (err) {
        saveBtn.disabled = false;
        saveBtn.innerHTML = origText;
        console.error(err);
        alert(err.message || scriptText('SplitSaveError'));
    }
}

function removeSplits() {
    if (!confirm(scriptText('SplitUndoConfirm'))) {
        return;
    }

    var btnDelete = document.getElementById('btnDeleteSplits');
    btnDelete.disabled = true;

    var token = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
    var formData = new FormData();
    formData.append('transactionId', currentSplitTxId);

    var baseUrl = window.location.pathname;
    fetch(baseUrl + '?handler=RemoveTransactionSplits', {
        method: 'POST',
        headers: {
            'RequestVerificationToken': token,
            'X-Requested-With': 'XMLHttpRequest'
        },
        body: formData
    })
    .then(function(res) {
        if (!res.ok) throw new Error('Erreur HTTP ' + res.status);
        return res.json();
    })
    .then(function(data) {
        if (data.success) {
            bsSplitModalInstance.hide();
            window.location.reload();
        } else {
            btnDelete.disabled = false;
            alert(data.message || scriptText('SplitUndoError'));
        }
    })
    .catch(function(err) {
        btnDelete.disabled = false;
        console.error(err);
        alert(scriptText('NetworkError'));
    });
}

function changePageSize(size) {
    var url = new URL(window.location.href);
    url.searchParams.set('PageSize', size);
    url.searchParams.set('PageNumber', '1');
    window.location.href = url.toString();
}

// Initialisation du mode d'affichage et des colonnes personnalisables
document.addEventListener('DOMContentLoaded', function() {
    var savedMode = 'compact';
    try { savedMode = localStorage.getItem('tx_display_mode') || 'compact'; } catch(e){}
    setDisplayMode(savedMode);

    var tableColumnsKey = transactionOperationsConfig.tableColumnsKey;
    var serverConfigJson = transactionOperationsConfig.serverConfigJson;
    if (window.TableColumns) {
        window.TableColumns.init({
            tableId: 'transactionsTable',
            tableKey: tableColumnsKey,
            serverConfigJson: serverConfigJson,
            saveUrl: window.location.pathname + '?handler=SaveColumnsConfig'
        });
    }
});
