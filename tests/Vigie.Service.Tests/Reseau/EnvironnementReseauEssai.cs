using Vigie.Core.Securite;
using Vigie.Core.Stockage;
using Vigie.Service.Reseau;

namespace Vigie.Service.Tests.Reseau;

internal sealed class EnvironnementReseauEssai : IDisposable
{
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
