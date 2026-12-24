// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using System.Windows;

namespace HutaoIslandLauncher;

public partial class App : Application
{
    private static Mutex? instance;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        instance = new(true, "HutaoIslandLauncher", out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show("启动器已在运行。", "Hutao Island Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        MainWindow = new MainWindow();
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        instance?.Dispose();
        base.OnExit(e);
    }
}
