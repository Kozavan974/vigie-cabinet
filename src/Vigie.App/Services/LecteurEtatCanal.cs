using System.Text.Json;
using Vigie.Core.Canal;

namespace Vigie.App.Services;

/// <summary>
/// Lit l'état et la liste des postes via le canal nommé. Aucune exception vers l'UI.
/// </summary>
public sealed class LecteurEtatCanal : ILecteurEtatLocal, IDisposable
{
    private readonly ClientCanal _client;
    private readonly TimeSpan _delaiConnexion;

    public LecteurEtatCanal(string? nomCanal = null, TimeSpan? delaiConnexion = null)
    {
        _client = new ClientCanal(nomCanal);
        _delaiConnexion = delaiConnexion ?? TimeSpan.FromSeconds(1);
    }

    public EtatLocalLu Lire()
    {
        try
        {
            if (!_client.Connecter(_delaiConnexion))
            {
                return ServiceAbsent();
            }

            var vide = JsonSerializer.SerializeToElement(new Dictionary<string, object?>());
            var reponseEtat = _client.Echanger(EnveloppeCanal.Demande(TypesCanal.EtatLire, vide));
            if (reponseEtat is null || !EstOk(reponseEtat))
            {
                return ServiceAbsent();
            }

            var nomPoste = LireChaine(reponseEtat.Donnees, "nomPoste");
            var nomCabinet = LireChaine(reponseEtat.Donnees, "nomCabinet");
            var role = LireChaine(reponseEtat.Donnees, "role");
            if (string.IsNullOrWhiteSpace(role))
            {
                role = "posteCabinet";
            }

            var postes = new List<PosteLu>();
            var reponsePostes = _client.Echanger(EnveloppeCanal.Demande(TypesCanal.PostesLire, vide));
            if (reponsePostes is not null && EstOk(reponsePostes)
                && reponsePostes.Donnees.TryGetProperty("postes", out var tableau)
                && tableau.ValueKind == JsonValueKind.Array)
            {
                foreach (var element in tableau.EnumerateArray())
                {
                    var rolePoste = LireChaine(element, "role");
                    postes.Add(new PosteLu
                    {
                        NomPoste = LireChaine(element, "nomPoste"),
                        Role = string.IsNullOrWhiteSpace(rolePoste) ? "posteCabinet" : rolePoste,
                        Etat = LireChaine(element, "etat"),
                        SessionOuverte = element.TryGetProperty("sessionOuverte", out var session)
                            && session.ValueKind == JsonValueKind.True,
                        DernierContact = LireChaineNullable(element, "dernierContact"),
                    });
                }
            }

            var serveurJoignable = !reponseEtat.Donnees.TryGetProperty("serveurJoignable", out var sj)
                || sj.ValueKind != JsonValueKind.False;

            return new EtatLocalLu
            {
                ServiceJoignable = true,
                ServeurJoignable = serveurJoignable,
                NomPoste = nomPoste,
                NomCabinet = nomCabinet,
                Role = role,
                Postes = postes,
            };
        }
        catch (Exception)
        {
            return ServiceAbsent();
        }
        finally
        {
            _client.Fermer();
        }
    }

    public void Dispose() => _client.Dispose();

    private static EtatLocalLu ServiceAbsent() => new()
    {
        ServiceJoignable = false,
        ServeurJoignable = true,
        NomPoste = "",
        NomCabinet = "",
        Role = "posteCabinet",
        Postes = [],
    };

    private static bool EstOk(EnveloppeCanal reponse) =>
        reponse.Donnees.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True;

    private static string LireChaine(JsonElement element, string nom) =>
        LireChaineNullable(element, nom) ?? "";

    private static string? LireChaineNullable(JsonElement element, string nom)
    {
        if (!element.TryGetProperty(nom, out var valeur) || valeur.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return valeur.GetString();
    }
}
