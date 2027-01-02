using Vigie.Checks.Almapro;
using Vigie.Checks.Reseau;
using Vigie.Checks.Sauvegarde;
using Vigie.Checks.Teleservices;
using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks;

/// <summary>
/// Catalogue des contrôles métier. <see cref="Tous"/> reste vide : le service
/// injecte la liste produite par <see cref="Creer(ISourceFaitsSauvegarde)"/>.
/// </summary>
public static class CatalogueControles
{
    public static IReadOnlyList<IControle> Tous { get; } = [];

    public static IReadOnlyList<IControle> Creer(FaitsSauvegarde faits) =>
        Creer(new SourceFaitsSauvegardeFixe(faits));

    public static IReadOnlyList<IControle> Creer(ISourceFaitsSauvegarde source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return
        [
            new Sav01DerniereSauvegarde(source),
            new Sav02SupportAccessible(source),
            new Sav03EspaceSupport(source),
            new Sav04DossierConnu(source),
            new Sav06EmplacementSauvegarde(source),
            new Sav11ModuleAutonome(source),
        ];
    }

    public static IReadOnlyList<IControle> Creer(FaitsSauvegarde sauvegarde, FaitsAlmaPro almapro) =>
        Creer(new SourceFaitsSauvegardeFixe(sauvegarde), new SourceFaitsAlmaProFixe(almapro));

    public static IReadOnlyList<IControle> Creer(ISourceFaitsSauvegarde sauvegarde, ISourceFaitsAlmaPro almapro)
    {
        ArgumentNullException.ThrowIfNull(sauvegarde);
        ArgumentNullException.ThrowIfNull(almapro);
        return
        [
            .. Creer(sauvegarde),
            new Alm01BaseDemarree(almapro),
            new Alm02PareFeu(almapro),
            new Alm03PartageAlmapro(almapro),
            new Alm04PartageBdmed(almapro),
            new Alm06Antivirus(almapro),
            new Alm07Version(almapro),
            new Alm11Bibliotheques(almapro),
        ];
    }

    public static IReadOnlyList<IControle> Creer(
        FaitsSauvegarde sauvegarde,
        FaitsAlmaPro almapro,
        FaitsReseau reseau) =>
        Creer(
            new SourceFaitsSauvegardeFixe(sauvegarde),
            new SourceFaitsAlmaProFixe(almapro),
            new SourceFaitsReseauFixe(reseau));

    public static IReadOnlyList<IControle> Creer(
        ISourceFaitsSauvegarde sauvegarde,
        ISourceFaitsAlmaPro almapro,
        ISourceFaitsReseau reseau)
    {
        ArgumentNullException.ThrowIfNull(sauvegarde);
        ArgumentNullException.ThrowIfNull(almapro);
        ArgumentNullException.ThrowIfNull(reseau);
        return
        [
            .. Creer(sauvegarde, almapro),
            new Net01ProfilReseau(reseau),
            new Net02DecouverteReseau(reseau),
            new Net05PartageFichiers(reseau),
            new Net06ServeurJoignable(reseau),
            new Net07PortBase(reseau),
            new Net08AccesDossiers(reseau),
            new Net09AdresseServeur(reseau),
        ];
    }

    public static IReadOnlyList<IControle> Creer(
        FaitsSauvegarde sauvegarde,
        FaitsAlmaPro almapro,
        FaitsReseau reseau,
        FaitsTeleservices teleservices) =>
        Creer(
            new SourceFaitsSauvegardeFixe(sauvegarde),
            new SourceFaitsAlmaProFixe(almapro),
            new SourceFaitsReseauFixe(reseau),
            new SourceFaitsTeleservicesFixe(teleservices));

    public static IReadOnlyList<IControle> Creer(
        ISourceFaitsSauvegarde sauvegarde,
        ISourceFaitsAlmaPro almapro,
        ISourceFaitsReseau reseau,
        ISourceFaitsTeleservices teleservices)
    {
        ArgumentNullException.ThrowIfNull(sauvegarde);
        ArgumentNullException.ThrowIfNull(almapro);
        ArgumentNullException.ThrowIfNull(reseau);
        ArgumentNullException.ThrowIfNull(teleservices);
        return
        [
            .. Creer(sauvegarde, almapro, reseau),
            new Tel01Internet(teleservices),
            new Tel02ServeurHeure(teleservices),
            new Tel03VersionCarteVitale(teleservices),
        ];
    }
}
