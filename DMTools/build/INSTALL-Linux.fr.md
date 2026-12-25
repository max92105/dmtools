# Installer DM Tools sous Linux

DM Tools fonctionne sur Linux 64 bits : Ubuntu 22.04 et plus récent (et Linux Mint, Pop!_OS…), Debian 13, Fedora 43 et
plus récent, openSUSE Leap 16, Arch. C'est un seul fichier, un AppImage : rien n'est installé dans le système.

*English version: the file INSTALL-Linux.md.*

## Installer

1. Téléchargez `DM-Tools-Linux.AppImage` depuis le lien que vous avez reçu.
2. Placez-le là où il restera : le dossier **Applications** de votre dossier personnel (`~/Applications` ; créez-le s'il
   n'existe pas). Les mises à jour remplacent ce fichier.
3. Rendez-le exécutable : clic droit → **Propriétés** → **Permissions**, cochez **Autoriser l'exécution du fichier comme
   un programme** (Fichiers de GNOME : **Exécutable comme un programme** ; Dolphin : **Est exécutable**). Dans un
   terminal : `chmod +x ~/Applications/DM-Tools-Linux.AppImage`.
4. Double-cliquez dessus. DM Tools s'ouvre.

**Rien ne se passe, ou « AppImages require FUSE to run » ?** Installez FUSE 2 pour votre distribution, puis réessayez :

| Distribution | Commande |
|---|---|
| Ubuntu 24.04 et plus récent, Linux Mint 22, Debian 13 | `sudo apt install libfuse2t64` |
| Ubuntu 22.04, Linux Mint 21 | `sudo apt install libfuse2` |
| Fedora | `sudo dnf install fuse-libs` |
| Arch | `sudo pacman -S fuse2` |
| openSUSE | `sudo zypper install libfuse2` |

Sans FUSE, il démarre aussi depuis un terminal avec
`~/Applications/DM-Tools-Linux.AppImage --appimage-extract-and-run` (plus lent : il se décompresse à chaque fois).

## Les aperçus et les exports PDF

- Les aperçus et les fiches de monstres ont besoin de **WebKitGTK 4.1**. La plupart des bureaux l'ont ; si un aperçu
  reste vide, DM Tools indique quoi installer pour votre distribution (aussi dans **Configuration → System check**,
  avec **Copy command**).
- Un aperçu vide avec certains pilotes graphiques (NVIDIA) : lancez DM Tools depuis un terminal avec
  `WEBKIT_DISABLE_DMABUF_RENDERER=1 ~/Applications/DM-Tools-Linux.AppImage`.
- Les exports en livre s'impriment avec Google Chrome, Microsoft Edge, Chromium ou Brave (pas les versions Snap). Si
  aucun n'est installé, l'export le dit et propose **Get Chrome**.

## Mettre à jour

1. **Fermez d'abord DM Tools.**
2. Remplacez l'ancien fichier par le nouveau (même nom, même endroit) et rendez-le de nouveau exécutable (étape 3
   ci-dessus).

Vos monstres, personnages, rencontres et tout ce que vous avez créé sont conservés. Ne gardez que le fichier le plus
récent : un DM Tools *plus ancien* refuse d'ouvrir vos données une fois qu'un plus récent les a ouvertes, et le dit.

Votre version est écrite en bas à droite du menu principal de DM Tools.

## Désinstaller

Supprimez le fichier AppImage.

Vos données sont **conservées** (au cas où vous réinstalleriez). Pour les trouver, les sauvegarder ou les supprimer :
dans DM Tools, **Configuration**, **System check**, le bouton **Open folder** de **Database** (avant de supprimer DM
Tools). Sans DM Tools : le dossier `~/.local/share/DMTools` (caché : **Ctrl+H** affiche les dossiers cachés dans le
gestionnaire de fichiers). `DmToolDatabase.db` contient vos données ; supprimer le dossier repart de zéro.

## En cas de problème

Envoyez à la personne qui vous a donné DM Tools :

- **Ce que vous avez fait** et le message affiché.
- **Le rapport** : DM Tools → **Configuration** → **System check** → **Copy report**, collé dans votre message.
- **Le journal** : le bouton **Open folder** de **Log** au même endroit ; envoyez le fichier le plus récent. Si DM Tools
  ne s'ouvre même pas, lancez-le depuis un terminal et envoyez ce qu'il affiche.
