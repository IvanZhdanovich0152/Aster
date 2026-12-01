using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Aster.Core.Views.Helpers;

namespace Aster.Core.Views;

public partial class PropertiesWindow : Window
{
    public PropertiesWindow()
    {
        InitializeComponent();
        ButtonClickLogger.Attach(this);
    }

    private void CloseWindow(object sender, RoutedEventArgs args) => Close();

    private void KeyPressed(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Escape)
            Close();
    }
}
