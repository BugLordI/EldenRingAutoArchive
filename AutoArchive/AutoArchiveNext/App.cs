using System.IO;
using System.Windows;

namespace AutoArchiveNext;

public sealed class App : Application
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, @"Local\AutoArchiveNext", out var first);
        if (!first)
        {
            MessageBox.Show("AutoArchive Next 已在运行，请从任务栏切换到现有窗口。", "AutoArchive Next");
            return;
        }

        var dataRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AutoArchiveNext");
        try
        {
            new App().Run(new MainWindow(dataRoot));
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "AutoArchive Next 无法启动", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
