using System;

namespace PicPad.Helper;

using System.IO;

internal static class SingleInstance
{
    private static FileStream? _lockFile;

    public static bool IsFirstInstance()
    {
        try
        {
            string lockPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "PicPad.lock");

            _lockFile = new FileStream(
                lockPath,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None);

            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }
}