namespace Ledger.Tests.E2E.Infrastructure.Coverage;

/// <summary>
/// Plage de couverture par blocs de V8 : décalages en unités UTF-16 du source du script, fin exclue.
/// </summary>
/// <param name="StartOffset">Décalage du premier caractère de la plage.</param>
/// <param name="EndOffset">Décalage qui suit le dernier caractère de la plage.</param>
/// <param name="Count">Nombre d'exécutions de la plage.</param>
public sealed record CoverageRange(int StartOffset, int EndOffset, int Count)
{
    /// <summary>
    /// Nombre de caractères couverts par la plage.
    /// </summary>
    public int Length => EndOffset - StartOffset;
}
