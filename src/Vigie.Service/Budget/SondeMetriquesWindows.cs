using System.Diagnostics;
using Vigie.Core.Budget;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.ProcessStatus;
using Windows.Win32.System.Threading;

namespace Vigie.Service.Budget;

/// <summary>
/// Lecture des compteurs processus et de la taille des données.
/// GetProcessMemoryInfo avec PROCESS_MEMORY_COUNTERS_EX2 pour PrivateWorkingSetSize.
/// </summary>
public sealed class SondeMetriquesWindows : ISondeMetriquesBudget
{
    private readonly string _racineDonnees;
    private readonly TimeProvider _horloge;
    private readonly bool _serviceEstProcessusCourant;
    private readonly bool _inclureApplication;

    public SondeMetriquesWindows(
        string racineDonnees,
        TimeProvider? horloge = null,
        bool serviceEstProcessusCourant = true,
        bool inclureApplication = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(racineDonnees);
        _racineDonnees = racineDonnees;
        _horloge = horloge ?? TimeProvider.System;
        _serviceEstProcessusCourant = serviceEstProcessusCourant;
        _inclureApplication = inclureApplication;
    }

    public FaitsBudget Lire()
    {
        FaitsProcessusBudget? service = null;
        var accesRefuse = false;
        try
        {
            service = _serviceEstProcessusCourant
                ? LireProcessusCourant()
                : LirePremierParNom("Vigie.Service", ref accesRefuse);
        }
        catch (UnauthorizedAccessException)
        {
            accesRefuse = true;
        }
        catch (Exception)
        {
            service = null;
        }

        FaitsProcessusBudget? icone = null;
        var iconePresente = false;
        try
        {
            icone = LireIconeMax(out iconePresente);
        }
        catch (Exception)
        {
            icone = null;
            iconePresente = false;
        }

        var applicationPresente = false;
        if (_inclureApplication)
        {
            applicationPresente = ProcessusPresent("Vigie.App");
        }

        long disque = 0;
        try
        {
            disque = MesureDonnees.Mesurer(_racineDonnees);
        }
        catch (Exception)
        {
        }

        return new FaitsBudget(
            _horloge.GetLocalNow(),
            service,
            icone,
            iconePresente,
            disque,
            Math.Max(1, Environment.ProcessorCount),
            accesRefuse,
            applicationPresente);
    }

    public static bool ProcessusApplicationPresent() => ProcessusPresent("Vigie.App");

    private static bool ProcessusPresent(string nom)
    {
        var processus = Process.GetProcessesByName(nom);
        try
        {
            return processus.Length > 0;
        }
        finally
        {
            foreach (var p in processus)
            {
                p.Dispose();
            }
        }
    }

    private static FaitsProcessusBudget? LireProcessusCourant()
    {
        using var processus = Process.GetCurrentProcess();
        return LireProcessus(processus, accesRefuse: out _);
    }

    private static FaitsProcessusBudget? LirePremierParNom(string nom, ref bool accesRefuse)
    {
        var liste = Process.GetProcessesByName(nom);
        try
        {
            if (liste.Length == 0)
            {
                return null;
            }

            return LireProcessus(liste[0], out accesRefuse);
        }
        finally
        {
            foreach (var p in liste)
            {
                p.Dispose();
            }
        }
    }

    private static FaitsProcessusBudget? LireIconeMax(out bool presente)
    {
        presente = false;
        var liste = Process.GetProcessesByName("Vigie.Tray");
        try
        {
            if (liste.Length == 0)
            {
                return null;
            }

            presente = true;
            FaitsProcessusBudget? meilleur = null;
            foreach (var processus in liste)
            {
                var lu = LireProcessus(processus, out _);
                if (lu is not { LectureReussie: true })
                {
                    continue;
                }

                if (meilleur is null || lu.MemoireBudgetOctets > meilleur.MemoireBudgetOctets)
                {
                    meilleur = lu;
                }
            }

            return meilleur;
        }
        finally
        {
            foreach (var p in liste)
            {
                p.Dispose();
            }
        }
    }

    private static FaitsProcessusBudget? LireProcessus(Process processus, out bool accesRefuse)
    {
        accesRefuse = false;
        try
        {
            processus.Refresh();
            var pid = processus.Id;
            var workingSet = processus.WorkingSet64;
            var privee = processus.PrivateMemorySize64;
            var temps = processus.TotalProcessorTime;
            long? residente = null;
            var methode = MethodeMemoireBudget.RepliPrivateBytes;

            if (EssayerLirePriveeResidente(pid, out var workingSetNatif, out var priveeNative, out var priveeResidente))
            {
                workingSet = workingSetNatif;
                privee = priveeNative;
                residente = priveeResidente;
                methode = MethodeMemoireBudget.PrivateWorkingSet;
            }

            return new FaitsProcessusBudget(
                pid,
                workingSet,
                privee,
                residente,
                temps,
                methode,
                lectureReussie: true);
        }
        catch (UnauthorizedAccessException)
        {
            accesRefuse = true;
            return new FaitsProcessusBudget(0, 0, 0, null, TimeSpan.Zero, MethodeMemoireBudget.RepliPrivateBytes, false, true);
        }
        catch (InvalidOperationException)
        {
            accesRefuse = true;
            return new FaitsProcessusBudget(0, 0, 0, null, TimeSpan.Zero, MethodeMemoireBudget.RepliPrivateBytes, false, true);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool EssayerLirePriveeResidente(
        int pid,
        out long workingSet,
        out long privee,
        out long priveeResidente)
    {
        workingSet = 0;
        privee = 0;
        priveeResidente = 0;
        HANDLE handle = default;
        try
        {
            handle = PInvoke.OpenProcess(PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION, false, (uint)pid);
            if (handle.IsNull)
            {
                return false;
            }

            unsafe
            {
                PROCESS_MEMORY_COUNTERS_EX2 compteurs = default;
                compteurs.cb = (uint)sizeof(PROCESS_MEMORY_COUNTERS_EX2);
                if (!PInvoke.GetProcessMemoryInfo(
                        handle,
                        (PROCESS_MEMORY_COUNTERS*)(&compteurs),
                        compteurs.cb))
                {
                    return false;
                }

                workingSet = (long)compteurs.WorkingSetSize;
                privee = (long)compteurs.PrivateUsage;
                priveeResidente = (long)compteurs.PrivateWorkingSetSize;
                return true;
            }
        }
        catch (Exception)
        {
            return false;
        }
        finally
        {
            if (!handle.IsNull)
            {
                PInvoke.CloseHandle(handle);
            }
        }
    }
}
