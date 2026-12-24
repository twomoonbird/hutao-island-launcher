// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using System.IO;

namespace HutaoIslandLauncher.Content;

/// <summary>
/// The launcher's own copy of the signed injection binaries. The upstream content repository
/// requires authentication, so files are imported from a Snap Hutao installation or a folder.
/// </summary>
internal sealed class ContentStore
{
    private const string FullTrustFileName = "Snap.Hutao.Remastered.FullTrust.exe";
    private const string IslandFilePattern = "Snap.Hutao.Remastered.UnlockerIsland_*.dll";

    private readonly string directory;

    public ContentStore(string directory)
    {
        this.directory = directory;
    }

    public static string IslandFileName(Version gameVersion)
    {
        return $"Snap.Hutao.Remastered.UnlockerIsland_{gameVersion}.dll";
    }

    /// <summary>Folders where an installed Snap Hutao keeps its content repository.</summary>
    public static IEnumerable<string> EnumerateInstalledSources()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string unpackagedRoot = Path.Combine(localAppData, "SnapHutaoRemastered");

        List<string> roots = [];
        if (ReadConfiguredDataDirectory(Path.Combine(unpackagedRoot, "settings.json")) is { } configured)
        {
            roots.Add(configured);
        }

        roots.Add(unpackagedRoot);
        roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Hutao"));

        string packages = Path.Combine(localAppData, "Packages");
        if (Directory.Exists(packages))
        {
            roots.AddRange(Directory.EnumerateDirectories(packages, "*Hutao*").Select(static package => Path.Combine(package, "LocalState", "Hutao")));
        }

        return roots
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(static root => Path.Combine(root, "Repository", "Snap.ContentDelivery"))
            .Where(Directory.Exists);
    }

    /// <summary>Copies newer, correctly signed binaries into the store.</summary>
    /// <returns>The number of files copied.</returns>
    public int Import(string source)
    {
        Directory.CreateDirectory(directory);

        int count = 0;
        foreach (string file in Directory.EnumerateFiles(source, IslandFilePattern).Append(Path.Combine(source, FullTrustFileName)))
        {
            string target = Path.Combine(directory, Path.GetFileName(file));
            if (!File.Exists(file) || (File.Exists(target) && File.GetLastWriteTimeUtc(target) >= File.GetLastWriteTimeUtc(file)))
            {
                continue;
            }

            string temporary = $"{target}.tmp";
            try
            {
                File.Copy(file, temporary, true);
                using (FileStream stream = OpenShared(temporary))
                {
                    if (!SignatureVerifier.IsTrusted(stream))
                    {
                        continue;
                    }
                }

                File.Move(temporary, target, true);
                count++;
            }
            finally
            {
                File.Delete(temporary);
            }
        }

        return count;
    }

    public bool Supports(Version gameVersion)
    {
        return File.Exists(Path.Combine(directory, FullTrustFileName)) && File.Exists(Path.Combine(directory, IslandFileName(gameVersion)));
    }

    /// <summary>
    /// Opens the two binaries for a launch. The returned handles deny writes and deletion, so the
    /// verified files are the ones that get executed for as long as the result is not disposed.
    /// </summary>
    public LaunchContent Open(Version gameVersion)
    {
        if (!Supports(gameVersion))
        {
            throw new LauncherException($"没有适配游戏 {gameVersion} 的注入模块。请先在胡桃工具箱中完成一次注入启动，或点击「导入模块」选择包含模块文件的文件夹。");
        }

        FileStream fullTrust = OpenVerified(FullTrustFileName);
        try
        {
            return new(fullTrust, OpenVerified(IslandFileName(gameVersion)));
        }
        catch
        {
            fullTrust.Dispose();
            throw;
        }
    }

    private static FileStream OpenShared(string path)
    {
        return new(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    private static string? ReadConfiguredDataDirectory(string settingsPath)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(settingsPath));
            return document.RootElement.TryGetProperty("Snap::Hutao::Application::DataFolderPath", out JsonElement value)
                && value.ValueKind is JsonValueKind.String
                && value.GetString() is { Length: > 0 } path
                && Path.IsPathFullyQualified(path)
                ? path
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Snap Hutao is not installed unpackaged; the default locations are still searched.
            return null;
        }
    }

    private FileStream OpenVerified(string fileName)
    {
        FileStream stream = OpenShared(Path.Combine(directory, fileName));
        if (SignatureVerifier.IsTrusted(stream))
        {
            return stream;
        }

        stream.Dispose();
        throw new LauncherException($"{fileName} 的数字签名无效，已拒绝加载。请删除 {directory} 后重新导入。");
    }
}
