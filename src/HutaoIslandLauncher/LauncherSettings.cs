// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using CommunityToolkit.Mvvm.ComponentModel;
using System.IO;

namespace HutaoIslandLauncher;

/// <summary>User options. Defaults match the application's LaunchOptions.</summary>
public sealed partial class LauncherSettings : ObservableObject
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    [ObservableProperty]
    public partial string GamePath { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool AutoStartBetterGi { get; set; }

    [ObservableProperty]
    public partial string BetterGiPath { get; set; } = string.Empty;

    // Command line
    [ObservableProperty]
    public partial bool UseWindowArguments { get; set; }

    [ObservableProperty]
    public partial bool IsFullScreen { get; set; } = true;

    [ObservableProperty]
    public partial bool IsBorderless { get; set; }

    public int ScreenWidth { get; set => SetProperty(ref field, Math.Clamp(value, 1, 16384)); } = PrimaryDisplay.Width;

    public int ScreenHeight { get; set => SetProperty(ref field, Math.Clamp(value, 1, 16384)); } = PrimaryDisplay.Height;

    [ObservableProperty]
    public partial string ExtraArguments { get; set; } = string.Empty;

    // Rendering
    [ObservableProperty]
    public partial bool EnableTargetFps { get; set; } = true;

    public int TargetFps { get; set => SetProperty(ref field, Math.Clamp(value, 1, 2000)); } = PrimaryDisplay.RefreshRate;

    [ObservableProperty]
    public partial bool EnableBackgroundFps { get; set; }

    public int BackgroundFps { get; set => SetProperty(ref field, Math.Clamp(value, 1, 2000)); } = 3;

    [ObservableProperty]
    public partial bool EnableFieldOfView { get; set; } = true;

    public float FieldOfView { get; set => SetProperty(ref field, float.IsFinite(value) ? Math.Clamp(value, 1f, 100f) : 45f); } = 45f;

    [ObservableProperty]
    public partial bool DisableFog { get; set; }

    [ObservableProperty]
    public partial bool DisablePlayerPerspective { get; set; } = true;

    [ObservableProperty]
    public partial bool DisablePlayerDiveMosaic { get; set; }

    [ObservableProperty]
    public partial bool HideGrass { get; set; }

    [ObservableProperty]
    public partial bool DisableEventCameraMove { get; set; }

    [ObservableProperty]
    public partial bool DisableShowDamageText { get; set; }

    // Behavior
    [ObservableProperty]
    public partial bool HideQuestBanner { get; set; }

    [ObservableProperty]
    public partial bool RemoveOpenTeamProgress { get; set; }

    [ObservableProperty]
    public partial bool EnableInLevelClockPageSpeedUp { get; set; }

    [ObservableProperty]
    public partial bool UsingTouchScreen { get; set; }

    [ObservableProperty]
    public partial bool GamepadHotSwitch { get; set; }

    [ObservableProperty]
    public partial bool RedirectCatherine { get; set; }

    [ObservableProperty]
    public partial bool RedirectCombineEntry { get; set; }

    /// <summary>Gets or sets the Win32 virtual key that opens the crafting bench, 0 when unset.</summary>
    [ObservableProperty]
    public partial int CombineHotkey { get; set; }

    [ObservableProperty]
    public partial bool WeakMapCheck { get; set; }

    [ObservableProperty]
    public partial bool LegacyPaimonMenu { get; set; }

    [ObservableProperty]
    public partial bool DisplayPaimon { get; set; }

    [ObservableProperty]
    public partial bool DebugMode { get; set; }

    // Domain rewards
    [ObservableProperty]
    public partial bool AllowOriginalResin { get; set; } = true;

    [ObservableProperty]
    public partial bool AllowPrimogem { get; set; } = true;

    [ObservableProperty]
    public partial bool AllowFragileResin { get; set; } = true;

    [ObservableProperty]
    public partial bool AllowTransientResin { get; set; } = true;

    [ObservableProperty]
    public partial bool AllowCondensedResin { get; set; } = true;

    public static LauncherSettings Load(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllBytes(path), Options) ?? new();
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return new();
        }
        catch (JsonException)
        {
            // Keep the unreadable file for the user instead of overwriting it on the next save.
            File.Move(path, $"{path}.bad", true);
            return new();
        }
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = $"{path}.tmp";
        File.WriteAllBytes(temporary, JsonSerializer.SerializeToUtf8Bytes(this, Options));
        File.Move(temporary, path, true);
    }

    public string BuildCommandLine()
    {
        List<string> arguments = [];
        if (UseWindowArguments)
        {
            if (IsBorderless)
            {
                arguments.Add("-popupwindow");
            }

            arguments.Add($"-screen-fullscreen {(IsFullScreen ? 1 : 0)}");
            arguments.Add($"-screen-width {ScreenWidth}");
            arguments.Add($"-screen-height {ScreenHeight}");
        }

        if (!string.IsNullOrWhiteSpace(ExtraArguments))
        {
            arguments.Add(ExtraArguments.Trim());
        }

        return string.Join(' ', arguments);
    }
}
