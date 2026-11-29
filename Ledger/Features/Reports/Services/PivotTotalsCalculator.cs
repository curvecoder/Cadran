using Ledger.Features.Reports.Models;

namespace Ledger.Features.Reports.Services;

/// <summary>
/// Calcule les totaux du tableau croisé par sens (revenus, dépenses, épargne, solde signé) et la part de chaque ligne dans le total de son sens.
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
            result.SavingsColumnTotals[colKey] = 0m;
        }

        AccumulateValueTotals(result, colKeys);

        var columnFlows = SumFlowsByColumn(result, colKeys);
        var periodFlows = SumFlows(columnFlows.Values);
        switch (result.Query.MetricType)
        {
            case PivotMetricType.Sum:
                ApplyFlowSums(result, columnFlows, periodFlows);
                break;
            case PivotMetricType.Average:
                ApplyFlowAverages(result, columnFlows, periodFlows);
                break;
        }

        ApplyPercentages(result);
    }

    // Somme des valeurs affichées : seul total pertinent en métrique Nombre, écrasé par le solde en métrique Somme.
    private static void AccumulateValueTotals(PivotResultDto result, List<string> colKeys)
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
        result.SavingsTotal = 0m;
        result.GrandTotal = result.Rows.Sum(r => r.RowTotal);
    }

    private static Dictionary<string, PivotCellFlows> SumFlowsByColumn(PivotResultDto result, List<string> colKeys) =>
        colKeys.ToDictionary(
            colKey => colKey,
            colKey => SumFlows(result.Rows.Select(row => row.CellFlows.TryGetValue(colKey, out var flows) ? flows : new PivotCellFlows())),
            StringComparer.Ordinal);

    private static PivotCellFlows SumFlows(IEnumerable<PivotCellFlows> cells)
    {
        var total = new PivotCellFlows();
        foreach (var cell in cells)
        {
            total.IncomeAmount += cell.IncomeAmount;
            total.IncomeCount += cell.IncomeCount;
            total.ExpenseAmount += cell.ExpenseAmount;
            total.ExpenseCount += cell.ExpenseCount;
            total.SavingsAmount += cell.SavingsAmount;
            total.SavingsCount += cell.SavingsCount;
        }

        return total;
    }

    // L'argent mis de côté n'est pas une dépense de consommation : il a sa ligne, et le solde reste ce qui demeure sur les comptes.
    private static void ApplyFlowSums(PivotResultDto result, Dictionary<string, PivotCellFlows> columnFlows, PivotCellFlows periodFlows)
    {
        foreach (var (colKey, flows) in columnFlows)
        {
            result.IncomeColumnTotals[colKey] = flows.IncomeAmount;
            result.ExpenseColumnTotals[colKey] = flows.ExpenseAmount;
            result.SavingsColumnTotals[colKey] = flows.SavingsAmount;
            result.ColumnTotals[colKey] = flows.IncomeAmount - flows.ExpenseAmount - flows.SavingsAmount;
        }

        result.IncomeTotal = periodFlows.IncomeAmount;
        result.ExpenseTotal = periodFlows.ExpenseAmount;
        result.SavingsTotal = periodFlows.SavingsAmount;
        result.GrandTotal = periodFlows.IncomeAmount - periodFlows.ExpenseAmount - periodFlows.SavingsAmount;
    }

    // Additionner des moyennes de lignes ne veut rien dire : la moyenne d'un sens se recalcule sur ses montants et ses opérations.
    private static void ApplyFlowAverages(PivotResultDto result, Dictionary<string, PivotCellFlows> columnFlows, PivotCellFlows periodFlows)
    {
        foreach (var (colKey, flows) in columnFlows)
        {
            result.IncomeColumnTotals[colKey] = Average(flows.IncomeAmount, flows.IncomeCount);
            result.ExpenseColumnTotals[colKey] = Average(flows.ExpenseAmount, flows.ExpenseCount);
            result.SavingsColumnTotals[colKey] = Average(flows.SavingsAmount, flows.SavingsCount);
        }

        result.IncomeTotal = Average(periodFlows.IncomeAmount, periodFlows.IncomeCount);
        result.ExpenseTotal = Average(periodFlows.ExpenseAmount, periodFlows.ExpenseCount);
        result.SavingsTotal = Average(periodFlows.SavingsAmount, periodFlows.SavingsCount);
    }

    private static decimal Average(decimal amount, int count) => count > 0 ? Math.Round(amount / count, 2) : 0m;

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
