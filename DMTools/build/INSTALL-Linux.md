# Installing DM Tools on Linux

DM Tools runs on 64-bit Linux: Ubuntu 22.04 and later (and Linux Mint, Pop!_OS…), Debian 13, Fedora 43 and later,
openSUSE Leap 16, Arch. It is one file, an AppImage: nothing is installed in the system.

*Version française : le fichier INSTALL-Linux.fr.md.*

## Install

1. Download `DM-Tools-Linux.AppImage` from the link you were sent.
2. Put it where it stays: the **Applications** folder of your home folder (`~/Applications`; create it if there is
   none). Updates replace this file.
3. Make it executable: right-click it → **Properties** → **Permissions**, tick **Allow executing file as program**
   (GNOME Files: **Executable as Program**; Dolphin: **Is executable**). In a terminal:
   `chmod +x ~/Applications/DM-Tools-Linux.AppImage`.
4. Double-click it. DM Tools opens.

**Nothing happens, or "AppImages require FUSE to run"?** Install FUSE 2 for your distribution, then try again:

| Distribution | Command |
|---|---|
| Ubuntu 24.04 and later, Linux Mint 22, Debian 13 | `sudo apt install libfuse2t64` |
| Ubuntu 22.04, Linux Mint 21 | `sudo apt install libfuse2` |
| Fedora | `sudo dnf install fuse-libs` |
| Arch | `sudo pacman -S fuse2` |
| openSUSE | `sudo zypper install libfuse2` |

Without FUSE, it also starts from a terminal with
`~/Applications/DM-Tools-Linux.AppImage --appimage-extract-and-run` (slower: it unpacks itself each time).

## The previews and the PDF exports

- The previews and stat blocks need **WebKitGTK 4.1**. Most desktops have it; if a preview stays empty, DM Tools says
  what to install for your distribution (also in **Configuration → System check**, with **Copy command**).
- A preview blank with some graphics drivers (NVIDIA): start DM Tools from a terminal with
  `WEBKIT_DISABLE_DMABUF_RENDERER=1 ~/Applications/DM-Tools-Linux.AppImage`.
- The book exports print with Google Chrome, Microsoft Edge, Chromium or Brave (not the Snap versions). If none is
  installed, the export says so and offers **Get Chrome**.

## Update to a new version

1. **Close DM Tools first.**
2. Replace the old file with the new one (same name, same place) and make it executable again (step 3 above).

Your monsters, characters, encounters and everything you created are kept. Keep only the newest file: an *older* DM
Tools refuses to open your data once a newer one has opened it, and says so.

The version you have is written at the bottom right of DM Tools' main menu.

## Uninstall

Delete the AppImage file.

Your data is **kept** (in case you reinstall). To find it, to back it up or to remove it: in DM Tools,
**Configuration**, **System check**, the **Open folder** button of **Database** (before deleting DM Tools). Without DM
Tools: the folder `~/.local/share/DMTools` (hidden: **Ctrl+H** shows hidden folders in the file manager).
`DmToolDatabase.db` is your data; deleting the folder starts over from scratch.

## When something goes wrong

Send the person who gave you DM Tools:

- **What you did** and the message you saw.
- **The report**: DM Tools → **Configuration** → **System check** → **Copy report**, pasted in your message.
- **The log**: the **Open folder** button of **Log** there; send the newest file. If DM Tools does not even open,
  start it from a terminal and send what it prints.
