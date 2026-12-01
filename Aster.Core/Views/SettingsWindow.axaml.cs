using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Aster.Core.ViewModels;
using Aster.Core.Views.Helpers;

namespace Aster.Core.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        DataContext = new SettingsWindowViewModel(AsterSettings.CurrentSettings);
        ButtonClickLogger.Attach(this);
        AddHandler(KeyDownEvent, KeyPressed, RoutingStrategies.Tunnel);
    }

    private void ResetToDefaults(object sender, RoutedEventArgs args)
    {
        if (DataContext is SettingsWindowViewModel viewModel)
        {
            DataContext = null;
            viewModel.ResetToDefault();
            DataContext = viewModel;
        }
    }

    private void CloseWindow(object? sender = null, RoutedEventArgs? args = null) => Close();

    private void SaveAndClose(object? sender = null, RoutedEventArgs? args = null)
    {
        if (DataContext is SettingsWindowViewModel viewModel)
        {
            viewModel.Save(viewModel.ExtractSettings());
            AsterSettings.SaveSettings();
        }

        CloseWindow();
    }

    private void BeginHotkeyCapture(object? sender, RoutedEventArgs e)
    {
        if (
            DataContext is SettingsWindowViewModel viewModel
            && sender is Button { DataContext: HotkeySettingViewModel hotkey } button
        )
        {
            viewModel.BeginHotkeyCapture(hotkey);
            button.Focus();
        }
    }

    private void ResetHotkey(object? sender, RoutedEventArgs e)
    {
        if (
            DataContext is SettingsWindowViewModel viewModel
            && sender is Button { DataContext: HotkeySettingViewModel hotkey }
        )
            viewModel.ResetHotkey(hotkey);
    }

    private void KeyPressed(object? sender, KeyEventArgs e)
    {
        if (DataContext is SettingsWindowViewModel viewModel)
        {
            if (viewModel.CaptureHotkey(e.Key, e.KeyModifiers))
            {
                e.Handled = true;
                return;
            }
        }

        if (e.Key == Key.Escape)
            CloseWindow();

        if (e.Key == Key.Enter)
            SaveAndClose();
    }
}
