## About 
PicPad is a screenshot management tool for Linux.  
It allows for quick and easy creation and annotation of screenshots.  

It is the modernised Linux version of this windows program I originally created.  
https://apps.microsoft.com/detail/9nk0kgskrhps?ocid=webpdpshare  


## Configuration & Log Paths

Local    
/home/{username}/.local/share/PicPad-Avalonia

Flatpak  
/home/{username}/.var/app/io.github.mparry96.PicPad_Avalonia/data/PicPad-Avalonia


## Flatpak build instructions

Install (run from the location .../packaging/flatpak)  
```
flatpak-builder --force-clean --user --install-deps-from=flathub --install build-dir io.github.mparry96.PicPad_Avalonia.json
```

Run PicPad from terminal  
```bash
flatpak run io.github.mparry96.PicPad_Avalonia
```

Uninstall
```bash
flatpak uninstall io.github.mparry96.PicPad_Avalonia
```


## Credits

The editor this program opens is Pinta, full credit to it's developers  
https://github.com/PintaProject/Pinta

