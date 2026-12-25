# Installer DM Tools sur un Mac

DM Tools fonctionne sur macOS 15 (Sequoia) et plus récent, sur les Mac Apple Silicon et Intel. Tout ce qu'il lui faut
est inclus.

*English version: the file INSTALL-macOS.md.*

> **À confirmer :** ce guide a été écrit avant que quiconque essaie DM Tools sur un Mac. Si une étape diffère, dites à
> la personne qui vous a envoyé DM Tools ce que vous avez vu ; le guide sera corrigé.

## Quel fichier ?

Menu Pomme  → **À propos de ce Mac** :

- **Puce : Apple M1, M2, M3…** → `DM-Tools-Mac-Apple-chip.pkg`
- **Processeur : Intel…** → `DM-Tools-Mac-Intel.pkg`

## Installer

1. Téléchargez le fichier depuis le lien que vous avez reçu.
2. Double-cliquez dessus. macOS indique qu'il **ne peut pas l'ouvrir** parce qu'Apple ne peut pas le vérifier
   (« impossible de vérifier le développeur » ou « Apple n'a pas pu confirmer… ne contient pas de logiciel
   malveillant ») : DM Tools n'est pas signé par un développeur Apple payant. Cliquez sur **Terminé** (ou **OK**). Ne le
   mettez **pas** à la corbeille.
3. Ouvrez **Réglages Système → Confidentialité et sécurité**, descendez jusqu'à **Sécurité** : le fichier bloqué y est
   nommé. Cliquez sur **Ouvrir quand même**, confirmez avec votre mot de passe ou Touch ID, puis à nouveau **Ouvrir
   quand même**.
4. Le programme d'installation s'ouvre : **Continuer**, choisissez de l'installer pour vous ou pour tous les
   utilisateurs du Mac, **Installer**.
5. DM Tools démarre à la fin de l'installation. Vous le trouvez dans **Applications** (ou dans les **Applications** de
   votre dossier personnel) et dans le Launchpad sous le nom **DM Tools**.

**« DM Tools est endommagé et ne peut pas être ouvert » ?** Ouvrez le **Terminal** (Applications → Utilitaires), collez
cette ligne et appuyez sur Entrée (elle retire seulement la marque « téléchargé depuis Internet » de DM Tools) :

    xattr -dr com.apple.quarantine "/Applications/DM Tools.app"

(Si DM Tools est dans les Applications de votre dossier personnel : `~/Applications/DM Tools.app`.)

## Exports PDF

Les exports en livre s'impriment avec Google Chrome, Microsoft Edge, Chromium ou Brave (Safari ne le peut pas). Si
aucun n'est installé, l'export le dit et propose **Get Chrome**. Les aperçus et les fiches de monstres n'ont besoin de
rien de plus.

## Mettre à jour

1. **Quittez d'abord DM Tools** (DM Tools → **Quit**, ou ⌘Q).
2. Installez le nouveau `.pkg` de la même façon (l'étape « Ouvrir quand même » revient pour chaque nouveau fichier).

Vos monstres, personnages, rencontres et tout ce que vous avez créé sont conservés. N'installez jamais une version
*plus ancienne* par-dessus une plus récente : l'ancien DM Tools refuse alors d'ouvrir vos données et le dit.

Votre version est écrite en bas à droite du menu principal de DM Tools (et dans DM Tools → **About DM Tools**).

## Désinstaller

Quittez DM Tools, puis glissez **DM Tools** depuis **Applications** vers la corbeille.

Vos données sont **conservées** (au cas où vous réinstalleriez). Pour les trouver, les sauvegarder ou les supprimer :
dans DM Tools, **Configuration**, **System check**, le bouton **Open folder** de **Database** (avant de désinstaller).
Sans DM Tools : dans le Finder, **Aller → Aller au dossier…** et tapez `~/Library/Application Support/DMTools`.
`DmToolDatabase.db` contient vos données ; supprimer le dossier repart de zéro.

## En cas de problème

Envoyez à la personne qui vous a donné DM Tools :

- **Ce que vous avez fait** et le message affiché (une capture : ⇧⌘4, puis cliquez sur la fenêtre).
- **Le rapport** : DM Tools → **Configuration** → **System check** → **Copy report**, collé dans votre message.
- **Le journal** : le bouton **Open folder** de **Log** au même endroit ; envoyez le fichier le plus récent.

### Liste pour le premier essai (pour l'ami qui teste DM Tools)

1. La puce de votre Mac et sa version de macOS (menu Pomme → À propos de ce Mac).
2. Chaque message vu pendant l'installation, mot pour mot (ou une capture), et si « Ouvrir quand même » a été
   nécessaire.
3. DM Tools s'ouvre : le menu principal, la barre des menus indique **DM Tools**.
4. Monster Manager : la fiche s'affiche à droite.
5. Feats → un don → l'aperçu s'affiche ; **Export PDF**, avec Chrome installé (et, si possible, sans).
6. Initiative Manager : ajoutez un monstre, tour suivant (touche →).
7. Quittez avec ⌘Q ; installez par-dessus la deuxième version envoyée ; DM Tools s'ouvre avec vos données.
8. Désinstallez (glisser vers la corbeille).
9. Le rapport du **System check** et le journal le plus récent.
