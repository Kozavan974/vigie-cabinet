using System.Runtime.InteropServices.ComTypes;
using Windows.Win32;

namespace Vigie.Service.Calme;

/// <summary>
/// Occupation processeur par <c>GetSystemTimes</c>. Échantillons légers,
/// moyenne glissante d'une minute, sans boucle serrée.
/// </summary>
public sealed class SondeProcesseurWindows : IOccupationProcesseur, IDisposable
{
    public static readonly TimeSpan IntervalleEchantillon = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Fenetre = TimeSpan.FromMinutes(1);

    private readonly TimeProvider _horloge;
    private readonly object _verrou = new();
    private readonly List<(DateTimeOffset Heure, double Pourcent)> _echantillons = [];
    private ulong _idlePrecedent;
    private ulong _totalPrecedent;
    private bool _aPrecedent;
    private double _dernier;
    private ITimer? _minuteur;
    private bool _dispose;

    public SondeProcesseurWindows(TimeProvider? horloge = null)
    {
        _horloge = horloge ?? TimeProvider.System;
    }

    public void Demarrer()
    {
        ObjectDisposedException.ThrowIf(_dispose, this);
        Echantillonner();
        _minuteur ??= _horloge.CreateTimer(
            static etat => ((SondeProcesseurWindows)etat!).Echantillonner(),
            this,
            IntervalleEchantillon,
            IntervalleEchantillon);
    }

    public double PourcentDerniereMinute()
    {
        lock (_verrou)
        {
            Elaguer(_horloge.GetUtcNow());
            if (_echantillons.Count == 0)
            {
                return _dernier;
            }

            var somme = 0d;
            foreach (var echantillon in _echantillons)
            {
                somme += echantillon.Pourcent;
            }

            return somme / _echantillons.Count;
        }
    }

    public double PourcentCourant()
    {
        lock (_verrou)
        {
            return _dernier;
        }
    }

    public void Dispose()
    {
        if (_dispose)
        {
            return;
        }

        _dispose = true;
        _minuteur?.Dispose();
    }

    private void Echantillonner()
    {
        if (_dispose)
        {
            return;
        }

        if (!LireTemps(out var idle, out var total) || total == 0)
        {
            return;
        }

        lock (_verrou)
        {
            if (_aPrecedent && total > _totalPrecedent)
            {
                var deltaTotal = total - _totalPrecedent;
                var deltaIdle = idle >= _idlePrecedent ? idle - _idlePrecedent : 0;
                var occupe = deltaTotal > deltaIdle ? deltaTotal - deltaIdle : 0;
                _dernier = Math.Clamp(100d * occupe / deltaTotal, 0, 100);
                var maintenant = _horloge.GetUtcNow();
                _echantillons.Add((maintenant, _dernier));
                Elaguer(maintenant);
            }

            _idlePrecedent = idle;
            _totalPrecedent = total;
            _aPrecedent = true;
        }
    }

    private void Elaguer(DateTimeOffset maintenant)
    {
        var limite = maintenant - Fenetre;
        _echantillons.RemoveAll(e => e.Heure < limite);
    }

    private static bool LireTemps(out ulong idle, out ulong total)
    {
        idle = 0;
        total = 0;
        if (!PInvoke.GetSystemTimes(out FILETIME idleFt, out FILETIME kernelFt, out FILETIME userFt))
        {
            return false;
        }

        idle = VersUlong(idleFt);
        var kernel = VersUlong(kernelFt);
        var user = VersUlong(userFt);
        total = kernel + user;
        return true;
    }

    private static ulong VersUlong(FILETIME temps) =>
        ((ulong)(uint)temps.dwHighDateTime << 32) | (uint)temps.dwLowDateTime;
}
