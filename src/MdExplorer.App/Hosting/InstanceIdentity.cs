using System.IO;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using MdExplorer.Core;

namespace MdExplorer.App.Hosting;

/// <summary>
/// Namen von Sperre und Kanal, über die sich die Instanzen eines Benutzers finden.
/// </summary>
/// <remarks>
/// Je Benutzer, nicht je Sitzung: Datenbank und Einstellungen liegen im Profil des Benutzers.
/// Zwei Sitzungen desselben Benutzers teilten sie sich, deshalb gilt die Sperre über alle
/// Sitzungen hinweg. Die Kennung des Benutzers im Namen trennt verschiedene Benutzer am selben
/// Rechner. Gibt eine Laufprobe über <see cref="AppPaths.DataDirectoryVariable"/> einen eigenen
/// Datenordner vor, gehört dieser Ordner mit in den Namen: Die Probe läuft dann neben der echten
/// Anwendung, statt an sie weiterzureichen.
/// </remarks>
/// <param name="LockName">Name der Sperre, ohne Namensraum-Vorsilbe.</param>
/// <param name="PipeName">Name des Kanals.</param>
internal sealed record InstanceIdentity(string LockName, string PipeName)
{
    private const string Prefix = "MdExplorer-";

    // 16 Hexzeichen, 64 Bit, genügen, um Ordner einer Probe zu trennen.
    private const int DirectoryKeyLength = 16;

    /// <summary>Die Namen für den angemeldeten Benutzer.</summary>
    public static InstanceIdentity ForCurrentUser()
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        string userKey = identity.User?.Value
            ?? throw new InvalidOperationException("Der angemeldete Benutzer hat keine Sicherheitskennung.");
        return ForUser(userKey, AppPaths.UsesCustomDataDirectory ? AppPaths.Default.ApplicationDataDirectory : null);
    }

    /// <summary>Die Namen für einen Benutzer.</summary>
    /// <param name="userKey">Eindeutige Kennung des Benutzers.</param>
    public static InstanceIdentity ForUser(string userKey) => ForUser(userKey, dataDirectory: null);

    /// <summary>Die Namen für einen Benutzer und, falls vorgegeben, einen eigenen Datenordner.</summary>
    /// <param name="userKey">Eindeutige Kennung des Benutzers.</param>
    /// <param name="dataDirectory">Eigener Datenordner einer Laufprobe, sonst <see langword="null"/>.</param>
    public static InstanceIdentity ForUser(string userKey, string? dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userKey);
        string name = string.IsNullOrWhiteSpace(dataDirectory) ? Prefix + userKey : Prefix + userKey + "-" + DirectoryKey(dataDirectory);
        return new InstanceIdentity(name, name);
    }

    // Groß- und Kleinschreibung zählt unter Windows nicht; derselbe Ordner ergibt denselben Namen.
    private static string DirectoryKey(string dataDirectory)
    {
        string normalized = Path.GetFullPath(dataDirectory).TrimEnd('\\', '/').ToUpperInvariant();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)))[..DirectoryKeyLength];
    }
}
