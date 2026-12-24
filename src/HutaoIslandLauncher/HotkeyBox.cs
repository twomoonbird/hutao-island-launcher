// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HutaoIslandLauncher;

/// <summary>Captures a single key as a Win32 virtual key. Esc, Backspace and Delete clear it.</summary>
public sealed class HotkeyBox : TextBox
{
    public static readonly DependencyProperty VirtualKeyProperty = DependencyProperty.Register(
        nameof(VirtualKey),
        typeof(int),
        typeof(HotkeyBox),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, static (d, _) => ((HotkeyBox)d).UpdateText()));

    public HotkeyBox()
    {
        SetResourceReference(StyleProperty, typeof(TextBox));
        IsReadOnly = true;
        InputMethod.SetIsInputMethodEnabled(this, false);
        UpdateText();
    }

    public int VirtualKey
    {
        get => (int)GetValue(VirtualKeyProperty);
        set => SetValue(VirtualKeyProperty, value);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        Key key = e.Key is Key.System ? e.SystemKey : e.Key;
        if (key is Key.Tab)
        {
            base.OnPreviewKeyDown(e);
            return;
        }

        VirtualKey = key is Key.Escape or Key.Back or Key.Delete ? 0 : KeyInterop.VirtualKeyFromKey(key);
        e.Handled = true;
    }

    private void UpdateText()
    {
        Text = VirtualKey is 0 ? "未设置" : KeyInterop.KeyFromVirtualKey(VirtualKey).ToString();
    }
}
