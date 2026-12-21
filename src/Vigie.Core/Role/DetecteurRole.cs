using Vigie.Core.Almapro;

namespace Vigie.Core.Role;

/// <summary>
/// Détection du rôle à l’installation, dans l’ordre des 6 étapes de roles.md.
/// </summary>
public sealed class DetecteurRole
{
    private readonly ISondeServeurVigie _serveur;
    private readonly ISondePartageAlmapro _partage;

    public DetecteurRole(ISondeServeurVigie serveur, ISondePartageAlmapro partage)
    {
        _serveur = serveur ?? throw new ArgumentNullException(nameof(serveur));
        _partage = partage ?? throw new ArgumentNullException(nameof(partage));
    }

    public ResultatDetectionRole Detecter(LectureMedicalProject lecture)
    {
        ArgumentNullException.ThrowIfNull(lecture);
        var chemin = _serveur.Sonder();
        var vigieJoignable = chemin is CheminServeurVigie.Lan or CheminServeurVigie.Tailscale;

        // 1. Base ici mais un serveur Vigie répond déjà : ne rien deviner.
        if (lecture.FichierPresent && !lecture.FichierIllisible && lecture.BaseIci && vigieJoignable)
        {
            return ResultatDetectionRole.Demander(1);
        }

        // 2. Base ici et dossier AlmaPro partagé.
        if (lecture.FichierPresent && !lecture.FichierIllisible && lecture.BaseIci && _partage.DossierAlmaproPartage())
        {
            return ResultatDetectionRole.RoleTrouve("serveur", 2);
        }

        // 3. Base ici, pas de partage.
        if (lecture.FichierPresent && !lecture.FichierIllisible && lecture.BaseIci)
        {
            return ResultatDetectionRole.RoleTrouve("posteUnique", 3);
        }

        // 4. Un autre poste désigné, serveur Vigie joignable : le rôle suit le chemin.
        if (lecture.FichierPresent && !lecture.FichierIllisible && !lecture.BaseIci && vigieJoignable)
        {
            return chemin == CheminServeurVigie.Tailscale
                ? ResultatDetectionRole.RoleTrouve("posteADistance", 4)
                : ResultatDetectionRole.RoleTrouve("posteCabinet", 4);
        }

        // 5. Adresse publique, aucun serveur Vigie.
        if (lecture.FichierPresent
            && !lecture.FichierIllisible
            && lecture.AdressePublique
            && !vigieJoignable)
        {
            return ResultatDetectionRole.RoleTrouve("posteAccesDistant", 5);
        }

        // 6. Rien de sûr (fichier absent, illisible, nom non résolu, etc.).
        return ResultatDetectionRole.Demander(6);
    }
}
