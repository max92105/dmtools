# Installing DM Tools on a Mac

DM Tools runs on macOS 15 (Sequoia) and later, on Apple Silicon and Intel Macs. Everything it needs is included.

*Version française : le fichier INSTALL-macOS.fr.md.*

> **To confirm:** this guide was written before anyone tried DM Tools on a Mac. If a step differs, tell the person who
> sent you DM Tools what you saw; the guide is corrected from it.

## Which file?

Apple menu  → **About This Mac**:

- **Chip: Apple M1, M2, M3…** → `DM-Tools-Mac-Apple-chip.pkg`
- **Processor: Intel…** → `DM-Tools-Mac-Intel.pkg`

## Install

1. Download the file from the link you were sent.
2. Double-click it. macOS says it **cannot open it** because Apple cannot check it ("cannot verify the developer" or
   "Apple could not verify… is free of malware"): DM Tools is not signed by a paying Apple developer. Click **Done**
   (or **OK**). Do **not** move it to the Trash.
3. Open **System Settings → Privacy & Security**, scroll down to **Security**: it names the file that was blocked. Click
   **Open Anyway**, then confirm with your password or Touch ID, and **Open Anyway** again.
4. The installer opens: **Continue**, choose to install for you or for every user of the Mac, **Install**.
5. DM Tools starts when the install is done. You find it in **Applications** (or in **Applications** of your home
   folder) and in Launchpad as **DM Tools**.

**"DM Tools is damaged and can't be opened"?** Open **Terminal** (Applications → Utilities) and paste this line, then
press Enter (it removes the "downloaded from the internet" mark from DM Tools, nothing else):

    xattr -dr com.apple.quarantine "/Applications/DM Tools.app"

(If DM Tools is in the Applications folder of your home folder: `~/Applications/DM Tools.app`.)

## PDF exports

The book exports print with Google Chrome, Microsoft Edge, Chromium or Brave (Safari cannot). If none is installed, the
export says so and offers **Get Chrome**. The previews and stat blocks need nothing more.

## Update to a new version

1. **Quit DM Tools first** (DM Tools → **Quit**, or ⌘Q).
2. Install the new `.pkg` the same way (the "Open Anyway" step comes back for each new file).

Your monsters, characters, encounters and everything you created are kept. Never install an *older* version over a
newer one: the older DM Tools refuses to open your data and says so.

The version you have is written at the bottom right of DM Tools' main menu (and in DM Tools → **About DM Tools**).

## Uninstall

Quit DM Tools, then drag **DM Tools** from **Applications** to the Trash.

Your data is **kept** (in case you reinstall). To find it, to back it up or to remove it: in DM Tools, **Configuration**,
**System check**, the **Open folder** button of **Database** (before uninstalling). Without DM Tools: in the Finder,
**Go → Go to Folder…** and type `~/Library/Application Support/DMTools`. `DmToolDatabase.db` is your data; deleting the
folder starts over from scratch.

## When something goes wrong

Send the person who gave you DM Tools:

- **What you did** and the message you saw (a screenshot: ⇧⌘4, then click the window).
- **The report**: DM Tools → **Configuration** → **System check** → **Copy report**, pasted in your message.
- **The log**: the **Open folder** button of **Log** there; send the newest file.

### Checklist for the first try (for the friend testing DM Tools)

1. Which chip your Mac has, and its macOS version (Apple menu → About This Mac).
2. Each message seen while installing, word for word (or a screenshot), and whether "Open Anyway" was needed.
3. DM Tools opens: the main menu, the menu bar says **DM Tools**.
4. Monster Manager: the stat block shows on the right.
5. Feats → a feat → the preview shows; **Export PDF**, with Chrome installed (and, if you can, without).
6. Initiative Manager: add a monster, Next turn (→ key).
7. Quit with ⌘Q; install the second version sent to you over it; DM Tools opens with your data.
8. Uninstall (drag to the Trash).
9. The **System check** report and the newest log.
