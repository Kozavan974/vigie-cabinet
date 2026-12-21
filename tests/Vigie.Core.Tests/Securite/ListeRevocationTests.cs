using Vigie.Core.Securite;

namespace Vigie.Core.Tests.Securite;

public sealed class ListeRevocationTests : IDisposable
{
    private readonly string _dossier = Path.Combine(Path.GetTempPath(), "VigieRevoc" + Guid.NewGuid().ToString("N"));

    public ListeRevocationTests() => Directory.CreateDirectory(_dossier);

    [Fact]
    public void Revocation_persistante()
    {
        var liste = new ListeRevocation(_dossier);
        var empreinte = new string('a', 64);
        Assert.False(liste.EstRevoque(empreinte));
        Assert.True(liste.Revoquer(empreinte));

        var relue = new ListeRevocation(_dossier);
        Assert.True(relue.EstRevoque(empreinte));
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
}
