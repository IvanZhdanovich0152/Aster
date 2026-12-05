using ReactiveUI;
using Aster.Core.Models;

namespace Aster.Core.ViewModels;

public sealed class HotkeySettingViewModel : ReactiveObject
{
    public HotkeyAction Action { get; }

    public string Description { get; }

    public string DefaultGesture { get; }

    public string Gesture
    {
        get => _gesture;
        set
        {
            this.RaiseAndSetIfChanged(ref _gesture, value);
            this.RaisePropertyChanged(nameof(DisplayGesture));
        }
    }
    private string _gesture;

    public bool IsCapturing
    {
        get => _isCapturing;
        set
        {
            this.RaiseAndSetIfChanged(ref _isCapturing, value);
            this.RaisePropertyChanged(nameof(DisplayGesture));
        }
    }
    private bool _isCapturing;

    public string DisplayGesture => IsCapturing ? "Press a shortcut..." : Gesture;

    public HotkeySettingViewModel(HotkeyDefinition definition, string gesture)
    {
        Action = definition.Action;
        Description = definition.Description;
        DefaultGesture = HotkeyCatalog.FormatGesture(definition.DefaultGesture);
        _gesture = gesture;
    }
}
