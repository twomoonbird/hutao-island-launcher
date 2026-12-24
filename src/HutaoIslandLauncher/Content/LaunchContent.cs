// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using System.IO;

namespace HutaoIslandLauncher.Content;

internal sealed class LaunchContent : IDisposable
{
    private readonly FileStream fullTrust;
    private readonly FileStream island;

    public LaunchContent(FileStream fullTrust, FileStream island)
    {
        this.fullTrust = fullTrust;
        this.island = island;
    }

    public string FullTrustPath { get => fullTrust.Name; }

    public string IslandPath { get => island.Name; }

    public void Dispose()
    {
        fullTrust.Dispose();
        island.Dispose();
    }
}
