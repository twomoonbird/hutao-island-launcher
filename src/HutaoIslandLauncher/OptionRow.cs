// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using System.Windows;
using System.Windows.Controls;

namespace HutaoIslandLauncher;

/// <summary>One settings line: header and description on the left, an editor on the right.</summary>
public sealed class OptionRow : HeaderedContentControl
{
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description), typeof(string), typeof(OptionRow), new(null));

    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }
}
