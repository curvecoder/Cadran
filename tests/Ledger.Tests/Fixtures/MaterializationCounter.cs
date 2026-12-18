using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Ledger.Tests.Fixtures;

/// <summary>
/// Compte les entités d'un type matérialisées par EF Core, pour vérifier qu'une page ne charge pas plus d'entités qu'elle n'en affiche.
/// Les projections (Select vers un autre type) ne sont pas comptées.
/// </summary>
public sealed class MaterializationCounter<TEntity> : IMaterializationInterceptor
{
    private int _count;

    public int Count => _count;

    public void Reset() => _count = 0;

    public object InitializedInstance(MaterializationInterceptionData materializationData, object entity)
    {
        if (entity is TEntity)
        {
            Interlocked.Increment(ref _count);
        }

        return entity;
    }
}
