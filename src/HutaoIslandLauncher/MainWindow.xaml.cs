// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HutaoIslandLauncher;

public partial class MainWindow : Window
{
    private readonly MainViewModel viewModel = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = viewModel;
        Loaded += async (_, _) => await viewModel.ResumeAsync();
        Closing += (_, _) =>
        {
            CommitFocusedEditor();
            viewModel.Save();
        };
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key is Key.Enter)
        {
            CommitFocusedEditor();
        }
    }

    // Text boxes write back when they lose focus, which Enter and closing the window do not cause.
    private static void CommitFocusedEditor()
    {
        if (Keyboard.FocusedElement is TextBox and not HotkeyBox)
        {
            (Keyboard.FocusedElement as TextBox)?.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        }
    }
}
