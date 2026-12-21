namespace Vigie.Service;

/// <summary>
/// Type de démarrage lu dans l’événement 27 de Microsoft-Windows-Kernel-Boot.
/// </summary>
public enum TypeDemarrage
{
    Inconnu = -1,
    Complet = 0,
    Rapide = 1,
    VeilleProlongee = 2,
}
