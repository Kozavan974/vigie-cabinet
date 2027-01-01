using System.Collections.Concurrent;
using System.Text.Json;
using Vigie.Core.Canal;

namespace Vigie.Tray;

/// <summary>
/// Connexion duplex vers le service, reconnexion douce.
/// </summary>
internal sealed class LiaisonCanal : IDisposable
{
    private readonly ClientCanal _client = new();
    private readonly ConcurrentDictionary<string, TaskCompletionSource<EnveloppeCanal?>> _attentes = new(StringComparer.Ordinal);
    private readonly object _envoi = new();
    private readonly CancellationTokenSource _arret = new();
    private Thread? _fil;
    private Action<string, string>? _surEtat;
    private Action? _surAbsence;

    public void Demarrer(Action<string, string> surEtat, Action surAbsence)
    {
        _surEtat = surEtat;
        _surAbsence = surAbsence;
        _fil = new Thread(Boucle)
        {
            IsBackground = true,
            Name = "Vigie.Tray.Canal",
        };
        _fil.Start();
    }

    public void DemanderVerification()
    {
        var donnees = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["portee"] = "cePoste",
            ["nomPoste"] = null,
            ["groupe"] = null,
            ["reveillerAbsents"] = false,
        });
        _ = Echanger(TypesCanal.VerificationLancer, donnees);
    }

    public void Dispose()
    {
        _arret.Cancel();
        _client.Fermer();
        _fil?.Join(TimeSpan.FromSeconds(2));
        _arret.Dispose();
        _client.Dispose();
    }

    private void Boucle()
    {
        var delai = LimitesCanal.DelaiReconnexionInitial;
        while (!_arret.IsCancellationRequested)
        {
            if (!_client.Connecter(TimeSpan.FromSeconds(2), _arret.Token))
            {
                _surAbsence?.Invoke();
                if (!Attendre(delai))
                {
                    return;
                }

                delai = delai + delai;
                if (delai > LimitesCanal.DelaiReconnexionPlafond)
                {
                    delai = LimitesCanal.DelaiReconnexionPlafond;
                }

                continue;
            }

            delai = LimitesCanal.DelaiReconnexionInitial;
            var lecteur = new Thread(LireJusquaCoupure)
            {
                IsBackground = true,
                Name = "Vigie.Tray.Lecture",
            };
            lecteur.Start();

            var etat = Echanger(TypesCanal.EtatLire, JsonSerializer.SerializeToElement(new Dictionary<string, object?>()));
            if (etat is null)
            {
                _client.Fermer();
                lecteur.Join(TimeSpan.FromSeconds(1));
                _surAbsence?.Invoke();
                continue;
            }

            AppliquerEtat(etat);
            lecteur.Join();
            EchouerAttentes();
            _surAbsence?.Invoke();
        }
    }

    private void LireJusquaCoupure()
    {
        while (!_arret.IsCancellationRequested && _client.EstConnecte)
        {
            var message = _client.Lire(_arret.Token);
            if (message is null)
            {
                return;
            }

            if (message.ReponseA is { } reponseA && _attentes.TryRemove(reponseA, out var attente))
            {
                attente.TrySetResult(message);
                continue;
            }

            if (message.ReponseA is null && message.Type == TypesCanal.SessionInactiviteLire)
            {
                RepondreInactivite(message);
                continue;
            }

            if (message.ReponseA is null && message.Type == TypesCanal.SessionControle)
            {
                var demande = message;
                _ = Task.Run(() => RepondreControle(demande));
            }
        }
    }

    private void RepondreControle(EnveloppeCanal demande)
    {
        Dictionary<string, object?> donnees;
        try
        {
            var code = "";
            if (demande.Donnees.ValueKind == JsonValueKind.Object
                && demande.Donnees.TryGetProperty("code", out var codeEl)
                && codeEl.ValueKind == JsonValueKind.String)
            {
                code = codeEl.GetString() ?? "";
            }

            if (!TypesCanal.EstCodeSessionControle(code))
            {
                return;
            }

            donnees = ControleSession.Executer(code);
        }
        catch (Exception)
        {
            donnees = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["code"] = "NET-08",
                ["niveau"] = "nonVerifie",
                ["aVerifierSurLePoste"] = false,
                ["details"] = new Dictionary<string, object?>(StringComparer.Ordinal),
            };
        }

        var reponse = EnveloppeCanal.Reponse(
            TypesCanal.SessionControleReponse,
            demande.Id,
            JsonSerializer.SerializeToElement(donnees));
        lock (_envoi)
        {
            _client.Envoyer(reponse);
        }
    }

    private void RepondreInactivite(EnveloppeCanal demande)
    {
        var donnees = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["inactifDepuisSecondes"] = MesureSession.InactifDepuisSecondes(),
            ["pleinEcran"] = MesureSession.PleinEcran(),
        });
        var reponse = EnveloppeCanal.Reponse(TypesCanal.SessionInactiviteLireReponse, demande.Id, donnees);
        lock (_envoi)
        {
            _client.Envoyer(reponse);
        }
    }

    private EnveloppeCanal? Echanger(string type, JsonElement donnees)
    {
        var demande = EnveloppeCanal.Demande(type, donnees);
        var attente = new TaskCompletionSource<EnveloppeCanal?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _attentes[demande.Id] = attente;
        lock (_envoi)
        {
            if (!_client.Envoyer(demande))
            {
                _attentes.TryRemove(demande.Id, out _);
                return null;
            }
        }

        if (!attente.Task.Wait(TimeSpan.FromSeconds(5)))
        {
            _attentes.TryRemove(demande.Id, out _);
            return null;
        }

        return attente.Task.Result;
    }

    private void AppliquerEtat(EnveloppeCanal reponse)
    {
        if (!reponse.Donnees.TryGetProperty("ok", out var ok) || ok.ValueKind != JsonValueKind.True)
        {
            _surAbsence?.Invoke();
            return;
        }

        var badge = "aucun";
        if (reponse.Donnees.TryGetProperty("badge", out var badgeEl) && badgeEl.ValueKind == JsonValueKind.String)
        {
            badge = badgeEl.GetString() ?? "aucun";
        }

        var phrase = "accueil.tout_va_bien";
        if (reponse.Donnees.TryGetProperty("phraseBadge", out var phraseEl) && phraseEl.ValueKind == JsonValueKind.String)
        {
            phrase = phraseEl.GetString() ?? phrase;
        }

        _surEtat?.Invoke(badge, phrase);
    }

    private void EchouerAttentes()
    {
        foreach (var paire in _attentes)
        {
            if (_attentes.TryRemove(paire.Key, out var attente))
            {
                attente.TrySetResult(null);
            }
        }
    }

    private bool Attendre(TimeSpan delai)
    {
        try
        {
            return !_arret.Token.WaitHandle.WaitOne(delai);
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
    }
}
