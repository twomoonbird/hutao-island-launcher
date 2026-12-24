// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using HutaoIslandLauncher.Content;
using HutaoIslandLauncher.Game;
using Snap.Hutao.Remastered.Service.Game.Island;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Net.Http;

namespace HutaoIslandLauncher.Injection;

/// <summary>Starts the game with the module and keeps its options up to date until the game exits.</summary>
internal sealed class IslandLauncher
{
    // The module opens the mapping by this name.
    public const string EnvironmentName = "4F3E8543-40F7-4808-82DC-21E48A6037A7";
    private const int EnvironmentSize = 1024;
    private const int MaxBadStateCount = 10;

    private readonly LauncherSettings settings;
    private readonly IProgress<string> status;

    public IslandLauncher(LauncherSettings settings, IProgress<string> status)
    {
        this.settings = settings;
        this.status = status;
    }

    public async Task LaunchAsync(GameInstallation game, ContentStore store)
    {
        if (GameLocator.IsGameRunning())
        {
            throw new LauncherException("游戏已在运行，请先退出游戏。");
        }

        if (GameLocator.IsRunning(FullTrustSession.ProcessName))
        {
            throw new LauncherException("另一个注入助手（Snap.Hutao.Remastered.FullTrust.exe）仍在运行。请等待它完成；如果长时间未退出，请在任务管理器中结束它。");
        }

        using MemoryMappedFile file = MemoryMappedFile.CreateOrOpen(EnvironmentName, EnvironmentSize);
        using MemoryMappedViewAccessor accessor = file.CreateViewAccessor();
        nint environment = accessor.SafeMemoryMappedViewHandle.DangerousGetHandle();
        unsafe
        {
            // A mapping kept alive by another process still holds the previous session's state.
            new Span<byte>((void*)environment, sizeof(IslandEnvironment)).Clear();
            IslandEnvironmentWriter.Initialize((IslandEnvironment*)environment, settings, game.IsOversea);
        }

        using Process process = StartInjected(game, store);
        status.Report("游戏已启动，修改选项会实时生效");
        await MonitorAsync(process, environment).ConfigureAwait(false);
    }

    /// <summary>Reconnects to a game that was started with the module before this launcher was closed.</summary>
    /// <returns>False when there is no such game.</returns>
    public async Task<bool> TryResumeAsync(string executablePath)
    {
        Process? process = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(executablePath)).FirstOrDefault();
        if (process is null)
        {
            return false;
        }

        using (process)
        {
            MemoryMappedFile file;
            try
            {
                file = MemoryMappedFile.OpenExisting(EnvironmentName);
            }
            catch (FileNotFoundException)
            {
                return false;
            }

            using (file)
            {
                using MemoryMappedViewAccessor accessor = file.CreateViewAccessor();
                status.Report("已重新连接到游戏，修改选项会实时生效");
                await MonitorAsync(process, accessor.SafeMemoryMappedViewHandle.DangerousGetHandle()).ConfigureAwait(false);
            }
        }

        return true;
    }

    private static void Kill(Process process)
    {
        try
        {
            process.Kill();
        }
        catch (InvalidOperationException)
        {
            // Already exited.
        }
    }

    private Process StartInjected(GameInstallation game, ContentStore store)
    {
        using LaunchContent content = store.Open(game.Version);

        status.Report("正在启动注入助手…");
        using FullTrustSession session = FullTrustSession.Start(content.FullTrustPath);

        status.Report("正在创建游戏进程…");
        Process process = Process.GetProcessById(session.CreateSuspendedGame(game.ExecutablePath, game.Directory, settings.BuildCommandLine()));
        try
        {
            status.Report("正在加载注入模块…");
            session.LoadLibrary(content.IslandPath);
            session.Resume();
            return process;
        }
        catch
        {
            // The game is suspended and has no window: the user could not close it.
            Kill(process);
            process.Dispose();
            throw;
        }
    }

    private async Task MonitorAsync(Process process, nint environment)
    {
        try
        {
            int badStateCount = 0;
            uint verifiedUid = 0;
            using PeriodicTimer timer = new(TimeSpan.FromMilliseconds(500));
            while (await timer.WaitForNextTickAsync().ConfigureAwait(false) && !process.HasExited)
            {
                IslandEnvironmentView view = Update(environment, process.Id);
                if (view.Uid is not 0 && view.Uid != verifiedUid)
                {
                    verifiedUid = view.Uid;
                    await VerifyAccountAsync(view.Uid).ConfigureAwait(false);
                }

                if (view.State is IslandState.None or IslandState.Stopped)
                {
                    if (++badStateCount >= MaxBadStateCount && !process.HasExited)
                    {
                        throw new LauncherException($"注入模块未正常工作（{view.State}，错误 {view.LastError}），游戏已关闭。");
                    }

                    continue;
                }

                badStateCount = 0;
                if (view.State is IslandState.Started && !IsLayoutCompatible(view))
                {
                    throw new LauncherException("注入模块与启动器版本不匹配，游戏已关闭。请更新启动器。");
                }
            }
        }
        catch
        {
            Kill(process);
            throw;
        }
    }

    private async Task VerifyAccountAsync(uint uid)
    {
        string? rejection;
        try
        {
            rejection = await AccountEligibility.GetRejectionAsync(uid, CancellationToken.None).ConfigureAwait(false);
        }
        catch (HttpRequestException)
        {
            status.Report("暂时无法连接账户检查服务，本次检查未完成，游戏将继续运行");
            return;
        }

        if (rejection is not null)
        {
            throw new LauncherException($"账户检查未通过，游戏已关闭：{rejection}");
        }
    }

    private unsafe IslandEnvironmentView Update(nint environment, int processId)
    {
        IslandEnvironment* pointer = (IslandEnvironment*)environment;
        IslandEnvironmentWriter.Update(pointer, settings, processId);
        return pointer->View;
    }

    private static unsafe bool IsLayoutCompatible(IslandEnvironmentView view)
    {
        return view.Size >= sizeof(IslandEnvironment);
    }
}
