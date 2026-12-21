using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.RemoteDesktop;

namespace Vigie.Service.Reseau;

/// <summary>
/// Session interactive active via WTSEnumerateSessions / WTSQuerySessionInformation.
/// </summary>
public sealed class LecteurSessionInteractiveWindows : ILecteurSessionInteractive
{
    // wtsapi32.h : WTS_CURRENT_SERVER_HANDLE = ((HANDLE)NULL)
    private static readonly HANDLE ServeurCourant = HANDLE.Null;

    public (bool Ouverte, string? Nom) Lire()
    {
        unsafe
        {
            WTS_SESSION_INFOW* sessions = null;
            uint count = 0;
            try
            {
                if (!PInvoke.WTSEnumerateSessions(
                        ServeurCourant,
                        0,
                        1,
                        &sessions,
                        &count)
                    || sessions is null
                    || count == 0)
                {
                    return (false, null);
                }

                for (uint i = 0; i < count; i++)
                {
                    var info = sessions[i];
                    if (info.State is not (WTS_CONNECTSTATE_CLASS.WTSActive or WTS_CONNECTSTATE_CLASS.WTSConnected))
                    {
                        continue;
                    }

                    if (info.SessionId == 0)
                    {
                        // Session Services : pas une session utilisateur interactive.
                        continue;
                    }

                    var nom = LireNomUtilisateur(info.SessionId);
                    if (string.IsNullOrWhiteSpace(nom))
                    {
                        continue;
                    }

                    return (true, nom);
                }

                return (false, null);
            }
            catch (Exception)
            {
                return (false, null);
            }
            finally
            {
                if (sessions is not null)
                {
                    PInvoke.WTSFreeMemory(sessions);
                }
            }
        }
    }

    private static string? LireNomUtilisateur(uint sessionId)
    {
        unsafe
        {
            PWSTR buffer = default;
            uint octets = 0;
            try
            {
                if (!PInvoke.WTSQuerySessionInformation(
                        ServeurCourant,
                        sessionId,
                        WTS_INFO_CLASS.WTSUserName,
                        &buffer,
                        &octets)
                    || buffer.Value is null
                    || octets <= sizeof(char))
                {
                    return null;
                }

                var nom = buffer.ToString();
                return string.IsNullOrWhiteSpace(nom) ? null : nom.Trim();
            }
            finally
            {
                if (buffer.Value is not null)
                {
                    PInvoke.WTSFreeMemory(buffer.Value);
                }
            }
        }
    }
}
