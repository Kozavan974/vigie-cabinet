using System.Globalization;
using System.Text;
using System.Xml;

namespace Vigie.Core.Almapro;

/// <summary>
/// Lecteur unique des fichiers d’AlmaPro, de la BCB et de MySQL.
/// </summary>
public sealed class LecteurFichiersAlmaPro
{
    private readonly GardeCheminsAlmaPro _garde;

    public LecteurFichiersAlmaPro(GardeCheminsAlmaPro? garde = null)
    {
        _garde = garde ?? new GardeCheminsAlmaPro();
        DecodeurTexte.EnregistrerFournisseur();
    }

    public GardeCheminsAlmaPro Garde => _garde;

    public MotifLecture? RefuserChemin(string chemin) => _garde.Evaluer(chemin);

    public void AjouterDossierInterdit(string? chemin) => _garde.AjouterDossierInterdit(chemin);

    public LectureFichier<LectureAlmaver> LireAlmaver(string chemin) =>
        LireIni(chemin, (s, c) => LecteurIni.CleEgale(s, "ALMAPRO") && LecteurIni.CleEgale(c, "VERSION"),
            ini => new LectureAlmaver { Version = LecteurIni.Valeur(ini, "ALMAPRO", "VERSION") });

    public LectureFichier<LectureAnnuaire> LireAnnuaire(string chemin) =>
        LireIni(
            chemin,
            (s, c) => LecteurIni.CleEgale(s, "ANNUAIRE")
                && (LecteurIni.CleEgale(c, "DATEMAJ") || LecteurIni.CleEgale(c, "PERIODEMAJJOUR")),
            ini => new LectureAnnuaire
            {
                DateMaj = LecteurIni.Valeur(ini, "ANNUAIRE", "DATEMAJ"),
                PeriodeMajJour = LecteurIni.Valeur(ini, "ANNUAIRE", "PERIODEMAJJOUR"),
            });

    public LectureFichier<LectureDmpConnectParams> LireDmpConnectParams(string chemin, string? dossierAlmapro = null)
    {
        var ini = LireIniBrut(chemin, (s, c) => s.Length == 0 && LecteurIni.CleEgale(c, "DmpFrameDumpPath"));
        if (!ini.EstLu || ini.Valeur is null)
        {
            return Convertir<ResultatIni, LectureDmpConnectParams>(ini);
        }

        var brut = LecteurIni.Valeur(ini.Valeur, "", "DmpFrameDumpPath");
        string? resolu = null;
        if (!string.IsNullOrWhiteSpace(dossierAlmapro) && !string.IsNullOrWhiteSpace(brut))
        {
            resolu = _garde.ResoudreRelatif(dossierAlmapro, brut);
            _garde.AjouterDossierInterdit(resolu);
        }

        return LectureFichier<LectureDmpConnectParams>.Ok(
            new LectureDmpConnectParams { DmpFrameDumpPath = brut, DossierResolu = resolu },
            ini.CleEnDouble);
    }

    public LectureFichier<LectureParamPrescription> LireParamPrescription(string chemin) =>
        LireIni(
            chemin,
            (s, c) => LecteurIni.CleEgale(s, "ConfigBCB") && LecteurIni.CleEgale(c, "CheminMED"),
            ini => new LectureParamPrescription { CheminMed = LecteurIni.Valeur(ini, "ConfigBCB", "CheminMED") });

    public LectureFichier<LectureMyIni> LireMyIni(string chemin)
    {
        var ini = LireIniBrut(
            chemin,
            (s, c) => LecteurIni.CleEgale(s, "mysqld")
                && (LecteurIni.CleEgale(c, "port")
                    || LecteurIni.CleEgale(c, "datadir")
                    || LecteurIni.CleEgale(c, "bind_address")),
            commentairesDiese: true,
            normaliserTiret: true,
            retirerGuillemets: true);
        if (!ini.EstLu || ini.Valeur is null)
        {
            return Convertir<ResultatIni, LectureMyIni>(ini);
        }

        var datadir = LecteurIni.Valeur(ini.Valeur, "mysqld", "datadir");
        if (!string.IsNullOrWhiteSpace(datadir))
        {
            datadir = datadir.Replace('/', '\\');
            _garde.AjouterDossierInterdit(datadir);
        }

        return LectureFichier<LectureMyIni>.Ok(
            new LectureMyIni
            {
                Port = LecteurIni.Valeur(ini.Valeur, "mysqld", "port"),
                DataDir = datadir,
                BindAddress = LecteurIni.Valeur(ini.Valeur, "mysqld", "bind_address"),
            },
            ini.CleEnDouble);
    }

    public LectureFichier<LectureSedica> LireSedica(string chemin)
    {
        var ini = LireIniBrut(chemin, CleSedicaAutorisee);
        if (!ini.EstLu || ini.Valeur is null)
        {
            return Convertir<ResultatIni, LectureSedica>(ini);
        }

        var lecteurs = new List<LecteurSedica>();
        var sections = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var identite in ini.Valeur.Valeurs.Keys)
        {
            var sep = identite.IndexOf('/');
            if (sep <= 0)
            {
                continue;
            }

            var section = identite[..sep];
            if (EstSectionNumerotee(section, "LECTEUR") && sections.Add(section))
            {
                lecteurs.Add(new LecteurSedica
                {
                    Section = section,
                    TypeLecteur = LecteurIni.Valeur(ini.Valeur, section, "TypeLecteur"),
                    NumCoupleur = LecteurIni.Valeur(ini.Valeur, section, "NumCoupleur"),
                    NomRessource = LecteurIni.Valeur(ini.Valeur, section, "NomRessource"),
                });
            }
        }

        lecteurs.Sort((a, b) => string.Compare(a.Section, b.Section, StringComparison.OrdinalIgnoreCase));
        return LectureFichier<LectureSedica>.Ok(
            new LectureSedica
            {
                NbLecteur = LecteurIni.Valeur(ini.Valeur, "Config", "NbLecteur"),
                Mode = LecteurIni.Valeur(ini.Valeur, "Config", "Mode"),
                Lecteurs = lecteurs,
            },
            ini.CleEnDouble);
    }

    public LectureFichier<LectureGalss> LireGalss(string chemin)
    {
        var ini = LireIniBrut(chemin, CleGalssAutorisee);
        if (!ini.EstLu || ini.Valeur is null)
        {
            return Convertir<ResultatIni, LectureGalss>(ini);
        }

        var protocoles = new List<ProtocoleGalss>();
        var canaux = new List<CanalGalss>();
        var lads = new List<LadGalss>();
        var vusP = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var vusC = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var vusL = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var identite in ini.Valeur.Valeurs.Keys)
        {
            var sep = identite.IndexOf('/');
            if (sep <= 0)
            {
                continue;
            }

            var section = identite[..sep];
            if (EstSectionNumerotee(section, "PROTOCOLE") && vusP.Add(section))
            {
                protocoles.Add(new ProtocoleGalss
                {
                    Section = section,
                    NomLib = LecteurIni.Valeur(ini.Valeur, section, "NomLib"),
                });
            }
            else if (EstCanalSimple(section) && vusC.Add(section))
            {
                canaux.Add(new CanalGalss
                {
                    Section = section,
                    TCanal = LecteurIni.Valeur(ini.Valeur, section, "TCanal"),
                    Index = LecteurIni.Valeur(ini.Valeur, section, "Index"),
                    Caracteristiques = LecteurIni.Valeur(ini.Valeur, section, "Caracteristiques"),
                });
            }
            else if (EstLad(section) && vusL.Add(section))
            {
                lads.Add(new LadGalss
                {
                    Section = section,
                    NomLad = LecteurIni.Valeur(ini.Valeur, section, "NomLAD"),
                    Alias = LireAlias(ini.Valeur, section),
                });
            }
        }

        protocoles.Sort((a, b) => string.Compare(a.Section, b.Section, StringComparison.OrdinalIgnoreCase));
        canaux.Sort((a, b) => string.Compare(a.Section, b.Section, StringComparison.OrdinalIgnoreCase));
        lads.Sort((a, b) => string.Compare(a.Section, b.Section, StringComparison.OrdinalIgnoreCase));
        return LectureFichier<LectureGalss>.Ok(
            new LectureGalss
            {
                NbCanaux = LecteurIni.Valeur(ini.Valeur, "CONFIG", "NbCanaux"),
                Protocoles = protocoles,
                Canaux = canaux,
                Lads = lads,
            },
            ini.CleEnDouble);
    }

    public LectureFichier<LectureAlmaParams> LireAlmaParams(string chemin)
    {
        var octets = LectureOctets.Lire(chemin, LectureOctets.TailleIni, _garde);
        if (octets.Statut != StatutLecture.Lu || octets.Valeur is null)
        {
            return Convertir<byte[], LectureAlmaParams>(octets);
        }

        var texte = DecodeurTexte.Decoder(octets.Valeur);
        var ini = LecteurIni.Analyser(texte, (_, _) => true);
        var fonctions = new List<FonctionEssai>();
        foreach (var paire in ini.Valeurs)
        {
            if (LecteurIni.Booleen(paire.Value) != true)
            {
                continue;
            }

            var sep = paire.Key.IndexOf('/');
            if (sep <= 0)
            {
                continue;
            }

            fonctions.Add(new FonctionEssai
            {
                Section = paire.Key[..sep],
                Cle = paire.Key[(sep + 1)..],
            });
        }

        return LectureFichier<LectureAlmaParams>.Ok(
            new LectureAlmaParams { FonctionsActives = fonctions },
            ini.CleEnDouble);
    }

    public LectureFichier<LectureVersinfo> LireVersinfo(string chemin)
    {
        var octets = LectureOctets.Lire(chemin, LectureOctets.TailleIni, _garde);
        if (octets.Statut != StatutLecture.Lu || octets.Valeur is null)
        {
            return Convertir<byte[], LectureVersinfo>(octets);
        }

        string? nom = null, version = null, configuration = null, hash = null, architecture = null;
        var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var cleEnDouble = false;
        using var lecteur = new StringReader(DecodeurTexte.Decoder(octets.Valeur));
        while (lecteur.ReadLine() is { } ligneBrute)
        {
            var ligne = ligneBrute.Trim();
            if (ligne.Length == 0)
            {
                continue;
            }

            var sep = ligne.IndexOf(':');
            if (sep <= 0)
            {
                continue;
            }

            var cle = ligne[..sep].Trim();
            var valeur = ligne[(sep + 1)..].Trim();
            if (!CleVersinfo(cle))
            {
                continue;
            }

            if (!vus.Add(cle))
            {
                cleEnDouble = true;
                continue;
            }

            if (LecteurIni.CleEgale(cle, "Product Name"))
            {
                nom = valeur;
            }
            else if (LecteurIni.CleEgale(cle, "Product Version"))
            {
                version = valeur;
            }
            else if (LecteurIni.CleEgale(cle, "Product Configuration"))
            {
                configuration = valeur;
            }
            else if (LecteurIni.CleEgale(cle, "Product Hash"))
            {
                hash = valeur;
            }
            else if (LecteurIni.CleEgale(cle, "Product Architecture"))
            {
                architecture = valeur;
            }
        }

        return LectureFichier<LectureVersinfo>.Ok(
            new LectureVersinfo
            {
                ProductName = nom,
                ProductVersion = version,
                ProductConfiguration = configuration,
                ProductHash = hash,
                ProductArchitecture = architecture,
            },
            cleEnDouble);
    }

    public LectureFichier<LectureUninstall> LireUninstall(string chemin, string dossierAlmapro)
    {
        var refus = _garde.Evaluer(chemin);
        if (refus is not null)
        {
            return LectureFichier<LectureUninstall>.Refuse(refus.Value);
        }

        var racine = _garde.Normaliser(dossierAlmapro);
        if (racine is null)
        {
            return LectureFichier<LectureUninstall>.Illisible(MotifLecture.ErreurLecture);
        }

        racine = Path.TrimEndingDirectorySeparator(racine);

        try
        {
            using var fluxFichier = new FileStream(
                chemin,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            using var flux = new FluxCompte(fluxFichier, LectureOctets.TailleUninstall);

            var fichiers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var mysql = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!LireUninstallEnFlux(flux, racine, fichiers, mysql))
            {
                return LectureFichier<LectureUninstall>.Illisible(MotifLecture.TropGros);
            }

            return LectureFichier<LectureUninstall>.Ok(new LectureUninstall
            {
                FichiersReference = [.. fichiers.Values],
                CheminsMyIni = [.. mysql.Values],
            });
        }
        catch (FileNotFoundException)
        {
            return LectureFichier<LectureUninstall>.Absent();
        }
        catch (DirectoryNotFoundException)
        {
            return LectureFichier<LectureUninstall>.Absent();
        }
        catch (IOException ex) when (EstVerrou(ex))
        {
            return LectureFichier<LectureUninstall>.Illisible(MotifLecture.Verrouille);
        }
        catch (Exception)
        {
            return LectureFichier<LectureUninstall>.Illisible(MotifLecture.ErreurLecture);
        }
    }

    public LectureFichier<LectureConfigXml> LireConfigXml(string chemin, string? dossierAlmapro = null)
    {
        var octets = LectureOctets.Lire(chemin, LectureOctets.TailleIni, _garde);
        if (octets.Statut != StatutLecture.Lu || octets.Valeur is null)
        {
            return Convertir<byte[], LectureConfigXml>(octets);
        }

        try
        {
            using var flux = new MemoryStream(octets.Valeur, writable: false);
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = 65_536,
                IgnoreComments = true,
                IgnoreProcessingInstructions = true,
                CloseInput = true,
            };

            string? ntpServer = null, ntpPort = null, serviceLog = null, dmpLog = null;
            string? transaction = null, proxyServer = null, proxyPort = null;
            var pile = new List<string>();
            StringBuilder? texte = null;

            using var reader = XmlReader.Create(flux, settings);
            var avancer = true;
            while (avancer ? reader.Read() : !reader.EOF)
            {
                avancer = true;
                if (reader.NodeType == XmlNodeType.DocumentType)
                {
                    return LectureFichier<LectureConfigXml>.Illisible(MotifLecture.DtdInterdite);
                }

                if (reader.NodeType == XmlNodeType.Element)
                {
                    pile.Add(reader.Name);
                    if (EstChemin(pile, "config", "psc")
                        || EstChemin(pile, "config", "proxy", "login")
                        || EstChemin(pile, "config", "proxy", "password"))
                    {
                        // Skip avance déjà jusqu’au nœud suivant, sans exposer la valeur.
                        reader.Skip();
                        pile.RemoveAt(pile.Count - 1);
                        avancer = false;
                        continue;
                    }

                    if (reader.IsEmptyElement)
                    {
                        AffecterXml(pile, "", ref ntpServer, ref ntpPort, ref serviceLog, ref dmpLog, ref transaction, ref proxyServer, ref proxyPort);
                        pile.RemoveAt(pile.Count - 1);
                    }
                    else if (EstValeurXmlAutorisee(pile))
                    {
                        texte = new StringBuilder();
                    }
                }
                else if (texte is not null
                    && reader.NodeType is XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.SignificantWhitespace)
                {
                    texte.Append(reader.Value);
                }
                else if (reader.NodeType == XmlNodeType.EndElement && pile.Count > 0)
                {
                    if (texte is not null)
                    {
                        AffecterXml(
                            pile,
                            texte.ToString().Trim(),
                            ref ntpServer,
                            ref ntpPort,
                            ref serviceLog,
                            ref dmpLog,
                            ref transaction,
                            ref proxyServer,
                            ref proxyPort);
                        texte = null;
                    }

                    pile.RemoveAt(pile.Count - 1);
                }
            }

            if (!string.IsNullOrWhiteSpace(dossierAlmapro) && !string.IsNullOrWhiteSpace(transaction))
            {
                _garde.AjouterDossierInterdit(_garde.ResoudreRelatif(dossierAlmapro, transaction));
            }

            return LectureFichier<LectureConfigXml>.Ok(new LectureConfigXml
            {
                NtpServer = ntpServer,
                NtpPort = ntpPort,
                ServiceLogLevel = serviceLog,
                DmpConnectLogLevel = dmpLog,
                TransactionDumpDirectory = transaction,
                ProxyServer = proxyServer,
                ProxyPort = proxyPort,
            });
        }
        catch (XmlException ex) when (EstDtd(ex))
        {
            return LectureFichier<LectureConfigXml>.Illisible(MotifLecture.DtdInterdite);
        }
        catch (XmlException)
        {
            return LectureFichier<LectureConfigXml>.Illisible(MotifLecture.ErreurLecture);
        }
        catch (Exception)
        {
            return LectureFichier<LectureConfigXml>.Illisible(MotifLecture.ErreurLecture);
        }
    }

    public LectureFichier<LectureVersionSauvegarde> LireVersionSauvegarde(string chemin)
    {
        var octets = LectureOctets.Lire(chemin, LectureOctets.TailleIni, _garde);
        if (octets.Statut != StatutLecture.Lu || octets.Valeur is null)
        {
            return Convertir<byte[], LectureVersionSauvegarde>(octets);
        }

        var dateFichier = LectureOctets.LireDateModification(chemin, _garde);
        if (!dateFichier.EstLu)
        {
            return Convertir<DateTime, LectureVersionSauvegarde>(dateFichier);
        }

        DateTime? dateSauvegarde = null;
        string? version = null;
        using var lecteur = new StringReader(DecodeurTexte.Decoder(octets.Valeur));
        while (lecteur.ReadLine() is { } ligneBrute)
        {
            var ligne = ligneBrute.Trim();
            var sep = ligne.IndexOf(':');
            if (sep <= 0)
            {
                continue;
            }

            var libelle = ligne[..sep].Trim();
            var valeur = ligne[(sep + 1)..].Trim();
            if (libelle.Equals("Date de sauvegarde", StringComparison.OrdinalIgnoreCase))
            {
                if (DateTime.TryParseExact(
                    valeur,
                    "dd/MM/yyyy",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var date))
                {
                    dateSauvegarde = date;
                }
            }
            else if (libelle.Equals("Version AlmaPro", StringComparison.OrdinalIgnoreCase))
            {
                version = valeur;
            }
        }

        return LectureFichier<LectureVersionSauvegarde>.Ok(new LectureVersionSauvegarde
        {
            DateSauvegarde = dateSauvegarde,
            DateModification = dateFichier.Valeur,
            VersionAlmaPro = version,
        });
    }

    public LectureFichier<LectureSauvegardeTxt> LireSauvegardeTxt(string chemin)
    {
        var date = LectureOctets.LireDateModification(chemin, _garde);
        if (!date.EstLu)
        {
            return Convertir<DateTime, LectureSauvegardeTxt>(date);
        }

        return LectureFichier<LectureSauvegardeTxt>.Ok(new LectureSauvegardeTxt
        {
            DateModification = date.Valeur,
        });
    }

    /// <summary>
    /// Métadonnées seules (nom, date, taille) du dossier de sauvegarde et de ses
    /// sous-dossiers directs. N’ouvre aucun fichier, ne suit aucun lien ni jonction.
    /// </summary>
    public LectureFichier<LectureMetadonneesSauvegarde> ListerMetadonneesSauvegarde(string dossier)
    {
        if (string.IsNullOrWhiteSpace(dossier))
        {
            return LectureFichier<LectureMetadonneesSauvegarde>.Illisible(MotifLecture.ErreurLecture);
        }

        var normalise = _garde.Normaliser(dossier);
        if (normalise is null)
        {
            return LectureFichier<LectureMetadonneesSauvegarde>.Illisible(MotifLecture.ErreurLecture);
        }

        try
        {
            if (!Directory.Exists(normalise))
            {
                return LectureFichier<LectureMetadonneesSauvegarde>.Absent();
            }

            if (EstLienOuJonction(normalise))
            {
                return LectureFichier<LectureMetadonneesSauvegarde>.Illisible(MotifLecture.ErreurLecture);
            }

            var fichiers = new List<MetadonneeFichierSauvegarde>();
            AjouterFichiersDirects(normalise, fichiers);
            foreach (var sous in Directory.EnumerateDirectories(normalise))
            {
                if (EstLienOuJonction(sous))
                {
                    continue;
                }

                AjouterFichiersDirects(sous, fichiers);
            }

            return LectureFichier<LectureMetadonneesSauvegarde>.Ok(new LectureMetadonneesSauvegarde
            {
                Dossier = normalise,
                Fichiers = fichiers,
            });
        }
        catch (UnauthorizedAccessException)
        {
            return LectureFichier<LectureMetadonneesSauvegarde>.Illisible(MotifLecture.ErreurLecture);
        }
        catch (DirectoryNotFoundException)
        {
            return LectureFichier<LectureMetadonneesSauvegarde>.Absent();
        }
        catch (IOException)
        {
            return LectureFichier<LectureMetadonneesSauvegarde>.Illisible(MotifLecture.ErreurLecture);
        }
        catch (Exception)
        {
            return LectureFichier<LectureMetadonneesSauvegarde>.Illisible(MotifLecture.ErreurLecture);
        }
    }

    public LectureFichier<LectureBcbVersions> LireBcbVersions(string chemin)
    {
        var octets = LectureOctets.Lire(chemin, LectureOctets.TailleBinaireBcb, _garde);
        if (octets.Statut != StatutLecture.Lu || octets.Valeur is null)
        {
            return Convertir<byte[], LectureBcbVersions>(octets);
        }

        if (!LecteurJavaSerialise.TryLire(
            octets.Valeur,
            "fr.resip.exchange.BcbInfo",
            ChampBcbInfoAutorise,
            out var champs))
        {
            return LectureFichier<LectureBcbVersions>.Illisible(MotifLecture.BinaireInvalide);
        }

        return LectureFichier<LectureBcbVersions>.Ok(new LectureBcbVersions
        {
            DateExpiration = Texte(champs, "dateExpiration"),
            DateMaj = Texte(champs, "dateMAJ"),
            DateFichiers = Texte(champs, "dateFichiers"),
            VersionDll = Texte(champs, "versionDLL"),
            TypeAbonnement = Texte(champs, "typeAbonnement"),
            CheminCtree = Texte(champs, "cheminCtree"),
            GeneratedTime = EntierLong(champs, "generatedTime"),
            ErreurConnexion = EntierLong(champs, "erreurConnexion"),
        });
    }

    public LectureFichier<LectureBcbAction> LireBcbAction(string chemin)
    {
        var octets = LectureOctets.Lire(chemin, LectureOctets.TailleBinaireBcb, _garde);
        if (octets.Statut != StatutLecture.Lu || octets.Valeur is null)
        {
            return Convertir<byte[], LectureBcbAction>(octets);
        }

        if (!LecteurJavaSerialise.TryLire(
            octets.Valeur,
            "fr.resip.exchange.BcbAction",
            ChampBcbActionAutorise,
            out var champs))
        {
            return LectureFichier<LectureBcbAction>.Illisible(MotifLecture.BinaireInvalide);
        }

        return LectureFichier<LectureBcbAction>.Ok(new LectureBcbAction
        {
            VersionDate = Texte(champs, "versionDate"),
            UpdateDescription = Texte(champs, "updateDescription"),
            DownloadedSize = EntierLong(champs, "downloadedSize"),
            FileSize = EntierLong(champs, "fileSize"),
            FileToLaunch = Texte(champs, "fileToLaunch"),
        });
    }

    public LectureFichier<LectureAlmaver> LireApiLec(string chemin)
    {
        var refus = _garde.Evaluer(chemin);
        if (refus is not null)
        {
            return LectureFichier<LectureAlmaver>.Refuse(refus.Value);
        }

        try
        {
            using var flux = new FileStream(
                chemin,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            return LectureFichier<LectureAlmaver>.Refuse(MotifLecture.FormatNonVu);
        }
        catch (FileNotFoundException)
        {
            return LectureFichier<LectureAlmaver>.Absent();
        }
        catch (DirectoryNotFoundException)
        {
            return LectureFichier<LectureAlmaver>.Absent();
        }
        catch (IOException)
        {
            return LectureFichier<LectureAlmaver>.Illisible(MotifLecture.Verrouille);
        }
        catch (Exception)
        {
            return LectureFichier<LectureAlmaver>.Illisible(MotifLecture.ErreurLecture);
        }
    }

    internal LectureFichier<ResultatIni> LireIniMedicalProject(string chemin) =>
        LireIniBrut(chemin, CleMedicalProjectAutorisee);

    private LectureFichier<T> LireIni<T>(
        string chemin,
        Func<string, string, bool> cleAutorisee,
        Func<ResultatIni, T> fabriquer)
        where T : class
    {
        var ini = LireIniBrut(chemin, cleAutorisee);
        if (!ini.EstLu || ini.Valeur is null)
        {
            return Convertir<ResultatIni, T>(ini);
        }

        return LectureFichier<T>.Ok(fabriquer(ini.Valeur), ini.CleEnDouble);
    }

    private LectureFichier<ResultatIni> LireIniBrut(
        string chemin,
        Func<string, string, bool> cleAutorisee,
        bool commentairesDiese = false,
        bool normaliserTiret = false,
        bool retirerGuillemets = false)
    {
        var octets = LectureOctets.Lire(chemin, LectureOctets.TailleIni, _garde);
        if (octets.Statut != StatutLecture.Lu || octets.Valeur is null)
        {
            return Convertir<byte[], ResultatIni>(octets);
        }

        var texte = DecodeurTexte.Decoder(octets.Valeur);
        var ini = LecteurIni.Analyser(texte, cleAutorisee, commentairesDiese, normaliserTiret, retirerGuillemets);
        return LectureFichier<ResultatIni>.Ok(ini, ini.CleEnDouble);
    }

    private static LectureFichier<TOut> Convertir<TIn, TOut>(LectureFichier<TIn> source) =>
        source.Statut switch
        {
            StatutLecture.Absent => LectureFichier<TOut>.Absent(),
            StatutLecture.Refuse => LectureFichier<TOut>.Refuse(source.Motif ?? MotifLecture.CheminInterdit),
            _ => LectureFichier<TOut>.Illisible(source.Motif ?? MotifLecture.ErreurLecture),
        };

    private static bool CleMedicalProjectAutorisee(string section, string cle) =>
        (LecteurIni.CleEgale(section, "ALMAPRO") && LecteurIni.CleEgale(cle, "VERSION"))
        || (LecteurIni.CleEgale(section, "CHEMIN")
            && (LecteurIni.CleEgale(cle, "SERVERNAME")
                || LecteurIni.CleEgale(cle, "CHEMIN_RESEAU")
                || LecteurIni.CleEgale(cle, "NOM_PARTAGE_DISQUE_SERVEUR")
                || LecteurIni.CleEgale(cle, "REP_ALMAPRO_PARTAGE")
                || LecteurIni.CleEgale(cle, "REP_BDMED_PARTAGE")))
        || (LecteurIni.CleEgale(section, "Sauvegarde") && LecteurIni.CleEgale(cle, "Path"))
        || (LecteurIni.CleEgale(section, "ACCES_DISTANT") && LecteurIni.CleEgale(cle, "RECONNEXION_AUTOMATIQUE"))
        || (LecteurIni.CleEgale(section, "DMP") && LecteurIni.CleEgale(cle, "NIVEAUERREUR"));

    private static bool CleSedicaAutorisee(string section, string cle)
    {
        if (LecteurIni.CleEgale(section, "Config")
            && (LecteurIni.CleEgale(cle, "NbLecteur") || LecteurIni.CleEgale(cle, "Mode")))
        {
            return true;
        }

        return EstSectionNumerotee(section, "LECTEUR")
            && (LecteurIni.CleEgale(cle, "TypeLecteur")
                || LecteurIni.CleEgale(cle, "NumCoupleur")
                || LecteurIni.CleEgale(cle, "NomRessource"));
    }

    private static bool CleGalssAutorisee(string section, string cle)
    {
        if (LecteurIni.CleEgale(section, "CONFIG") && LecteurIni.CleEgale(cle, "NbCanaux"))
        {
            return true;
        }

        if (EstSectionNumerotee(section, "PROTOCOLE") && LecteurIni.CleEgale(cle, "NomLib"))
        {
            return true;
        }

        if (EstCanalSimple(section)
            && (LecteurIni.CleEgale(cle, "TCanal")
                || LecteurIni.CleEgale(cle, "Index")
                || LecteurIni.CleEgale(cle, "Caracteristiques")))
        {
            return true;
        }

        return EstLad(section)
            && (LecteurIni.CleEgale(cle, "NomLAD") || EstNomAlias(cle));
    }

    private static bool CleVersinfo(string cle) =>
        LecteurIni.CleEgale(cle, "Product Name")
        || LecteurIni.CleEgale(cle, "Product Version")
        || LecteurIni.CleEgale(cle, "Product Configuration")
        || LecteurIni.CleEgale(cle, "Product Hash")
        || LecteurIni.CleEgale(cle, "Product Architecture");

    private static bool EstSectionNumerotee(string section, string prefixe)
    {
        if (!section.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase) || section.Length == prefixe.Length)
        {
            return false;
        }

        for (var i = prefixe.Length; i < section.Length; i++)
        {
            if (!char.IsDigit(section[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool EstCanalSimple(string section) =>
        EstSectionNumerotee(section, "CANAL");

    private static bool EstLad(string section)
    {
        // CANAL<n>.PAD<m>.LAD<k>
        var parties = section.Split('.');
        return parties.Length == 3
            && EstSectionNumerotee(parties[0], "CANAL")
            && EstSectionNumerotee(parties[1], "PAD")
            && EstSectionNumerotee(parties[2], "LAD");
    }

    private static bool EstNomAlias(string cle)
    {
        if (!cle.StartsWith("NomAlias", StringComparison.OrdinalIgnoreCase) || cle.Length == 8)
        {
            return false;
        }

        for (var i = 8; i < cle.Length; i++)
        {
            if (!char.IsDigit(cle[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static IReadOnlyList<string> LireAlias(ResultatIni ini, string section)
    {
        var alias = new List<(int Index, string Valeur)>();
        foreach (var paire in ini.Valeurs)
        {
            var prefixe = section + "/";
            if (!paire.Key.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var cle = paire.Key[(prefixe.Length)..];
            if (!EstNomAlias(cle))
            {
                continue;
            }

            if (int.TryParse(cle[8..], NumberStyles.None, CultureInfo.InvariantCulture, out var index))
            {
                alias.Add((index, paire.Value));
            }
        }

        alias.Sort((a, b) => a.Index.CompareTo(b.Index));
        return alias.ConvertAll(a => a.Valeur);
    }

    private bool LireUninstallEnFlux(
        FluxCompte flux,
        string racine,
        Dictionary<string, string> fichiers,
        Dictionary<string, string> mysql)
    {
        var utf8Strict = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        var debut = PreparerEncodageUninstall(flux, utf8Strict, out var encodage, out var repliPossible);
        try
        {
            LireLignesUninstall(flux, encodage, racine, fichiers, mysql);
        }
        catch (Exception ex) when (repliPossible && EstEchecUtf8(ex))
        {
            fichiers.Clear();
            mysql.Clear();
            flux.Repositionner(debut);
            LireLignesUninstall(flux, DecodeurTexte.Windows1252(), racine, fichiers, mysql);
        }

        return !flux.TropGros;
    }

    private static long PreparerEncodageUninstall(
        FluxCompte flux,
        UTF8Encoding utf8Strict,
        out Encoding encodage,
        out bool repliPossible)
    {
        Span<byte> bom = stackalloc byte[3];
        var lus = 0;
        while (lus < bom.Length)
        {
            var n = flux.Read(bom[lus..]);
            if (n == 0)
            {
                break;
            }

            lus += n;
        }

        if (lus >= 3 && bom[0] == 0xEF && bom[1] == 0xBB && bom[2] == 0xBF)
        {
            flux.Repositionner(3);
            encodage = utf8Strict;
            repliPossible = false;
            return 3;
        }

        flux.Repositionner(0);
        encodage = utf8Strict;
        repliPossible = true;
        return 0;
    }

    private void LireLignesUninstall(
        FluxCompte flux,
        Encoding encodage,
        string racine,
        Dictionary<string, string> fichiers,
        Dictionary<string, string> mysql)
    {
        using var lecteur = new StreamReader(
            flux,
            encodage,
            detectEncodingFromByteOrderMarks: false,
            bufferSize: 1024,
            leaveOpen: true);
        while (lecteur.ReadLine() is { } ligne)
        {
            if (flux.TropGros)
            {
                return;
            }

            if (ligne.StartsWith("Q0,", StringComparison.OrdinalIgnoreCase))
            {
                var cheminFichier = ExtraireCheminGuillemets(ligne);
                if (cheminFichier is null)
                {
                    continue;
                }

                if (TryFichierReference(cheminFichier, racine, out var normalise))
                {
                    fichiers.TryAdd(normalise, normalise);
                }
            }
            else if (ligne.StartsWith("N0,", StringComparison.OrdinalIgnoreCase))
            {
                var cheminIni = ExtraireCheminGuillemets(ligne);
                if (cheminIni is null)
                {
                    continue;
                }

                if (TryMyIniAutorise(cheminIni, out var normalise))
                {
                    mysql.TryAdd(normalise, normalise);
                }
            }
        }
    }

    private bool TryFichierReference(string cheminFichier, string racineAlmapro, out string normalise)
    {
        normalise = "";
        var candidat = _garde.Normaliser(cheminFichier);
        if (candidat is null)
        {
            return false;
        }

        if (ContientUsers(candidat) || _garde.Evaluer(candidat) is not null)
        {
            return false;
        }

        var dossier = Path.GetDirectoryName(candidat);
        if (dossier is null)
        {
            return false;
        }

        dossier = Path.TrimEndingDirectorySeparator(dossier);
        var racine = Path.TrimEndingDirectorySeparator(racineAlmapro);
        if (!string.Equals(dossier, racine, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var ext = Path.GetExtension(candidat);
        if (!ext.Equals(".exe", StringComparison.OrdinalIgnoreCase)
            && !ext.Equals(".dll", StringComparison.OrdinalIgnoreCase)
            && !ext.Equals(".ocx", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        normalise = candidat;
        return true;
    }

    private bool TryMyIniAutorise(string cheminIni, out string normalise)
    {
        normalise = "";
        var candidat = _garde.Normaliser(cheminIni);
        if (candidat is null)
        {
            return false;
        }

        if (ContientUsers(candidat) || _garde.Evaluer(candidat) is not null)
        {
            return false;
        }

        if (!Path.GetFileName(candidat).Equals("my.ini", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        normalise = candidat;
        return true;
    }

    private static void AjouterFichiersDirects(string dossier, List<MetadonneeFichierSauvegarde> fichiers)
    {
        foreach (var chemin in Directory.EnumerateFiles(dossier))
        {
            if (EstLienOuJonction(chemin))
            {
                continue;
            }

            var info = new FileInfo(chemin);
            fichiers.Add(new MetadonneeFichierSauvegarde
            {
                Nom = info.Name,
                Chemin = info.FullName,
                DateModification = info.LastWriteTime,
                Taille = info.Length,
            });
        }
    }

    private static bool EstLienOuJonction(string chemin)
    {
        try
        {
            var attributs = File.GetAttributes(chemin);
            return (attributs & FileAttributes.ReparsePoint) != 0;
        }
        catch (Exception)
        {
            return true;
        }
    }

    private static bool EstEchecUtf8(Exception ex) =>
        ex is DecoderFallbackException or ArgumentException;

    private static bool EstVerrou(IOException ex)
    {
        const int violationPartage = unchecked((int)0x80070020);
        const int verrouViolation = unchecked((int)0x80070021);
        return ex.HResult is violationPartage or verrouViolation;
    }

    private static bool ContientUsers(string chemin)
    {
        var racine = Path.GetPathRoot(chemin) ?? "";
        var reste = chemin[racine.Length..];
        foreach (var segment in reste.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
        {
            if (segment.Equals("Users", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string? ExtraireCheminGuillemets(string ligne)
    {
        var debut = ligne.IndexOf('"');
        if (debut < 0)
        {
            return null;
        }

        var fin = ligne.IndexOf('"', debut + 1);
        if (fin <= debut + 1)
        {
            return null;
        }

        return ligne[(debut + 1)..fin];
    }

    private static bool EstValeurXmlAutorisee(List<string> pile) =>
        EstChemin(pile, "config", "ntp", "server")
        || EstChemin(pile, "config", "ntp", "port")
        || EstChemin(pile, "config", "service", "log_level")
        || EstChemin(pile, "config", "dmpconnect", "log_level")
        || EstChemin(pile, "config", "dmpconnect", "transactionDumpDirectory")
        || EstChemin(pile, "config", "proxy", "server")
        || EstChemin(pile, "config", "proxy", "port");

    private static bool EstChemin(List<string> pile, params string[] attendu)
    {
        if (pile.Count != attendu.Length)
        {
            return false;
        }

        for (var i = 0; i < attendu.Length; i++)
        {
            if (!pile[i].Equals(attendu[i], StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private static void AffecterXml(
        List<string> pile,
        string valeur,
        ref string? ntpServer,
        ref string? ntpPort,
        ref string? serviceLog,
        ref string? dmpLog,
        ref string? transaction,
        ref string? proxyServer,
        ref string? proxyPort)
    {
        if (EstChemin(pile, "config", "ntp", "server"))
        {
            ntpServer ??= valeur;
        }
        else if (EstChemin(pile, "config", "ntp", "port"))
        {
            ntpPort ??= valeur;
        }
        else if (EstChemin(pile, "config", "service", "log_level"))
        {
            serviceLog ??= valeur;
        }
        else if (EstChemin(pile, "config", "dmpconnect", "log_level"))
        {
            dmpLog ??= valeur;
        }
        else if (EstChemin(pile, "config", "dmpconnect", "transactionDumpDirectory"))
        {
            transaction ??= valeur;
        }
        else if (EstChemin(pile, "config", "proxy", "server"))
        {
            proxyServer ??= valeur;
        }
        else if (EstChemin(pile, "config", "proxy", "port"))
        {
            proxyPort ??= valeur;
        }
    }

    private static bool EstDtd(XmlException ex) =>
        ex.Message.Contains("DTD", StringComparison.OrdinalIgnoreCase);

    private static bool ChampBcbInfoAutorise(string nom) =>
        nom is "dateExpiration" or "dateMAJ" or "dateFichiers" or "versionDLL"
            or "typeAbonnement" or "cheminCtree" or "generatedTime" or "erreurConnexion";

    private static bool ChampBcbActionAutorise(string nom) =>
        nom is "versionDate" or "updateDescription" or "downloadedSize" or "fileSize" or "fileToLaunch";

    private static string? Texte(Dictionary<string, object?> champs, string nom) =>
        champs.TryGetValue(nom, out var v) ? v as string : null;

    private static long? EntierLong(Dictionary<string, object?> champs, string nom)
    {
        if (!champs.TryGetValue(nom, out var v) || v is null)
        {
            return null;
        }

        return v switch
        {
            long l => l,
            int i => i,
            _ => null,
        };
    }

    /// <summary>
    /// Compte les octets lus et permet de repositionner le flux, sans le fermer.
    /// </summary>
    private sealed class FluxCompte : Stream
    {
        private readonly Stream _flux;
        private readonly int _limite;
        private int _lus;

        public FluxCompte(Stream flux, int limite)
        {
            _flux = flux;
            _limite = limite;
        }

        public bool TropGros => _lus > _limite;

        public void Repositionner(long position)
        {
            _flux.Seek(position, SeekOrigin.Begin);
            _lus = (int)position;
        }

        public override bool CanRead => true;

        public override bool CanSeek => true;

        public override bool CanWrite => false;

        public override long Length => _flux.Length;

        public override long Position
        {
            get => _flux.Position;
            set => Repositionner(value);
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) =>
            Read(buffer.AsSpan(offset, count));

        public override int Read(Span<byte> buffer)
        {
            var reste = _limite + 1 - _lus;
            if (reste <= 0)
            {
                return 0;
            }

            var aLire = Math.Min(buffer.Length, reste);
            var n = _flux.Read(buffer[..aLire]);
            _lus += n;
            return n;
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            var position = _flux.Seek(offset, origin);
            _lus = (int)position;
            return position;
        }

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException();
    }
}
