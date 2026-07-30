using System.Diagnostics;
using System.Threading.Tasks;

namespace AvaloniaWPF.Helper;

public static class KeySimulator
{
    public static async Task StartYdotooldService()
    {
        // Start ydotoold if not already running
        if (Process.GetProcessesByName("ydotoold").Length == 0)
            Process.Start(new ProcessStartInfo
            {
                FileName = "bash",
                Arguments = "-c \"ydotoold >/dev/null 2>&1 &\"",
                UseShellExecute = false,
                CreateNoWindow = true
            });
        await Task.Delay(1000);
    }

    public static async Task PrintScreenKey()
    {
        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = "ydotool",
            Arguments = "key SysRq",
            UseShellExecute = false
        });

        if (process != null)
            await process.WaitForExitAsync();
    }
    
}