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
            Func<int, CancellationToken, Task<ResultatControle>> execution)
        {
            Code = code;
            Cout = cout;
            _execution = execution;
        }

        public string Code { get; }

        public Groupe Groupe => Groupe.AlmaPro;

        public Cout Cout { get; }

        public Contexte Contexte => Contexte.Service;

        public RolePoste Roles => RolePoste.Tous;

        public bool AnnulationObservee { get; private set; }

        public async Task<ResultatControle> ExecuterAsync(CancellationToken jeton)
        {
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
