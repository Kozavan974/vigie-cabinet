using Vigie.Core.Faits;

namespace Vigie.Core.Tests.Faits;

public sealed class SondeRacinePartageTests
{
    [Fact]
    public void Chemin_vide_est_vide()
    {
        var lecture = SondeRacinePartage.Sonder("  ");
        Assert.True(lecture.Vide);
        Assert.False(lecture.Ok);
    }

    [Fact]
    public void Echec_porte_hresult_sans_message()
    {
        var lecture = SondeRacinePartage.Sonder(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        Assert.False(lecture.Ok);
        Assert.False(string.IsNullOrWhiteSpace(lecture.CodeWindows));
        Assert.StartsWith("0x", lecture.CodeWindows, StringComparison.Ordinal);
        Assert.DoesNotContain("message", lecture.CodeWindows, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("réseau", lecture.CodeWindows ?? "", StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Racine_locale_reussit_sans_garder_de_nom()
    {
        var lecture = SondeRacinePartage.Sonder(Path.GetTempPath());
        Assert.True(lecture.Ok);
        Assert.Null(lecture.CodeWindows);
    }
}
