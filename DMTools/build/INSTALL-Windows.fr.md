# Installer DM Tools sous Windows

DM Tools fonctionne sous Windows 10 et 11 (64 bits). Tout ce dont il a besoin est inclus ; rien d'autre à installer à
la main.

*English version: the file INSTALL-Windows.md.*

DM Tools lui-même est en anglais ; l'installateur s'affiche dans la langue de Windows.

## Installer

1. Téléchargez `DM-Tools-Windows-Setup.exe` depuis le lien que vous avez reçu. Votre navigateur peut prévenir que le
   fichier **« n'est pas téléchargé couramment »** : il est nouveau, pas dangereux. Dans Edge, cliquez sur **…** à côté,
   puis **Conserver**, **Afficher plus** et **Conserver quand même** ; dans Chrome, **Télécharger quand même** (ou
   **Conserver**).
2. Lancez-le. Windows peut afficher **« Windows a protégé votre ordinateur »** : l'installateur n'est pas signé par une
   entreprise, donc Windows ne le connaît pas encore. Cliquez sur **Informations complémentaires**, puis sur
   **Exécuter quand même**.
3. Si l'installateur demande des **« Composants supplémentaires requis »** (le runtime WebView2, qui affiche les
   aperçus), cliquez sur **Installer**. Il faut une connexion Internet. Windows 11 l'a généralement déjà.
4. DM Tools s'ouvre à la fin de l'installation. Vous le trouvez sur le bureau et dans le menu Démarrer sous le nom
   **DM Tools**.

Aucun droit d'administrateur n'est nécessaire : DM Tools est installé pour votre compte Windows seulement.

**Windows bloque l'installateur sans proposer « Exécuter quand même » ?** Certains ordinateurs neufs sous Windows 11
ont le **contrôle intelligent des applications** (Smart App Control) activé ; il bloque tout programme non signé, DM
Tools compris. Vous le trouvez dans **Sécurité Windows → Contrôle des applications et du navigateur → Paramètres du
contrôle intelligent des applications**. DM Tools ne peut fonctionner que s'il est désactivé ; Windows explique ce que
cela implique avant de le désactiver. En cas de doute, demandez à la personne qui vous a envoyé DM Tools.

## Mettre à jour vers une nouvelle version

1. **Fermez DM Tools** (sinon l'installateur le ferme, et les modifications non enregistrées sont perdues).
2. Lancez le nouveau `DM-Tools-Windows-Setup.exe`. Il indique **« DM Tools est déjà installé »** et propose la mise à
   jour : cliquez sur **Mettre à jour**.

Vos monstres, personnages, rencontres et tout ce que vous avez créé sont conservés. Ne lancez jamais un installateur
*plus ancien* par-dessus une version plus récente (il prévient : « Une version plus récente de DM Tools est déjà
installée ») : cliquez sur **Annuler**. Un DM Tools plus ancien refuse d'ouvrir vos données une fois qu'un plus récent
les a ouvertes, et le dit.

La version installée est écrite en bas à droite du menu principal de DM Tools.

## Désinstaller

- Windows 11 : **Paramètres → Applications → Applications installées**, le bouton **⋯** à côté de **DM Tools**,
  **Désinstaller**, puis **Désinstaller** de nouveau pour confirmer.
- Windows 10 : **Paramètres → Applications → Applications et fonctionnalités → DM Tools → Désinstaller**, puis
  **Désinstaller** de nouveau pour confirmer.

Puis **OK** sur « Désinstallation terminée ».

Vos données sont **conservées** (au cas où vous réinstalleriez). Pour les supprimer aussi, ou pour les sauvegarder,
ouvrez l'Explorateur de fichiers, tapez `%LocalAppData%\DMTools` dans la barre d'adresse et appuyez sur Entrée :
`DmToolDatabase.db` contient vos données. Pour repartir de zéro, supprimez ce dossier ; DM Tools en recrée un au
prochain démarrage.

## En cas de problème

Envoyez à la personne qui vous a donné DM Tools :

- **Ce que vous avez fait** et le message affiché.
- **Le rapport** : DM Tools → **Configuration** → **System check** → **Copy report**, collé dans votre message.
- **Le journal** : le bouton **Open folder** de **Log** au même endroit (ou, dans l'Explorateur de fichiers, tapez
  `%LocalAppData%\DMTools\Logs` dans la barre d'adresse) ; envoyez le fichier le plus récent.
- Si c'est **l'installateur** qui a échoué : les fichiers de `%LocalAppData%\velopack`.
