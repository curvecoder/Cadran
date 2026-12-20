namespace Ledger.Features.Categories.Services;

/// <summary>
/// Icône proposée par le sélecteur ; ses mots-clés de recherche et le nom de son groupe
/// sont lus dans les fichiers de langue pour que la recherche fonctionne dans chaque langue.
/// </summary>
/// <param name="ClassName">Classe Bootstrap Icons (ex. <c>bi-cart3</c>).</param>
/// <param name="Group">Groupe d'affichage de l'icône.</param>
public sealed record CategoryIcon(string ClassName, CategoryIconGroup Group)
{
    /// <summary>Clé de langue des mots-clés de recherche de l'icône.</summary>
    public string KeywordsKey => $"IconKeywords.{ClassName}";

    /// <summary>Clé de langue du nom du groupe de l'icône.</summary>
    public string GroupLabelKey => $"Categories.IconGroup{Group}";
}
