using System.Globalization;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Accounts.Services;
using Ledger.Features.Categories.Entities;
using Ledger.Features.Merchants.Entities;
using Ledger.Features.Merchants.Services;
using Ledger.Features.RulesEngine.Entities;
using Ledger.Features.RulesEngine.Services;
using Ledger.Features.Settings.Services;
using Ledger.Infrastructure.Configuration;
using Ledger.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Ledger.Features.Accounts.Pages;

public abstract partial class TransactionOperationsPageModelBase(
    AppDbContext dbContext,
    ITransactionStatusService statusService,
    IUiSettingsService uiSettingsService,
    IRulesEngineService rulesEngineService,
    IMerchantService merchantService,
    Ledger.Features.Recurring.Services.IRecurringExpenseService recurringExpenseService,
    ILocalizedEntityService localizedEntityService,
    TimeProvider timeProvider,
    IStringLocalizer localizer) : PageModel
{
    protected readonly AppDbContext DbContext = dbContext;
    protected readonly ITransactionStatusService StatusService = statusService;
    protected readonly IUiSettingsService UiSettingsService = uiSettingsService;
    protected readonly IRulesEngineService RulesEngineService = rulesEngineService;
    protected readonly IMerchantService MerchantService = merchantService;
    protected readonly Ledger.Features.Recurring.Services.IRecurringExpenseService RecurringExpenseService = recurringExpenseService;
    protected readonly ILocalizedEntityService LocalizedEntityService = localizedEntityService;
    protected IStringLocalizer Localizer { get; } = localizer;

    /// <summary>Date du jour au format attendu par un champ HTML de type date.</summary>
    protected DateTime LocalToday => timeProvider.GetLocalNow().Date;

    public string TodayInputValue => timeProvider.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public abstract string DefaultTableKey { get; }
    protected abstract string GetDefaultRedirectUrl(Transaction? transaction = null);

    /// <summary>Compte présélectionné dans la modale de saisie manuelle : celui que la page affiche, s'il y en a un.</summary>
    public abstract Guid? ManualEntryAccountId { get; }

    public string? TableColumnsConfig { get; set; }
    public Dictionary<Guid, string> CategoryTranslations { get; set; } = new();
    public Dictionary<Guid, string> StatusTranslations { get; set; } = new();
    public List<Merchant> AvailableMerchants { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public Guid? CategoryId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? SearchTerm { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? StartDate { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? EndDate { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Period { get; set; }

    [BindProperty(SupportsGet = true)]
    public TransactionType? Type { get; set; }

    [BindProperty(SupportsGet = true)]
    public TransactionOrigin? Origin { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? AmountOperator { get; set; }

    [BindProperty(SupportsGet = true)]
    public decimal? AmountValue { get; set; }

    [BindProperty(SupportsGet = true)]
    public decimal? AmountMaxValue { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? RuleFilter { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? RecurringFilter { get; set; }

    public List<Category> AvailableCategories { get; set; } = new();
    public List<Category> ParentCategories { get; set; } = new();
    public List<BankAccount> AvailableAccounts { get; set; } = new();
    public List<Ledger.Features.Recurring.Entities.RecurringExpense> AvailableRecurringExpenses { get; set; } = new();
    public List<TransactionCustomStatus> AvailableStatuses { get; set; } = new();

    public IReadOnlyList<Transaction> Transactions { get; set; } = new List<Transaction>();

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int? PageSize { get; set; }

    public int EffectivePageSize { get; set; } = 50;
    public int MaxTransactionsLimit { get; set; } = Ledger.Features.Settings.Services.UiSettingsService.DefaultTransactionsPageSize;
    public bool ShowKpiCents { get; set; } = true;
    public Dictionary<Guid, DetailedRuleMatch> RuleMatches { get; set; } = new();
    public Dictionary<Guid, Ledger.Features.Recurring.Models.RecurringMatchDto> RecurringMatches { get; set; } = new();

    protected bool HasBaseActiveFilters =>
        !string.IsNullOrWhiteSpace(SearchTerm) ||
        CategoryId.HasValue ||
        HasChosenDates ||
        Type.HasValue ||
        Origin.HasValue ||
        (AmountValue.HasValue && !string.IsNullOrWhiteSpace(AmountOperator)) ||
        (!string.IsNullOrWhiteSpace(RuleFilter) && !string.Equals(RuleFilter, "all", StringComparison.Ordinal)) ||
        (!string.IsNullOrWhiteSpace(RecurringFilter) && !string.Equals(RecurringFilter, "all", StringComparison.Ordinal));

    protected int BaseFilterCriteriaCount
    {
        get
        {
            int count = 0;
            if (CategoryId.HasValue) count++;
            if (Type.HasValue) count++;
            if (Origin.HasValue) count++;
            if (HasChosenDates) count++;
            if (AmountValue.HasValue && !string.IsNullOrWhiteSpace(AmountOperator)) count++;
            if (!string.IsNullOrWhiteSpace(RuleFilter) && !string.Equals(RuleFilter, "all", StringComparison.Ordinal)) count++;
            if (!string.IsNullOrWhiteSpace(RecurringFilter) && !string.Equals(RecurringFilter, "all", StringComparison.Ordinal)) count++;
            return count;
        }
    }

    // Les dates de la période par défaut sont posées à chaque ouverture : ce ne sont pas des filtres choisis par l'utilisateur.
    private bool HasChosenDates => (StartDate.HasValue || EndDate.HasValue) && !IsDefaultPeriod;

    private bool IsDefaultPeriod { get; set; }

    /// <summary>
    /// Fixe la période affichée à partir de la demande ou, à défaut, de la période par défaut des réglages.
    /// </summary>
    /// <param name="defaultPeriod">Code de la période par défaut des réglages.</param>
    /// <param name="salaryMonthStartDay">Jour de début du mois salarial.</param>
    protected void ApplyPeriod(string defaultPeriod, int salaryMonthStartDay = 1)
    {
        // Le jour est lu une seule fois : si minuit passait entre les deux calculs, la période par défaut passerait pour un filtre.
        var today = LocalToday;
        var resolved = BudgetPeriodCalculator.ResolvePeriod(Period, StartDate, EndDate, defaultPeriod, salaryMonthStartDay, today);
        var byDefault = BudgetPeriodCalculator.ResolvePeriod(null, null, null, defaultPeriod, salaryMonthStartDay, today);
        StartDate = resolved.StartDate;
        EndDate = resolved.EndDate;
        Period = resolved.Period;
        IsDefaultPeriod = resolved.StartDate == byDefault.StartDate && resolved.EndDate == byDefault.EndDate;
    }

    // Retourne la période par défaut ; fixe aussi la taille de page effective (50 si le réglage est absent) et l'affichage des centimes.
    protected async Task<string> LoadListingSettingsAsync(CancellationToken cancellationToken)
    {
        var defaultPeriod = await UiSettingsService.GetDefaultPeriodAsync(cancellationToken);
        var defaultPageSize = await UiSettingsService.GetTransactionsPageSizeAsync(cancellationToken);
        int fallbackPageSize = defaultPageSize > 0 ? defaultPageSize : 50;
        EffectivePageSize = PageSize is > 0 ? PageSize.Value : fallbackPageSize;
        MaxTransactionsLimit = EffectivePageSize;
        ShowKpiCents = await UiSettingsService.GetShowKpiCentsAsync(cancellationToken);
        return defaultPeriod;
    }

    /// <summary>
    /// Renvoie l'arbre des catégories de la modale d'une opération (partielle <c>_CategoryTreeNodes</c>).
    /// </summary>
    /// <param name="cancellationToken">Jeton d'annulation de la requête.</param>
    /// <returns>La partielle de l'arbre.</returns>
    public async Task<IActionResult> OnGetCategoryTreeAsync(CancellationToken cancellationToken = default)
    {
        await LoadCategoriesAsync(cancellationToken);
        return Partial("_CategoryTreeNodes", this);
    }

    private async Task LoadCategoriesAsync(CancellationToken cancellationToken)
    {
        AvailableCategories = await DbContext.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        ParentCategories = await DbContext.Categories
            .AsNoTracking()
            .Include(c => c.SubCategories)
            .Where(c => c.ParentCategoryId == null)
            .OrderBy(c => c.IsIncome)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

        CategoryTranslations = await LocalizedEntityService.GetTranslationsAsync(
            "Category",
            AvailableCategories.Select(c => c.Id),
            "Name",
            cancellationToken: cancellationToken) ?? new();
    }

    protected async Task LoadReferenceSelectorsAsync(string tableColumnsKey, Guid? accountFilterForRecurring = null, CancellationToken cancellationToken = default)
    {
        AvailableStatuses = await StatusService.GetAllStatusesAsync(cancellationToken) ?? new();
        TableColumnsConfig = await UiSettingsService.GetTableColumnsConfigAsync(tableColumnsKey, cancellationToken);

        await LoadCategoriesAsync(cancellationToken);

        StatusTranslations = await LocalizedEntityService.GetTranslationsAsync(
            "TransactionCustomStatus",
            AvailableStatuses.Select(s => s.Id),
            "Name",
            cancellationToken: cancellationToken) ?? new();

        var recQuery = DbContext.RecurringExpenses.Where(r => r.IsActive);
        if (accountFilterForRecurring.HasValue)
        {
            recQuery = recQuery.Where(r => !r.TargetBankAccountId.HasValue || r.TargetBankAccountId.Value == accountFilterForRecurring.Value);
        }

        AvailableRecurringExpenses = await recQuery
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);

        AvailableMerchants = await MerchantService.GetAllMerchantsAsync(cancellationToken) ?? new();
    }

    protected async Task<IQueryable<Transaction>> ApplyCommonTransactionFiltersAsync(IQueryable<Transaction> query, CancellationToken cancellationToken = default)
    {
        if (CategoryId.HasValue)
        {
            query = await TransactionCategoryFilter.ApplyAsync(query, DbContext, CategoryId.Value, cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(SearchTerm))
        {
            var term = SearchTerm.Trim();
            query = query.Where(t => EF.Functions.Like(t.Label, $"%{term}%")
                                  || (t.RawLabel != null && EF.Functions.Like(t.RawLabel, $"%{term}%"))
                                  || (t.Reference != null && EF.Functions.Like(t.Reference, $"%{term}%"))
                                  || (t.Notes != null && EF.Functions.Like(t.Notes, $"%{term}%")));
        }

        if (StartDate.HasValue)
        {
            query = query.Where(t => (t.BudgetDate ?? t.Date) >= StartDate.Value.Date);
        }

        if (EndDate.HasValue)
        {
            var endOfDay = EndDate.Value.Date.AddDays(1).AddTicks(-1);
            query = query.Where(t => (t.BudgetDate ?? t.Date) <= endOfDay);
        }

        if (Type.HasValue)
        {
            query = query.Where(t => t.Type == Type.Value);
        }

        if (Origin.HasValue)
        {
            query = query.Where(t => t.Origin == Origin.Value);
        }

        if (AmountValue.HasValue && !string.IsNullOrWhiteSpace(AmountOperator))
        {
            query = TransactionAmountFilter.Apply(query, AmountOperator, AmountValue.Value, AmountMaxValue);
        }

        return query;
    }

    private async Task<List<Transaction>> ApplyPostEvaluationFiltersAsync(List<Transaction> allFiltered, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(RuleFilter) && !string.Equals(RuleFilter, "all", StringComparison.Ordinal))
        {
            var allMatches = await RulesEngineService.GetMatchesForTransactionsAsync(allFiltered, cancellationToken);
            allFiltered = RuleFilter switch
            {
                "none" => allFiltered.Where(t => allMatches.TryGetValue(t.Id, out var m) && m.MatchCount == 0).ToList(),
                "single" => allFiltered.Where(t => allMatches.TryGetValue(t.Id, out var m) && m.MatchCount == 1).ToList(),
                "multiple" => allFiltered.Where(t => allMatches.TryGetValue(t.Id, out var m) && m.MatchCount > 1).ToList(),
                _ => allFiltered
            };
        }

        if (!string.IsNullOrWhiteSpace(RecurringFilter) && !string.Equals(RecurringFilter, "all", StringComparison.Ordinal))
        {
            var allRecurringMatches = await RecurringExpenseService.GetMatchesForTransactionsAsync(allFiltered, cancellationToken);
            if (Guid.TryParse(RecurringFilter, out var targetExpenseId))
            {
                allFiltered = allFiltered.Where(t => allRecurringMatches.TryGetValue(t.Id, out var m) &&
                                                     m.MatchingExpenseIds != null &&
                                                     m.MatchingExpenseIds.Contains(targetExpenseId)).ToList();
            }
            else
            {
                allFiltered = RecurringFilter switch
                {
                    "none" => allFiltered.Where(t => allRecurringMatches.TryGetValue(t.Id, out var m) && m.MatchCount == 0).ToList(),
                    "any" => allFiltered.Where(t => allRecurringMatches.TryGetValue(t.Id, out var m) && m.MatchCount > 0).ToList(),
                    "single" => allFiltered.Where(t => allRecurringMatches.TryGetValue(t.Id, out var m) && m.MatchCount == 1).ToList(),
                    "multiple" => allFiltered.Where(t => allRecurringMatches.TryGetValue(t.Id, out var m) && m.MatchCount > 1).ToList(),
                    _ => allFiltered
                };
            }
        }

        return allFiltered;
    }

    private bool HasPostEvaluationFilters =>
        (!string.IsNullOrWhiteSpace(RuleFilter) && !string.Equals(RuleFilter, "all", StringComparison.Ordinal))
        || (!string.IsNullOrWhiteSpace(RecurringFilter) && !string.Equals(RecurringFilter, "all", StringComparison.Ordinal));

    /// <summary>
    /// Calcule les totaux de toute la sélection filtrée puis ne charge, avec ses données d'affichage, que la page demandée.
    /// Les totaux se contentent d'une projection légère ; seuls les filtres par règle ou charge récurrente, évalués en mémoire
    /// (expressions régulières), obligent à lire les opérations de la sélection.
    /// </summary>
    /// <param name="filtered">Opérations filtrées, sans <c>Include</c>.</param>
    /// <param name="includeDisplayData">Ajoute les données affichées par la page (catégorie, tiers, ventilations...).</param>
    /// <param name="cancellationToken">Jeton d'annulation de la requête.</param>
    /// <returns>Les totaux de la sélection entière.</returns>
    private protected async Task<TransactionTotals> LoadTotalsAndPageAsync(
        IQueryable<Transaction> filtered,
        Func<IQueryable<Transaction>, IQueryable<Transaction>> includeDisplayData,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(includeDisplayData);
        filtered = filtered.AsNoTracking();
        TransactionTotals totals;
        if (HasPostEvaluationFilters)
        {
            var candidates = await filtered.Include(t => t.Category).ToListAsync(cancellationToken);
            var kept = await ApplyPostEvaluationFiltersAsync(candidates, cancellationToken);
            totals = TransactionTotals.Of(kept);
            var keptIds = kept.ConvertAll(t => t.Id);
            filtered = filtered.Where(t => keptIds.Contains(t.Id));
        }
        else
        {
            var entries = await filtered
                .Select(t => new TotalsEntry(t.Amount, t.Type, t.Category != null && t.Category.IsSalary))
                .ToListAsync(cancellationToken);
            totals = TransactionTotals.Of(entries);
        }

        var pageSize = EffectivePageSize > 0 ? EffectivePageSize : 50;
        var totalPagesCount = Math.Max(1, (int)Math.Ceiling((double)totals.Count / pageSize));
        PageNumber = Math.Clamp(PageNumber, 1, totalPagesCount);

        Transactions = await includeDisplayData(filtered)
            .OrderByDescending(t => t.BudgetDate ?? t.Date)
            .ThenByDescending(t => t.Date)
            .ThenByDescending(t => t.CreatedAtUtc)
            .ThenBy(t => t.Id)
            .Skip((PageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        RuleMatches = await RulesEngineService.GetMatchesForTransactionsAsync(Transactions, cancellationToken);
        RecurringMatches = await RecurringExpenseService.GetMatchesForTransactionsAsync(Transactions, cancellationToken);
        return totals;
    }

    /// <summary>
    /// Données affichées dans chaque ligne d'opération, communes aux pages Opérations et Détail d'un compte.
    /// </summary>
    protected static IQueryable<Transaction> IncludeRowDisplayData(IQueryable<Transaction> query) =>
        query
            .Include(t => t.Category)
            .Include(t => t.CustomStatus)
            .Include(t => t.Merchant)
            .Include(t => t.Splits)
                .ThenInclude(s => s.Category)
            .Include(t => t.Splits)
                .ThenInclude(s => s.Merchant);

    protected string BuildPageQueryString(int page)
    {
        var dict = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (Request?.Query != null)
        {
            foreach (var q in Request.Query)
            {
                dict[q.Key] = q.Value.ToString();
            }
        }
        dict["PageNumber"] = page.ToString(CultureInfo.InvariantCulture);
        dict["PageSize"] = EffectivePageSize.ToString(CultureInfo.InvariantCulture);

        return string.Join("&", dict
            .Where(kvp => !string.IsNullOrEmpty(kvp.Value))
            .Select(kvp => $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value ?? string.Empty)}"));
    }

    public async Task<IActionResult> OnPostUpdateCategoryAsync(Guid transactionId,
        Guid? newCategoryId,
        DateTime? budgetDate = null,
        string? notes = null,
        Guid? statusId = null,
        TransactionStatus? status = null,
        bool applyToSimilarLabels = false,
        Guid? merchantId = null,
        string? newMerchantName = null, CancellationToken cancellationToken = default)
    {
        var transaction = await DbContext.Transactions
            .Include(t => t.CustomStatus)
            .Include(t => t.Merchant)
            .FirstOrDefaultAsync(t => t.Id == transactionId, cancellationToken);
        if (transaction == null)
        {
            return NotFound();
        }

        Guid? targetCategoryId = (newCategoryId.HasValue && newCategoryId.Value != Guid.Empty)
            ? newCategoryId.Value
            : null;

        Category? updatedCategory = null;
        if (targetCategoryId.HasValue)
        {
            updatedCategory = await DbContext.Categories.FindAsync([targetCategoryId.Value], cancellationToken);
            if (updatedCategory == null)
            {
                return BadRequest(Localizer["Transactions.CategoryNotFound"].Value);
            }
        }

        var targetMerchantId = await ResolveTargetMerchantIdAsync(merchantId, newMerchantName, cancellationToken);
        var updatedMerchant = targetMerchantId.HasValue
            ? await MerchantService.GetByIdAsync(targetMerchantId.Value, cancellationToken)
            : null;

        transaction.BudgetDate = budgetDate;
        transaction.Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        await new TransactionStatusApplier(StatusService).ApplyAsync(transaction, statusId, status, cancellationToken);

        var recipients = applyToSimilarLabels && !string.IsNullOrWhiteSpace(transaction.Label)
            ? await DbContext.Transactions.Where(t => t.Label == transaction.Label).ToListAsync(cancellationToken)
            : [transaction];
        foreach (var recipient in recipients)
        {
            recipient.CategoryId = targetCategoryId;
            recipient.MerchantId = targetMerchantId;
        }

        await DbContext.SaveChangesAsync(cancellationToken);

        if (IsJsonRequest())
        {
            var statusName = await GetTranslatedStatusNameAsync(transaction.CustomStatusId, cancellationToken);
            return new JsonResult(CategoryUpdateResponseFactory.Create(
                transaction, targetCategoryId, updatedCategory, targetMerchantId, updatedMerchant,
                Localizer["Accounts.Uncategorized"].Value, statusName));
        }

        return RedirectToRefererOrDefault(transaction);
    }

    private async Task<string?> GetTranslatedStatusNameAsync(Guid? statusId, CancellationToken cancellationToken)
    {
        if (statusId is not { } id)
        {
            return null;
        }

        var translations = await LocalizedEntityService.GetTranslationsAsync("TransactionCustomStatus", [id], "Name", cancellationToken: cancellationToken) ?? new();
        return translations.GetValueOrDefault(id);
    }

    private async Task<Guid?> ResolveTargetMerchantIdAsync(Guid? merchantId, string? newMerchantName, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(newMerchantName))
        {
            var createdMerchant = await MerchantService.GetOrCreateByNameAsync(newMerchantName.Trim(), cancellationToken: cancellationToken);
            return createdMerchant.Id;
        }

        return merchantId == Guid.Empty ? null : merchantId;
    }

    public async Task<IActionResult> OnPostUpdateStatusAsync(Guid transactionId, Guid statusId, CancellationToken cancellationToken = default)
    {
        var transaction = await DbContext.Transactions
            .Include(t => t.CustomStatus)
            .FirstOrDefaultAsync(t => t.Id == transactionId, cancellationToken);

        if (transaction == null)
        {
            return NotFound();
        }

        var customStatus = await StatusService.GetByIdAsync(statusId, cancellationToken);
        if (customStatus == null)
        {
            return BadRequest(Localizer["Transactions.StatusNotFound"].Value);
        }

        transaction.CustomStatusId = customStatus.Id;
        transaction.CustomStatus = customStatus;
        if (!string.IsNullOrEmpty(customStatus.Code) && Enum.TryParse<TransactionStatus>(customStatus.Code, out var enumStatus))
        {
            transaction.Status = enumStatus;
        }

        await DbContext.SaveChangesAsync(cancellationToken);

        if (IsJsonRequest())
        {
            return new JsonResult(new
            {
                success = true,
                transactionId = transaction.Id,
                statusId = customStatus.Id,
                displayName = await GetTranslatedStatusNameAsync(customStatus.Id, cancellationToken) ?? customStatus.Name,
                colorHex = customStatus.ColorHex,
                iconClass = customStatus.IconName
            });
        }

        return RedirectToRefererOrDefault(transaction);
    }

    public async Task<IActionResult> OnPostBulkUpdateStatusAsync(List<Guid> transactionIds, Guid statusId, CancellationToken cancellationToken = default)
    {
        if (transactionIds == null || transactionIds.Count == 0)
        {
            return BadRequest(Localizer["Transactions.NoOperationSelected"].Value);
        }

        var customStatus = await StatusService.GetByIdAsync(statusId, cancellationToken);
        if (customStatus == null)
        {
            return BadRequest(Localizer["Transactions.StatusNotFound"].Value);
        }

        var transactions = await DbContext.Transactions
            .Where(t => transactionIds.Contains(t.Id))
            .ToListAsync(cancellationToken);

        foreach (var t in transactions)
        {
            t.CustomStatusId = customStatus.Id;
            if (!string.IsNullOrEmpty(customStatus.Code) && Enum.TryParse<TransactionStatus>(customStatus.Code, out var enumStatus))
            {
                t.Status = enumStatus;
            }
        }

        await DbContext.SaveChangesAsync(cancellationToken);
        var statusName = await GetTranslatedStatusNameAsync(customStatus.Id, cancellationToken) ?? customStatus.Name;

        if (IsJsonRequest())
        {
            return new JsonResult(new
            {
                success = true,
                count = transactions.Count,
                statusId = customStatus.Id,
                displayName = statusName,
                colorHex = customStatus.ColorHex,
                iconClass = customStatus.IconName,
                updatedIds = transactions.Select(t => t.Id).ToList()
            });
        }

        TempData["SuccessMessage"] = Localizer["Transactions.StatusAppliedSuccess", transactions.Count, statusName].Value;
        return RedirectToRefererOrDefault();
    }

    public async Task<IActionResult> OnPostSaveColumnsConfigAsync([FromBody] ColumnConfigDto dto, CancellationToken cancellationToken = default)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.ConfigJson))
        {
            return BadRequest(Localizer["Transactions.InvalidConfiguration"].Value);
        }

        await UiSettingsService.SetTableColumnsConfigAsync(dto.TableKey ?? DefaultTableKey, dto.ConfigJson, cancellationToken);
        return new JsonResult(new { success = true });
    }

    public async Task<IActionResult> OnPostCreateRuleFromTransactionAsync([FromBody] QuickRuleDto dto, CancellationToken cancellationToken = default)
    {
        var validationError = ValidateQuickRule(dto);
        if (validationError is not null)
        {
            return BadRequest(validationError);
        }

        Guid? targetMerchantId = dto.TargetMerchantId;
        if (!targetMerchantId.HasValue && !string.IsNullOrWhiteSpace(dto.NewMerchantName))
        {
            var createdMerchant = await MerchantService.GetOrCreateByNameAsync(dto.NewMerchantName.Trim(), cancellationToken: cancellationToken);
            targetMerchantId = createdMerchant.Id;
        }

        var rule = new CategorizationRule
        {
            UserId = string.Empty,
            Name = dto.Name.Trim(),
            Pattern = dto.Pattern.Trim(),
            TargetCategoryId = dto.TargetCategoryId,
            TargetBankAccountId = dto.TargetBankAccountId,
            TargetMerchantId = targetMerchantId,
            Priority = dto.Priority > 0 ? dto.Priority : 10,
            ShiftToNextMonth = dto.ShiftToNextMonth,
            IsActive = true
        };

        DbContext.CategorizationRules.Add(rule);
        await DbContext.SaveChangesAsync(cancellationToken);

        int appliedCount = 0;
        if (dto.ApplyImmediately)
        {
            appliedCount = await RulesEngineService.ApplyRulesToDatabaseAsync(
                overwriteExisting: dto.OverwriteExisting,
                bankAccountId: dto.TargetBankAccountId,
                singleRuleId: rule.Id,
                cancellationToken: cancellationToken);
        }

        return new JsonResult(new
        {
            success = true,
            ruleId = rule.Id,
            ruleName = rule.Name,
            appliedCount
        });
    }

    public async Task<IActionResult> OnPostDeleteTransactionAsync(Guid transactionId, CancellationToken cancellationToken = default)
    {
        var tx = await DbContext.Transactions.FirstOrDefaultAsync(t => t.Id == transactionId, cancellationToken);
        if (tx == null)
        {
            return NotFound(new { success = false, message = Localizer["Transactions.OperationNotFound"].Value });
        }

        DbContext.Transactions.Remove(tx);
        await DbContext.SaveChangesAsync(cancellationToken);

        if (IsJsonRequest())
        {
            return new JsonResult(new { success = true, transactionId });
        }

        TempData["SuccessMessage"] = Localizer["Transactions.OperationDeletedSuccess"].Value;
        return RedirectToRefererOrDefault();
    }

    public async Task<IActionResult> OnPostBulkDeleteTransactionsAsync([FromForm] List<Guid> transactionIds, CancellationToken cancellationToken = default)
    {
        if (transactionIds == null || transactionIds.Count == 0)
        {
            return BadRequest(new { success = false, message = Localizer["Transactions.NoOperationSelected"].Value });
        }

        var txs = await DbContext.Transactions
            .Where(t => transactionIds.Contains(t.Id))
            .ToListAsync(cancellationToken);

        var count = txs.Count;
        DbContext.Transactions.RemoveRange(txs);
        await DbContext.SaveChangesAsync(cancellationToken);

        if (IsJsonRequest())
        {
            return new JsonResult(new { success = true, deletedCount = count, deletedIds = transactionIds });
        }

        TempData["SuccessMessage"] = Localizer["Transactions.OperationsDeletedSuccess", count].Value;
        return RedirectToRefererOrDefault();
    }

    public async Task<IActionResult> OnPostCreateRecurringFromTransactionAsync([FromBody] CreateRecurringDto dto, CancellationToken cancellationToken = default)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Pattern) || dto.ExpectedAmount <= 0)
        {
            return BadRequest(Localizer["Transactions.RecurringDataIncomplete"].Value);
        }

        var candidate = new Ledger.Features.Recurring.Models.RecurringCandidateDto
        {
            Pattern = dto.Pattern.Trim(),
            SuggestedName = dto.Name.Trim(),
            AverageAmount = dto.ExpectedAmount,
            LastAmount = dto.ExpectedAmount,
            ExpectedDayOfMonth = dto.ExpectedDayOfMonth,
            Frequency = dto.Frequency,
            SuggestedCategoryId = dto.TargetCategoryId,
            BankAccountId = dto.TargetBankAccountId,
            LastDate = timeProvider.GetLocalNow().Date
        };

        var created = await RecurringExpenseService.ConfirmCandidateAsync(candidate, cancellationToken);

        if (dto.AmountTolerancePercentage.HasValue || !string.IsNullOrWhiteSpace(dto.Notes))
        {
            created.AmountTolerancePercentage = dto.AmountTolerancePercentage ?? 0.05m;
            if (!string.IsNullOrWhiteSpace(dto.Notes))
            {
                created.Notes = dto.Notes.Trim();
            }
            await RecurringExpenseService.UpdateAsync(created, cancellationToken);
        }

        return new JsonResult(new
        {
            success = true,
            expenseId = created.Id,
            expenseName = created.Name
        });
    }

    public async Task<IActionResult> OnGetTransactionSplitsAsync(Guid transactionId, CancellationToken cancellationToken = default)
    {
        var tx = await DbContext.Transactions
            .Include(t => t.Splits)
            .Include(t => t.BankAccount)
            .FirstOrDefaultAsync(t => t.Id == transactionId, cancellationToken);

        if (tx == null) return NotFound(new { success = false, message = Localizer["Transactions.OperationNotFound"].Value });

        var splits = tx.Splits
            .OrderBy(s => s.CreatedAtUtc)
            .Select(s => new
            {
                id = s.Id,
                amount = s.Amount,
                categoryId = s.CategoryId,
                merchantId = s.MerchantId,
                notes = s.Notes
            })
            .ToList();

        var currencySymbol = CurrencyService.GetStaticSymbol(tx.BankAccount?.Currency);

        return new JsonResult(new
        {
            success = true,
            transactionId = tx.Id,
            label = tx.Label,
            totalAmount = tx.Amount,
            type = tx.Type,
            date = tx.Date,
            isSplit = tx.IsSplit,
            currencySymbol,
            splits
        });
    }

    public async Task<IActionResult> OnPostSaveTransactionSplitsAsync([FromBody] SaveSplitsDto dto, CancellationToken cancellationToken = default)
    {
        if (dto == null) return BadRequest(new { success = false, message = Localizer["Transactions.InvalidData"].Value });

        var tx = await DbContext.Transactions
            .Include(t => t.Splits)
            .FirstOrDefaultAsync(t => t.Id == dto.TransactionId, cancellationToken);

        if (tx == null) return NotFound(new { success = false, message = Localizer["Transactions.OperationNotFound"].Value });

        if (dto.Splits == null || dto.Splits.Count < 2)
        {
            return BadRequest(new { success = false, message = Localizer["Transactions.SplitMinPartsError"].Value });
        }

        var splitsSum = dto.Splits.Sum(s => s.Amount);
        if (Math.Abs(splitsSum - tx.Amount) > 0.01m)
        {
            return BadRequest(new { success = false, message = Localizer["Transactions.SplitBalanceError"].Value });
        }

        DbContext.TransactionSplits.RemoveRange(tx.Splits);

        foreach (var s in dto.Splits)
        {
            var split = new TransactionSplit
            {
                Id = Guid.NewGuid(),
                UserId = tx.UserId,
                TransactionId = tx.Id,
                Amount = Math.Abs(s.Amount),
                CategoryId = s.CategoryId,
                MerchantId = s.MerchantId,
                Notes = s.Notes?.Trim(),
                CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime
            };
            DbContext.TransactionSplits.Add(split);
        }

        tx.IsSplit = true;
        tx.UpdatedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        await DbContext.SaveChangesAsync(cancellationToken);

        return new JsonResult(new { success = true, splitsCount = dto.Splits.Count });
    }

    public async Task<IActionResult> OnPostRemoveTransactionSplitsAsync(Guid transactionId, CancellationToken cancellationToken = default)
    {
        var tx = await DbContext.Transactions
            .Include(t => t.Splits)
            .FirstOrDefaultAsync(t => t.Id == transactionId, cancellationToken);

        if (tx == null) return NotFound(new { success = false, message = Localizer["Transactions.OperationNotFound"].Value });

        DbContext.TransactionSplits.RemoveRange(tx.Splits);
        tx.IsSplit = false;
        tx.UpdatedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        await DbContext.SaveChangesAsync(cancellationToken);

        return new JsonResult(new { success = true });
    }

    private bool IsJsonRequest()
    {
        return Request.Headers.XRequestedWith == "XMLHttpRequest" ||
               Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<IActionResult> OnPostCreateTransactionAsync(
        [FromServices] ManualTransactionService manualTransactionService,
        [FromForm(Name = "manual")] ManualTransactionForm form,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(manualTransactionService);
        ArgumentNullException.ThrowIfNull(form);

        var request = new ManualTransactionRequest(
            form.BankAccountId,
            form.Date ?? default,
            form.Label,
            ManualAmountParser.ParseOrZero(form.AmountText),
            form.Type,
            form.CategoryId == Guid.Empty ? null : form.CategoryId,
            form.Notes);

        var result = await manualTransactionService.CreateAsync(request, cancellationToken);

        // Le résultat est transmis par clé et non par texte : la vue le localise dans la langue de l'utilisateur.
        TempData["ManualEntryResult"] = result.Succeeded ? "Created" : result.Error.ToString();
        return RedirectToRefererOrDefault(result.Transaction);
    }

    protected RedirectResult RedirectToRefererOrDefault(Transaction? transaction = null)
    {
        var referer = Request.Headers.Referer.ToString();
        return Redirect(!string.IsNullOrEmpty(referer) ? referer : GetDefaultRedirectUrl(transaction));
    }

    public class ColumnConfigDto
    {
        public string? TableKey { get; set; }
        public string? ConfigJson { get; set; }
    }

    public class CreateRecurringDto
    {
        /// <summary>Charge à modifier ; absent pour une création.</summary>
        public Guid? ExpenseId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Pattern { get; set; } = string.Empty;
        public decimal ExpectedAmount { get; set; }
        public int? ExpectedDayOfMonth { get; set; }
        public Ledger.Features.Recurring.Entities.RecurringFrequency Frequency { get; set; } = Ledger.Features.Recurring.Entities.RecurringFrequency.Monthly;
        public decimal? AmountTolerancePercentage { get; set; } = 0.05m;
        public Guid? TargetCategoryId { get; set; }
        public Guid? TargetBankAccountId { get; set; }
        public string? Notes { get; set; }
    }

    public class QuickRuleDto
    {
        /// <summary>Règle à modifier ; absent pour une création.</summary>
        public Guid? RuleId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Pattern { get; set; } = string.Empty;
        public Guid TargetCategoryId { get; set; }
        public Guid? TargetBankAccountId { get; set; }
        public Guid? TargetMerchantId { get; set; }
        public string? NewMerchantName { get; set; }
        public int Priority { get; set; } = 10;
        public bool ShiftToNextMonth { get; set; }
        public bool ApplyImmediately { get; set; } = true;
        public bool OverwriteExisting { get; set; } = false;
    }

    public class SaveSplitsDto
    {
        public Guid TransactionId { get; set; }
        public List<SplitLineDto> Splits { get; set; } = new();
    }

    public class SplitLineDto
    {
        public decimal Amount { get; set; }
        public Guid? CategoryId { get; set; }
        public Guid? MerchantId { get; set; }
        public string? Notes { get; set; }
    }
}
