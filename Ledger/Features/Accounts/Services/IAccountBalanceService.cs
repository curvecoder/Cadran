using Ledger.Features.Accounts.Entities;

namespace Ledger.Features.Accounts.Services;

/// <summary>
/// Synthèse financière et soldes calculés pour un compte bancaire.
/// </summary>
public record AccountBalanceSummaryDto(
    Guid AccountId,
    string AccountName,
    string BankName,
    AccountType Type,
    decimal CurrentBalance,
    decimal ClearedBalance,
    decimal PendingBalance,
    string Currency,
    Guid? CustomAccountTypeId = null,
    string? CustomAccountTypeName = null,
    string? CustomAccountTypeColor = null,
    string? CustomAccountTypeIcon = null,
    AccountCategoryGroup? CustomCategoryGroup = null);

/// <summary>
/// Totaux du patrimoine dans une devise : seuls les comptes tenus dans cette devise y contribuent.
/// </summary>
/// <param name="Currency">Code ISO 4217 des comptes cumulés.</param>
/// <param name="NetWorth">Liquidités plus épargne moins dettes.</param>
/// <param name="LiquidAssets">Total des liquidités.</param>
/// <param name="Savings">Total de l'épargne et des placements.</param>
/// <param name="Debts">Total des dettes, exprimé en valeur positive.</param>
public record CurrencyTotalsDto(string Currency, decimal NetWorth, decimal LiquidAssets, decimal Savings, decimal Debts);

/// <summary>
/// Synthèse financière globale du patrimoine de l'utilisateur.
/// </summary>
/// <param name="TotalsByCurrency">Totaux par devise, la plus représentée en premier ; vide sans compte actif.</param>
/// <param name="Accounts">Soldes des comptes actifs, triés par nom.</param>
public record DashboardSummaryDto(
    IReadOnlyList<CurrencyTotalsDto> TotalsByCurrency,
    IReadOnlyList<AccountBalanceSummaryDto> Accounts);

/// <summary>
/// Contrat du service de calcul des soldes et synthèses de comptes bancaires.
/// </summary>
public interface IAccountBalanceService
{
    /// <summary>
    /// Calcule la synthèse et les soldes d'un compte bancaire identifié.
    /// </summary>
    /// <param name="accountId">Identifiant unique du compte bancaire.</param>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>Synthèse détaillée des soldes du compte.</returns>
    Task<AccountBalanceSummaryDto> GetAccountBalanceAsync(Guid accountId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Calcule la synthèse globale de l'ensemble des comptes de l'utilisateur connecté.
    /// </summary>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>Synthèse globale du patrimoine et liste des soldes par compte.</returns>
    Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Calcule le solde d'un compte bancaire à une date passée ou cible donnée.
    /// </summary>
    /// <param name="accountId">Identifiant unique du compte bancaire.</param>
    /// <param name="targetDate">Date cible jusqu'à laquelle les transactions sont prises en compte.</param>
    /// <param name="cancellationToken">Jeton d'annulation de l'opération asynchrone.</param>
    /// <returns>Montant du solde calculé à la date cible.</returns>
    Task<decimal> CalculateBalanceAtDateAsync(Guid accountId, DateTime targetDate, CancellationToken cancellationToken = default);
}
