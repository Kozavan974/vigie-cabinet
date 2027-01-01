using System.Runtime.InteropServices;
using Vigie.Core.Faits;

namespace Vigie.Service.Faits;

/// <summary>
/// Catégorie MSFT_NetConnectionProfile (0 Public, 1 Privé, 2 Domaine).
/// </summary>
public sealed class ProfilConnexionWindows : ISondeProfilConnexion
{
    public LectureProfilConnexion Lire(uint ifIndex)
    {
        object? locatorObj = null;
        object? servicesObj = null;
        object? resultatsObj = null;
        try
        {
            var type = Type.GetTypeFromProgID("WbemScripting.SWbemLocator");
            if (type is null)
            {
                return new LectureProfilConnexion();
            }

            locatorObj = Activator.CreateInstance(type);
            if (locatorObj is null)
            {
                return new LectureProfilConnexion();
            }

            dynamic locator = locatorObj;
            servicesObj = locator.ConnectServer(".", @"root\StandardCimv2");
            if (servicesObj is null)
            {
                return new LectureProfilConnexion();
            }

            dynamic services = servicesObj;
            resultatsObj = services.ExecQuery(
                "SELECT InterfaceIndex, NetworkCategory FROM MSFT_NetConnectionProfile");
            foreach (dynamic profil in (dynamic)resultatsObj)
            {
                try
                {
                    var index = Convert.ToUInt32(profil.InterfaceIndex);
                    if (index != ifIndex)
                    {
                        continue;
                    }

                    var categorie = Convert.ToInt32(profil.NetworkCategory);
                    return new LectureProfilConnexion
                    {
                        Trouve = true,
                        NetworkCategory = categorie,
                    };
                }
                catch (Exception)
                {
                }
                finally
                {
                    Liberer(profil);
                }
            }
        }
        catch (Exception)
        {
        }
        finally
        {
            Liberer(resultatsObj);
            Liberer(servicesObj);
            Liberer(locatorObj);
        }

        return new LectureProfilConnexion();
    }

    private static void Liberer(object? objet)
    {
        if (objet is not null && Marshal.IsComObject(objet))
        {
            try
            {
                Marshal.ReleaseComObject(objet);
            }
            catch (Exception)
            {
            }
        }
    }
}
