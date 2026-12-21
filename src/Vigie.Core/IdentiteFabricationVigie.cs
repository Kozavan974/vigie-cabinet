using System.Reflection;

namespace Vigie.Core;

/// <summary>
/// Version et indicateur de version d’essai inscrits à la fabrication.
/// </summary>
public interface IIdentiteFabricationVigie
{
    string Version { get; }

    bool EstVersionDeTest { get; }
}

/// <summary>
/// Lit les métadonnées d’assemblée produites par Directory.Build.props.
/// </summary>
public sealed class IdentiteFabricationVigie : IIdentiteFabricationVigie
{
    public const string CleVersion = "VigieVersion";

    public const string CleVersionDeTest = "VigieEstVersionDeTest";

    public static IdentiteFabricationVigie Production { get; } =
        Lire(typeof(IdentiteFabricationVigie).Assembly);

    public IdentiteFabricationVigie(string version, bool estVersionDeTest)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        Version = version;
        EstVersionDeTest = estVersionDeTest;
    }

    public string Version { get; }

    public bool EstVersionDeTest { get; }

    public static IdentiteFabricationVigie Lire(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        string? version = null;
        string? versionDeTest = null;
        foreach (var attribut in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (string.Equals(attribut.Key, CleVersion, StringComparison.Ordinal))
            {
                version = attribut.Value;
            }
            else if (string.Equals(attribut.Key, CleVersionDeTest, StringComparison.Ordinal))
            {
                versionDeTest = attribut.Value;
            }
        }

        if (string.IsNullOrWhiteSpace(version))
        {
            var informationnelle = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                ?.InformationalVersion;
            if (!string.IsNullOrWhiteSpace(informationnelle))
            {
                var plus = informationnelle.IndexOf('+', StringComparison.Ordinal);
                version = plus >= 0 ? informationnelle[..plus] : informationnelle;
            }
        }

        if (string.IsNullOrWhiteSpace(version))
        {
            version = assembly.GetName().Version?.ToString(3) ?? "0.1.0";
        }

        // Sans métadonnée explicite, on reste en version d’essai (non signée).
        var estVersionDeTest = !string.Equals(versionDeTest, "false", StringComparison.OrdinalIgnoreCase);
        return new IdentiteFabricationVigie(version, estVersionDeTest);
    }
}
