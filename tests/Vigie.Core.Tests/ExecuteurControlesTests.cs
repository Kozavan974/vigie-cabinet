using Vigie.Core;

namespace Vigie.Core.Tests;

public sealed class ExecuteurControlesTests
{
    private static readonly TimeSpan DelaiEssai = TimeSpan.FromMilliseconds(80);

    [Fact]
    public async Task Controle_qui_reussit_rend_en_ordre()
    {
        var executeur = new ExecuteurControles();
        var controle = new ControleFactice(
            "ALM-01",
            Cout.Leger,
            (_, _) => Task.FromResult(Resultat(Niveau.EnOrdre)));

        var resultat = await executeur.ExecuterAsync(controle);

        Assert.Equal("ALM-01", resultat.Code);
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
        Assert.Equal("enOrdre", NomsSchema.De(resultat.Niveau));
        Assert.NotEqual(Niveau.NonVerifie, resultat.Niveau);
    }

    [Fact]
    public async Task Controle_qui_leve_une_exception_rend_non_verifie_sans_planter()
    {
        var executeur = new ExecuteurControles();
        var controle = new ControleFactice(
            "NET-07",
            Cout.Leger,
            (_, _) => throw new InvalidOperationException("echec"));

        var resultat = await executeur.ExecuterAsync(controle);

        Assert.Equal("NET-07", resultat.Code);
        Assert.Equal(Niveau.NonVerifie, resultat.Niveau);
        Assert.Equal("nonVerifie", NomsSchema.De(resultat.Niveau));
        Assert.NotEqual(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Controle_qui_depasse_son_delai_rend_non_verifie_et_annule()
    {
        var executeur = new ExecuteurControles(_ => DelaiEssai);
        var controle = new ControleFactice(
            "SYS-01",
            Cout.Leger,
            async (_, jeton) =>
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, jeton);
                return Resultat(Niveau.EnOrdre, "SYS-01");
            });

        var resultat = await executeur.ExecuterAsync(controle);

        Assert.Equal(Niveau.NonVerifie, resultat.Niveau);
        Assert.NotEqual(Niveau.EnOrdre, resultat.Niveau);
        await AttendreAnnulationAsync(controle);
    }

    [Fact]
    public async Task Lot_dont_un_controle_plante_ou_expire_poursuit_les_autres()
    {
        var executeur = new ExecuteurControles(_ => DelaiEssai);
        var succesAvant = new ControleFactice(
            "ALM-06",
            Cout.Leger,
            (_, _) => Task.FromResult(Resultat(Niveau.EnOrdre, "ALM-06")));
        var exception = new ControleFactice(
            "ALM-01",
            Cout.Leger,
            (_, _) => throw new InvalidOperationException("echec"));
        var delai = new ControleFactice(
            "TEL-01",
            Cout.Lourd,
            async (_, jeton) =>
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, jeton);
                return Resultat(Niveau.EnOrdre, "TEL-01");
            });
        var succesApres = new ControleFactice(
            "CAR-01",
            Cout.Leger,
            (_, _) => Task.FromResult(Resultat(Niveau.ASurveiller, "CAR-01")));

        var resultats = await executeur.ExecuterLotAsync([succesAvant, exception, delai, succesApres]);

        Assert.Equal(4, resultats.Count);
        Assert.Equal(Niveau.EnOrdre, resultats[0].Niveau);
        Assert.Equal(Niveau.NonVerifie, resultats[1].Niveau);
        Assert.Equal(Niveau.NonVerifie, resultats[2].Niveau);
        Assert.Equal(Niveau.ASurveiller, resultats[3].Niveau);
        await AttendreAnnulationAsync(delai);
    }

    private static async Task AttendreAnnulationAsync(ControleFactice controle)
    {
        var limite = DateTime.UtcNow + TimeSpan.FromSeconds(2);
        while (!controle.AnnulationObservee && DateTime.UtcNow < limite)
        {
            await Task.Delay(10);
        }

        Assert.True(controle.AnnulationObservee);
    }

    [Fact]
    public async Task Controle_session_hors_role_rend_sans_objet_avant_absence_de_session()
    {
        var executeur = new ExecuteurControles();
        var controle = new ControleFactice(
            "CAR-10",
            Cout.Leger,
            (_, _) => Task.FromResult(Resultat(Niveau.EnOrdre, "CAR-10")),
            Contexte.Session,
            RolePoste.Serveur);

        var resultat = await executeur.ExecuterAsync(
            controle,
            new ContexteExecution(RolePoste.PosteCabinet, sessionOuverte: false, lanceADistance: true),
            CancellationToken.None);

        Assert.Equal(Niveau.SansObjet, resultat.Niveau);
        Assert.False(resultat.AVerifierSurLePoste);
        Assert.False(controle.Appele);
        Assert.False(resultat.CompteCommeReussi);
    }

    [Fact]
    public async Task Controle_session_sans_session_rend_non_verifie_sans_appeler()
    {
        var executeur = new ExecuteurControles();
        var controle = new ControleFactice(
            "NET-08",
            Cout.Leger,
            (_, _) => Task.FromResult(Resultat(Niveau.EnOrdre, "NET-08")),
            Contexte.Session,
            RolePoste.Tous);

        var resultat = await executeur.ExecuterAsync(
            controle,
            new ContexteExecution(RolePoste.PosteCabinet, sessionOuverte: false, lanceADistance: false),
            CancellationToken.None);

        Assert.Equal(Niveau.NonVerifie, resultat.Niveau);
        Assert.False(controle.Appele);
        Assert.False(resultat.CompteCommeReussi);
    }

    [Fact]
    public async Task Controle_session_lance_a_distance_rend_a_verifier_sur_le_poste()
    {
        var executeur = new ExecuteurControles();
        var controle = new ControleFactice(
            "NET-08",
            Cout.Leger,
            (_, _) => Task.FromResult(Resultat(Niveau.EnOrdre, "NET-08")),
            Contexte.Session,
            RolePoste.Tous);

        var resultat = await executeur.ExecuterAsync(
            controle,
            new ContexteExecution(RolePoste.PosteCabinet, sessionOuverte: true, lanceADistance: true),
            CancellationToken.None);

        Assert.Equal(Niveau.AVerifierSurLePoste, resultat.Niveau);
        Assert.True(resultat.AVerifierSurLePoste);
        Assert.False(controle.Appele);
        Assert.False(resultat.CompteCommeReussi);
    }

    [Fact]
    public async Task Drapeau_a_verifier_n_est_vrai_que_pour_ce_niveau()
    {
        var executeur = new ExecuteurControles();
        var controle = new ControleFactice(
            "ALM-01",
            Cout.Leger,
            (_, _) => Task.FromResult(new ResultatControle(
                "ALM-01",
                Niveau.EnOrdre,
                DateTimeOffset.UtcNow,
                Contexte.Service,
                aVerifierSurLePoste: true)));

        var resultat = await executeur.ExecuterAsync(controle);

        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
        Assert.False(resultat.AVerifierSurLePoste);
        Assert.True(resultat.CompteCommeReussi);
    }

    [Fact]
    public async Task Arret_du_service_relance_l_annulation()
    {
        var executeur = new ExecuteurControles();
        using var arret = new CancellationTokenSource();
        var controle = new ControleFactice(
            "SYS-01",
            Cout.Leger,
            async (_, jeton) =>
            {
                arret.Cancel();
                await Task.Delay(Timeout.InfiniteTimeSpan, jeton);
                return Resultat(Niveau.EnOrdre, "SYS-01");
            });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => executeur.ExecuterAsync(controle, ContexteExecution.Defaut, arret.Token));
        Assert.True(controle.AnnulationObservee);
    }

    [Fact]
    public async Task Perte_du_moment_calme_leve_sans_rendre_non_verifie()
    {
        var executeur = new ExecuteurControles();
        using var calme = new CancellationTokenSource();
        var controle = new ControleFactice(
            "TEL-01",
            Cout.Lourd,
            async (_, jeton) =>
            {
                calme.Cancel();
                await Task.Delay(Timeout.InfiniteTimeSpan, jeton);
                return Resultat(Niveau.EnOrdre, "TEL-01");
            });

        await Assert.ThrowsAsync<PerteMomentCalmeException>(
            () => executeur.ExecuterAsync(
                controle,
                ContexteExecution.Defaut,
                CancellationToken.None,
                calme.Token));
        Assert.True(controle.AnnulationObservee);
    }

    [Fact]
    public async Task Delai_depasse_avec_horloge_rend_non_verifie()
    {
        var horloge = new HorlogeEssai(new DateTimeOffset(2026, 12, 21, 8, 0, 0, TimeSpan.Zero));
        var executeur = new ExecuteurControles(horloge: horloge);
        var demarre = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var controle = new ControleFactice(
            "SYS-01",
            Cout.Leger,
            async (_, jeton) =>
            {
                demarre.TrySetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, jeton);
                return Resultat(Niveau.EnOrdre, "SYS-01");
            });

        var tache = executeur.ExecuterAsync(controle);
        await demarre.Task.WaitAsync(TimeSpan.FromSeconds(2));
        horloge.Avancer(TimeSpan.FromSeconds(10));
        var resultat = await tache.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal(Niveau.NonVerifie, resultat.Niveau);
        Assert.False(resultat.CompteCommeReussi);
        await AttendreAnnulationAsync(controle);
    }

    [Fact]
    public async Task Details_hors_liste_blanche_sont_retires()
    {
        var executeur = new ExecuteurControles();
        var details = new Dictionary<string, object?>
        {
            ["portMysql"] = 3306,
            ["stackTrace"] = "pile",
            ["message"] = "texte d'affichage",
            ["exception"] = new InvalidOperationException("brut"),
            ["tropLong"] = new string('a', FiltreDetails.LongueurTexteMax + 1),
        };
        var controle = new ControleFactice(
            "ALM-01",
            Cout.Leger,
            (_, _) => Task.FromResult(new ResultatControle(
                "ALM-01",
                Niveau.Probleme,
                DateTimeOffset.UtcNow,
                Contexte.Service,
                aVerifierSurLePoste: false,
                details)));

        var resultat = await executeur.ExecuterAsync(controle);

        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.True(resultat.Details.ContainsKey("portMysql"));
        Assert.False(resultat.Details.ContainsKey("stackTrace"));
        Assert.False(resultat.Details.ContainsKey("message"));
        Assert.False(resultat.Details.ContainsKey("exception"));
        Assert.False(resultat.Details.ContainsKey("tropLong"));
        Assert.False(resultat.CompteCommeReussi);
    }

    [Theory]
    [InlineData(Niveau.EnOrdre, true)]
    [InlineData(Niveau.Information, false)]
    [InlineData(Niveau.ASurveiller, false)]
    [InlineData(Niveau.Probleme, false)]
    [InlineData(Niveau.NonVerifie, false)]
    [InlineData(Niveau.SansObjet, false)]
    [InlineData(Niveau.AVerifierSurLePoste, false)]
    public void Compte_comme_reussi_seulement_en_ordre(Niveau niveau, bool attendu)
    {
        Assert.Equal(attendu, niveau.CompteCommeReussi());
        Assert.Equal(attendu, new ResultatControle("ALM-01", niveau, DateTimeOffset.UtcNow, Contexte.Service).CompteCommeReussi);
    }

    [Fact]
    public void Delais_leger_dix_secondes_et_lourd_soixante()
    {
        Assert.Equal(TimeSpan.FromSeconds(10), DelaisControle.Pour(Cout.Leger));
        Assert.Equal(TimeSpan.FromSeconds(60), DelaisControle.Pour(Cout.Lourd));
    }

    [Theory]
    [InlineData(Niveau.EnOrdre, "enOrdre")]
    [InlineData(Niveau.Information, "information")]
    [InlineData(Niveau.ASurveiller, "aSurveiller")]
    [InlineData(Niveau.Probleme, "probleme")]
    [InlineData(Niveau.NonVerifie, "nonVerifie")]
    [InlineData(Niveau.SansObjet, "sansObjet")]
    [InlineData(Niveau.AVerifierSurLePoste, "aVerifierSurLePoste")]
    public void Niveau_correspond_au_schema_de_stockage(Niveau niveau, string nomSchema)
    {
        Assert.Equal(nomSchema, NomsSchema.De(niveau));
    }

    private static ResultatControle Resultat(Niveau niveau, string code = "ALM-01") =>
        new(code, niveau, DateTimeOffset.Now, Contexte.Service);

    private sealed class ControleFactice : IControle
    {
        private readonly Func<int, CancellationToken, Task<ResultatControle>> _execution;

        public ControleFactice(
            string code,
            Cout cout,
            Func<int, CancellationToken, Task<ResultatControle>> execution,
            Contexte contexte = Contexte.Service,
            RolePoste roles = RolePoste.Tous)
        {
            Code = code;
            Cout = cout;
            Contexte = contexte;
            Roles = roles;
            _execution = execution;
        }

        public string Code { get; }

        public Groupe Groupe => Groupe.AlmaPro;

        public Cout Cout { get; }

        public Contexte Contexte { get; }

        public RolePoste Roles { get; }

        public bool Appele { get; private set; }

        public bool AnnulationObservee { get; private set; }

        public async Task<ResultatControle> ExecuterAsync(CancellationToken jeton)
        {
            Appele = true;
            try
            {
                return await _execution(0, jeton);
            }
            catch (OperationCanceledException)
            {
                AnnulationObservee = true;
                throw;
            }
        }
    }
}
