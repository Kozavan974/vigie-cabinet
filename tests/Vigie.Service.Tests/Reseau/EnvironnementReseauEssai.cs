using System.Security.Cryptography.X509Certificates;
using Vigie.Core.Securite;
using Vigie.Core.Stockage;
using Vigie.Service.Reseau;

namespace Vigie.Service.Tests.Reseau;

internal sealed class EnvironnementReseauEssai : IDisposable
{
    private static readonly StoreName[] MagasinsUtilisateur =
    [
        StoreName.CertificateAuthority,
        StoreName.Root,
        StoreName.My,
    ];

    private static readonly object VerrouMagasin = new();

    private readonly string _empreinteAutorite;
    private readonly bool _autoriteDejaDansMagasin;

    public EnvironnementReseauEssai(bool clesExportables = true)
    {
        Dossier = Path.Combine(Path.GetTempPath(), "VigieReseau" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Dossier);
        MagasinCles = new MagasinClesEssai(clesExportables);
        Magasin = MagasinVigie.Ouvrir(Dossier);
        PareFeu = new GestionnairePareFeuMemoire();
        Autorite = new AutoriteCabinet(Path.Combine(Dossier, "autorite"), MagasinCles);
        Fenetre = new FenetreAppairageService(Magasin, PareFeu);
        var creation = Autorite.Creer("Cabinet Essai", Magasin);
        if (!creation.Ok)
        {
            throw new InvalidOperationException("Création d'autorité impossible.");
        }

        using (var autorite = Autorite.ChargerAutorite())
        {
            _empreinteAutorite = autorite.Thumbprint;
        }

        _autoriteDejaDansMagasin = AutoriteEssaiPresente(_empreinteAutorite);

        CodeCabinet = creation.CodeCabinet;
        Options = new OptionsReseauCabinet
        {
            Magasin = Magasin,
            Autorite = Autorite,
            Fenetre = Fenetre,
            PareFeu = PareFeu,
            MagasinCles = MagasinCles,
            PortTcp = 0,
            PortUdp = 0,
        };
    }

    public string Dossier { get; }

    public MagasinVigie Magasin { get; }

    public MagasinClesEssai MagasinCles { get; }

    public GestionnairePareFeuMemoire PareFeu { get; }

    public AutoriteCabinet Autorite { get; }

    public FenetreAppairageService Fenetre { get; }

    public OptionsReseauCabinet Options { get; }

    public string CodeCabinet { get; }

    public void Dispose()
    {
        try
        {
            if (!_autoriteDejaDansMagasin)
            {
                RetirerAutoriteEssai(_empreinteAutorite);
                Assert.False(
                    AutoriteEssaiPresente(_empreinteAutorite),
                    "Le certificat d'autorité d'essai est resté dans le magasin Windows.");
            }
        }
        finally
        {
            MagasinCles.Dispose();
            try
            {
                Directory.Delete(Dossier, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }

    private static bool AutoriteEssaiPresente(string empreinte)
    {
        lock (VerrouMagasin)
        {
            foreach (var nom in MagasinsUtilisateur)
            {
                using var magasin = new X509Store(nom, StoreLocation.CurrentUser);
                magasin.Open(OpenFlags.ReadOnly);
                if (magasin.Certificates.Find(X509FindType.FindByThumbprint, empreinte, validOnly: false).Count > 0)
                {
                    return true;
                }
            }

            return false;
        }
    }

    private static void RetirerAutoriteEssai(string empreinte)
    {
        lock (VerrouMagasin)
        {
            foreach (var nom in MagasinsUtilisateur)
            {
                using var magasin = new X509Store(nom, StoreLocation.CurrentUser);
                magasin.Open(OpenFlags.ReadWrite);
                var trouves = magasin.Certificates.Find(X509FindType.FindByThumbprint, empreinte, validOnly: false);
                foreach (var cert in trouves)
                {
                    magasin.Remove(cert);
                    cert.Dispose();
                }
            }
        }
    }
}
