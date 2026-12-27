// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using System.Diagnostics;
using System.IO;

namespace HutaoIslandLauncher.Game;

internal static class BetterGiLauncher
{
    public static async Task StartAsync(int gameId, string path, IProgress<string> status, CancellationToken token)
    {
        try
        {
            // Own a separate Process so refreshing the window never races the monitor's handle.
            using Process game = Process.GetProcessById(gameId);
            Stopwatch elapsed = Stopwatch.StartNew();
            while (!token.IsCancellationRequested && !game.HasExited)
            {
                if (elapsed.Elapsed >= TimeSpan.FromMinutes(2))
                {
                    status.Report("等待游戏主窗口超时，未启动 BetterGI。");
                    return;
                }

                game.Refresh();
                if (game.MainWindowHandle != 0)
                {
                    ProcessStartInfo startInfo = CreateStartInfo(path);
                    if (!token.IsCancellationRequested && !game.HasExited)
                    {
                        Process.Start(startInfo)?.Dispose();
                    }

                    return;
                }

                await Task.Delay(500, token).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested)
            {
                status.Report($"BetterGI 启动失败：{ex.Message}");
            }
        }
    }

    private static ProcessStartInfo CreateStartInfo(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return new("bettergi://start") { UseShellExecute = true };
        }

        if (!Path.IsPathFullyQualified(path) || !string.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase)
            || !File.Exists(path))
        {
            throw new LauncherException("请选择有效的 BetterGI 程序（.exe）或清空路径以使用系统协议。");
        }

        string fullPath = Path.GetFullPath(path);
        return new(fullPath) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(fullPath)! };
    }
}
