using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Vigie.Core.Securite;

/// <summary>
/// Magasin de clés ECDSA P-256. Production : CNG machine non exportable.
/// Essais : clés nommées uniques, détruites à la disposition.
/// </summary>
public interface IMagasinClesEcdsa : IDisposable
{
    ECDsa CreerCle(string nomConteneur);

    ECDsa? OuvrirCle(string nomConteneur);

    void SupprimerCle(string nomConteneur);

    X509Certificate2 CreerCertificatAutoSigne(
        string nomConteneur,
        string sujet,
        DateTimeOffset pasAvant,
        DateTimeOffset pasApres);

    X509Certificate2 EmmettreDepuisDemande(
        string nomConteneurAutorite,
        X509Certificate2 autorite,
        byte[] demandePkcs10Der,
        string sujet,
        DateTimeOffset pasAvant,
        DateTimeOffset pasApres);

    byte[] CreerDemandePkcs10(string nomConteneur, string sujet);
}
