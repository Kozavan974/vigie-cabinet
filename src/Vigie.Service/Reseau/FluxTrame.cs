using System.Buffers.Binary;
using Vigie.Core.Canal;
using Vigie.Core.Protocole;

namespace Vigie.Service.Reseau;

internal static class FluxTrame
{
    public static async Task<IssueLectureTrame> LireAsync(
        Stream flux,
        CompteurRejetsLiaison rejets,
        CancellationToken annulation,
        Action? surRejet = null)
    {
        var prefixe = new byte[4];
        if (!await LireExactAsync(flux, prefixe, annulation).ConfigureAwait(false))
        {
            return IssueLectureTrame.MalForme;
        }

        if (!LecteurTrame.EssayerLireLongueur(prefixe, out var longueur) || longueur > LimitesProtocole.TailleMaxJson)
        {
            Noter(rejets, surRejet);
            return IssueLectureTrame.TropLong;
        }

        if (longueur == 0)
        {
            Noter(rejets, surRejet);
            return IssueLectureTrame.MalForme;
        }

        var json = new byte[longueur];
        if (!await LireExactAsync(flux, json, annulation).ConfigureAwait(false))
        {
            return IssueLectureTrame.MalForme;
        }

        return LecteurTrame.LireJson(json, out _);
    }

    public static async Task<(IssueLectureTrame Issue, EnveloppeCanal? Message)> LireMessageAsync(
        Stream flux,
        CompteurRejetsLiaison rejets,
        CancellationToken annulation)
    {
        var prefixe = new byte[4];
        if (!await LireExactAsync(flux, prefixe, annulation).ConfigureAwait(false))
        {
            return (IssueLectureTrame.MalForme, null);
        }

        if (!LecteurTrame.EssayerLireLongueur(prefixe, out var longueur))
        {
            if (rejets.NoterRejet())
            {
                return (IssueLectureTrame.TropLong, null);
            }

            return (IssueLectureTrame.MalForme, null);
        }

        if (longueur > LimitesProtocole.TailleMaxJson)
        {
            rejets.NoterRejet();
            return (IssueLectureTrame.TropLong, null);
        }

        if (longueur <= 0)
        {
            rejets.NoterRejet();
            return (IssueLectureTrame.MalForme, null);
        }

        var json = new byte[longueur];
        if (!await LireExactAsync(flux, json, annulation).ConfigureAwait(false))
        {
            return (IssueLectureTrame.MalForme, null);
        }

        var issue = LecteurTrame.LireJson(json, out var message);
        if (issue != IssueLectureTrame.Ok)
        {
            rejets.NoterRejet();
        }

        return (issue, message);
    }

    public static Task EcrireAsync(Stream flux, EnveloppeCanal message, CancellationToken annulation)
    {
        var trame = LecteurTrame.Ecrire(message);
        return flux.WriteAsync(trame, annulation).AsTask();
    }

    private static async Task<bool> LireExactAsync(Stream flux, byte[] tampon, CancellationToken annulation)
    {
        var lu = 0;
        while (lu < tampon.Length)
        {
            var n = await flux.ReadAsync(tampon.AsMemory(lu, tampon.Length - lu), annulation).ConfigureAwait(false);
            if (n == 0)
            {
                return false;
            }

            lu += n;
        }

        return true;
    }

    private static void Noter(CompteurRejetsLiaison rejets, Action? surRejet)
    {
        rejets.NoterRejet();
        surRejet?.Invoke();
    }
}
