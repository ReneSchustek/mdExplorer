namespace MdExplorer.Core;

/// <summary>
/// Zentrale Pfade der Anwendung unter <c>%LOCALAPPDATA%\MdExplorer\</c>.
/// </summary>
/// <remarks>
/// <see cref="Default"/> rechnet nur und legt nichts an; das tut einmal der Start
/// (<see cref="AppPathLayout.EnsureDirectories"/> im <c>AppInitializer</c>). Statisch bleibt der
/// Zugang, weil Protokoll und Datenbankpfad schon gebraucht werden, bevor die Abhängigkeits-
/// verwaltung steht. Wer testen will, nimmt <see cref="AppPathLayout"/> mit eigener Wurzel.
/// <para>
/// Eine Laufprobe am fertigen Programm gibt den Ordner über <see cref="DataDirectoryVariable"/> vor.
/// Ohne diese Naht liefe jede Probe mit Datenbank, Einstellungen und Verlauf des Nutzers, denn
/// <see cref="Environment.GetFolderPath(Environment.SpecialFolder)"/> liest <c>LOCALAPPDATA</c> nicht.
/// </para>
/// </remarks>
public static class AppPaths
{
    /// <summary>Name des Anwendungsverzeichnisses unter <c>%LOCALAPPDATA%</c>.</summary>
    public const string ApplicationFolderName = "MdExplorer";

    /// <summary>Dateiname der primären SQLite-Datenbank.</summary>
    public const string DatabaseFileName = "app.db";

    /// <summary>Unterverzeichnis für tägliche Log-Dateien.</summary>
    public const string LogsFolderName = "logs";

    /// <summary>Dateiname der Settings-Datei.</summary>
    public const string SettingsFileName = "settings.json";

    /// <summary>Unterverzeichnis für Settings-Snapshots des Audit-Trails.</summary>
    public const string SettingsHistoryFolderName = "settings-history";

    /// <summary>Unterverzeichnis für die Benutzerdaten der eingebetteten Browser-Ansichten.</summary>
    public const string WebView2FolderName = "webview2";

    /// <summary>Dateiname der Settings-Diff-Audit-Datei (JSON-Lines, ein Eintrag pro Save).</summary>
    public const string SettingsAuditLogFileName = "settings-audit.log";

    /// <summary>
    /// Umgebungsvariable mit einem eigenen Datenordner für Laufproben. Ungesetzt oder leer gilt der
    /// Ordner unter <c>%LOCALAPPDATA%</c>.
    /// </summary>
    public const string DataDirectoryVariable = "MDEXPLORER_DATA_DIR";

    /// <summary>Die Pfade dieser Anwendung, im Normalfall unter dem Anwendungsverzeichnis des Benutzers.</summary>
    public static AppPathLayout Default { get; } = Resolve(
        Environment.GetEnvironmentVariable(DataDirectoryVariable),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

    /// <summary>
    /// <see langword="true"/>, wenn <see cref="DataDirectoryVariable"/> einen eigenen Ordner vorgibt.
    /// Dann bleibt alles außerhalb dieses Ordners unberührt, auch Sprungliste und Einzelinstanz.
    /// </summary>
    public static bool UsesCustomDataDirectory { get; } =
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(DataDirectoryVariable));

    /// <summary>Bestimmt den Datenordner aus dem Wert der Variable und dem Profilordner.</summary>
    /// <param name="customDirectory">Wert von <see cref="DataDirectoryVariable"/>, oder <see langword="null"/>.</param>
    /// <param name="localApplicationData">Der Ordner <c>%LOCALAPPDATA%</c> des Benutzers.</param>
    /// <exception cref="InvalidOperationException">Der vorgegebene Ordner ist kein absoluter Pfad.</exception>
    public static AppPathLayout Resolve(string? customDirectory, string localApplicationData)
    {
        if (string.IsNullOrWhiteSpace(customDirectory))
        {
            return new AppPathLayout(Path.Combine(localApplicationData, ApplicationFolderName));
        }

        // Ein relativer Pfad hinge vom Arbeitsverzeichnis des Aufrufers ab, und eine Probe landete je
        // nach Startort woanders. Abgewiesen wird laut, nicht still auf das Profil zurückgefallen:
        // Sonst liefe die Probe unbemerkt doch wieder gegen die echten Daten.
        string trimmed = customDirectory.Trim();
        if (!Path.IsPathFullyQualified(trimmed))
        {
            throw new InvalidOperationException(
                $"{DataDirectoryVariable} muss ein absoluter Pfad sein, angegeben war „{trimmed}“.");
        }
        return new AppPathLayout(Path.GetFullPath(trimmed));
    }
}
