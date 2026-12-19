using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MsBox.Avalonia;
using PicPad.Helper;
using PicPad.Views;


namespace PicPad.ViewModels;

public partial class UserControlBoxViewModel : ViewModelBase
{
    #region Observable Properties

    [ObservableProperty] private bool disableNameChanges;

    [ObservableProperty] private bool editButtonVisible = true;

    [ObservableProperty] private bool saveButtonVisible = true;

    [ObservableProperty] private bool copyButtonVisible = true;

    [ObservableProperty] private bool deleteButtonVisible = true;

    [ObservableProperty] private Bitmap? selectedImage;

    [ObservableProperty] private string? selectedEditVersion;

    [ObservableProperty] private ObservableCollection<string>? editVersionsCombobox = ["Original"];

    [ObservableProperty] private string imageNameWithoutExtension = string.Empty; // Displayed on top of the UC box

    #endregion

    #region Properties

    public string ImagePath { get; private set; } = null!; // May point to an edited image

    private ImageInfo? ImageInfoThisUserControlBox { get; set; } // Image Info always links to the orginal

    public DateTime ImageLastModified { get; set; }

    private CancellationTokenSource? _thumbnailLoadCts;
    private ThumbnailCache.ThumbnailLease? _thumbnailLease;
    private int _thumbnailRequestVersion;
    private bool _editVersionsLoaded;
    private bool _thumbnailActive;

    #endregion

    #region Constructor

    public UserControlBoxViewModel()
    {
        // these start as hidden for preview purposes
        DeleteButtonVisible = false;
        EditButtonVisible = false;
        SaveButtonVisible = false;
        CopyButtonVisible = false;
    }

    #endregion


    public void LoadImageIntoUserControlBox(string imagePath)
    {
        ImagePath = imagePath;
        ImageLastModified = File.GetCreationTime(imagePath);

        SelectedEditVersion = "Original";
        ImageInfoThisUserControlBox = new ImageInfo()
        {
            FilePath = imagePath
        };
        EditVersionsCombobox = ["Original"];
        _editVersionsLoaded = false;
        ImageNameWithoutExtension = ImageInfoThisUserControlBox.ImageNameWithoutExtension;
    }

    public async Task LoadThumbnailAsync()
    {
        _thumbnailActive = true;
        var cancellation = new CancellationTokenSource();
        CancellationTokenSource? previous = Interlocked.Exchange(ref _thumbnailLoadCts, cancellation);
        previous?.Cancel();
        int requestVersion = Interlocked.Increment(ref _thumbnailRequestVersion);
        string imagePath = ImagePath;

        try
        {
            if (!_editVersionsLoaded && ImageInfoThisUserControlBox != null)
            {
                ObservableCollection<string> editOptions = await Task.Run(
                    () => Helper.PopulateEditVersionsComboBox.PopulateFromFile(ImageInfoThisUserControlBox),
                    cancellation.Token);

                await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                {
                    if (requestVersion != _thumbnailRequestVersion || cancellation.IsCancellationRequested)
                        return;

                    EditVersionsCombobox = editOptions;
                    _editVersionsLoaded = true;
                });
            }

            ThumbnailCache.ThumbnailLease lease =
                await ThumbnailCache.AcquireAsync(imagePath, cancellation.Token);
            bool leaseAccepted = false;

            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (requestVersion != _thumbnailRequestVersion || cancellation.IsCancellationRequested)
                    return;

                ThumbnailCache.ThumbnailLease? previousLease = _thumbnailLease;
                _thumbnailLease = lease;
                SelectedImage = lease.Bitmap;
                previousLease?.Dispose();
                leaseAccepted = true;
            });

            if (!leaseAccepted)
                lease.Dispose();
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            LoggingWithSerilog.Logger($"Failed to load image thumbnail: {imagePath}", ex);
        }
        finally
        {
            Interlocked.CompareExchange(ref _thumbnailLoadCts, null, cancellation);
            cancellation.Dispose();
        }
    }

    public void UnloadThumbnail()
    {
        _thumbnailActive = false;
        Interlocked.Increment(ref _thumbnailRequestVersion);
        CancellationTokenSource? cancellation = Interlocked.Exchange(ref _thumbnailLoadCts, null);
        cancellation?.Cancel();

        SelectedImage = null;
        _thumbnailLease?.Dispose();
        _thumbnailLease = null;
    }


    #region OnChnage Event for Observable Properties

    // this is only triggered when the textbox looses focus, don't want to rename after every character change
    partial void OnImageNameWithoutExtensionChanged(string value)
    {
        if (ImageInfoThisUserControlBox == null)
            return;

        string oldPath = ImageInfoThisUserControlBox.FilePath;

        string newPath = Path.Combine(
            ImageInfoThisUserControlBox.ContainingFolderPath,
            $"{value}{ImageInfoThisUserControlBox.Extension}");

        // Nothing changed
        if (oldPath == newPath)
            return;

        // Prevent overwriting an existing file
        if (File.Exists(newPath))
            return;

        File.Move(oldPath, newPath);

        // Rename related edit files
        if (EditVersionsCombobox != null)
        {
            foreach (var cb in EditVersionsCombobox)
            {
                if (cb == "Original") continue;

                if (ImageInfoThisUserControlBox?.ContainingFolderPath == null) continue;

                string extension = Path.GetExtension(ImagePath);

                string oldPathEdit = Path.Combine(ImageInfoThisUserControlBox.ContainingFolderPath
                    , ImageInfo.PicPadEditedImagesFolderName
                    , $"{ImageInfoThisUserControlBox.ImageNameWithoutExtension}_{cb}{extension}");

                string newPathEdit = Path.Combine(ImageInfoThisUserControlBox.ContainingFolderPath
                    , ImageInfo.PicPadEditedImagesFolderName
                    , $"{value}_{cb}{extension}");

                File.Move(oldPathEdit, newPathEdit);
            }
        }

        // Update the stored path after the move succeeds
        ImageInfoThisUserControlBox?.FilePath = newPath;
        string? filePath = ImageInfoThisUserControlBox?.FilePath;

        if (!string.IsNullOrEmpty(filePath))
        {
            ImagePath = filePath;
        }
    }

    partial void OnSelectedEditVersionChanged(string? value)
    {
        if (ImageInfoThisUserControlBox != null && value != null)
        {
            if (value.Contains("Edit"))
            {
                DisableNameChanges = true;
                string pathToImageToLoad = Path.Combine(ImageInfoThisUserControlBox.ContainingFolderPath,
                    ImageInfo.PicPadEditedImagesFolderName,
                    $"{ImageInfoThisUserControlBox.ImageNameWithoutExtension}_{value}{ImageInfoThisUserControlBox.Extension}");

                ImagePath = pathToImageToLoad;
                ReloadThumbnailIfActive();
            }

            if (value.Contains("Original"))
            {
                DisableNameChanges = false;
                ImagePath = ImageInfoThisUserControlBox.FilePath;
                ReloadThumbnailIfActive();
            }
        }
    }

    private void ReloadThumbnailIfActive()
    {
        if (_thumbnailActive)
            _ = LoadThumbnailAsync();
    }

    #endregion

    [RelayCommand]
    public void ViewCommand()
    {
        if (string.IsNullOrWhiteSpace(ImagePath) || !File.Exists(ImagePath))
            return;

        var bitmap = new Bitmap(ImagePath);

        var ew = new ImageViewerWindow();

        if (ew.DataContext is ImageViewerWindowViewModel vm)
            vm.BitmapToEdit = bitmap;

        // Get the main window (the owner)
        var owner = Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
            ? desktop.MainWindow
            : null;

        if (owner != null)
        {
            var screen = ew.Screens.ScreenFromWindow(owner) ?? ew.Screens.Primary;
            if (screen != null)
            {
                var workingArea = screen.WorkingArea;

                const double horizontalChrome = 40;
                const double verticalChrome = 120;

                ew.Width = Math.Min(bitmap.Size.Width + horizontalChrome,
                    workingArea.Width * 0.9);

                ew.Height = Math.Min(bitmap.Size.Height + verticalChrome,
                    workingArea.Height * 0.9);
            }

            ew.Show(owner);
            return;
        }
        else
        {
            // Fallback if no owner exists
            var screen = ew.Screens.Primary;
            if (screen != null)
            {
                var workingArea = screen.WorkingArea;

                const double horizontalChrome = 40;
                const double verticalChrome = 120;

                ew.Width = Math.Min(bitmap.Size.Width + horizontalChrome,
                    workingArea.Width * 0.9);

                ew.Height = Math.Min(bitmap.Size.Height + verticalChrome,
                    workingArea.Height * 0.9);
            }

            ew.Show();
        }
    }

    // [RelayCommand]
    // public void ViewCommand()
    // {
    //     if (string.IsNullOrWhiteSpace(ImagePath) || !File.Exists(ImagePath))
    //         return;
    //
    //     EditWindow ew = new EditWindow();
    //
    //     (ew.DataContext as EditWindowViewModel)?.BitmapToEdit = new Bitmap(ImagePath);
    //
    //     ew.Show();
    // }

    private const string EditFolderName = ".PicPad Edited Images";

    [RelayCommand]
    public async Task EditCommand(Window owner)
    {
        string currentDir = Path.GetDirectoryName(ImagePath)!;

        string editedImagesFolder = Path.Combine(
            currentDir,
            EditFolderName);

        // Are we already editing an existing Edit1/Edit2/etc?
        bool editingExistingEdit =
            Path.GetFileName(currentDir) == EditFolderName;

        string destinationPath;

        if (editingExistingEdit)
        {
            // Edit the existing version directly
            // e.g. .PicPad Edited Images/image_Edit1.jpg
            destinationPath = ImagePath;
            editedImagesFolder = currentDir;
        }
        else
        {
            // Editing the original image, so create a new Edit version
            Directory.CreateDirectory(editedImagesFolder);

            int versionCount = 1;

            string editName =
                $"{Path.GetFileNameWithoutExtension(ImagePath)}_Edit{versionCount}{Path.GetExtension(ImagePath)}";

            destinationPath = Path.Combine(
                editedImagesFolder,
                editName);

            // Increment Edit1, Edit2, Edit3 etc. until we find a free filename
            while (File.Exists(destinationPath))
            {
                versionCount++;

                editName =
                    $"{Path.GetFileNameWithoutExtension(ImagePath)}_Edit{versionCount}{Path.GetExtension(ImagePath)}";

                destinationPath = Path.Combine(
                    editedImagesFolder,
                    editName);
            }

            File.Copy(ImagePath, destinationPath, overwrite: false);
        }

        // Make sure the image we're going to edit exists
        for (int i = 0; i < 5; i++)
        {
            if (File.Exists(destinationPath))
                break;

            LoggingWithSerilog.Logger(
                $"Awaiting creation of {destinationPath}");

            await Task.Delay(200);
        }

        if (!File.Exists(destinationPath))
        {
            string errorMessage =
                $"Could not find editable image to open at {destinationPath}";

            LoggingWithSerilog.Logger(errorMessage);

            throw new Exception(errorMessage);
        }

        // Keep the edit file in the user's Pictures directory while Pinta is editing it.
        string pintaTempFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            "PicPadTemp");

        Directory.CreateDirectory(pintaTempFolder);

        string pintaTempPath = Path.Combine(
            pintaTempFolder,
            Path.GetFileName(destinationPath));

        // Move the image to the Pinta-accessible location
        File.Move(
            destinationPath,
            pintaTempPath,
            overwrite: true);

        // Hash before editing
        byte[] hashBefore;

        await using (FileStream stream = File.OpenRead(pintaTempPath))
        {
            hashBefore =
                await System.Security.Cryptography.SHA256.HashDataAsync(stream);
        }

        int? pintaExitCode = null;
        Exception? pintaError = null;

        try
        {
            pintaExitCode = await EditWithPintaAsync(pintaTempPath);
        }
        catch (Exception ex)
        {
            pintaError = ex;
        }
        finally
        {
            if (File.Exists(pintaTempPath))
            {
                File.Move(
                    pintaTempPath,
                    destinationPath,
                    overwrite: true);
            }
        }

        if (pintaError != null)
        {
            LoggingWithSerilog.Logger("Could not open the image in Pinta.", pintaError);
            await MessageBoxManager
                .GetMessageBoxStandard(
                    "PicPad",
                    $"Could not start Pinta.\n\n{pintaError.Message}")
                .ShowWindowDialogAsync(owner);
            return;
        }

        if (!File.Exists(destinationPath))
            throw new FileNotFoundException("The edited image could not be found after Pinta closed.", destinationPath);

        if (pintaExitCode != 0)
        {
            string message = $"Pinta exited with code {pintaExitCode}.";
            LoggingWithSerilog.Logger(message);
            await MessageBoxManager
                .GetMessageBoxStandard("PicPad", message)
                .ShowWindowDialogAsync(owner);
            return;
        }

        // Hash after editing
        byte[] hashAfter;

        await using (FileStream stream = File.OpenRead(destinationPath))
        {
            hashAfter =
                await System.Security.Cryptography.SHA256.HashDataAsync(stream);
        }

        bool imageChanged =
            !hashBefore.SequenceEqual(hashAfter);

        if (!imageChanged)
        {
            // If we were editing the ORIGINAL and created a new Edit version,
            // remove it because the user didn't actually change anything.
            if (!editingExistingEdit)
            {
                try
                {
                    File.Delete(destinationPath);
                }
                catch
                {
                    // ignored
                }
            }

            LoggingWithSerilog.Logger(
                $"No changes detected - edit not created/changed for {Path.GetFileName(ImagePath)}");

            return;
        }

        if (ImageInfoThisUserControlBox != null)
        {
            ThumbnailCache.Invalidate(destinationPath);

            ObservableCollection<string> editOptions =
                Helper.PopulateEditVersionsComboBox.PopulateFromFile(
                    ImageInfoThisUserControlBox);

            EditVersionsCombobox = editOptions;

            string editedFileName =
                Path.GetFileNameWithoutExtension(destinationPath);

            string editVersion =
                editedFileName.Split('_').Last();

            bool selectedVersionUnchanged = SelectedEditVersion == editVersion;
            SelectedEditVersion = editVersion;
            ImagePath = destinationPath;

            if (selectedVersionUnchanged)
                ReloadThumbnailIfActive();
        }

        // Keep the original last modified date behaviour
        // ImageLastModified = DateTime.Now;

        LoggingWithSerilog.Logger(
            $"Re-Loaded Edited Image {Path.GetFileName(destinationPath)}");
    }

    [RelayCommand]
    public async Task CopyCommand()
    {
        if (string.IsNullOrWhiteSpace(ImagePath) || !File.Exists(ImagePath))
            return;

        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            return;

        desktop.MainWindow?.Cursor = new Cursor(StandardCursorType.Wait);

        try
        {
            await Task.Delay(200);
            if (OperatingSystem.IsLinux() &&
                !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")))
            {
                await CopyImageWithWlCopyAsync(ImagePath);
            }
            else
            {
                var bitmap = new Bitmap(ImagePath);
                await App.Clipboard!.SetBitmapAsync(bitmap);
            }
        }
        catch (Exception ex) when (
            ex is Win32Exception or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            const string message = "Could not copy image to clipboard.";
            LoggingWithSerilog.Logger(message, ex);

            if (desktop.MainWindow is { } mainWindow)
            {
                await MessageBoxManager
                    .GetMessageBoxStandard("PicPad", $"{message}\n\n{ex.Message}")
                    .ShowWindowDialogAsync(mainWindow);
            }
        }
        finally
        {
            desktop.MainWindow?.Cursor = new Cursor(StandardCursorType.Arrow);
        }
    }

    private static async Task CopyImageWithWlCopyAsync(string imagePath)
    {
        using var bitmap = new Bitmap(imagePath);
        using var imageStream = new MemoryStream();
        bitmap.Save(imageStream, PngBitmapEncoderOptions.Default);
        imageStream.Position = 0;

        var startInfo = new ProcessStartInfo
        {
            FileName = "wl-copy",
            UseShellExecute = false,
            RedirectStandardInput = true,
        };
        startInfo.ArgumentList.Add("--type");
        startInfo.ArgumentList.Add("image/png");

        using var process = new Process { StartInfo = startInfo };
        try
        {
            process.Start();
        }
        catch (Win32Exception ex)
        {
            throw new InvalidOperationException(
                "wl-copy is required to copy images on Wayland. Install wl-clipboard and ensure wl-copy is on PATH.",
                ex);
        }

        try
        {
            await imageStream.CopyToAsync(process.StandardInput.BaseStream);
        }
        catch (IOException ex)
        {
            process.StandardInput.Close();
            await process.WaitForExitAsync();
            throw new InvalidOperationException($"wl-copy could not copy the image: {ex.Message}", ex);
        }

        process.StandardInput.Close();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
            throw new InvalidOperationException($"wl-copy exited with code {process.ExitCode}.");
    }

    [RelayCommand]
    public void DeleteCommand()
    {
        var lifetime =
            Application.Current?.ApplicationLifetime
                as IClassicDesktopStyleApplicationLifetime;

        ObservableCollection<UserControlBoxViewModel>? userControlBoxViewModels =
            (lifetime?.MainWindow?.DataContext as MainWindowViewModel)
            ?.ImageBoxUserControlList;

        if (userControlBoxViewModels == null || string.IsNullOrEmpty(ImagePath))
            return;

        Process.Start(new ProcessStartInfo
        {
            FileName = "gio",
            ArgumentList =
            {
                "trash",
                ImagePath
            },
            UseShellExecute = false
        });


        if (SelectedEditVersion == null) return;


        if (SelectedEditVersion == "Original") // Delete all edits too
        {
            EditVersionsCombobox?.Remove(SelectedEditVersion); // Removes Original as option

            // Deletes all the related edit files
            if (EditVersionsCombobox != null)
                foreach (var cb in EditVersionsCombobox)
                {
                    if (ImageInfoThisUserControlBox?.ContainingFolderPath != null)
                    {
                        string extension = Path.GetExtension(ImagePath);

                        string editToDelete = Path.Combine(ImageInfoThisUserControlBox.ContainingFolderPath
                            , ImageInfo.PicPadEditedImagesFolderName
                            , $"{ImageInfoThisUserControlBox.ImageNameWithoutExtension}_{cb}{extension}");

                        Process.Start(new ProcessStartInfo
                        {
                            FileName = "gio",
                            ArgumentList =
                            {
                                "trash",
                                editToDelete
                            },
                            UseShellExecute = false
                        });
                    }
                }

            // Remove  the instance of the User Control when the original is deleted
            userControlBoxViewModels.Remove(this);
            return;
        }


        EditVersionsCombobox?.Remove(SelectedEditVersion); // remove edit version only from the dropdown
        SelectedEditVersion =
            EditVersionsCombobox?[0]; // Switch to the first combobox item, which should be the original
    }

    private async Task<int> EditWithPintaAsync(string pathToEditableImage)
    {
        if (string.IsNullOrWhiteSpace(pathToEditableImage) || !File.Exists(pathToEditableImage))
            throw new FileNotFoundException("The image to edit could not be found.", pathToEditableImage);

        var psi = new ProcessStartInfo
        {
            UseShellExecute = false
        };

        string? flatpakId = Environment.GetEnvironmentVariable("FLATPAK_ID");
        bool isBundledFlatpak = flatpakId == "io.github.mparry96.PicPad-Avalonia";

        if (isBundledFlatpak)
        {
            psi.FileName = "/app/lib/io.github.mparry96.PicPad-Avalonia/Pinta/Pinta";
        }
        else if (string.IsNullOrEmpty(flatpakId))
        {
            psi.FileName = "flatpak";
        }
        else
        {
            psi.FileName = "flatpak-spawn";
            psi.ArgumentList.Add("--host");
        }

        if (isBundledFlatpak)
        {
            psi.ArgumentList.Add(Path.GetFullPath(pathToEditableImage));
        }
        else if (!string.IsNullOrEmpty(flatpakId))
        {
            psi.ArgumentList.Add("flatpak");
        }

        if (!isBundledFlatpak)
        {
            psi.ArgumentList.Add("run");
            psi.ArgumentList.Add("--file-forwarding");
            psi.ArgumentList.Add("com.github.PintaProject.Pinta");
            psi.ArgumentList.Add("@@");
            psi.ArgumentList.Add(Path.GetFullPath(pathToEditableImage));
            psi.ArgumentList.Add("@@");
        }

        using var process = Process.Start(psi)
                            ?? throw new InvalidOperationException("Could not start the Flatpak launcher.");

        await process.WaitForExitAsync();
        return process.ExitCode;
    }
}