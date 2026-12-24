// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using Snap.Hutao.Remastered.Service.Game.Island;
using System.Runtime.InteropServices;

namespace HutaoIslandLauncher.Injection;

internal static unsafe class IslandEnvironmentWriter
{
    /// <summary>Writes the values the module reads only once, followed by the live options.</summary>
    public static void Initialize(IslandEnvironment* environment, LauncherSettings settings, bool isOversea)
    {
        environment->IsOversea = isOversea;
        environment->UsingTouchScreen = settings.UsingTouchScreen;
        Update(environment, settings, 0);
    }

    public static void Update(IslandEnvironment* environment, LauncherSettings settings, int gameProcessId)
    {
        environment->ProvideOffsets = false;

        environment->EnableSetFieldOfView = settings.EnableFieldOfView;
        environment->FieldOfView = settings.FieldOfView;
        environment->EnableSetTargetFrameRate = settings.EnableTargetFps;
        environment->TargetFrameRate = IslandFrameRate.SelectTarget(
            settings.EnableTargetFps,
            settings.TargetFps,
            settings.EnableBackgroundFps,
            settings.BackgroundFps,
            gameProcessId,
            GetForegroundProcessId());

        environment->DisableFog = settings.DisableFog;
        environment->DisablePlayerPerspective = settings.DisablePlayerPerspective;
        environment->DisablePlayerDiveMosaic = settings.DisablePlayerDiveMosaic;
        environment->HideGrass = settings.HideGrass;
        environment->DisableEventCameraMove = settings.DisableEventCameraMove;
        environment->DisableShowDamageText = settings.DisableShowDamageText;

        environment->HideQuestBanner = settings.HideQuestBanner;
        environment->RemoveOpenTeamProgress = settings.RemoveOpenTeamProgress;
        environment->EnableInLevelClockPageSpeedUp = settings.EnableInLevelClockPageSpeedUp;
        environment->GamepadHotSwitchEnabled = settings.GamepadHotSwitch;
        environment->RedirectCatherine = settings.RedirectCatherine;
        environment->RedirectCombineEntry = settings.RedirectCombineEntry;
        environment->CombineHotkey = settings.CombineHotkey;
        environment->WeakMapCheck = settings.WeakMapCheck;
        environment->LegacyPaimonMenu = settings.LegacyPaimonMenu;
        environment->DisplayPaimon = settings.DisplayPaimon;
        environment->DebugMode = settings.DebugMode;

        // The application offers these two only to signed-in developers.
        environment->HidePlayerInfo = false;
        environment->FastSkipTalk = false;

        environment->ResinListItemId000106Allowed = settings.AllowOriginalResin;
        environment->ResinListItemId000201Allowed = settings.AllowPrimogem;
        environment->ResinListItemId107009Allowed = settings.AllowFragileResin;
        environment->ResinListItemId107012Allowed = settings.AllowTransientResin;
        environment->ResinListItemId220007Allowed = settings.AllowCondensedResin;
    }

    private static uint GetForegroundProcessId()
    {
        nint window = GetForegroundWindow();
        uint processId = 0;
        return window is not 0 && GetWindowThreadProcessId(window, &processId) is not 0 ? processId : 0;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint GetWindowThreadProcessId(nint hWnd, uint* lpdwProcessId);
}
