using System.Text.RegularExpressions;
using Ledger.Features.Recurring.Entities;
using Ledger.Features.Recurring.Services;
using Ledger.Features.RulesEngine.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Features.Accounts.Pages;

// Modification, depuis la liste des opérations, de la règle ou de la charge récurrente qui correspond déjà à une opération.
public abstract partial class TransactionOperationsPageModelBase
{
    private MatchingRuleEditor MatchingRuleEditor => new(DbContext, RulesEngineService);

    /// <summary>Renvoie en JSON les règles qui correspondent déjà à l'opération, dans l'ordre d'application du moteur.</summary>
    public async Task<IActionResult> OnGetMatchingRulesAsync(Guid transactionId, CancellationToken cancellationToken = default)
    {
        return new JsonResult(await MatchingRuleEditor.ListForTransactionAsync(transactionId, cancellationToken));
    }

    /// <summary>Modifie la règle choisie depuis la modale de l'opération ; 404 si elle n'existe pas pour l'utilisateur.</summary>
    public async Task<IActionResult> OnPostUpdateRuleFromTransactionAsync([FromBody] QuickRuleDto dto, CancellationToken cancellationToken = default)
    {
        var validationError = ValidateQuickRule(dto);
        if (validationError is not null)
        {
            return BadRequest(validationError);
        }

        if (dto.RuleId is not { } ruleId)
        {
            return BadRequest(Localizer["Transactions.RuleIdMissing"].Value);
        }

        // Le tiers demandé n'est créé que si la règle existe : un 404 ne doit laisser aucun tiers orphelin.
        if (!await DbContext.CategorizationRules.AnyAsync(r => r.Id == ruleId, cancellationToken))
        {
            return NotFound(Localizer["Transactions.RuleNotFound"].Value);
        }

        var targetMerchantId = await ResolveTargetMerchantIdAsync(dto.TargetMerchantId, dto.NewMerchantName, cancellationToken);
        var rule = await MatchingRuleEditor.UpdateAsync(ruleId, new RuleChanges(
            dto.Name,
            dto.Pattern,
            dto.TargetCategoryId,
            targetMerchantId,
            dto.TargetBankAccountId,
            dto.Priority > 0 ? dto.Priority : 10,
            dto.ShiftToNextMonth), cancellationToken);
        if (rule is null)
        {
            return NotFound(Localizer["Transactions.RuleNotFound"].Value);
        }

        var appliedCount = dto.ApplyImmediately
            ? await RulesEngineService.ApplyRulesToDatabaseAsync(
                overwriteExisting: dto.OverwriteExisting,
                bankAccountId: dto.TargetBankAccountId,
                singleRuleId: rule.Id,
                cancellationToken: cancellationToken)
            : 0;

        return new JsonResult(new { success = true, ruleId = rule.Id, ruleName = rule.Name, appliedCount });
    }

    /// <summary>Renvoie en JSON les charges récurrentes qui correspondent déjà à l'opération, la plus proche en montant d'abord.</summary>
    public async Task<IActionResult> OnGetMatchingRecurringAsync(Guid transactionId, CancellationToken cancellationToken = default)
    {
        var provider = new MatchingRecurringExpenseProvider(DbContext, RecurringExpenseService);
        return new JsonResult(await provider.ListForTransactionAsync(transactionId, cancellationToken));
    }

    /// <summary>Modifie la charge récurrente choisie depuis la modale de l'opération ; 404 si elle n'existe pas pour l'utilisateur.</summary>
    public async Task<IActionResult> OnPostUpdateRecurringFromTransactionAsync(
        [FromBody] CreateRecurringDto dto,
        CancellationToken cancellationToken = default)
    {
        if (dto is not { ExpenseId: { } expenseId } || string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Pattern) || dto.ExpectedAmount <= 0)
        {
            return BadRequest(Localizer["Transactions.RecurringUpdateDataIncomplete"].Value);
        }

        var updated = await RecurringExpenseService.UpdateAsync(new RecurringExpense
        {
            Id = expenseId,
            UserId = string.Empty,
            Name = dto.Name,
            Pattern = dto.Pattern,
            ExpectedAmount = dto.ExpectedAmount,
            ExpectedDayOfMonth = dto.ExpectedDayOfMonth,
            Frequency = dto.Frequency,
            AmountTolerancePercentage = dto.AmountTolerancePercentage ?? 0.05m,
            TargetCategoryId = dto.TargetCategoryId,
            TargetBankAccountId = dto.TargetBankAccountId,
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
            IsActive = true
        }, cancellationToken);
        if (updated is null)
        {
            return NotFound(Localizer["Transactions.RecurringNotFound"].Value);
        }

        return new JsonResult(new { success = true, expenseId = updated.Id, expenseName = updated.Name });
    }

    private string? ValidateQuickRule(QuickRuleDto? dto)
    {
        if (dto is null || string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Pattern) || dto.TargetCategoryId == Guid.Empty)
        {
            return Localizer["Transactions.RuleDataIncomplete"].Value;
        }

        try
        {
            _ = new Regex(dto.Pattern.Trim(), RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(500));
            return null;
        }
        catch (ArgumentException)
        {
            // Un motif saisi à la main peut être syntaxiquement faux : il est refusé par une erreur 400 lisible plutôt qu'enregistré.
            return Localizer["Transactions.RulePatternInvalid"].Value;
        }
    }
}
