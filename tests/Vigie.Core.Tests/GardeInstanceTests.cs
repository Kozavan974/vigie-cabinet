using System.Threading;
using Vigie.Core;

namespace Vigie.Core.Tests;

public sealed class GardeInstanceTests
{
    [Fact]
    public void Seconde_prise_est_refusee_tant_que_la_premiere_tient()
    {
        var nom = NomUnique();
        Assert.Equal(IssueGardeInstance.Acquise, GardeInstance.Essayer(nom, out var premiere));
        using (premiere)
        {
            Assert.Equal(IssueGardeInstance.DejaPresente, GardeInstance.Essayer(nom, out var seconde));
            seconde?.Dispose();
        }

        Assert.Equal(IssueGardeInstance.Acquise, GardeInstance.Essayer(nom, out var reprise));
        reprise?.Dispose();
    }

    [Fact]
    public void AbandonedMutexException_reprend_la_garde()
    {
        var nom = NomUnique();
        using var gardien = new Mutex(initiallyOwned: false, nom);
        using var pret = new ManualResetEventSlim(false);
        var fil = new Thread(() =>
        {
            var mutex = new Mutex(initiallyOwned: true, nom);
            pret.Set();
            GC.KeepAlive(mutex);
        });
        fil.Start();
        Assert.True(pret.Wait(TimeSpan.FromSeconds(5)));
        fil.Join();

        var issue = GardeInstance.Essayer(nom, out var garde);
        using (garde)
        {
            Assert.Equal(IssueGardeInstance.Acquise, issue);
            Assert.NotNull(garde);
            Assert.True(garde!.Acquise);
        }
    }

    [Fact]
    public void Signal_ramene_la_fenetre()
    {
        var nom = @"Local\Vigie.Test.Signal." + Guid.NewGuid().ToString("N");
        using var signal = GardeInstance.CreerSignal(nom);
        Assert.NotNull(signal);
        Assert.True(GardeInstance.Signaler(nom));
        Assert.True(signal!.WaitOne(TimeSpan.FromSeconds(2)));
    }

    private static string NomUnique() => @"Local\Vigie.Test.Garde." + Guid.NewGuid().ToString("N");
}
