using System.Net;
using System.Text;
using System.Text.Json;
using Vigie.Core.Faits;
using Vigie.Core.Stockage;

namespace Vigie.Core.Tests.Faits;

public sealed class CollecteurFaitsTeleservicesTests
{
    [Fact]
    public void Cache_vingt_secondes_sans_attendre()
    {
        using var env = Env.Creer();
        var horloge = new HorlogeEssai(new DateTimeOffset(2027, 1, 2, 8, 0, 0, TimeSpan.Zero));
        var ping = new PingEspion { Ok = true };
        var collecteur = env.Collecteur(horloge, ping);

        _ = collecteur.Lire();
        Assert.Equal(1, ping.Appels);

        horloge.Avancer(TimeSpan.FromSeconds(10));
        _ = collecteur.Lire();
        Assert.Equal(1, ping.Appels);

        horloge.Avancer(TimeSpan.FromSeconds(11));
        _ = collecteur.Lire();
        Assert.Equal(2, ping.Appels);
    }

    [Fact]
    public void Tests_internet_desactives_aucun_trafic()
    {
        using var env = Env.Creer(testsInternet: false, ntp: "3.africa.pool.ntp.org");
        var ping = new PingEspion();
        var sntp = new SntpEspion();
        var pareFeu = new PareFeuEspion();
        var faits = env.Collecteur(ping: ping, sntp: sntp, pareFeu: pareFeu).Lire();

        Assert.False(faits.TestsInternet);
        Assert.Equal(0, ping.Appels);
        Assert.Equal(0, sntp.Appels);
        Assert.Equal(0, pareFeu.Appels);
        Assert.Equal("4.4.1.3", faits.VersionAlmaver);
        Assert.Equal("4.4.0.9", faits.AlmaproMinForApCV);
    }

    [Fact]
    public void Port_personnalise_est_transmis_a_la_sonde()
    {
        using var env = Env.Creer(ntp: "heure.exemple.test", port: "1234");
        var sntp = new SntpEspion { Ok = true };
        var faits = env.Collecteur(sntp: sntp).Lire();
        Assert.False(faits.PortHeureInvalide);
        Assert.Equal(1234, faits.NtpPort);
        Assert.Contains(sntp.Ports, p => p == 1234);
        Assert.True(faits.SntpOk);
    }

    [Fact]
    public void Port_invalide_sans_exception_ni_sntp_configure()
    {
        using var env = Env.Creer(ntp: "heure.exemple.test", port: "abc");
        var sntp = new SntpEspion();
        var faits = env.Collecteur(sntp: sntp).Lire();
        Assert.True(faits.PortHeureInvalide);
        Assert.DoesNotContain(sntp.Hotes, h => h == "heure.exemple.test");
    }

    [Fact]
    public void Serveur_valide_ne_lance_pas_le_conseil()
    {
        using var env = Env.Creer(ntp: "heure.exemple.test");
        var sntp = new SntpEspion { Ok = true };
        var faits = env.Collecteur(sntp: sntp).Lire();
        Assert.True(faits.SntpOk);
        Assert.Null(faits.ServeurHeureConseille);
        Assert.DoesNotContain(sntp.Hotes, h => h.Contains("pool.ntp.org", StringComparison.Ordinal));
    }

    [Fact]
    public void Dernier_ntp_non_vide_n_est_pas_ecrase_par_vide()
    {
        using var env = Env.Creer(ntp: "", dernier: "re.pool.ntp.org", versionNtp: "4.4.1.3");
        var memorises = new List<(string Nom, string? Version)>();
        _ = env.Collecteur(memoriser: (nom, version) => memorises.Add((nom, version))).Lire();
        Assert.Empty(memorises);
        Assert.Equal("re.pool.ntp.org", env.Etat.DernierServeurHeureNtp);
        Assert.Equal("4.4.1.3", env.Etat.DerniereVersionAlmaproNtp);
    }

    [Fact]
    public void Efface_survit_au_redemarrage_apres_mise_a_jour()
    {
        using var env = Env.Creer(ntp: "re.pool.ntp.org");
        var horloge = new HorlogeEssai(new DateTimeOffset(2027, 1, 2, 8, 0, 0, TimeSpan.Zero));
        var memorises = 0;
        void Memoriser(string nom, string? version)
        {
            memorises++;
            env.Etat.DernierServeurHeureNtp = nom;
            env.Etat.DerniereVersionAlmaproNtp = version;
        }

        var premier = env.Collecteur(horloge, memoriser: Memoriser).Lire();
        Assert.Equal("re.pool.ntp.org", premier.NtpServer);
        Assert.Equal(1, memorises);
        Assert.Equal("re.pool.ntp.org", env.Etat.DernierServeurHeureNtp);
        Assert.Equal("4.4.1.3", env.Etat.DerniereVersionAlmaproNtp);

        env.EcrireVersion("4.4.2.0");
        env.EcrireNtp("");

        var apresRedemarrage = env.Collecteur(horloge, memoriser: Memoriser).Lire();
        Assert.True(string.IsNullOrWhiteSpace(apresRedemarrage.NtpServer));
        Assert.Equal("re.pool.ntp.org", apresRedemarrage.DernierServeurHeureNtp);
        Assert.True(apresRedemarrage.VersionAlmaproChangee);
        Assert.Equal(1, memorises);

        horloge.Avancer(TimeSpan.FromSeconds(21));
        var passageSuivant = env.Collecteur(horloge, memoriser: Memoriser).Lire();
        Assert.True(string.IsNullOrWhiteSpace(passageSuivant.NtpServer));
        Assert.Equal("re.pool.ntp.org", passageSuivant.DernierServeurHeureNtp);
        Assert.True(passageSuivant.VersionAlmaproChangee);
        Assert.Equal("4.4.1.3", env.Etat.DerniereVersionAlmaproNtp);
        Assert.Equal(1, memorises);
    }

    [Fact]
    public void Ntp_inchange_n_ecrit_pas_l_etat()
    {
        using var env = Env.Creer(ntp: "re.pool.ntp.org", dernier: "re.pool.ntp.org", versionNtp: "4.4.1.3");
        var horloge = new HorlogeEssai(new DateTimeOffset(2027, 1, 2, 8, 0, 0, TimeSpan.Zero));
        var memorises = 0;
        var collecteur = env.Collecteur(horloge, memoriser: (_, _) => memorises++);
        _ = collecteur.Lire();
        Assert.Equal(0, memorises);

        horloge.Avancer(TimeSpan.FromSeconds(21));
        _ = collecteur.Lire();
        Assert.Equal(0, memorises);
    }

    [Fact]
    public void Ancien_etat_sans_version_memorisee_reste_vide()
    {
        using var env = Env.Creer(ntp: "", dernier: "re.pool.ntp.org", version: "4.4.2.0");
        var faits = env.Collecteur().Lire();
        Assert.True(string.IsNullOrWhiteSpace(faits.NtpServer));
        Assert.Equal("re.pool.ntp.org", faits.DernierServeurHeureNtp);
        Assert.False(faits.VersionAlmaproChangee);
        Assert.Null(env.Etat.DerniereVersionAlmaproNtp);
    }

    [Fact]
    public void Ancien_json_sans_version_ntp_se_relit()
    {
        var etat = EtatPoste.CreerDefaut();
        etat.DernierServeurHeureNtp = "re.pool.ntp.org";
        var json = JsonSerializer.Serialize(etat, OptionsJson.Indentees);
        using var document = JsonDocument.Parse(json);
        var objet = document.RootElement.EnumerateObject()
            .Where(p => p.Name != "derniereVersionAlmaproNtp")
            .ToDictionary(p => p.Name, p => p.Value.Clone());
        var sansVersion = JsonSerializer.Serialize(objet);
        var relu = JsonSerializer.Deserialize<EtatPoste>(sansVersion, OptionsJson.Indentees);
        Assert.NotNull(relu);
        Assert.Equal("re.pool.ntp.org", relu.DernierServeurHeureNtp);
        Assert.Null(relu.DerniereVersionAlmaproNtp);
        Assert.True(relu.EstValide());
    }

    [Fact]
    public void Faits_sans_proxy_ni_psc()
    {
        using var env = Env.Creer(ntp: "heure.exemple.test", secrets: true);
        var faits = env.Collecteur().Lire();
        var json = JsonSerializer.Serialize(faits);
        Assert.DoesNotContain("proxy", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("psc", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("login", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("client_secret", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("s3cret", json, StringComparison.Ordinal);
    }

    private sealed class PingEspion : ISondePing
    {
        public int Appels { get; private set; }

        public bool Ok { get; init; }

        public bool Envoyer(IPAddress adresse, TimeSpan delai)
        {
            Appels++;
            return Ok;
        }
    }

    private sealed class SntpEspion : ISondeSntp
    {
        public int Appels { get; private set; }

        public bool Ok { get; init; }

        public List<string> Hotes { get; } = [];

        public List<int> Ports { get; } = [];

        public bool Interroger(string hote, int port, TimeSpan delai)
        {
            Appels++;
            Hotes.Add(hote);
            Ports.Add(port);
            return Ok;
        }
    }

    private sealed class PareFeuEspion : ISondePareFeuSortie
    {
        public int Appels { get; private set; }

        public LecturePareFeuSortie Lire()
        {
            Appels++;
            return new LecturePareFeuSortie { PareFeuActif = true, ActionSortie = 1, Profil = 2 };
        }
    }

    private sealed class CarteOk : ISondeCarteReseau
    {
        public LectureCarteReseau LireRouteParDefaut() =>
            new() { Trouvee = true, Connectee = true, IfIndex = 7 };

        public LectureCarteReseau LireRouteVers(IPAddress destination) => LireRouteParDefaut();

        public LectureCarteReseau LireCarteTailscale() => new();
    }

    private sealed class PresenceOk : ISondePresenceVigie
    {
        public bool ServeurJoignable => true;
    }

    private sealed class Env : IDisposable
    {
        public required string Racine { get; init; }

        public required EtatPoste Etat { get; init; }

        public static Env Creer(
            bool testsInternet = true,
            string ntp = "heure.exemple.test",
            string port = "",
            string? dernier = null,
            string? versionNtp = null,
            string version = "4.4.1.3",
            bool secrets = false)
        {
            var racine = Path.Combine(Path.GetTempPath(), "Vigie-tel-" + Guid.NewGuid().ToString("N"));
            var windows = Path.Combine(racine, "Windows");
            Directory.CreateDirectory(racine);
            Directory.CreateDirectory(windows);
            var env = new Env
            {
                Racine = racine,
                Etat = new EtatPoste
                {
                    Role = "posteCabinet",
                    DernierServeurHeureNtp = dernier,
                    DerniereVersionAlmaproNtp = versionNtp,
                    Cabinet = new CabinetEtat
                    {
                        Fuseau = "Mauritius Standard Time",
                        TestsInternet = testsInternet,
                    },
                },
            };
            env.EcrireVersion(version);
            env.EcrireNtp(ntp, port, secrets);
            return env;
        }

        public void EcrireVersion(string version)
        {
            File.WriteAllText(Path.Combine(Racine, "almaver.ini"), "[ALMAPRO]\r\nVERSION=" + version + "\r\n");
            File.WriteAllText(
                Path.Combine(Racine, "Windows", "MedicalProject.ini"),
                "[ALMAPRO]\r\nVERSION=" + version + "\r\n[CHEMIN]\r\nSERVERNAME=192.168.1.10\r\n");
        }

        public void EcrireNtp(string ntp, string port = "", bool secrets = false) =>
            File.WriteAllText(Path.Combine(Racine, "config.xml"), Config(ntp, port, secrets), new UTF8Encoding(false));

        public CollecteurFaitsTeleservices Collecteur(
            HorlogeEssai? horloge = null,
            PingEspion? ping = null,
            SntpEspion? sntp = null,
            PareFeuEspion? pareFeu = null,
            Action<string, string?>? memoriser = null) =>
            new(
                ping ?? new PingEspion { Ok = true },
                sntp ?? new SntpEspion { Ok = true },
                pareFeu ?? new PareFeuEspion(),
                new CarteOk(),
                new PresenceOk(),
                () => Etat,
                () => Racine,
                () => Path.Combine(Racine, "Windows"),
                memoriser,
                references: ReferencesPannesConnues.Charger(Racine),
                horloge: horloge ?? new HorlogeEssai(DateTimeOffset.UtcNow));

        public void Dispose()
        {
            try
            {
                Directory.Delete(Racine, recursive: true);
            }
            catch (IOException)
            {
            }
        }

        private static string Config(string ntp, string port, bool secrets)
        {
            var login = secrets ? "compte" : "";
            var password = secrets ? "s3cret" : "";
            var psc = secrets ? "psc-secret" : "";
            return $"""
                <?xml version="1.0" encoding="UTF-8"?>
                <config>
                  <proxy>
                    <server>proxy.exemple.test</server>
                    <port>8080</port>
                    <login>{login}</login>
                    <password>{password}</password>
                  </proxy>
                  <ntp>
                    <server>{ntp}</server>
                    <port>{port}</port>
                  </ntp>
                  <psc>
                    <client_secret>{psc}</client_secret>
                  </psc>
                </config>
                """;
        }
    }
}
