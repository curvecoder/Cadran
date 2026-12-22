using System.Globalization;

namespace Ledger.Features.Reports.Services;

/// <summary>
/// Écrit un montant de rapport précédé de son signe (« + » pour une entrée, « - » pour une sortie), sans signe quand il est nul.
/// </summary>
public static class SignedAmountFormatter
{
    /// <summary>
    /// Écrit une valeur signée : son signe vient de la valeur elle-même.
    /// </summary>
    /// <param name="value">Montant signé.</param>
    /// <param name="format">Format numérique .NET (« N2 », « C2 »).</param>
    /// <param name="culture">Culture d'affichage.</param>
    /// <returns>Le montant précédé de son signe.</returns>
    public static string Format(decimal value, string format, CultureInfo culture) =>
        Format(value > 0, value, format, culture);

    /// <summary>
    /// Écrit un montant dont le sens est connu à part (entrée ou sortie), la valeur pouvant être stockée en absolu.
    /// </summary>
    /// <param name="isCredit">Vrai pour une entrée d'argent.</param>
    /// <param name="value">Montant, signé ou absolu.</param>
    /// <param name="format">Format numérique .NET (« N2 », « C2 »).</param>
    /// <param name="culture">Culture d'affichage.</param>
    /// <returns>Le montant précédé du signe de son sens.</returns>
    public static string Format(bool isCredit, decimal value, string format, CultureInfo culture)
    {
        var amount = Math.Abs(value).ToString(format, culture);

        // Un montant nul n'est ni une entrée ni une sortie : « + 0,00 » ou « - 0,00 » laisserait croire le contraire.
        if (value == 0) return amount;

        return $"{(isCredit ? "+" : "-")} {amount}";
    }
}
