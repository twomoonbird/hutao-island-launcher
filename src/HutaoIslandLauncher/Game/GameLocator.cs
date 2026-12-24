// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using Microsoft.Win32;
using Snap.Hutao.Remastered.Service.Game;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace HutaoIslandLauncher.Game;

internal static partial class GameLocator
{
    [GeneratedRegex(@".:(?:\\|/).+(?:GenshinImpact|YuanShen)(?=_Data)", RegexOptions.IgnoreCase)]
    private static partial Regex WarmupFileLine { get; }

    public static string? Locate()
    {
        return EnumerateOfficialLauncher(@"Software\miHoYo\HYP", GameConstants.YuanShenFileName)
            .Concat(EnumerateOfficialLauncher(@"Software\Cognosphere\HYP", GameConstants.GenshinImpactFileName))
            .Concat(EnumerateUnityLogs())
            .FirstOrDefault(File.Exists);
    }

    public static bool IsGameRunning()
    {
        return IsRunning(GameConstants.YuanShenProcessName) || IsRunning(GameConstants.GenshinImpactProcessName);
    }

    public static bool IsRunning(string processName)
    {
        Process[] processes = Process.GetProcessesByName(processName);
        foreach (Process process in processes)
        {
            process.Dispose();
        }

        return processes.Length > 0;
    }

    private static IEnumerable<string> EnumerateOfficialLauncher(string root, string fileName)
    {
        using RegistryKey? rootKey = Registry.CurrentUser.OpenSubKey(root);
        foreach (string version in rootKey?.GetSubKeyNames() ?? [])
        {
            using RegistryKey? versionKey = rootKey!.OpenSubKey(version);
            foreach (string game in versionKey?.GetSubKeyNames().Where(static name => name.StartsWith("hk4e_", StringComparison.OrdinalIgnoreCase)) ?? [])
            {
                using RegistryKey? gameKey = versionKey!.OpenSubKey(game);
                if (gameKey?.GetValue("GameInstallPath") is string { Length: > 0 } path)
                {
                    yield return Path.Combine(path, fileName);
                }
            }
        }
    }

    private static IEnumerable<string> EnumerateUnityLogs()
    {
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (string product in (string[])["原神", "Genshin Impact"])
        {
            string log = Path.Combine(profile, @"AppData\LocalLow\miHoYo", product, "output_log.txt");
            string content;
            try
            {
                using FileStream stream = new(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using StreamReader reader = new(stream);
                content = reader.ReadToEnd();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            if (WarmupFileLine.Match(content) is { Success: true } match)
            {
                yield return Path.GetFullPath($"{match.Value}.exe");
            }
        }
    }
}
