// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using HutaoIslandLauncher.Content;
using HutaoIslandLauncher.Game;
using HutaoIslandLauncher.Injection;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace HutaoIslandLauncher;

public sealed partial class MainViewModel : ObservableObject
{
    private const string Title = "Hutao Island Launcher";

    private readonly ContentStore store = new(LauncherPaths.Content);
    private readonly DispatcherTimer saveTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private GameInstallation? game;

    public MainViewModel()
    {
        Settings = LauncherSettings.Load(LauncherPaths.Settings);
        if (!File.Exists(Settings.GamePath))
        {
            Settings.GamePath = GameLocator.Locate() ?? Settings.GamePath;
        }

        Settings.PropertyChanged += OnSettingsPropertyChanged;
        saveTimer.Tick += (_, _) => Save();
        Refresh();
    }

    public LauncherSettings Settings { get; }

    [ObservableProperty]
    public partial string GameStatus { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Status { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LaunchCommand))]
    public partial bool CanLaunch { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LaunchCommand), nameof(BrowseCommand), nameof(ImportCommand))]
    public partial bool IsBusy { get; private set; }

    private bool IsIdle { get => !IsBusy; }

    /// <summary>Continues to serve a game started before the launcher was restarted.</summary>
    public async Task ResumeAsync()
    {
        // An open Snap Hutao writes the same options; two writers would overwrite each other.
        if (game is not null && !GameLocator.IsRunning("Snap.Hutao.Remastered"))
        {
            await RunAsync(async launcher => await launcher.TryResumeAsync(game.ExecutablePath) ? "游戏已退出" : Status);
        }
    }

    public void Save()
    {
        saveTimer.Stop();
        try
        {
            Settings.Save(LauncherPaths.Settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Status = $"保存设置失败：{ex.Message}";
        }
    }

    private bool CanExecuteLaunch()
    {
        return CanLaunch && !IsBusy;
    }

    [RelayCommand(CanExecute = nameof(CanExecuteLaunch))]
    private async Task LaunchAsync()
    {
        // The game may have been updated, and Snap Hutao may have received a newer module since.
        Refresh();
        if (CanLaunch && game is { } target)
        {
            Save();
            await RunAsync(async launcher =>
            {
                await launcher.LaunchAsync(target, store);
                return "游戏已退出";
            });
        }
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private void Browse()
    {
        OpenFileDialog dialog = new() { Title = "选择游戏程序", Filter = "原神|YuanShen.exe;GenshinImpact.exe" };
        if (dialog.ShowDialog() is true)
        {
            Settings.GamePath = dialog.FileName;
            Refresh();
        }
    }

    [RelayCommand]
    private void BrowseBetterGi()
    {
        OpenFileDialog dialog = new() { Title = "选择 BetterGI 程序", Filter = "可执行文件|*.exe" };
        if (dialog.ShowDialog() is true)
        {
            Settings.BetterGiPath = dialog.FileName;
        }
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private void Import()
    {
        OpenFolderDialog dialog = new() { Title = "选择包含 FullTrust 与 UnlockerIsland 文件的文件夹" };
        if (dialog.ShowDialog() is not true)
        {
            return;
        }

        try
        {
            int count = store.Import(dialog.FolderName);
            Refresh();
            Status = count > 0 ? $"已导入 {count} 个文件" : "没有找到比现有版本更新且签名有效的模块文件";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError($"导入失败：{ex.Message}");
        }
    }

    private static void ShowError(string message)
    {
        MessageBox.Show(message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private void Refresh()
    {
        CanLaunch = false;
        foreach (string source in ContentStore.EnumerateInstalledSources())
        {
            try
            {
                store.Import(source);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Usually Snap Hutao is replacing the file right now. The files already imported stay usable.
                Status = $"同步胡桃的注入模块失败：{ex.Message}";
            }
        }

        try
        {
            game = GameInstallation.Read(Settings.GamePath);
            CanLaunch = store.Supports(game.Version);
            GameStatus = $"{(game.IsOversea ? "国际服" : "国服")} {game.Version} · {(CanLaunch ? "注入模块已就绪" : "缺少适配此版本的注入模块")}";
        }
        catch (LauncherException ex)
        {
            game = null;
            GameStatus = ex.Message;
        }
    }

    private async Task RunAsync(Func<IslandLauncher, Task<string>> action)
    {
        IsBusy = true;
        try
        {
            IslandLauncher launcher = new(Settings, new Progress<string>(message => Status = message));
            Status = await Task.Run(() => action(launcher));
        }
        catch (Exception ex)
        {
            Status = "启动失败";
            ShowError(ex is LauncherException ? ex.Message : $"发生意外错误：{ex}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void OnSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        saveTimer.Stop();
        saveTimer.Start();

        if (e.PropertyName?.StartsWith("Allow", StringComparison.Ordinal) is true
            && Settings is { AllowOriginalResin: false, AllowPrimogem: false, AllowFragileResin: false, AllowTransientResin: false, AllowCondensedResin: false }
            && MessageBox.Show("全部关闭后将无法领取秘境奖励，确定吗？", Title, MessageBoxButton.YesNo, MessageBoxImage.Warning) is not MessageBoxResult.Yes)
        {
            typeof(LauncherSettings).GetProperty(e.PropertyName)!.SetValue(Settings, true);
        }
    }
}
