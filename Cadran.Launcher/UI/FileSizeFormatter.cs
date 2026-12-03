using System.Globalization;
using Microsoft.Extensions.Localization;

namespace Cadran.Launcher.UI;

/// <summary>
/// Affiche une taille de fichier avec l'unité et le séparateur décimal de la langue courante.
/// </summary>
internal sealed class FileSizeFormatter(IStringLocalizer localizer)
{
    private const double BytesPerKilobyte = 1024.0;
    private const double BytesPerMegabyte = 1024.0 * 1024.0;

    public string Format(long bytes)
    {
        var (key, value) = bytes switch
        {
            >= 1024 * 1024 => ("Backups.SizeMegabytes", bytes / BytesPerMegabyte),
            >= 1024 => ("Backups.SizeKilobytes", bytes / BytesPerKilobyte),
            _ => ("Backups.SizeBytes", (double)bytes)
        };

        return string.Format(CultureInfo.CurrentCulture, localizer[key], value);
    }
}
