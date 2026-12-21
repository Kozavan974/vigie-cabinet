using System.Text;
using System.Text.Json;

namespace Vigie.Core.Securite;

/// <summary>
/// Liste locale des empreintes de certificats révoqués (serveur).
/// </summary>
public sealed class ListeRevocation
{
    private readonly string _chemin;
    private readonly HashSet<string> _empreintes = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _verrou = new();

    public ListeRevocation(string dossierAutorite)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dossierAutorite);
        Directory.CreateDirectory(dossierAutorite);
        _chemin = Path.Combine(dossierAutorite, "revocation.json");
        Charger();
    }

    public IReadOnlyCollection<string> Empreintes
    {
        get
        {
            lock (_verrou)
            {
                return _empreintes.ToArray();
            }
        }
    }

    public bool EstRevoque(string empreinte)
    {
        if (string.IsNullOrWhiteSpace(empreinte))
        {
            return true;
        }

        lock (_verrou)
        {
            return _empreintes.Contains(empreinte);
        }
    }

    public bool Revoquer(string empreinte)
    {
        if (string.IsNullOrWhiteSpace(empreinte) || empreinte.Length != 64)
        {
            return false;
        }

        lock (_verrou)
        {
            if (!_empreintes.Add(empreinte.ToLowerInvariant()))
            {
                return true;
            }

            return EnregistrerSansVerrou();
        }
    }

    private void Charger()
    {
        if (!File.Exists(_chemin))
        {
            return;
        }

        try
        {
            var json = File.ReadAllText(_chemin, Encoding.UTF8);
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("empreintes", out var tableau)
                || tableau.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            lock (_verrou)
            {
                _empreintes.Clear();
                foreach (var element in tableau.EnumerateArray())
                {
                    var valeur = element.GetString();
                    if (!string.IsNullOrWhiteSpace(valeur) && valeur.Length == 64)
                    {
                        _empreintes.Add(valeur.ToLowerInvariant());
                    }
                }
            }
        }
        catch (Exception)
        {
            // Fichier illisible : liste vide jusqu'à la prochaine écriture.
        }
    }

    private bool EnregistrerSansVerrou()
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(new
        {
            schema = 1,
            empreintes = _empreintes.OrderBy(e => e, StringComparer.Ordinal).ToArray(),
        });
        var temporaire = _chemin + ".vigie-tmp";
        try
        {
            File.WriteAllBytes(temporaire, payload);
            File.Move(temporaire, _chemin, overwrite: true);
            return true;
        }
        catch (Exception)
        {
            try
            {
                if (File.Exists(temporaire))
                {
                    File.Delete(temporaire);
                }
            }
            catch (IOException)
            {
            }

            return false;
        }
    }
}
