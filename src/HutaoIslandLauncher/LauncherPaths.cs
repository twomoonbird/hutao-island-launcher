// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using System.IO;

namespace HutaoIslandLauncher;

internal static class LauncherPaths
{
    public static string Root { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HutaoIslandLauncher");

    public static string Content { get; } = Path.Combine(Root, "Content");

    public static string Settings { get; } = Path.Combine(Root, "settings.json");
}
