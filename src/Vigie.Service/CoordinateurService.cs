using Vigie.Core.Stockage;
using Vigie.Service.Reseau;

namespace Vigie.Service;

/// <summary>
/// Ouverture du stockage, marqueur d’arrêt, historique de démarrage et délai
/// avant tout travail lourd.
/// </summary>
public sealed class CoordinateurService : IDisposable
{
    public static readonly TimeSpan DelaiTravailLourdProduction = TimeSpan.FromMinutes(2);

    private readonly string _racine;
    private readonly TimeProvider _horloge;
    private readonly TimeSpan _delaiTravailLourd;
    private readonly ILecteurDemarrage _lecteurDemarrage;
    private readonly ICapacitesVeille _capacitesVeille;
    private readonly ObservateurAlimentation _observateur;
    private readonly object _verrou = new();
    private CancellationTokenSource? _annulationDelai;
    private Task? _tacheDelai;
    private IGestionnairePareFeu? _pareFeu;
    private FenetreAppairageService? _fenetreAppairage;
    private bool _demarre;
    private bool _dispose;

    public CoordinateurService(
        string racine,
        TimeProvider horloge,
        TimeSpan delaiTravailLourd,
        ILecteurDemarrage lecteurDemarrage,
        ICapacitesVeille capacitesVeille,
        ObservateurAlimentation observateur)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(racine);
        _racine = racine;
        _horloge = horloge ?? TimeProvider.System;
        _delaiTravailLourd = delaiTravailLourd < TimeSpan.Zero ? TimeSpan.Zero : delaiTravailLourd;
        _lecteurDemarrage = lecteurDemarrage;
        _capacitesVeille = capacitesVeille;
        _observateur = observateur;
    }

    public MagasinVigie? Magasin { get; private set; }

    public bool TravailLourdAutorise { get; private set; }

    public bool VeilleModerne { get; private set; }

    public TypeDemarrage TypeDemarrageAuLancement { get; private set; } = TypeDemarrage.Inconnu;

    public ObservateurAlimentation Observateur => _observateur;

    public void Demarrer()
    {
        lock (_verrou)
        {
            if (_demarre)
            {
                return;
            }

            _demarre = true;
        }

        try
        {
            Magasin = MagasinVigie.Ouvrir(_racine, horloge: _horloge);
            TypeDemarrageAuLancement = LireTypeDemarrage();
            VeilleModerne = LireVeilleModerne();
            _observateur.SignalerDemarrage(TypeDemarrageAuLancement);
            NoterDemarrage();
            MarquerEnCours();
            if (!PrioriteBasse.DerniereApplicationReussie)
            {
                Magasin.Journal.Noter("Priorite basse incomplete.");
            }

            Magasin.Journal.Noter(
                VeilleModerne
                    ? "Veille moderne detectee."
                    : "Veille moderne non detectee.");
            RestaurerFenetreAppairage();
            DemarrerDelai();
        }
        catch (Exception)
        {
            Magasin?.Journal.Noter("Demarrage du service incomplet.");
        }
    }

    public void MarquerArretPropre()
    {
        lock (_verrou)
        {
            _annulationDelai?.Cancel();
            TravailLourdAutorise = false;
        }

        try
        {
            if (Magasin is null)
            {
                return;
            }

            var etat = Magasin.Etat;
            etat.Service ??= new ServiceEtat();
            etat.Service.ArretPropre = true;
            Magasin.EcrireEtat(etat);
        }
        catch (Exception)
        {
            Magasin?.Journal.Noter("Marqueur d'arret propre non ecrit.");
        }
    }

    public void Dispose()
    {
        if (_dispose)
        {
            return;
        }

        _dispose = true;
        _annulationDelai?.Cancel();
        _annulationDelai?.Dispose();
        try
        {
            _pareFeu?.RetirerRegleAppairage();
        }
        catch (Exception)
        {
            Magasin?.Journal.Noter("Regle d'appairage non retiree a l'arret.");
        }
    }

    private void RestaurerFenetreAppairage()
    {
        if (Magasin is null)
        {
            return;
        }

        try
        {
            _pareFeu = new GestionnairePareFeuWindows();
            _fenetreAppairage = new FenetreAppairageService(Magasin, _pareFeu, _horloge);
            _fenetreAppairage.RestaurerApresDemarrage();
        }
        catch (Exception)
        {
            Magasin.Journal.Noter("Restauration de la fenetre d'appairage incomplete.");
        }
    }

    private void NoterDemarrage()
    {
        if (Magasin is null)
        {
            return;
        }

        var premier = Magasin.Etat.Service is null;
        var arretInattendu = Magasin.Etat.Service is { ArretPropre: false };
        var nom = string.IsNullOrWhiteSpace(Magasin.Etat.NomPoste)
            ? Environment.MachineName
            : Magasin.Etat.NomPoste;
        if (string.IsNullOrWhiteSpace(nom))
        {
            nom = "poste";
        }

        Magasin.AjouterHistorique(new LigneHistorique
        {
            Heure = _horloge.GetLocalNow(),
            NomPoste = nom,
            Genre = "service",
            Action = "service.demarrage",
            Resultat = arretInattendu ? "echec" : "fait",
            Raison = premier ? "premierDemarrage" : arretInattendu ? "arretInattendu" : null,
        });

        if (arretInattendu)
        {
            Magasin.Journal.Noter("Redemarrage apres un arret inattendu.");
        }
    }

    private void MarquerEnCours()
    {
        if (Magasin is null)
        {
            return;
        }

        var etat = Magasin.Etat;
        etat.Service = new ServiceEtat { ArretPropre = false };
        Magasin.EcrireEtat(etat);
    }

    private TypeDemarrage LireTypeDemarrage()
    {
        try
        {
            return _lecteurDemarrage.Lire();
        }
        catch (Exception)
        {
            Magasin?.Journal.Noter("Type de demarrage illisible.");
            return TypeDemarrage.Inconnu;
        }
    }

    private bool LireVeilleModerne()
    {
        try
        {
            return _capacitesVeille.EstVeilleModerne();
        }
        catch (Exception)
        {
            Magasin?.Journal.Noter("Capacite de veille illisible.");
            return false;
        }
    }

    private void DemarrerDelai()
    {
        _annulationDelai = new CancellationTokenSource();
        var jeton = _annulationDelai.Token;
        if (_delaiTravailLourd <= TimeSpan.Zero)
        {
            TravailLourdAutorise = true;
            return;
        }

        _tacheDelai = AttendreDelaiAsync(jeton);
    }

    private async Task AttendreDelaiAsync(CancellationToken jeton)
    {
        try
        {
            await Task.Delay(_delaiTravailLourd, _horloge, jeton).ConfigureAwait(false);
            if (!jeton.IsCancellationRequested)
            {
                TravailLourdAutorise = true;
            }
        }
        catch (OperationCanceledException) when (jeton.IsCancellationRequested)
        {
        }
    }
}
