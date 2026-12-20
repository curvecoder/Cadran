using Ledger.Domain.Entities;
using Ledger.Features.Accounts.Entities;
using Ledger.Features.Security.Context;
using Ledger.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace Ledger.Features.Accounts.Services;

/// <summary>
/// Service gérant les statuts personnalisés d'opérations bancaires.
/// </summary>
public sealed class TransactionStatusService(
    AppDbContext dbContext,
    ICurrentUserService currentUserService,
    ILogger<TransactionStatusService> logger,
    IStringLocalizer localizer) : ITransactionStatusService
{
    public async Task<List<TransactionCustomStatus>> GetAllStatusesAsync(CancellationToken cancellationToken = default)
    {
        var userId = currentUserService.UserId;
        if (!string.IsNullOrEmpty(userId))
        {
            await EnsureDefaultStatusesForUserAsync(userId, cancellationToken).ConfigureAwait(false);
        }

        await EnsureDefaultTranslationsAsync(cancellationToken).ConfigureAwait(false);

        return await dbContext.TransactionStatuses
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.Name)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<TransactionCustomStatus?> GetDefaultStatusAsync(CancellationToken cancellationToken = default)
    {
        var statuses = await GetAllStatusesAsync(cancellationToken).ConfigureAwait(false);
        return statuses.FirstOrDefault(s => s.IsDefault)
            ?? statuses.FirstOrDefault(s => string.Equals(s.Code, "Cleared", StringComparison.Ordinal))
            ?? statuses.FirstOrDefault();
    }

    public Task<TransactionCustomStatus?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.TransactionStatuses.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task<TransactionCustomStatus> CreateAsync(TransactionCustomStatus status, CancellationToken cancellationToken = default)
    {
        var userId = currentUserService.UserId ?? string.Empty;
        status.UserId = userId;

        if (status.IsDefault)
        {
            var otherDefaults = await dbContext.TransactionStatuses
                .Where(s => s.IsDefault)
                .ToListAsync(cancellationToken).ConfigureAwait(false);

            foreach (var s in otherDefaults)
            {
                s.IsDefault = false;
            }
        }

        var maxOrder = await dbContext.TransactionStatuses
            .MaxAsync(s => (int?)s.DisplayOrder, cancellationToken).ConfigureAwait(false) ?? 0;
        status.DisplayOrder = maxOrder + 1;

        dbContext.TransactionStatuses.Add(status);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        logger.LogInformation("Nouveau statut '{StatusName}' créé pour l'utilisateur {UserId}.", status.Name, userId);
        return status;
    }

    public async Task<TransactionCustomStatus> UpdateAsync(TransactionCustomStatus status, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.TransactionStatuses.FirstOrDefaultAsync(s => s.Id == status.Id, cancellationToken).ConfigureAwait(false);
        if (existing == null)
        {
            throw new KeyNotFoundException("Statut introuvable.");
        }

        existing.Name = status.Name.Trim();
        existing.Description = string.IsNullOrWhiteSpace(status.Description) ? null : status.Description.Trim();
        existing.ColorHex = string.IsNullOrWhiteSpace(status.ColorHex) ? "#3b82f6" : status.ColorHex.Trim();
        existing.IconName = string.IsNullOrWhiteSpace(status.IconName) ? "bi-check-circle" : status.IconName.Trim();

        if (status.IsDefault && !existing.IsDefault)
        {
            var otherDefaults = await dbContext.TransactionStatuses
                .Where(s => s.Id != existing.Id && s.IsDefault)
                .ToListAsync(cancellationToken).ConfigureAwait(false);

            foreach (var s in otherDefaults)
            {
                s.IsDefault = false;
            }
            existing.IsDefault = true;
        }
        else if (!status.IsDefault && existing.IsDefault)
        {
            // Conserver au moins un statut par défaut si possible
            existing.IsDefault = false;
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Statut '{StatusName}' ({StatusId}) mis à jour.", existing.Name, existing.Id);
        return existing;
    }

    public async Task<(bool Success, string? ErrorMessage)> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var status = await dbContext.TransactionStatuses.FirstOrDefaultAsync(s => s.Id == id, cancellationToken).ConfigureAwait(false);
        if (status == null)
        {
            return (false, "Statut introuvable.");
        }

        if (status.IsSystem)
        {
            return (false, localizer["Statuses.BaseStatusesUndeletable"].Value);
        }

        var usedCount = await dbContext.Transactions.CountAsync(t => t.CustomStatusId == id, cancellationToken).ConfigureAwait(false);
        if (usedCount > 0)
        {
            return (false, localizer["Statuses.StatusInUse", usedCount].Value);
        }

        dbContext.TransactionStatuses.Remove(status);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        logger.LogInformation("Statut '{StatusName}' ({StatusId}) supprimé.", status.Name, id);
        return (true, null);
    }

    public Task<int> GetTransactionCountForStatusAsync(Guid statusId, CancellationToken cancellationToken = default)
    {
        return dbContext.Transactions.CountAsync(t => t.CustomStatusId == statusId, cancellationToken);
    }

    public async Task EnsureDefaultStatusesForUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(userId)) return;

        var statuses = await dbContext.TransactionStatuses
            .IgnoreQueryFilters()
            .Where(s => s.UserId == userId)
            .OrderBy(s => s.DisplayOrder)
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        if (statuses.Count == 0)
        {
            var defaults = DefaultTransactionStatuses.CreateFor(userId);
            dbContext.TransactionStatuses.AddRange(defaults.All);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            statuses = [.. defaults.All];
            logger.LogInformation("Statuts par défaut créés pour l'utilisateur {UserId}.", userId);
            await EnsureDefaultTranslationsAsync(cancellationToken).ConfigureAwait(false);
        }

        await LinkTransactionsWithoutStatusAsync(userId, statuses, cancellationToken).ConfigureAwait(false);
    }

    private async Task LinkTransactionsWithoutStatusAsync(string userId, List<TransactionCustomStatus> statuses, CancellationToken cancellationToken)
    {
        // Une opération sans statut personnalisé (antérieure aux statuts, ou saisie à la main avant qu'elle n'en reçoive un)
        // n'a ni la traduction, ni l'icône, ni la couleur de son statut : on la rattache au statut système de même code.
        // Sans statut système correspondant, elle reste sans statut : l'afficher sous un autre statut contredirait ses filtres et ses totaux.
        var transactionsWithoutStatus = await dbContext.Transactions
            .IgnoreQueryFilters()
            .Where(t => t.UserId == userId && t.CustomStatusId == null)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        if (transactionsWithoutStatus.Count == 0) return;

        foreach (var transaction in transactionsWithoutStatus)
        {
            var code = transaction.Status.ToString();
            transaction.CustomStatusId = statuses.Find(s => s.IsSystem && string.Equals(s.Code, code, StringComparison.Ordinal))?.Id;
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task EnsureDefaultTranslationsAsync(CancellationToken cancellationToken)
    {
        var statuses = await dbContext.TransactionStatuses
            .Where(s => s.Code != null && s.Code != "")
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        if (statuses.Count == 0) return;

        var statusIds = statuses.Select(s => s.Id).ToHashSet();
        var existingTranslations = await dbContext.EntityTranslations
            .Where(t => t.EntityType == "TransactionCustomStatus" && statusIds.Contains(t.EntityId) && t.Field == "Name")
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var existingKeySet = existingTranslations
            .Select(t => $"{t.EntityId}:{t.LanguageCode.ToLowerInvariant()}")
            .ToHashSet(StringComparer.Ordinal);

        var toAdd = StatusTranslationPlanner.PlanMissing(statuses, existingKeySet);

        if (toAdd.Count > 0)
        {
            dbContext.EntityTranslations.AddRange(toAdd);
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                logger.LogInformation("Ajout de {Count} traductions de statuts par défaut (EN, ES, DE).", toAdd.Count);
            }
            catch (DbUpdateException ex)
            {
                logger.LogWarning(ex, "Concurrence lors de l'insertion des traductions par défaut des statuts.");
            }
        }
    }

    public async Task<int> DeduplicateStatusesAsync(CancellationToken cancellationToken = default)
    {
        var allStatuses = await dbContext.TransactionStatuses
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        if (allStatuses.Count == 0)
        {
            return 0;
        }

        var usedStatusIdsList = await dbContext.Transactions
            .IgnoreQueryFilters()
            .Where(t => t.CustomStatusId != null)
            .Select(t => t.CustomStatusId)
            .Distinct()
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var usedStatusIds = usedStatusIdsList
            .Where(id => id.HasValue)
            .Select(id => id.GetValueOrDefault())
            .ToHashSet();

        var toDelete = DuplicateStatusSelector.SelectRemovable(allStatuses, usedStatusIds);
        if (toDelete.Count == 0)
        {
            return 0;
        }

        var deletedIds = toDelete.Select(s => s.Id).ToHashSet();
        var orphanTranslations = await dbContext.EntityTranslations
            .Where(t => t.EntityType == "TransactionCustomStatus" && deletedIds.Contains(t.EntityId))
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        if (orphanTranslations.Count > 0)
        {
            dbContext.EntityTranslations.RemoveRange(orphanTranslations);
        }

        dbContext.TransactionStatuses.RemoveRange(toDelete);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // En cas d'exécution concurrente (ex: démarrage simultané d'hôtes de tests E2E),
            // les doublons ont déjà été purgés par l'autre instance.
            logger.LogWarning(ex, "Concurrence détectée lors de la suppression des doublons de statuts d'opérations.");
            return 0;
        }

        logger.LogInformation("Nettoyage des statuts d'opérations terminé : {DeletedCount} doublon(s) non utilisé(s) supprimé(s).", toDelete.Count);
        return toDelete.Count;
    }
}
