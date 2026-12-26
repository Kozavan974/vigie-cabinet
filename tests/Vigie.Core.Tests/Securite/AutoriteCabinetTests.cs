using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Vigie.Core.Securite;
using Vigie.Core.Stockage;

namespace Vigie.Core.Tests.Securite;

public sealed class AutoriteCabinetTests : IDisposable
{
    private readonly string _dossier = Path.Combine(Path.GetTempPath(), "VigieAutorite" + Guid.NewGuid().ToString("N"));

    public AutoriteCabinetTests() => Directory.CreateDirectory(_dossier);

    [Fact]
    public void ChargerServeur_cle_exportable_fournit_la_cle_privee()
    {
        using var cles = new MagasinClesEssai();
        var autorite = CreerAutorite(cles);
        using var cert = autorite.ChargerServeur();
        Assert.True(cert.HasPrivateKey);
        using var ecdsa = cert.GetECDsaPrivateKey();
        Assert.NotNull(ecdsa);
        _ = ecdsa.SignData(new byte[] { 1, 2, 3 }, HashAlgorithmName.SHA256);
    }

    [Fact]
    public void ChargerServeur_cle_non_exportable_associe_la_cle_sans_pfx()
    {
        using var cles = new MagasinClesEssai(exportable: false);
        var autorite = CreerAutorite(cles);
        using var cert = autorite.ChargerServeur();
        Assert.True(cert.HasPrivateKey);
        using var ecdsa = cert.GetECDsaPrivateKey();
        Assert.NotNull(ecdsa);
        _ = ecdsa.SignData(new byte[] { 1, 2, 3 }, HashAlgorithmName.SHA256);
        Assert.Throws<CryptographicException>(() => cert.Export(X509ContentType.Pfx));
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_dossier, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private AutoriteCabinet CreerAutorite(MagasinClesEssai cles)
    {
        var magasin = MagasinVigie.Ouvrir(_dossier);
        var autorite = new AutoriteCabinet(Path.Combine(_dossier, "autorite"), cles);
        var creation = autorite.Creer("Cabinet Essai", magasin);
        Assert.True(creation.Ok);
        return autorite;
    }
}
