namespace Cadran.Launcher.Configuration;

/// <summary>
/// Magasin de paramètres sans persistance, pour les exécutions qui ne doivent pas modifier le <c>launcher.json</c> de l'utilisateur (capture de documentation).
/// </summary>
internal sealed class InMemoryLauncherConfigurationStore(LauncherSettings initialSettings) : ILauncherConfigurationStore
{
    private LauncherSettings _settings = initialSettings;

    public LauncherSettings LoadSettings() => _settings;

    public void SaveSettings(LauncherSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
    }
}
