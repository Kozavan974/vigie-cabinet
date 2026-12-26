using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Vigie.Core.Budget;
using Vigie.Core.Canal;
using Vigie.Service.Canal;

namespace Vigie.Service.Tests.Canal;

public sealed class ServeurCanalTests
{
    [Fact]
    public void Echange_nominal_repond_avec_reponseA()
    {
        using var canal = new CanalEssai(new IdentiteEssai());
        using var client = canal.Connecter();
        var demande = CanalEssai.DemandeEtat();
        var reponse = client.Echanger(demande);

        Assert.True(reponse is not null, "Journal : " + string.Join(" | ", canal.Journal));
        Assert.NotNull(reponse);
        Assert.Equal(TypesCanal.EtatLireReponse, reponse.Type);
        Assert.Equal(demande.Id, reponse.ReponseA);
        Assert.True(reponse.Donnees.GetProperty("ok").GetBoolean());
        Assert.Equal("aucun", reponse.Donnees.GetProperty("badge").GetString());
        Assert.Equal("accueil.tout_va_bien", reponse.Donnees.GetProperty("phraseBadge").GetString());
        Assert.Equal(VersionVigie.Courante, reponse.Donnees.GetProperty("versionVigie").GetString());
        Assert.True(reponse.Donnees.GetProperty("serviceJoignable").GetBoolean());
        Assert.True(reponse.Donnees.TryGetProperty("nomCabinet", out var nomCabinet));
        Assert.Equal(JsonValueKind.String, nomCabinet.ValueKind);
        Assert.True(reponse.Donnees.TryGetProperty("verificationInstallation", out var verification));
        Assert.Equal(JsonValueKind.Null, verification.ValueKind);
        Assert.True(reponse.Donnees.TryGetProperty("budget", out var budget));
        Assert.False(budget.GetProperty("disponible").GetBoolean());
    }

    [Fact]
    public void Etat_lire_expose_le_budget_quand_un_releve_existe()
    {
        var faits = new FaitsBudget(
            DateTimeOffset.Now,
            new FaitsProcessusBudget(1, 10_000_000, 9_000_000, 8_000_000, TimeSpan.Zero, MethodeMemoireBudget.PrivateWorkingSet, true),
            null,
            false,
            2_000_000,
            2);
        var releve = EvaluateurBudget.Evaluer(faits, null);
        using var canal = new CanalEssai(new IdentiteEssai(), budget: releve);
        using var client = canal.Connecter();
        var reponse = client.Echanger(CanalEssai.DemandeEtat());

        Assert.NotNull(reponse);
        var budget = reponse.Donnees.GetProperty("budget");
        Assert.True(budget.GetProperty("disponible").GetBoolean());
        Assert.Equal("privateWorkingSet", budget.GetProperty("methodeMemoire").GetString());
        Assert.Equal(JsonValueKind.Null, budget.GetProperty("memoireIconeMo").ValueKind);
    }

    [Fact]
    public void Postes_lire_renvoie_au_moins_ce_poste()
    {
        using var canal = new CanalEssai(new IdentiteEssai());
        using var client = canal.Connecter();
        var demande = EnveloppeCanal.Demande(
            TypesCanal.PostesLire,
            JsonSerializer.SerializeToElement(new Dictionary<string, object?>()));
        var reponse = client.Echanger(demande);

        Assert.NotNull(reponse);
        Assert.Equal(TypesCanal.PostesLireReponse, reponse.Type);
        Assert.True(reponse.Donnees.GetProperty("ok").GetBoolean());
        var postes = reponse.Donnees.GetProperty("postes");
        Assert.Equal(JsonValueKind.Array, postes.ValueKind);
        Assert.True(postes.GetArrayLength() >= 1);
        Assert.Equal("allume", postes[0].GetProperty("etat").GetString());
    }

    [Fact]
    public void Champ_inconnu_est_accepte()
    {
        using var canal = new CanalEssai(new IdentiteEssai());
        using var tuyau = canal.ConnecterBrut();
        var id = Guid.NewGuid().ToString("D");
        CanalEssai.EcrireTexte(tuyau, "{\"v\":1,\"type\":\"etat.lire\",\"id\":\"" + id + "\",\"reponseA\":null,\"donnees\":{},\"extra\":1}");
        var reponse = CanalEssai.LireReponse(tuyau, TimeSpan.FromSeconds(2));

        Assert.NotNull(reponse);
        Assert.Equal(id, reponse.ReponseA);
        Assert.True(reponse.Donnees.GetProperty("ok").GetBoolean());
    }

    [Fact]
    public void Message_trop_long_est_rejete_sans_reponse_detaillee()
    {
        using var canal = new CanalEssai(new IdentiteEssai());
        using var tuyau = canal.ConnecterBrut();
        var trop = new byte[LimitesCanal.TailleMaxMessage + 1];
        Array.Fill(trop, (byte)'x');
        CanalEssai.EcrireBrut(tuyau, trop);

        var demande = CanalEssai.DemandeEtat();
        CanalEssai.EcrireBrut(tuyau, LecteurEnveloppe.Ecrire(demande));
        var reponse = CanalEssai.LireReponse(tuyau, TimeSpan.FromSeconds(2));

        Assert.NotNull(reponse);
        Assert.Equal(demande.Id, reponse.ReponseA);
        Assert.True(reponse.Donnees.GetProperty("ok").GetBoolean());
    }

    [Fact]
    public void Type_inconnu_est_rejete()
    {
        using var canal = new CanalEssai(new IdentiteEssai());
        using var tuyau = canal.ConnecterBrut();
        var id = Guid.NewGuid().ToString("D");
        CanalEssai.EcrireTexte(tuyau, "{\"v\":1,\"type\":\"inconnu\",\"id\":\"" + id + "\",\"reponseA\":null,\"donnees\":{}}");

        var demande = CanalEssai.DemandeEtat();
        CanalEssai.EcrireBrut(tuyau, LecteurEnveloppe.Ecrire(demande));
        var reponse = CanalEssai.LireReponse(tuyau, TimeSpan.FromSeconds(2));

        Assert.NotNull(reponse);
        Assert.Equal(TypesCanal.EtatLireReponse, reponse.Type);
        Assert.Equal(demande.Id, reponse.ReponseA);
        Assert.NotEqual(id, reponse.ReponseA);
        Assert.True(reponse.Donnees.GetProperty("ok").GetBoolean());
    }

    [Fact]
    public void Json_mal_forme_est_rejete()
    {
        using var canal = new CanalEssai(new IdentiteEssai());
        using var tuyau = canal.ConnecterBrut();
        CanalEssai.EcrireTexte(tuyau, "{");

        var demande = CanalEssai.DemandeEtat();
        CanalEssai.EcrireBrut(tuyau, LecteurEnveloppe.Ecrire(demande));
        var reponse = CanalEssai.LireReponse(tuyau, TimeSpan.FromSeconds(2));

        Assert.NotNull(reponse);
        Assert.Equal(demande.Id, reponse.ReponseA);
    }

    [Fact]
    public void Neuf_rejets_laissent_la_connexion_ouverte()
    {
        using var canal = new CanalEssai(new IdentiteEssai());
        using var tuyau = canal.ConnecterBrut();
        for (var i = 0; i < 9; i++)
        {
            CanalEssai.EcrireTexte(tuyau, "{");
        }

        var demande = CanalEssai.DemandeEtat();
        CanalEssai.EcrireBrut(tuyau, LecteurEnveloppe.Ecrire(demande));
        var reponse = CanalEssai.LireReponse(tuyau, TimeSpan.FromSeconds(2));

        Assert.NotNull(reponse);
        Assert.Equal(demande.Id, reponse.ReponseA);
    }

    [Fact]
    public void Dix_rejets_ferment_puis_refusent_une_minute()
    {
        var horloge = new HorlogeEssai();
        using var canal = new CanalEssai(new IdentiteEssai(), horloge: horloge);
        using (var tuyau = canal.ConnecterBrut())
        {
            for (var i = 0; i < 10; i++)
            {
                CanalEssai.EcrireTexte(tuyau, "{");
            }

            var ferme = CanalEssai.LireReponse(tuyau, TimeSpan.FromSeconds(2));
            Assert.Null(ferme);
        }

        Assert.Contains(canal.Journal, ligne => ligne.Contains("10 rejets", StringComparison.Ordinal));

        using (var refuse = new ClientCanal(canal.Nom))
        {
            Assert.True(refuse.Connecter(TimeSpan.FromSeconds(2)));
            var reponse = refuse.Echanger(CanalEssai.DemandeEtat());
            Assert.Null(reponse);
        }

        horloge.Avancer(TimeSpan.FromMinutes(1));

        using var accepte = canal.Connecter();
        var apres = accepte.Echanger(CanalEssai.DemandeEtat());
        Assert.NotNull(apres);
        Assert.True(apres.Donnees.GetProperty("ok").GetBoolean());
    }

    [Fact]
    public void Appelant_non_eleve_niveau_3_est_refuse_nonEleve()
    {
        using var canal = new CanalEssai(new IdentiteEssai { EstIcone = false }, new ElevationEssai { Eleve = false });
        using var client = canal.Connecter();
        var demande = EnveloppeCanal.Demande(
            TypesCanal.ReparationAdmin,
            JsonSerializer.SerializeToElement(new Dictionary<string, object?>
            {
                ["action"] = "net.set_private",
                ["confirmation"] = true,
            }));
        var reponse = client.Echanger(demande);

        Assert.NotNull(reponse);
        Assert.Equal(TypesCanal.ReparationAdminReponse, reponse.Type);
        Assert.Equal(demande.Id, reponse.ReponseA);
        Assert.False(reponse.Donnees.GetProperty("ok").GetBoolean());
        Assert.Equal(MotifsCanal.NonEleve, reponse.Donnees.GetProperty("motif").GetString());
    }

    [Fact]
    public void Icone_niveau_3_est_refusee()
    {
        using var canal = new CanalEssai(new IdentiteEssai { EstIcone = true }, new ElevationEssai { Eleve = true });
        using var client = canal.Connecter();
        var demande = EnveloppeCanal.Demande(
            TypesCanal.ReparationAdmin,
            JsonSerializer.SerializeToElement(new Dictionary<string, object?>
            {
                ["action"] = "net.set_private",
                ["confirmation"] = true,
            }));
        var reponse = client.Echanger(demande);

        Assert.NotNull(reponse);
        Assert.False(reponse.Donnees.GetProperty("ok").GetBoolean());
        Assert.Equal(MotifsCanal.Refuse, reponse.Donnees.GetProperty("motif").GetString());
    }

    [Fact]
    public void Appelant_non_reconnu_peut_se_connecter_sans_reponse()
    {
        using var canal = new CanalEssai(new IdentiteEssai { ProgrammeReconnu = false });
        using var client = canal.Connecter();
        Assert.True(client.EstConnecte);
        var reponse = client.Echanger(CanalEssai.DemandeEtat());
        Assert.Null(reponse);
    }

    [Fact]
    public void Programme_hors_dossier_est_refuse()
    {
        var ailleurs = Path.Combine(Path.GetTempPath(), "VigieAilleurs" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(ailleurs);
        try
        {
            using var canal = new CanalEssai(identite: null, dossierInstallation: ailleurs);
            using var client = new ClientCanal(canal.Nom);
            Assert.True(client.Connecter(TimeSpan.FromSeconds(2)));
            var reponse = client.Echanger(CanalEssai.DemandeEtat());
            Assert.Null(reponse);
        }
        finally
        {
            Directory.Delete(ailleurs, recursive: true);
        }
    }

    [Fact]
    public void Action_d_une_autre_session_est_refusee_horsSession()
    {
        using var canal = new CanalEssai(new IdentiteEssai
        {
            Session = 1,
            SessionApresPremiereLecture = 2,
        });
        using var client = canal.Connecter();
        var demande = EnveloppeCanal.Demande(
            TypesCanal.ExtinctionDecision,
            JsonSerializer.SerializeToElement(new Dictionary<string, object?> { ["choix"] = "reporter" }));
        var reponse = client.Echanger(demande);

        Assert.NotNull(reponse);
        Assert.Equal(TypesCanal.ExtinctionDecisionReponse, reponse.Type);
        Assert.False(reponse.Donnees.GetProperty("ok").GetBoolean());
        Assert.Equal(MotifsCanal.HorsSession, reponse.Donnees.GetProperty("motif").GetString());
    }

    [Fact]
    public void Dix_septieme_connexion_est_refusee_tant_que_seize_restent_ouvertes()
    {
        using var canal = new CanalEssai(new IdentiteEssai());
        var ouverts = new List<NamedPipeClientStream>();
        try
        {
            for (var i = 0; i < 16; i++)
            {
                ouverts.Add(canal.ConnecterBrut());
            }

            using var trop = new NamedPipeClientStream(".", canal.Nom, PipeDirection.InOut, PipeOptions.None);
            Assert.Throws<TimeoutException>(() => trop.Connect(400));
        }
        finally
        {
            foreach (var tuyau in ouverts)
            {
                tuyau.Dispose();
            }
        }

        using var ensuite = canal.Connecter();
        var reponse = ensuite.Echanger(CanalEssai.DemandeEtat());
        Assert.NotNull(reponse);
        Assert.Equal(TypesCanal.EtatLireReponse, reponse.Type);
    }

    [Fact]
    public void Verification_lancer_est_acceptee_sans_controle()
    {
        using var canal = new CanalEssai(new IdentiteEssai());
        using var client = canal.Connecter();
        var demande = EnveloppeCanal.Demande(
            TypesCanal.VerificationLancer,
            JsonSerializer.SerializeToElement(new Dictionary<string, object?>
            {
                ["portee"] = "cePoste",
                ["reveillerAbsents"] = false,
            }));
        var reponse = client.Echanger(demande);

        Assert.NotNull(reponse);
        Assert.Equal(TypesCanal.VerificationLancerReponse, reponse.Type);
        Assert.Equal(demande.Id, reponse.ReponseA);
        Assert.True(reponse.Donnees.GetProperty("ok").GetBoolean());
    }
}
