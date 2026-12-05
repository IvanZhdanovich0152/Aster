using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text;
using Avalonia.Input;
using ReactiveUI;
using Aster.Core.Models;

namespace Aster.Core.ViewModels;

[SuppressMessage("ReSharper", "MemberCanBeMadeStatic.Global")]
public sealed class SettingsWindowViewModel : ReactiveObject
{
    private static readonly char[] InvalidPathChars = Path.GetInvalidPathChars();
    private static readonly char[] InvalidFileNameChars = Path.GetInvalidFileNameChars();

    public bool IsWindows { get; } = OperatingSystem.IsWindows();

    public ObservableCollection<HotkeySettingViewModel> Hotkeys { get; } = [];

    public string HotkeyStatusMessage
    {
        get => _hotkeyStatusMessage;
        private set
        {
            this.RaiseAndSetIfChanged(ref _hotkeyStatusMessage, value);
            this.RaisePropertyChanged(nameof(HasHotkeyStatusMessage));
        }
    }
    private string _hotkeyStatusMessage = string.Empty;

    public bool HasHotkeyStatusMessage => !string.IsNullOrEmpty(HotkeyStatusMessage);

    private HotkeySettingViewModel? _capturingHotkey;

    public string NewImageName
    {
        get => _newImageName;
        set =>
            this.RaiseAndSetIfChanged(
                ref _newImageName,
                SanitizeInput(value, InvalidFileNameChars)
            );
    }
    private string _newImageName = string.Empty;

    public string NewTextFileName
    {
        get => _newTextFileName;
        set =>
            this.RaiseAndSetIfChanged(
                ref _newTextFileName,
                SanitizeInput(value, InvalidFileNameChars)
            );
    }
    private string _newTextFileName = string.Empty;

    public string NewFileName
    {
        get => _newFileName;
        set =>
            this.RaiseAndSetIfChanged(ref _newFileName, SanitizeInput(value, InvalidFileNameChars));
    }
    private string _newFileName = string.Empty;

    public string NewDirectoryName
    {
        get => _newDirectoryName;
        set =>
            this.RaiseAndSetIfChanged(
                ref _newDirectoryName,
                SanitizeInput(value, InvalidFileNameChars)
            );
    }
    private string _newDirectoryName = string.Empty;

    public string NotepadApp
    {
        get => _notepadApp;
        set => this.RaiseAndSetIfChanged(ref _notepadApp, SanitizeInput(value, InvalidPathChars));
    }
    private string _notepadApp = string.Empty;

    public string NotepadAppArgs
    {
        get => _notepadAppArgs;
        set => this.RaiseAndSetIfChanged(ref _notepadAppArgs, value);
    }
    private string _notepadAppArgs = string.Empty;

    public string Terminal
    {
        get => _terminal;
        set => this.RaiseAndSetIfChanged(ref _terminal, SanitizeInput(value, InvalidPathChars));
    }
    private string _terminal = string.Empty;

    public string TerminalArgs
    {
        get => _terminalArgs;
        set => this.RaiseAndSetIfChanged(ref _terminalArgs, value);
    }
    private string _terminalArgs = string.Empty;

    public bool OpenInLastLocation
    {
        get => _openInLastLocation;
        set => this.RaiseAndSetIfChanged(ref _openInLastLocation, value);
    }
    private bool _openInLastLocation;

    public string OpenIn
    {
        get => _openIn;
        set => this.RaiseAndSetIfChanged(ref _openIn, SanitizeInput(value, InvalidPathChars));
    }
    private string _openIn = string.Empty;

    public string ThemeMode { get; set; } = nameof(AppThemeMode.System);

    public IEnumerable<string> ThemeModeOptions { get; } =
        Enum.GetNames<AppThemeMode>();

    public string DisplayMode { get; set; } = nameof(global::Aster.Core.DisplayMode.ListView);

    public IEnumerable<string> DisplayModeOptions { get; } =
        Enum.GetValues<DisplayMode>().Select(option => option.ToString());

    public string DefaultSort { get; set; } = nameof(global::Aster.Core.SortBy.Name);

    public IEnumerable<string> SortOptions { get; } =
        Enum.GetValues<SortBy>().Select(option => option.ToString());

    public int? FileSizeUnitLimit { get; set; }

    public int FileSizeUnitLimitLowerBound => AsterSettings.FileSizeUnitLimitLowerBound;

    public int FileSizeUnitLimitUpperBound => AsterSettings.FileSizeUnitLimitUpperBound;

    public bool SortReversed { get; set; }

    public bool ShowSpecialFolders { get; set; }

    public bool ShowProtectedFiles { get; set; }

    public bool ShowHiddenFiles { get; set; }

    public bool TreatDotFilesAsHidden { get; set; }

    public bool ShowUndoRedoErrorDialogs { get; set; }

    public bool AutomaticRefresh { get; set; }

    public int? AutomaticRefreshInterval { get; set; }

    public int AutomaticRefreshIntervalLowerBound =>
        AsterSettings.AutomaticRefreshIntervalLowerBound;

    public int AutomaticRefreshIntervalUpperBound =>
        AsterSettings.AutomaticRefreshIntervalUpperBound;

    public int? SynchronizerPollingInterval { get; set; }

    public int SynchronizerPollingIntervalLowerBound =>
        AsterSettings.SynchronizerPollingIntervalLowerBound;

    public int SynchronizerPollingIntervalUpperBound =>
        AsterSettings.SynchronizerPollingIntervalUpperBound;

    public SettingsWindowViewModel(SettingsRecord settings) => SetValues(settings);

    public SettingsWindowViewModel() => SetValues(AsterSettings.CurrentSettings);

    private void SetValues(SettingsRecord settings)
    {
        NewImageName = settings.newImageName;
        NewTextFileName = settings.newTextFileName;
        NewFileName = settings.newFileName;
        NewDirectoryName = settings.newDirectoryName;
        NotepadApp = settings.notepadApp;
        NotepadAppArgs = settings.notepadAppArgs;
        Terminal = settings.terminal;
        TerminalArgs = settings.terminalArgs;
        OpenInLastLocation = settings.openInLastLocation;
        OpenIn = settings.openIn;
        ThemeMode =
            settings.themeMode
            ?? (settings.useDarkMode ? nameof(AppThemeMode.Dark) : nameof(AppThemeMode.Light));
        DisplayMode = settings.displayMode;
        DefaultSort = settings.defaultSort;
        FileSizeUnitLimit = settings.fileSizeUnitLimit;
        SortReversed = settings.sortReversed;
        ShowSpecialFolders = settings.showSpecialFolders;
        ShowProtectedFiles = settings.showProtectedFiles;
        ShowHiddenFiles = settings.showHiddenFiles;
        TreatDotFilesAsHidden = settings.treatDotFilesAsHidden;
        ShowUndoRedoErrorDialogs = settings.showUndoRedoErrorDialogs;
        AutomaticRefresh = settings.automaticRefresh;
        AutomaticRefreshInterval = settings.automaticRefreshInterval;
        SynchronizerPollingInterval = settings.synchronizerPollingInterval;

        _capturingHotkey = null;
        HotkeyStatusMessage = string.Empty;
        Hotkeys.Clear();
        Dictionary<string, string> hotkeys = HotkeyCatalog.Normalize(settings.hotkeys);
        foreach (HotkeyDefinition definition in HotkeyCatalog.Definitions)
            Hotkeys.Add(
                new HotkeySettingViewModel(
                    definition,
                    hotkeys[definition.Action.ToString()]
                )
            );
    }

    public SettingsRecord ExtractSettings() =>
        new()
        {
            newImageName = NewImageName.Trim(),
            newTextFileName = NewTextFileName.Trim(),
            newFileName = NewFileName.Trim(),
            newDirectoryName = NewDirectoryName.Trim(),
            notepadApp = NotepadApp.Trim(),
            notepadAppArgs = NotepadAppArgs.Trim(),
            terminal = Terminal.Trim(),
            terminalArgs = TerminalArgs.Trim(),
            openInLastLocation = OpenInLastLocation,
            openIn = OpenIn.Trim(),
            useDarkMode = ThemeMode == nameof(AppThemeMode.Dark),
            themeMode = ThemeMode,
            displayMode = DisplayMode,
            defaultSort = DefaultSort,
            fileSizeUnitLimit = FileSizeUnitLimit ?? FileSizeUnitLimitLowerBound,
            sortReversed = SortReversed,
            showSpecialFolders = ShowSpecialFolders,
            showProtectedFiles = ShowProtectedFiles,
            showHiddenFiles = ShowHiddenFiles,
            treatDotFilesAsHidden = TreatDotFilesAsHidden,
            showUndoRedoErrorDialogs = ShowUndoRedoErrorDialogs,
            automaticRefresh = AutomaticRefresh,
            automaticRefreshInterval =
                AutomaticRefreshInterval ?? AutomaticRefreshIntervalLowerBound,
            synchronizerPollingInterval =
                SynchronizerPollingInterval ?? SynchronizerPollingIntervalLowerBound,
            quickAccess = AsterSettings.QuickAccess,
            hotkeys = Hotkeys.ToDictionary(
                item => item.Action.ToString(),
                item => item.Gesture,
                StringComparer.Ordinal
            ),
        };

    public void Save(SettingsRecord settings) => AsterSettings.ImportSettings(settings);

    public void ResetToDefault() => SetValues(AsterSettings.DefaultSettings);

    public void BeginHotkeyCapture(HotkeySettingViewModel hotkey)
    {
        if (_capturingHotkey is not null)
            _capturingHotkey.IsCapturing = false;

        _capturingHotkey = hotkey;
        hotkey.IsCapturing = true;
        HotkeyStatusMessage = "Press a key combination. Escape cancels.";
    }

    public void ResetHotkey(HotkeySettingViewModel hotkey)
    {
        string defaultGesture = hotkey.DefaultGesture;
        HotkeySettingViewModel? conflict = Hotkeys.FirstOrDefault(item =>
            item != hotkey && item.Gesture == defaultGesture
        );
        if (conflict is not null)
        {
            HotkeyStatusMessage =
                $"Cannot restore {defaultGesture}: it is currently assigned to {conflict.Description}.";
            return;
        }

        CancelHotkeyCapture();
        hotkey.Gesture = defaultGesture;
        HotkeyStatusMessage = string.Empty;
    }

    public bool CaptureHotkey(Key key, KeyModifiers modifiers)
    {
        if (_capturingHotkey is not { } hotkey)
            return false;

        if (key == Key.Escape)
        {
            CancelHotkeyCapture();
            HotkeyStatusMessage = string.Empty;
            return true;
        }

        if (IsModifierKey(key))
            return true;

        if (key == Key.Enter || key == Key.None)
        {
            HotkeyStatusMessage = "Enter and Escape are reserved for dialog controls.";
            return true;
        }

        string gesture = HotkeyCatalog.FormatGesture(new KeyGesture(key, modifiers));
        HotkeySettingViewModel? conflict = Hotkeys.FirstOrDefault(item =>
            item != hotkey && item.Gesture == gesture
        );
        if (conflict is not null)
        {
            HotkeyStatusMessage = $"{gesture} is already assigned to {conflict.Description}.";
            return true;
        }

        hotkey.Gesture = gesture;
        CancelHotkeyCapture();
        HotkeyStatusMessage = string.Empty;
        return true;
    }

    private void CancelHotkeyCapture()
    {
        if (_capturingHotkey is not null)
            _capturingHotkey.IsCapturing = false;
        _capturingHotkey = null;
    }

    private static bool IsModifierKey(Key key) =>
        key is Key.LeftCtrl
            or Key.RightCtrl
            or Key.LeftShift
            or Key.RightShift
            or Key.LeftAlt
            or Key.RightAlt
            or Key.LWin
            or Key.RWin;

    private static string SanitizeInput(string input, char[] invalidChars)
    {
        if (string.IsNullOrWhiteSpace(input))
            return input;

        StringBuilder sb = new(input.Length);
        foreach (char c in input.Where(ch => !invalidChars.Contains(ch)))
            sb.Append(c);

        return sb.ToString();
    }
}
