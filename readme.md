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

The `*-nuget-*.json` files contain hash-pinned NuGet packages generated with
[`flatpak-builder-tools`](https://github.com/flatpak/flatpak-builder-tools/tree/master/dotnet).
Both projects restore from the local `nuget-sources` directory during the build. If
project dependencies or publish settings change, regenerate the source lists for both
`linux-x64` and `linux-arm64`. Include Pinta's `TargetFramework=net8.0` override and
PicPad's `PublishSingleFile=true` and `SelfContained=true` properties when generating.

Flatpak Builder downloads the declared package archives before building; the build
itself restores and publishes without network access. A first build still needs network
access to fetch uncached sources.

The Flatpak does not get blanket access to the home directory. Workspace folders are
selected through the desktop file chooser portal, and the Pictures permission is only
needed for the temporary image used while editing with Pinta.


## Credits

The editor this program opens is Pinta, full credit to it's developers  
https://github.com/PintaProject/Pinta

