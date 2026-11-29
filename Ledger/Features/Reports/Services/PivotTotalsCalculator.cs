using Ledger.Features.Reports.Models;

namespace Ledger.Features.Reports.Services;

/// <summary>
/// Calcule les totaux du tableau croisé par sens (revenus, dépenses, solde signé) et la part de chaque ligne dans le total de son sens.
/// </summary>
internal static class PivotTotalsCalculator
{
    /// <summary>
    /// Renseigne les totaux de colonnes, les totaux globaux et les pourcentages de lignes du résultat.
    /// </summary>
    public static void Apply(PivotResultDto result)
    {
        var colKeys = result.Columns.Select(c => c.Key).ToList();
        foreach (var colKey in colKeys)
        {
            result.ColumnTotals[colKey] = 0m;
            result.IncomeColumnTotals[colKey] = 0m;
            result.ExpenseColumnTotals[colKey] = 0m;
        }

        if (result.Query.MetricType == PivotMetricType.Sum)
        {
            AccumulateFlowTotals(result, colKeys);
        }
        else
        {
            AccumulateMetricTotals(result, colKeys);
        }

        ApplyPercentages(result);
    }

    // En métrique Somme, le solde se lit revenus moins dépenses ; additionner les montants des deux sens n'aurait pas de sens.
    private static void AccumulateFlowTotals(PivotResultDto result, List<string> colKeys)
    {
        var byCategory = result.Query.RowDimension == PivotRowDimension.Category;
        foreach (var row in result.Rows)
        {
            foreach (var colKey in colKeys)
            {
                var (income, expense) = byCategory ? CategoryFlows(row, colKey) : GrossFlows(row, colKey);
                result.IncomeColumnTotals[colKey] += income;
                result.ExpenseColumnTotals[colKey] += expense;
            }
        }

        foreach (var colKey in colKeys)
        {
            result.ColumnTotals[colKey] = result.IncomeColumnTotals[colKey] - result.ExpenseColumnTotals[colKey];
        }

        result.IncomeTotal = result.IncomeColumnTotals.Values.Sum();
        result.ExpenseTotal = result.ExpenseColumnTotals.Values.Sum();
        result.GrandTotal = result.IncomeTotal - result.ExpenseTotal;
    }

    // Une ligne de catégorie porte un montant positif dans son propre sens, remboursements déjà déduits.
    private static (decimal Income, decimal Expense) CategoryFlows(PivotRowDto row, string colKey)
    {
        var value = row.CellValues.TryGetValue(colKey, out var v) ? v : 0m;
        return row.IsIncome ? (value, 0m) : (0m, value);
    }

    // Une ligne de compte ou de commerçant ne porte que le net : les flux bruts gardent les entrées et sorties qu'il compense.
    private static (decimal Income, decimal Expense) GrossFlows(PivotRowDto row, string colKey)
    {
        var credits = row.CellCredits.TryGetValue(colKey, out var c) ? c : 0m;
        var debits = row.CellDebits.TryGetValue(colKey, out var d) ? d : 0m;
        return (credits, debits);
    }

    // Nombre d'opérations ou montant moyen : pas de sens à opposer, on conserve la somme des valeurs.
    private static void AccumulateMetricTotals(PivotResultDto result, List<string> colKeys)
    {
        foreach (var row in result.Rows)
        {
            foreach (var colKey in colKeys)
            {
                if (row.CellValues.TryGetValue(colKey, out var value))
                {
                    result.ColumnTotals[colKey] += value;
                }
            }
        }

        result.IncomeTotal = 0m;
        result.ExpenseTotal = 0m;
        result.GrandTotal = result.Rows.Sum(r => r.RowTotal);
    }

    private static void ApplyPercentages(PivotResultDto result)
    {
        var byCategory = result.Query.RowDimension == PivotRowDimension.Category;
        var groups = result.Rows.GroupBy(row => byCategory ? row.IsIncome : row.RowTotal >= 0);

        foreach (var group in groups)
        {
            // Les lignes à plat de net négatif sont des sorties : leur part se lit en valeur positive sur le total des sorties.
            var direction = byCategory || group.Key ? 1m : -1m;
            var denominator = group.Sum(row => row.RowTotal * direction);
            if (denominator <= 0)
            {
                continue;
            }

            foreach (var row in group)
            {
                ApplyPercentage(row, denominator, direction);
            }
        }
    }

    private static void ApplyPercentage(PivotRowDto row, decimal denominator, decimal direction)
    {
        row.PercentOfGrandTotal = Math.Round(row.RowTotal * direction / denominator * 100m, 1);
        foreach (var sub in row.SubRows)
        {
            ApplyPercentage(sub, denominator, direction);
        }
    }
}
