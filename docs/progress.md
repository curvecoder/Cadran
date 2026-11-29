# Progression — Fluxa (Cadran)
Mis à jour : 29/11/2026 (TCD : totaux signés). Note condensée : le détail des lots passés est dans `git log` (commits `1c88870` à `645f18b`).

## État
- `main` ; dernière release publiée `v1.3.7`. La version Linux de l'utilisateur reste à redéployer avec cette archive.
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
- `verify.ps1` : voir le dernier lot. Le script n'a pas d'option `-SkipSonar` : si SonarQube est arrêté, l'utilisateur le lance.
- **Reste à faire** :
  - Rapports et TCD : choisir le ou les comptes analysés (aujourd'hui tous les comptes sont cumulés, PEL, livrets et comptes courants confondus) et enregistrer ce choix comme valeur par défaut. `WidgetConfigDto.AccountIds` existe et filtre les KPI, camemberts et top dépenses ; `ChartBarMonthly` et `ChartLineSavings` l'ignorent ; le TCD a son propre filtre à vérifier.
  - Réordonner les widgets d'un tableau de bord : `ReportWidget.DisplayOrder` existe, il manque l'IHM et le handler d'enregistrement de l'ordre.
  - TCD : sortir l'épargne des dépenses ou l'afficher sur une 4e ligne de pied « Épargne » (question de l'utilisateur, à trancher avec lui après la session « catégorie marquée épargne »). Point d'extension : `PivotTotalsCalculator.CategoryFlows` / `GrossFlows`.
  - TCD en métrique Moyenne : le total additionne des moyennes, ce qui n'a pas de sens (défaut antérieur).
  - La page `/Recurring` n'affiche aucune erreur de validation quand `ModelState` est invalide (ajouter un `ValidationSummary`, à valider avec l'utilisateur).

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
