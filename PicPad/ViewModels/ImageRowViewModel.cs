using System.Collections.ObjectModel;

namespace PicPad.ViewModels;

public sealed class ImageRowViewModel(ObservableCollection<UserControlBoxViewModel> images, int columns)
{
    public ObservableCollection<UserControlBoxViewModel> Images { get; } = images;
    public int Columns { get; } = columns;
}
