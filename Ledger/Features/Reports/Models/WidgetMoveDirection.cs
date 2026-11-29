namespace Ledger.Features.Reports.Models;

/// <summary>
/// Sens de déplacement d'un widget dans la grille de son tableau de bord.
/// </summary>
public enum WidgetMoveDirection
{
    /// <summary>Échange le widget avec celui qui le précède.</summary>
    Up,

    /// <summary>Échange le widget avec celui qui le suit.</summary>
    Down
}
