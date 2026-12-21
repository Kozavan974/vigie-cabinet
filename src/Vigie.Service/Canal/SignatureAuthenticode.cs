using System.Security.Cryptography.X509Certificates;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Security.WinTrust;

namespace Vigie.Service.Canal;

/// <summary>
/// Authenticode : WinVerifyTrust, puis empreinte du certificat signataire.
/// </summary>
internal static class SignatureAuthenticode
{
    private const int TrustENoSignature = unchecked((int)0x800B0100);

    public static bool EstSigne(string chemin)
    {
        return Verifier(chemin) == 0;
    }

    public static bool MemeSignature(string cheminA, string cheminB)
    {
        if (!EstSigne(cheminA) || !EstSigne(cheminB))
        {
            return false;
        }

        try
        {
#pragma warning disable SYSLIB0057
            using var certA = X509Certificate.CreateFromSignedFile(cheminA);
            using var certB = X509Certificate.CreateFromSignedFile(cheminB);
#pragma warning restore SYSLIB0057
            return string.Equals(certA.GetCertHashString(), certB.GetCertHashString(), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static bool AccepteAppelant(string cheminService, string cheminAppelant)
    {
        var serviceSigne = EstSigne(cheminService);
        if (!serviceSigne)
        {
            return true;
        }

        return MemeSignature(cheminService, cheminAppelant);
    }

    private static unsafe int Verifier(string chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin) || !File.Exists(chemin))
        {
            return TrustENoSignature;
        }

        fixed (char* cheminFixe = chemin)
        {
            var fichier = new WINTRUST_FILE_INFO
            {
                cbStruct = (uint)sizeof(WINTRUST_FILE_INFO),
                pcwszFilePath = cheminFixe,
            };

            var donnees = new WINTRUST_DATA
            {
                cbStruct = (uint)sizeof(WINTRUST_DATA),
                dwUIChoice = WINTRUST_DATA_UICHOICE.WTD_UI_NONE,
                fdwRevocationChecks = WINTRUST_DATA_REVOCATION_CHECKS.WTD_REVOKE_NONE,
                dwUnionChoice = WINTRUST_DATA_UNION_CHOICE.WTD_CHOICE_FILE,
                dwStateAction = WINTRUST_DATA_STATE_ACTION.WTD_STATEACTION_VERIFY,
                dwProvFlags = WINTRUST_DATA_PROVIDER_FLAGS.WTD_CACHE_ONLY_URL_RETRIEVAL | WINTRUST_DATA_PROVIDER_FLAGS.WTD_REVOCATION_CHECK_NONE,
            };
            donnees.Anonymous.pFile = &fichier;

            var action = PInvoke.WINTRUST_ACTION_GENERIC_VERIFY_V2;
            var statut = PInvoke.WinVerifyTrust(HWND.Null, &action, &donnees);

            donnees.dwStateAction = WINTRUST_DATA_STATE_ACTION.WTD_STATEACTION_CLOSE;
            PInvoke.WinVerifyTrust(HWND.Null, &action, &donnees);
            return statut;
        }
    }
}
