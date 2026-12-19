## About 
PicPad is a screenshot management tool for Linux.  
It allows for quick and easy creation and annotation of screenshots.  

It is the modernised Linux version of this windows program I originally created.  
https://apps.microsoft.com/detail/9nk0kgskrhps?ocid=webpdpshare  


## Configuration & Log Paths

Local    
/home/{username}/.local/share/PicPad-Avalonia

Flatpak  
/home/{username}/.var/app/io.github.mparry96.PicPad-Avalonia/data/PicPad-Avalonia


## Flatpak build instructions

Build (run from the location .../packaging/flatpak)  
```
flatpak run --command=flathub-build org.flatpak.Builder --install io.github.mparry96.PicPad-Avalonia.json
```

The Flathub Builder wrapper already uses `--force-clean`. If a local build fails
while mounting with `rofiles-fuse`, retry with this local workaround:
```
flatpak run --command=flathub-build org.flatpak.Builder --disable-rofiles-fuse --install io.github.mparry96.PicPad-Avalonia.json
```
This workaround is for local FUSE setup issues; it is not required for Flathub builds.

Run the Flathub manifest linter (from `packaging/flatpak`):
```
flatpak run --command=flatpak-builder-lint org.flatpak.Builder manifest io.github.mparry96.PicPad-Avalonia.json
```

After building, run the repository linter:
```
flatpak run --command=flatpak-builder-lint org.flatpak.Builder repo repo
```

Run PicPad from terminal  
```bash
flatpak run io.github.mparry96.PicPad-Avalonia
```

Uninstall
```bash
flatpak uninstall io.github.mparry96.PicPad-Avalonia
```


## Flatpak build information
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

Image copying on Wayland uses `wl-copy` to work around an Avalonia clipboard issue.
The Flatpak bundles `wl-clipboard`; running PicPad from source on Wayland requires
`wl-copy` to be installed and available on `PATH`.


## Credits

The image editor this program opens is Pinta, full credit to it's developers  
https://github.com/PintaProject/Pinta

## AI Disclosure

AI assistance was used for small enhancements throughout the project, but the majority of the code was written by me.

Significant AI generated code was used for these items.   
-Implementing the Screenshot Portal (ScreenshotPortal.cs)  
-Pagination and thumbnail cache (ThumbnailCache.cs)  


AI was used to help understand and fix flatpak errors.
The flathub submission has been created following the exact steps from here: https://docs.flathub.org/docs/for-app-authors/submission







