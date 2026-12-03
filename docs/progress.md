# Progression — Fluxa (Cadran)
Mis à jour : 03/12/2026 (release `v1.6.1` publiée). Note condensée : le détail des lots passés est dans `git log` (commits `1c88870` à `645f18b`).

## État
- Release `v1.6.1` publiée le 03/12 (tag annoté sur `e9d11a8`, https://github.com/curvecoder/Cadran/releases/tag/v1.6.1, marquée latest), même procédure et mêmes contrôles que `v1.6.0` : `verify.ps1` PASSED sur l'arbre de `e9d11a8` (50 + 843 + 74 E2E), binaires `1.6.1+e9d11a8`, tar.gz `0/0` (169 entrées). Contenu : tailles des sauvegardes du lanceur traduites, copie Antigravity supprimée, captures `01-login-screen*` orphelines supprimées. Notes : `dist/release-notes-1.6.1.md` (ignoré par Git).
- Release `v1.6.0` publiée le 03/12 (tag annoté sur `bde1f13`, https://github.com/curvecoder/Cadran/releases/tag/v1.6.0, « Cadran v1.6.0 », marquée latest) : zip Windows, tar.gz Linux, `update-cadran.ps1`, `update-cadran.sh` (inchangés depuis 1.5.1), `SHA256SUMS.txt`. Même procédure que `v1.5.1` : `verify.ps1` PASSED sur `bde1f13` (42 + 843 + 74 E2E, Pester 28, bash 47), tag poussé avant `scripts/package-release.ps1 -Version 1.6.0` (lancé à la racine, avec `[Environment]::CurrentDirectory` positionné) pour que MinVer estampille les binaires `1.6.0+bde1f13`, puis `gh release create`. Contrôles : empreintes OK, tar.gz en `0/0` (169 entrées), `VERSION` = 1.6.0, aucun `*.db`, `appsettings.Development.json` ni `.sonar-token`, nouvelle icône et favicon dans les deux archives. Notes : `dist/release-notes-1.6.0.md` (ignoré par Git).
- Lot livré (03/12, publié en `v1.6.0`, commits `9e2c427` à `6be964e`) : nouvelle icône « Répartition » (anneau à trois segments sur carré clair).
  - Source vectorielle `assets/cadran-logo.svg` ; `.ico` (16 à 256 px), `favicon.ico` (16 à 48 px) et PNG 32/64/1024 rendus avec Pillow (aucun outil de conversion SVG sur la machine), même géométrie que le SVG.
  - Captures de la documentation régénérées : tests `DocumentationScreenshot*GeneratorTests` puis `scripts/refresh-doc-screenshots.ps1` (Web), `dotnet run --project Cadran.Launcher -- --screenshot en|fr` (lanceur, écrit directement dans `docs/images/screens`).
  - Correctif du lanceur : `RunAsyncSafe` exécutait toutes les actions (démarrage, arrêt, sauvegardes) par `Task.Run`, donc la `ListView` des sauvegardes était modifiée hors du thread d'interface (`NullReferenceException` à la destruction du formulaire). Les actions restent maintenant sur le thread d'interface.
  - Mode `--screenshot` : espace jetable `%TEMP%\cadran-launcher-screenshot` recréé à chaque exécution avec trois sauvegardes datées, `InMemoryLauncherConfigurationStore` (démarrage automatique coupé, `launcher.json` intact) ; capture identique d'une exécution à l'autre. L'en-tête affiche désormais « Serveur arrêté ».
  - `01-login-screen*.png`, produits par aucun test et cités par aucun document, ont été supprimés.
  - La copie des captures du lanceur vers un chemin Antigravity codé en dur a été supprimée avec `DocumentationScreenshotWriter` ; `Program` enregistre directement dans `docs/images/screens`. Le fond de l'onglet sélectionné varie selon la souris au moment de la capture : ne pas commiter ces seules différences.
  - Tailles des sauvegardes du lanceur traduites (`FileSizeFormatter`, clés `Backups.SizeBytes|SizeKilobytes|SizeMegabytes` dans les 4 langues) : « MB » en anglais, « Mo » en français.
- `main` (poussé sur `origin`) ; dernière release publiée `v1.5.1` (tag annoté sur `3bb396f`, https://github.com/curvecoder/Cadran/releases/tag/v1.5.1, titre « Cadran v1.5.1 » : zip Windows, tar.gz Linux, `update-cadran.ps1`, `update-cadran.sh`, `SHA256SUMS.txt`). Produite par `scripts/package-release.ps1 -Version 1.5.1` puis `gh release create` (pas `publish-github-release.ps1`, qui lit le jeton du gestionnaire d'identifiants Git), après `verify.ps1` PASSED sur `3bb396f` (38 + 843 + 74 E2E). Contrôles : empreintes OK, tar.gz en `0/0` (169 entrées), `VERSION` = 1.5.1, archives sans `*.db`, `appsettings.Development.json` ni `.sonar-token`. Releases précédentes : `v1.5.0` (tag sur `c2d607b`), `v1.4.0` (tag sur `e743df4`).
- `package-release.ps1` écrit `VERSION` par `[IO.File]::WriteAllText` avec un chemin relatif, résolu contre le dossier du processus et non celui de PowerShell : lancé depuis un autre dossier (worktree), il échoue sur `publish\Cadran-Linux\VERSION`. Contournement : `[Environment]::CurrentDirectory = (Get-Location).Path` avant l'appel ; correctif possible : chemin résolu par `Join-Path`.
- Lot livré (29/11) : scripts de mise à jour `scripts/update-cadran.ps1` (Windows : lanceur ou service NSSM) et `scripts/update-cadran.sh` (Linux : service `systemd` ou dossier), §3.4 du guide (4 langues).
  - Dernière release (ou `-Version`/`--version`) via l'API GitHub, contrôle `SHA256SUMS.txt` (BOM et CRLF de PowerShell 5.1 gérés), instantané dans `update-backups/` (3 gardés), redémarrage puis attente d'une réponse HTTP, retour à l'instantané sinon.
  - `package-release.ps1` écrit `VERSION` dans les deux archives, y copie le script et le joint à la release : effectif depuis `v1.5.0` ; une installation 1.4.0 récupère le script depuis `main` (URL dans le guide).
  - Tests : Pester `tests/scripts/update-cadran.Tests.ps1` (26, Pester 3.4) et bash `tests/scripts/update-cadran.tests.sh` (33, via WSL), étapes 5b/5c de `verify.ps1` (échoue sans distribution WSL). Essais réels sur l'archive v1.4.0 : lanceur Windows et service `systemd` WSL (mise à jour, déjà à jour, retour arrière), mode dossier Linux ; le mode service NSSM n'a pas été essayé.
- Correctif (29/11, publié en `v1.5.1`) : première mise à jour réelle sous Debian 12 (service `systemd` dans un conteneur LXC non privilégié) arrêtée sur `tar: Cannot change ownership to uid 197609` après `systemctl stop`, service resté arrêté.
  - Cause : le tar.gz construit sous Windows enregistrait les propriétaires Windows ; root les restaure par défaut, le conteneur ne peut pas les mapper, et `set -e` interrompait le script avant tout retour arrière.
  - `package-release.ps1` : tar.gz créé avec `--uid 0 --gid 0 --uname root --gname root` (bsdtar 3.8, vérifié `0/0` par `tar tvzf --numeric-owner`).
  - `update-cadran.sh` : extraction `--no-same-owner` (installation et instantané) ; un échec de l'instantané relance le service, un échec de l'extraction remet l'instantané, rétablit le propriétaire, relance ce qui tournait (en mode dossier : affiche la commande) puis sort en erreur.
  - `update-cadran.ps1` avait le même défaut (exception après `Stop-CadranInstallation` sans retour arrière) : extrait dans `Update-CadranInstallation`, blocs `finally` qui remettent l'instantané et relancent.
  - Tests : bash 47 (stubs `tar`, `curl`, `systemctl` autour de `main`), Pester 28. Guide §3.4 (4 langues) : étape 6 et consigne pour une installation bloquée par la 1.5.0 (relancer le script une fois la 1.5.1 publiée).
- Côté utilisateur : passer en `v1.5.1` (sous Linux, si le script de la 1.5.0 s'est arrêté sur le propriétaire de l'archive, lancer le `update-cadran.sh` joint à la v1.5.1) ; renommer les widgets « Épargne nette » existants ou réinitialiser le tableau de bord ; marquer ses catégories d'épargne.
- Guide utilisateur §2.4 (4 langues) réécrit pour les rapports : sélecteur de comptes, Monter/Descendre, marqueur Épargne, pied du TCD. §3.3 du guide et section Linux des README (4 langues) alignés sur la distribution réelle : archive tar.gz seule, plus de binaire autonome.
- Lot livré (29/11) : rapports.
  - « Épargne nette » renommé « Solde net » (4 langues) : c'est revenus moins dépenses, pas de l'épargne.
  - La courbe `ChartLineSavings` est devenue un vrai cumul sur 6 mois (elle traçait le solde de chaque mois).
  - Nouveau KPI `KpiSavingsAccounts` (« Épargne ») : versements moins retraits des comptes du groupe Épargne ou Placement (`BankAccount.ResolveCategoryGroup()`, extrait de `NetWorthTotals`), avec les filtres de comptes et de catégories du widget.
  - Tests remplacés par ceux du marqueur Épargne (voir ci-dessous).
  - Les widgets déjà enregistrés gardent le titre stocké en base (« Épargne nette ») : l'utilisateur doit les renommer ou réinitialiser le tableau de bord.
- Lot livré (29/11) : marqueur « Épargne » sur les catégories (`Category.IsSavings`, migration `AddIsSavingsToCategories` + `SupplementarySchemaCatalog`, interrupteur dans `/Categories/CreateOrEdit`, badge dans la liste, 4 langues).
  - Règle retenue par l'utilisateur (option a) : le KPI `KpiSavingsAccounts` ne compte que les opérations des catégories marquées, débits moins crédits ; le type des comptes n'intervient plus (`LoadSavingsAccountIdsAsync` supprimé).
  - Si les deux côtés d'un virement interne sont catégorisés Épargne, ils s'annulent : l'aide du marqueur demande de ne catégoriser que le côté d'origine.
  - Tests : `ReportServiceSavingsTests` (4), `CategoryPagesTests` (+2), E2E `AddWidget_WhenSubcategoryIsMarkedSavings_DisplaysDepositsMinusWithdrawalsOfThatSubcategory` (Page Object `EditCategoryPage`).
- Lot livré (29/11) : TCD `/Reports`, totaux signés.
  - Pied à 3 lignes : total revenus, total dépenses, solde signé (par colonne, total, moyenne) ; le badge au-dessus de la grille affiche le solde. En métrique Nombre ou Moyenne, une seule ligne de total comme avant.
  - `PivotTotalsCalculator` : catégorie selon `IsIncome` ; compte et commerçant en flux bruts (`PivotRowDto.CellCredits` / `CellDebits`). Chaque % est rapporté au total de son sens.
  - `GrandTotal` est désormais signé : un TCD de dépenses seules affiche un solde négatif.
  - Tests : `PivotAggregationCalculatorTests` (5 nouveaux), E2E `PivotTab_WhenCategoriesMixIncomeAndExpenses_…` et `PivotTab_WhenGroupedByAccount_…`.
- Lot livré (29/11) : TCD, ligne Épargne et moyenne par sens.
  - Pied en Somme : revenus, dépenses hors épargne, Épargne (affichée seulement s'il y en a), solde = revenus − dépenses − épargne. Même règle que la vignette Épargne : catégorie de l'opération marquée `IsSavings`, débit = versement, crédit = retrait.
  - Pied en Moyenne : montant moyen d'un revenu, d'une dépense et d'une opération d'épargne (somme ÷ nombre), sans solde.
  - `PivotRowDto.CellFlows` (`PivotCellFlows`, rempli par `PivotCellFlowsRecorder`) remplace `CellCredits` / `CellDebits`.
  - Correctif : `PivotReportService` ne chargeait pas `Transaction.Category` (seules les catégories des scissions l'étaient) ; ajout de `.Include(t => t.Category)`.
  - Tests : `PivotAggregationCalculatorTests` (+4), `PivotReportServiceTests` (+1), E2E `PivotTab_WhenSubcategoryIsMarkedSavings_…` et `PivotTab_WhenMetricIsAverage_…`.
- Lot livré (29/11) : comptes analysés par les rapports.
  - `ReportDashboard.AccountIds` (`List<Guid>?`, colonne JSON, migration `AddReportDashboardAccountIds`) : `null` = jamais enregistré, les comptes courants actifs (groupe Liquid) s'appliquent ; liste vide = tous les comptes.
  - Priorité : `WidgetConfigDto.AccountIds` du widget, sinon la sélection du tableau de bord (`WidgetAccountScopeResolver`). Exception : `KpiSavingsAccounts` sans liste propre ignore la sélection du tableau de bord.
  - Tous les widgets transactionnels filtrent, y compris `ChartBarMonthly` et `ChartLineSavings`. `KpiRemainingToLive` et `RecurringGauges` (service des charges récurrentes) ne filtrent pas.
  - IHM : sélecteur « Comptes » en tête du tableau de bord, avec « Appliquer » (sélection ponctuelle dans l'URL, badge « non enregistrée ») et « Enregistrer par défaut ». Cases de comptes dans la modale d'ajout de widget. Filtre « Comptes » dans le TCD (`SelectedAccountIds`), présélectionné depuis le tableau de bord par défaut quand ni filtre ni vue par défaut ne s'applique.
  - Tests : `ReportServiceAccountScopeTests` (7), `ReportsIndexModelAccountScopeTests` (7), 2 E2E `DashboardAccounts_*`.
- Lot livré (29/11) : réordonner les widgets. Boutons « Monter » / « Descendre » dans le menu de chaque carte (POST `MoveWidget`, antiforgery), désactivés en bord de grille ; le bouton du menu a un `aria-label` « Actions du widget {titre} ».
  - `ReportService.MoveWidgetAsync(widgetId, WidgetMoveDirection, ct)` échange avec le voisin puis renumérote tout le tableau à partir de 1 : `AddWidgetAsync` numérote par comptage, d'où des doublons de `DisplayOrder` après une suppression. L'ordre d'affichage départage par `CreatedAtUtc` puis `Id` (`OrderForDisplay`).
  - Tests : `ReportServiceMoveWidgetTests` (7), `OnPostMoveWidgetAsync_WhenCalled_MovesWidgetAndRedirectsToDashboard`, E2E `MoveWidget_WhenSecondWidgetIsMovedUp_SwapsTheFirstTwoWidgetsAndKeepsTheRest`.
- Fusion (29/11) des trois lots ci-dessus dans `main` (`chore: merge …`). `LoadSavingsAccountIdsAsync`, réintroduite par la branche des comptes, est retirée à nouveau ; le test `ComputeDashboardDataAsync_WhenKpiSavingsAccountsWithoutOwnAccounts_IgnoresDashboardSelection` est réécrit avec la règle du marqueur Épargne (comportement inchangé : le KPI Épargne ignore la sélection du tableau de bord).
  - `SupplementarySchemaCatalog` répare désormais `ReportDashboards.AccountIds` (colonne absente, ou table recréée par le `CREATE TABLE IF NOT EXISTS`) ; tests `DatabaseSchemaSynchronizerTests` (+2).
- Lot livré (29/11) : `/Recurring` affiche les erreurs de validation serveur. La modale se rouvre avec la saisie et un résumé localisé (`data-testid="recurring-validation-summary"`, clés `Common.*` traduites par le localiseur) ; le titre suit l'ajout ou la modification. E2E `SaveExpense_WhenAmountIsZero_ReopensModalWithLocalizedValidationError`.
- Lot livré (29/11, branche `claude/widgets-dnd-edit-161efd`) : glisser-déposer des widgets de `/Reports`.
  - SortableJS 1.15.7 (MIT) servi depuis `wwwroot/lib/sortablejs/` (intégrité npm vérifiée), `forceFallback` pour le même comportement souris et tactile ; poignée `widget-drag-handle` à gauche du titre. Script `wwwroot/js/report-widget-order.js`.
  - Au lâcher comme sur « Monter » / « Descendre » : un seul `fetch` POST `?handler=ReorderWidgets` (JSON `WidgetOrderRequest`, en-tête `RequestVerificationToken`), sans rechargement ; 204 ou 400. En cas d'échec, l'ordre précédent revient et `widget-order-error` s'affiche. Les formulaires `MoveWidget` restent comme repli sans JavaScript.
  - `ReportService.ReorderWidgetsAsync(dashboardId, ids, ct)` exige l'ensemble exact des widgets du tableau de bord de l'utilisateur (étranger, inconnu, manquant ou répété → refus), puis renumérote à partir de 1.
  - `verify.ps1` du 29/11 (lot 1) : 38 + 832 + 73 E2E verts, QUALITY GATE PASSED.
  - Tests : `ReportServiceReorderWidgetsTests` (6), `ReportsIndexModelWidgetEditingTests` (3), E2E `MoveWidget_WhenMovedUp_SavesOrderWithoutReloadingThePage`, `MoveWidget_WhenSavingFails_…`, `DragWidget_WhenSecondWidgetIsDroppedFirst_…`.
- Lot livré (29/11, même branche) : modifier un widget de `/Reports`.
  - Action « Modifier » du menu de la carte : la modale d'ajout s'ouvre préremplie (`WidgetEditorValues`, attribut `data-widget-editor`, script `wwwroot/js/report-widget-editor.js`) et poste vers `?handler=UpdateWidget`. La modale gagne les champs Catégories du widget et Nombre d'éléments du top (aussi enregistrés à l'ajout).
  - `WidgetSettingsValidator` (titre, type, largeur, période connus, top 1 à 50) : en cas de refus, `Page()` avec la modale rouverte et le résumé `widget-validation-summary` ; sinon PRG avec `Reports.WidgetUpdatedSuccess`, ou `Reports.WidgetNotFound`. `ModelState.IsValid` n'est pas utilisé (`DashInput` et `SavePivot` y portent leurs erreurs à chaque POST).
  - `UpdateWidgetAsync(dashboardId, widgetId, title, widgetType, …)` passe par le tableau de bord (filtre utilisateur) et met à jour le type ; avant, un widget d'un autre utilisateur était modifiable. `ParseConfig` extrait dans `WidgetConfigSerializer`.
  - `verify.ps1` du 29/11 (lot 2) : 38 + 843 + 74 E2E verts, QUALITY GATE PASSED.
  - Tests : `ReportServiceUpdateWidgetTests` (3), `ReportsIndexModelWidgetEditingTests` (+8), E2E `EditWidget_WhenTitleAndPeriodAreChanged_DisplaysNewTitlePeriodAndAmount`.
- `verify.ps1` du 29/11 (après le correctif `/Recurring`) : 38 + 823 + 70 E2E verts, QUALITY GATE PASSED. Dans un worktree, copier `.sonar-token` du checkout principal (ignoré par Git). Le script n'a pas d'option `-SkipSonar` : si SonarQube est arrêté, l'utilisateur le lance.
- **Reste à faire** :
  - Aucun point de code ouvert.

## Acquis majeurs (résumé)
- Harnais qualité complet (lot 1) : SonarAnalyzer partout, règles de culture/comparaison, MA0004 (sauf `tests/**`), MA0051 (sauf `tests/**` ; `OnModelCreating` et les longues méthodes découpées en composants métier), scans masquage / `!` / recopies.
- Assainissement des règles d'or : constructeurs primaires, annulation et catch typés, `TimeProvider` injecté, E2E de chargement des pages (15 sur 17 ; `UnlockDatabase` et `LoginWith2fa` écartées et justifiées).
- Fonctionnalité saisie manuelle et rapprochement (lots 1 à 7) : `TransactionOrigin`, `ManualTransactionService`, `ManualEntryMatchFinder`/`Loader`, `ManualEntryMerger`, page `/Accounts/Reconcile`, badge à l'import, guide 25.
- Correctifs 1.3.x : verrou de migration orphelin, `--urls` prioritaire, cookie de langue en HTTP, déconnexion (POST seul, reverrouillage de la base), boucle d'URL sur base verrouillée (`/Error`, validation du cookie), fixture E2E qui écrivait dans `bin/.../data/cadran.db` (corrigée par `UseSetting`, gardée par `TestDatabaseIsolationTests` ; si un dossier `data/` réapparaît dans `bin`, la régression est là).
- Distribution : zip Windows et tar.gz Linux seulement (pas d'exe ni de binaire Linux autonomes).

## Décisions
- Aucun `git push`, tag ni publication GitHub sans accord explicite.
- MA0004 et MA0051 exclus pour `tests/**` (xUnit1030 interdit `ConfigureAwait(false)` dans les tests).
- Documentation : `docs/` en anglais avec `docs/fr/`, `docs/de/` (guides 1 à 25 complets), `README.*` en, fr, es, de.

## Points d'attention
- `./verify.ps1` : `powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./verify.ps1` (pas de `pwsh`), ≈ 3 min ; ne pas modifier de fichier pendant son exécution.
- Sortie du build en français avec espaces insécables : en tenir compte dans les regex.
- Dépôt en LF (`core.autocrlf=true`) mais certains fichiers de test sont en CRLF : conserver la fin de ligne de chaque fichier ; pour un fichier CRLF, éviter `Edit` multi-lignes (préférer un nouveau fichier ou `sed`).
- Toujours lire un fichier de test avant de l'écrire (un `Write` a déjà écrasé des tests existants).
- Un champ d'une classe à constructeur primaire ne peut pas référencer un autre champ d'instance (CS0236) ; CS9107 interdit de capturer `timeProvider` dans une classe dérivée qui le passe à la base (utiliser `LocalToday` de `TransactionOperationsPageModelBase`).
- Le jeton Sonar est un jeton d'analyse : `measures/component_tree` est refusé, `issues/search` fonctionne.
- Aucun nom de domaine privé ni IP interne dans le dépôt (hook `pre-push`).
- Le tag `v1.3.0` pointe sur `bdcf930` : ne pas le déplacer.
- Guides allemands vérifiés pour les liens et images seulement, pas relus par un germanophone.
- Les formulaires qui postent un décimal avec un point (`<option value="0.05">`) sont rejetés par le binding en culture `fr` : écrire la valeur avec `CultureInfo.CurrentCulture`. Les `<input type="number">` ne sont pas concernés.
