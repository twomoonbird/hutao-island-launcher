// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using System.Runtime.InteropServices;

namespace HutaoIslandLauncher;

internal static class PrimaryDisplay
{
    public static int RefreshRate { get; } = Query(116, 60); // VREFRESH

    public static int Width { get; } = Query(118, 1920); // DESKTOPHORZRES

    public static int Height { get; } = Query(117, 1080); // DESKTOPVERTRES

    private static int Query(int index, int fallback)
    {
        nint context = GetDC(0);
        int value = GetDeviceCaps(context, index);
        _ = ReleaseDC(0, context);

        // 0 and 1 stand for the hardware's default refresh rate
        return value > 1 ? value : fallback;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetDC(nint hWnd);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int ReleaseDC(nint hWnd, nint hDC);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    private static extern int GetDeviceCaps(nint hdc, int index);
}
