using Ledger.Features.Accounts.Entities;
using Ledger.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Features.Accounts.Services;

/// <summary>
/// Service de calcul des soldes bancaires et d'agrégation financière.
/// Bénéficie nativement du filtre global multi-utilisateur appliqué sur AppDbContext.
/// </summary>
public sealed class AccountBalanceService(
    AppDbContext dbContext,
    Ledger.Infrastructure.Configuration.ILocalizedEntityService localizedEntityService) : IAccountBalanceService
{
    public async Task<AccountBalanceSummaryDto> GetAccountBalanceAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        var account = await dbContext.BankAccounts
            .AsNoTracking()
            .Include(a => a.Bank)
            .Include(a => a.CustomAccountType)
            .FirstOrDefaultAsync(a => a.Id == accountId, cancellationToken)
.ConfigureAwait(false) ?? throw new KeyNotFoundException($"Compte bancaire {accountId} non trouvé.");

        var entries = await LoadBalanceEntriesAsync(dbContext.Transactions.Where(t => t.BankAccountId == accountId), cancellationToken).ConfigureAwait(false);
        var balances = AccountBalances.Of(account.InitialBalance, entries);

        string? customTypeName = account.CustomAccountType?.Name;
        if (account.CustomAccountType != null)
        {
            customTypeName = await localizedEntityService.GetTranslationAsync(
                "CustomAccountType",
                account.CustomAccountType.Id,
                "Name",
                account.CustomAccountType.Name,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        return new AccountBalanceSummaryDto(
            account.Id,
            account.Name,
            account.Bank?.Name ?? "Banque",
            account.Type,
            balances.Current,
            balances.Cleared,
            balances.Pending,
            account.Currency,
            account.CustomAccountTypeId,
            customTypeName,
            account.CustomAccountType?.ColorHex,
            account.CustomAccountType?.IconName,
            account.CustomAccountType?.CategoryGroup);
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken cancellationToken = default)
    {
        var accounts = await dbContext.BankAccounts
            .AsNoTracking()
            .Include(a => a.Bank)
            .Include(a => a.CustomAccountType)
            .Where(a => !a.IsArchived)
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var accountIds = accounts.ConvertAll(a => a.Id);
        var entriesByAccount = (await LoadBalanceEntriesAsync(dbContext.Transactions.Where(t => accountIds.Contains(t.BankAccountId)), cancellationToken).ConfigureAwait(false))
            .GroupBy(e => e.BankAccountId)
            .ToDictionary(g => g.Key, g => (IReadOnlyCollection<BalanceEntry>)g.ToList());

        // Tri en mémoire : SQLite ne sait pas ordonner sans tenir compte de la casse selon la culture, et sans tri explicite l'ordre dépend des identifiants Guid aléatoires.
        accounts.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));

        var summaries = new List<AccountBalanceSummaryDto>();

        // Sans taux de change, additionner des soldes de devises différentes donnerait un total faux : chaque devise a ses propres totaux.
        var totalsByCurrency = new Dictionary<string, NetWorthTotals>(StringComparer.Ordinal);

        var typeIds = accounts
            .Select(a => a.CustomAccountTypeId)
            .OfType<Guid>()
            .Distinct();

        var typeTranslations = await localizedEntityService.GetTranslationsAsync(
            "CustomAccountType",
            typeIds,
            "Name",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        foreach (var account in accounts)
        {
            var balances = AccountBalances.Of(account.InitialBalance, entriesByAccount.GetValueOrDefault(account.Id, []));

            var summary = ToSummary(account, balances, typeTranslations);

            summaries.Add(summary);

            var currency = account.Currency.ToUpperInvariant();
            if (!totalsByCurrency.TryGetValue(currency, out var totals))
            {
                totals = new NetWorthTotals();
                totalsByCurrency.Add(currency, totals);
            }

            totals.Add(account, balances.Current);
        }

        // La devise qui compte le plus de comptes vient en premier : c'est en général celle du foyer.
        var currencyTotals = totalsByCurrency
            .OrderByDescending(entry => entry.Value.AccountCount)
            .ThenBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => entry.Value.ToDto(entry.Key))
            .ToList();

        return new DashboardSummaryDto(currencyTotals, summaries);
    }

    public async Task<decimal> CalculateBalanceAtDateAsync(Guid accountId, DateTime targetDate, CancellationToken cancellationToken = default)
    {
        var initialBalance = await dbContext.BankAccounts
            .Where(a => a.Id == accountId)
            .Select(a => (decimal?)a.InitialBalance)
            .FirstOrDefaultAsync(cancellationToken)
.ConfigureAwait(false) ?? throw new KeyNotFoundException($"Compte bancaire {accountId} non trouvé.");

        var endOfTargetDay = targetDate.Date.AddDays(1);
        var entries = await LoadBalanceEntriesAsync(
            dbContext.Transactions.Where(t => t.BankAccountId == accountId && t.Date < endOfTargetDay),
            cancellationToken).ConfigureAwait(false);

        return AccountBalances.Of(initialBalance, entries).Current;
    }

    private static AccountBalanceSummaryDto ToSummary(BankAccount account, AccountBalances balances, IReadOnlyDictionary<Guid, string> typeTranslations)
    {
        string? localizedTypeName = account.CustomAccountType?.Name;
        if (account.CustomAccountTypeId != null && typeTranslations.TryGetValue(account.CustomAccountTypeId.Value, out var trans) && !string.IsNullOrWhiteSpace(trans))
        {
            localizedTypeName = trans;
        }

        return new AccountBalanceSummaryDto(
            account.Id,
            account.Name,
            account.Bank?.Name ?? "Banque",
            account.Type,
            balances.Current,
            balances.Cleared,
            balances.Pending,
            account.Currency,
            account.CustomAccountTypeId,
            localizedTypeName,
            account.CustomAccountType?.ColorHex,
            account.CustomAccountType?.IconName,
            account.CustomAccountType?.CategoryGroup);
    }

    private static Task<List<BalanceEntry>> LoadBalanceEntriesAsync(IQueryable<Transaction> transactions, CancellationToken cancellationToken) =>
        transactions
            .Select(t => new BalanceEntry(t.BankAccountId, t.Amount, t.Type, t.Status))
            .ToListAsync(cancellationToken);
}
