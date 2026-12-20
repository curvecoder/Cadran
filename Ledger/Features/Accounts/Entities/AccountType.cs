using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Ledger.Features.Accounts.Entities;

/// <summary>
/// Types de comptes et supports financiers selon la typologie bancaire française.
/// </summary>
public enum AccountType
{
    // Comptes de gestion courante / liquidités
    [Display(Name = "AccountTypeNames.Checking")]
    Checking = 0,

    [Display(Name = "AccountTypeNames.CreditCard")]
    CreditCard = 2,

    [Display(Name = "AccountTypeNames.Cash")]
    Cash = 4,

    // Épargne réglementée
    [Display(Name = "AccountTypeNames.LivretA")]
    LivretA = 10,

    [Display(Name = "AccountTypeNames.Ldds")]
    Ldds = 11,

    [Display(Name = "AccountTypeNames.Lep")]
    Lep = 12,

    [Display(Name = "AccountTypeNames.LivretJeune")]
    LivretJeune = 13,

    // Épargne bancaire et logement
    [Display(Name = "AccountTypeNames.Savings")]
    Savings = 1,

    [Display(Name = "AccountTypeNames.Pel")]
    Pel = 20,

    [Display(Name = "AccountTypeNames.Cel")]
    Cel = 21,

    [Display(Name = "AccountTypeNames.Cat")]
    Cat = 22,

    // Placements, bourse et titres
    [Display(Name = "AccountTypeNames.Pea")]
    Pea = 30,

    [Display(Name = "AccountTypeNames.Investment")]
    Investment = 3,

    [Display(Name = "AccountTypeNames.PartsSociales")]
    PartsSociales = 31,

    [Display(Name = "AccountTypeNames.AssuranceVie")]
    AssuranceVie = 32,

    [Display(Name = "AccountTypeNames.Per")]
    Per = 33,

    [Display(Name = "AccountTypeNames.Crypto")]
    Crypto = 34
}

public static class AccountTypeExtensions
{
    /// <summary>
    /// Retourne la clé de langue du nom du type, portée par l'attribut Display et traduite par la vue.
    /// </summary>
    /// <param name="type">Type de compte.</param>
    /// <returns>La clé <c>AccountTypeNames.&lt;Type&gt;</c>, ou le nom technique d'une valeur non déclarée.</returns>
    public static string GetDisplayNameKey(this AccountType type)
    {
        var member = typeof(AccountType).GetMember(type.ToString());
        if (member.Length > 0)
        {
            var displayAttr = member[0].GetCustomAttribute<DisplayAttribute>();
            if (displayAttr?.Name != null)
            {
                return displayAttr.Name;
            }
        }
        return type.ToString();
    }

    /// <summary>
    /// Indique si ce type de compte correspond à des liquidités courantes (compte de dépôt, espèces).
    /// </summary>
    public static bool IsLiquid(this AccountType type)
    {
        return type is AccountType.Checking or AccountType.Cash;
    }

    /// <summary>
    /// Indique si ce type de compte correspond à de l'épargne ou des investissements.
    /// </summary>
    public static bool IsSavingsOrInvestment(this AccountType type)
    {
        return type is AccountType.LivretA
            or AccountType.Ldds
            or AccountType.Lep
            or AccountType.LivretJeune
            or AccountType.Savings
            or AccountType.Pel
            or AccountType.Cel
            or AccountType.Cat
            or AccountType.Pea
            or AccountType.Investment
            or AccountType.PartsSociales
            or AccountType.AssuranceVie
            or AccountType.Per
            or AccountType.Crypto;
    }

    /// <summary>
    /// Retourne la classe CSS Bootstrap pour le badge du type de compte.
    /// </summary>
    public static string GetBadgeClass(this AccountType type)
    {
        return type switch
        {
            AccountType.Checking => "bg-primary-subtle text-primary",
            AccountType.CreditCard => "bg-warning-subtle text-warning",
            AccountType.Cash => "bg-secondary-subtle text-secondary",
            AccountType.LivretA or AccountType.Ldds or AccountType.Lep or AccountType.LivretJeune or AccountType.Savings or AccountType.Pel or AccountType.Cel or AccountType.Cat => "bg-info-subtle text-info",
            AccountType.Pea or AccountType.Investment or AccountType.PartsSociales or AccountType.AssuranceVie or AccountType.Per or AccountType.Crypto => "bg-success-subtle text-success",
            _ => "bg-secondary-subtle text-secondary"
        };
    }
}
