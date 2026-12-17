

## Configuration & Log Paths

Local
/home/mparry/.local/share/PicPad-Avalonia

Flatpack
/home/mparry/.var/app/com.mparry96.PicPad/data/PicPad-Avalonia


## Flatpak build instructions

Install (run from the location .../packaging/flatpak) 
flatpak-builder --force-clean --user --install-deps-from=flathub --install build-dir com.mparry96.PicPad.json

Run PicPad from terminal
flatpak run com.mparry96.PicPad

Uninstall
flatpak uninstall com.mparry96.PicPad
