// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using Snap.Hutao.Remastered.Service.Game;
using System.IO;

namespace HutaoIslandLauncher.Game;

internal sealed record GameInstallation(string ExecutablePath, bool IsOversea, Version Version)
{
    public string Directory { get => Path.GetDirectoryName(ExecutablePath)!; }

    public static GameInstallation Read(string executablePath)
    {
        if (!File.Exists(executablePath))
        {
            throw new LauncherException("找不到游戏程序，请重新选择游戏路径。");
        }

        bool isOversea = Path.GetFileName(executablePath).ToUpperInvariant() switch
        {
            GameConstants.GenshinImpactFileNameUpper => true,
            GameConstants.YuanShenFileNameUpper => false,
            _ => throw new LauncherException("请选择 YuanShen.exe 或 GenshinImpact.exe。"),
        };

        string directory = Path.GetDirectoryName(executablePath)!;
        string dataName = isOversea ? GameConstants.GenshinImpactData : GameConstants.YuanShenData;

        // The two sources disagree while an update is incomplete. The module only works with the
        // exact game build, so a conflict or a malformed file is an error rather than a guess.
        Version? config = ReadVersion(Path.Combine(directory, GameConstants.ConfigFileName), ReadConfigVersion);
        Version? script = ReadVersion(Path.Combine(directory, dataName, "Persistent", "ScriptVersion"), static text => text);
        if (config is not null && script is not null && Normalize(config) != Normalize(script))
        {
            throw new LauncherException($"游戏版本来源不一致（config.ini 为 {config}，ScriptVersion 为 {script}），请先用官方启动器更新或校验游戏。");
        }

        return new(executablePath, isOversea, config ?? script ?? throw new LauncherException("无法读取游戏版本，请先用官方启动器校验游戏。"));
    }

    private static Version? ReadVersion(string path, Func<string, string?> select)
    {
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new LauncherException($"无法读取 {path}：{ex.Message}", ex);
        }

        return Version.TryParse(select(text)?.Trim(), out Version? version)
            ? version
            : throw new LauncherException($"{path} 中的游戏版本无效，请先用官方启动器校验游戏。");
    }

    private static string? ReadConfigVersion(string text)
    {
        foreach (string line in text.Split('\n'))
        {
            int separator = line.IndexOf('=');
            if (separator > 0 && line.AsSpan(0, separator).Trim().Equals(GameConstants.GameVersion, StringComparison.OrdinalIgnoreCase))
            {
                return line[(separator + 1)..];
            }
        }

        return null;
    }

    private static Version Normalize(Version version)
    {
        return new(version.Major, version.Minor, Math.Max(version.Build, 0), Math.Max(version.Revision, 0));
    }
}
