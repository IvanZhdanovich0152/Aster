using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Aster.Core.Views.Helpers;

internal static class ButtonClickLogger
{
    public static void Attach(Window window) =>
        window.AddHandler(
            Button.ClickEvent,
            OnButtonClicked,
            RoutingStrategies.Bubble,
            handledEventsToo: true
        );

    private static void OnButtonClicked(object? sender, RoutedEventArgs e)
    {
        if (e.Source is not Button button)
            return;

        string label = GetButtonLabel(button);
        Trace.TraceInformation("Button \"{0}\" clicked.", label);
    }

    private static string GetButtonLabel(Button button)
    {
        if (button.Content is string content && !string.IsNullOrWhiteSpace(content))
            return content.Trim();

        if (ToolTip.GetTip(button) is string toolTip && !string.IsNullOrWhiteSpace(toolTip))
            return toolTip.Trim();

        if (!string.IsNullOrWhiteSpace(button.Name))
            return button.Name;

        return "unnamed";
    }
}
