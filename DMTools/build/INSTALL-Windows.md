# Installing DM Tools on Windows

DM Tools runs on Windows 10 and 11 (64-bit). Everything it needs is included; nothing else to install by hand.

*Version française : le fichier INSTALL-Windows.fr.md.*

## Install

1. Download `DM-Tools-Windows-Setup.exe` from the link you were sent. Your browser may warn that the file **"isn't
   commonly downloaded"**: it is new, not dangerous. In Edge, click **…** next to it, then **Keep**, **Show more** and
   **Keep anyway**; in Chrome, **Download anyway** (or **Keep**).
2. Run it. Windows may show **"Windows protected your PC"**: the installer is not signed by a company, so Windows does
   not know it yet. Click **More info**, then **Run anyway**.
3. If the installer asks to install **"Additional Components Required"** (the WebView2 runtime, which shows the previews),
   click **Install**. This needs an internet connection. Windows 11 usually has it already.
4. DM Tools opens when the install is done. You find it on the desktop and in the Start menu as **DM Tools**.

No administrator rights are needed: DM Tools is installed for your Windows account only.

**Windows blocks the installer and offers no "Run anyway"?** Some new Windows 11 computers have **Smart App Control**
on, which blocks every program that is not signed, DM Tools included. You can see it in **Windows Security → App &
browser control → Smart App Control settings**. DM Tools can only run with it off; Windows explains what turning it off
means before you do it. Ask the person who sent you DM Tools if you are unsure.

## Update to a new version

1. **Close DM Tools** (the installer closes it otherwise, and unsaved changes are lost).
2. Run the new `DM-Tools-Windows-Setup.exe`. It says **"DM Tools is already installed"** and offers to update: click
   **Update**.

Your monsters, characters, encounters and everything you created are kept. Never run an *older* installer over a newer
version (it warns: "A newer version of DM Tools is already installed"): click **Cancel**. An older DM Tools refuses to
open your data once a newer one has opened it, and says so.

The version you have is written at the bottom right of DM Tools' main menu.

## Uninstall

- Windows 11: **Settings → Apps → Installed apps**, the **⋯** button next to **DM Tools**, **Uninstall**, and
  **Uninstall** again to confirm.
- Windows 10: **Settings → Apps → Apps & features → DM Tools → Uninstall**, and **Uninstall** again to confirm.

Then **OK** on "Uninstall Complete".

Your data is **kept** (in case you reinstall). To remove it too, or to back it up, open the File Explorer, type
`%LocalAppData%\DMTools` in the address bar and press Enter: `DmToolDatabase.db` is your data. To start over from
scratch, delete that folder; DM Tools creates a new one at its next start.

## When something goes wrong

Send the person who gave you DM Tools:

- **What you did** and the message you saw.
- **The report**: DM Tools → **Configuration** → **System check** → **Copy report**, pasted in your message.
- **The log**: the **Open folder** button of **Log** there (or, in the File Explorer, type `%LocalAppData%\DMTools\Logs`
  in the address bar); send the newest file.
- If the **installer** failed: the files in `%LocalAppData%\velopack`.
