// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

namespace HutaoIslandLauncher;

/// <summary>A failure whose message is written for the user.</summary>
internal sealed class LauncherException : Exception
{
    public LauncherException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
