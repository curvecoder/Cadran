// Mémorise, pour l'onglet courant, la dernière vue d'opérations consultée (détail d'un compte ou liste « Opérations »)
// avec ses filtres, pour y revenir après un détour par les pages de référence (tiers, catégories, statuts...)
// sans refaire le parcours ni ressaisir les filtres. sessionStorage limite ce souvenir à l'onglet.
(function () {
    'use strict';

    const accountDetailsPath = '/Accounts/Details/';
    const returnContainer = document.querySelector('[data-operations-return]');
    // Le souvenir est rangé sous l'identifiant de l'utilisateur : après une déconnexion, une autre personne
    // dans le même onglet ne doit voir ni le nom ni les filtres des comptes du précédent.
    const owner = returnContainer ? (returnContainer.dataset.operationsOwner || '') : '';
    const storagePrefix = 'cadran.operations.' + owner + '.';
    const lastViewKey = storagePrefix + 'lastView';
    const accountQueryPrefix = storagePrefix + 'accountQuery.';

    function readStorage(key) {
        try {
            return sessionStorage.getItem(key);
        } catch (error) {
            // Stockage refusé par le navigateur (mode privé strict) : la page fonctionne, seul le retour mémorisé est perdu.
            console.warn('Retour vers les opérations indisponible :', error);
            return null;
        }
    }

    function writeStorage(key, value) {
        try {
            if (value === null) {
                sessionStorage.removeItem(key);
            } else {
                sessionStorage.setItem(key, value);
            }
        } catch (error) {
            // Même cas que readStorage : on renonce au souvenir sans bloquer la page.
            console.warn('Retour vers les opérations non mémorisé :', error);
        }
    }

    function readLastView() {
        const raw = readStorage(lastViewKey);
        if (!raw) return null;
        try {
            const view = JSON.parse(raw);
            const isLocalPath = view && typeof view.url === 'string' && view.url.startsWith('/') && !view.url.startsWith('//');
            return isLocalPath ? view : null;
        } catch (error) {
            // Valeur illisible (ancienne version du script) : elle est oubliée.
            console.warn('Retour vers les opérations illisible, ignoré :', error);
            writeStorage(lastViewKey, null);
            return null;
        }
    }

    function rememberCurrentView(marker) {
        const url = window.location.pathname + window.location.search;
        writeStorage(lastViewKey, JSON.stringify({ url: url, label: marker.dataset.operationsLabel || '' }));
        const accountId = (marker.dataset.accountId || '').toLowerCase();
        if (accountId) {
            writeStorage(accountQueryPrefix + accountId, window.location.search || null);
        }
    }

    function forgetOwnerViews() {
        try {
            Object.keys(sessionStorage)
                .filter(function (key) { return key.startsWith(storagePrefix); })
                .forEach(function (key) { sessionStorage.removeItem(key); });
        } catch (error) {
            // Même cas que readStorage ; les clés restent rangées sous cet utilisateur et ne sont donc pas montrées à un autre.
            console.warn('Retour vers les opérations non effacé :', error);
        }
    }

    function showReturnLink() {
        const container = returnContainer;
        const view = readLastView();
        if (!container || !view) return;

        const link = container.querySelector('a');
        const label = container.querySelector('[data-operations-return-label]');
        const template = container.dataset.labelTemplate || '{0}';
        link.href = view.url;
        label.textContent = template.replace('{0}', view.label);
        container.classList.remove('d-none');

        const dismiss = container.querySelector('[data-operations-return-dismiss]');
        if (dismiss) {
            dismiss.addEventListener('click', function () {
                writeStorage(lastViewKey, null);
                container.classList.add('d-none');
            });
        }
    }

    // Les liens nus vers un compte (liste des comptes, menus) reprennent ses derniers filtres.
    // Le lien vers la page courante est laissé tel quel : c'est lui qui sert à effacer les filtres.
    function restoreAccountFiltersOnLinks() {
        document.querySelectorAll('a[href^="' + accountDetailsPath + '"]').forEach(function (link) {
            const href = link.getAttribute('href');
            if (href.includes('?') || href.includes('#') || href.toLowerCase() === window.location.pathname.toLowerCase()) return;
            const accountId = href.substring(accountDetailsPath.length).toLowerCase();
            const query = readStorage(accountQueryPrefix + accountId);
            if (query && query.startsWith('?')) {
                link.setAttribute('href', href + query);
            }
        });
    }

    // Sans utilisateur connecté (connexion, déverrouillage, page d'erreur), rien n'est lu ni mémorisé.
    if (!owner) return;

    document.querySelectorAll('form[action="/Security/Logout"]').forEach(function (form) {
        form.addEventListener('submit', forgetOwnerViews);
    });

    const marker = document.querySelector('[data-operations-view]');
    if (marker) {
        rememberCurrentView(marker);
    } else {
        showReturnLink();
    }
    restoreAccountFiltersOnLinks();
})();
