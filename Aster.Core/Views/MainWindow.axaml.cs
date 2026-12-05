using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml.Templates;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Aster.Core.Models;
using Aster.Core.ViewModels;
using Aster.Core.Views.Helpers; 
using ICommand = System.Windows.Input.ICommand;

namespace Aster.Core.Views;

public partial class MainWindow : Window
{
    private MainWindowViewModel? _viewModel;

    private readonly Dictionary<Button, KeyGesture?> _buttonHotKeys = new();
    private readonly Dictionary<Button, object?> _buttonToolTips = new();
    private readonly List<KeyBinding> _keyBindings = new();
    private readonly Dictionary<HotkeyAction, Button> _shortcutButtons = new();
    private readonly Dictionary<HotkeyAction, KeyBinding> _shortcutKeyBindings = new();
    private KeyBinding? _backupDeleteKeyBinding;
    private KeyGesture _searchGesture = new(Key.F, KeyModifiers.Control);

    private readonly DataTemplate _iconViewTemplate;
    private readonly DataTemplate _listViewTemplate;
    private readonly DataTemplate _searchViewTemplate;
    private readonly ItemsPanelTemplate _listViewPanel;
    private readonly ItemsPanelTemplate _iconViewPanel;

    private DataTemplate _previousTemplate;
    private ItemsPanelTemplate _previousPanel;

    public MainWindow()
    {
        InitializeComponent();

        if (
            Resources["ListViewTemplate"] is not DataTemplate listViewTemplate
            || Resources["ListViewTemplateLinux"] is not DataTemplate listViewTemplateLinux
            || Resources["IconViewTemplate"] is not DataTemplate iconViewTemplate
            || Resources["SearchViewTemplate"] is not DataTemplate searchViewTemplate
            || Resources["ListViewPanel"] is not ItemsPanelTemplate listViewPanel
            || Resources["IconViewPanel"] is not ItemsPanelTemplate iconViewPanel
        )
            throw new UnreachableException();

        _listViewTemplate = OperatingSystem.IsLinux() ? listViewTemplateLinux : listViewTemplate;
        _iconViewTemplate = iconViewTemplate;
        _searchViewTemplate = searchViewTemplate;
        _listViewPanel = listViewPanel;
        _iconViewPanel = iconViewPanel;

        _previousPanel = listViewPanel;
        _previousTemplate = listViewTemplate;

        ButtonClickLogger.Attach(this);
        AddHandler(KeyDownEvent, TunnelKeyDown, RoutingStrategies.Tunnel);
    }

    private void ViewModelLoaded(object? sender, EventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel && _viewModel is null)
            _viewModel = viewModel;

        ClearFocus();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (DataContext is MainWindowViewModel vm)
        {
            vm.PropertyChanged += OnViewModelPropertyChanged;
            vm.RenameEntryRequested += OnRenameEntryRequested;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_viewModel is null)
            return;

        switch (e.PropertyName)
        {
            case nameof(MainWindowViewModel.Searching) when _viewModel.Searching:
                FileDisplay.ItemTemplate = _searchViewTemplate;
                FileDisplay.ItemsPanel = _listViewPanel;
                FileContentScrollViewer.HorizontalScrollBarVisibility =
                    ScrollBarVisibility.Auto;
                break;

            case nameof(MainWindowViewModel.Searching):
                FileDisplay.ItemTemplate = _previousTemplate;
                FileDisplay.ItemsPanel = _previousPanel;
                SetHorizontalScrolling(_previousTemplate != _iconViewTemplate);
                SearchBox.Text = string.Empty;
                break;

            case nameof(MainWindowViewModel.IsLocal) when _backupDeleteKeyBinding is not null:
                _backupDeleteKeyBinding.Gesture = _viewModel.IsLocal
                    ? new KeyGesture(Key.None)
                    : new KeyGesture(Key.Delete);
                break;
        }
    }


    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        foreach (Button button in this.GetVisualDescendants().OfType<Button>())
        {
            _buttonToolTips[button] = ToolTip.GetTip(button);
            ConstructToolTip(button);
            if (button.HotKey is not null)
                _buttonHotKeys[button] = button.HotKey;
        }

        foreach (Button button in _buttonHotKeys.Keys)
            button.HotKey = null;

        _keyBindings.AddRange(KeyBindings);
        _backupDeleteKeyBinding = _keyBindings.FirstOrDefault(kb => kb.Gesture.Key is Key.None);
        if (_backupDeleteKeyBinding is not null)
            _backupDeleteKeyBinding.Gesture = _viewModel?.IsLocal == false
                ? new KeyGesture(Key.Delete)
                : new KeyGesture(Key.None);

        ConfigureShortcutTargets();
        ApplyShortcutBindings();

        if (AsterSettings.DisplayMode is DisplayMode.IconView)
            IconView();
        else
            ListView();
    }

    private void ConstructToolTip(Button button) =>
        ConstructToolTip(button, button.HotKey);

    private void ConstructToolTip(Button button, KeyGesture? gesture)
    {
        object? tooltip = _buttonToolTips.GetValueOrDefault(button);
        object? content = button.Content;

        switch (tooltip)
        {
            case not null when gesture is not null:
                ToolTip.SetTip(button, $"{tooltip} ({HotkeyCatalog.FormatGesture(gesture)})");
                break;
            case not null:
                ToolTip.SetTip(button, tooltip);
                break;
            case null when content is not null && gesture is not null:
                ToolTip.SetTip(button, $"{content} ({HotkeyCatalog.FormatGesture(gesture)})");
                break;
            case null when gesture is not null:
                ToolTip.SetTip(button, HotkeyCatalog.FormatGesture(gesture));
                break;
        }
    }

    private void ConfigureShortcutTargets()
    {
        _shortcutButtons[HotkeyAction.GoBack] = GoBackButton;
        _shortcutButtons[HotkeyAction.GoForward] = GoForwardButton;
        _shortcutButtons[HotkeyAction.Reload] = ReloadButton;
        _shortcutButtons[HotkeyAction.OpenTerminal] = OpenTerminalButton;
        _shortcutButtons[HotkeyAction.NewFile] = NewFileButton;
        _shortcutButtons[HotkeyAction.NewDirectory] = NewDirectoryButton;
        _shortcutButtons[HotkeyAction.Cut] = CutButton;
        _shortcutButtons[HotkeyAction.Copy] = CopyButton;
        _shortcutButtons[HotkeyAction.Paste] = PasteButton;
        _shortcutButtons[HotkeyAction.Rename] = RenameButton;
        _shortcutButtons[HotkeyAction.MoveToTrash] = DeleteButton;

        _shortcutKeyBindings[HotkeyAction.MoveToTrash] = FindKeyBinding(
            Key.Delete,
            KeyModifiers.None
        );
        _shortcutKeyBindings[HotkeyAction.PermanentlyDelete] = FindKeyBinding(
            Key.Delete,
            KeyModifiers.Shift
        );
        _shortcutKeyBindings[HotkeyAction.Undo] = FindKeyBinding(Key.Z, KeyModifiers.Control);
        _shortcutKeyBindings[HotkeyAction.Redo] = FindKeyBinding(Key.Y, KeyModifiers.Control);
        _shortcutKeyBindings[HotkeyAction.SelectAll] = FindKeyBinding(Key.A, KeyModifiers.Control);
        _shortcutKeyBindings[HotkeyAction.SelectNone] = FindKeyBinding(
            Key.L,
            KeyModifiers.Control | KeyModifiers.Shift
        );
        _shortcutKeyBindings[HotkeyAction.InvertSelection] = FindKeyBinding(
            Key.Multiply,
            KeyModifiers.None
        );
        _shortcutKeyBindings[HotkeyAction.GoUp] = FindKeyBinding(Key.Up, KeyModifiers.Alt);
        _shortcutKeyBindings[HotkeyAction.Preview] = FindKeyBinding(Key.Space, KeyModifiers.None);
    }

    private KeyBinding FindKeyBinding(Key key, KeyModifiers modifiers) =>
        _keyBindings.Single(binding =>
            binding.Gesture.Key == key && binding.Gesture.KeyModifiers == modifiers
        );

    private void ApplyShortcutBindings()
    {
        if (_shortcutButtons.Count == 0 || _shortcutKeyBindings.Count == 0)
            return;

        foreach (HotkeyDefinition definition in HotkeyCatalog.Definitions)
        {
            KeyGesture gesture = HotkeyCatalog.GetGesture(
                AsterSettings.Hotkeys,
                definition.Action
            );

            switch (definition.Target)
            {
                case HotkeyTarget.Button:
                    Button button = _shortcutButtons[definition.Action];
                    KeyGesture? buttonGesture =
                        definition.Action == HotkeyAction.MoveToTrash ? null : gesture;
                    _buttonHotKeys[button] = buttonGesture;
                    button.HotKey =
                        FocusManager?.GetFocusedElement() is TextBox ? null : buttonGesture;
                    ConstructToolTip(button, gesture);
                    break;
                case HotkeyTarget.KeyBinding:
                    _shortcutKeyBindings[definition.Action].Gesture = gesture;
                    break;
                case HotkeyTarget.WindowHandler:
                    _searchGesture = gesture;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
    
    private void GoBackTapped(object? sender, SelectionChangedEventArgs e)
    {
        GoBackButton.ContextFlyout?.Hide();
        GoForwardButton.ContextFlyout?.Hide();
        if (e.AddedItems is [LocationDisplay location])
            ExecuteCommand(_viewModel?.GoBackCommand, location);
    }
    
    private void GoForwardTapped(object? sender, SelectionChangedEventArgs e)
    {
        GoBackButton.ContextFlyout?.Hide();
        GoForwardButton.ContextFlyout?.Hide();
        if (e.AddedItems is [LocationDisplay location])
            ExecuteCommand(_viewModel?.GoForwardCommand, location);
    }

    private void FilesDoubleTapped(object sender, TappedEventArgs e)
    {
        if (sender is ListBox listBox)
        {
            Visual? hitElement = (Visual?)listBox.InputHitTest(e.GetPosition(listBox));
            while (hitElement is not null)
            {
                if (hitElement is CheckBox)
                    return;

                hitElement = hitElement.GetVisualParent();
            }

            if (listBox.SelectedItem is FileSystemEntryViewModel entry)
                ExecuteCommand(_viewModel?.OpenEntryCommand, entry);
            else
                ExecuteCommand(_viewModel?.GoUpCommand);
        }
    }


    private void MoveUpQuickAccess(object sender, RoutedEventArgs e) =>
        ListBoxHelper.MoveUp(QuickAccessListBox, _viewModel!.QuickAccess);
    
    private void MoveDownQuickAccess(object sender, RoutedEventArgs e) =>
        ListBoxHelper.MoveDown(QuickAccessListBox, _viewModel!.QuickAccess);

    private void RemoveFromQuickAccess(object sender, RoutedEventArgs e) =>
        ListBoxHelper.Remove(QuickAccessListBox, _viewModel!.QuickAccess);

    private void FilesTapped(object sender, TappedEventArgs e)
    {
        if (sender is not ListBox listBox)
            return;

        Visual? hitElement = (Visual?)listBox.InputHitTest(e.GetPosition(listBox));
        while (hitElement is not null)
        {
            if (hitElement is ListBoxItem)
                return;

            hitElement = hitElement.GetVisualParent();
        }
        _viewModel?.SelectedFiles.Clear();
        NewNameBar.IsVisible = false;
    }

    private void SideBarEntryClicked(object sender, TappedEventArgs e)
    {
        if (sender is ListBox { SelectedItem: SideBarEntryViewModel entry })
            ExecuteCommand(_viewModel?.OpenSideBarEntryCommand, entry);

        ClearFocus();
    }

    private void MouseButtonPressed(object sender, PointerPressedEventArgs e)
    {
        PointerPointProperties properties = e.GetCurrentPoint(this).Properties;
        if (properties.IsXButton1Pressed)
            ExecuteCommand(_viewModel?.GoBackCommand);

        if (properties.IsXButton2Pressed)
            ExecuteCommand(_viewModel?.GoForwardCommand);
    }

    private void OnRenameClicked(object sender, RoutedEventArgs e)
    {
        if (_viewModel is null)
            return;

        if (
            sender is Control { DataContext: FileSystemEntryViewModel contextEntry }
            && !_viewModel.SelectedFiles.Contains(contextEntry)
        )
        {
            _viewModel.SelectedFiles.Clear();
            _viewModel.SelectedFiles.Add(contextEntry);
        }

        if (_viewModel.SelectedFiles.Count == 1)
        {
            BeginInlineRename(_viewModel.SelectedFiles[0]);
            return;
        }

        if (_viewModel.SelectedFiles.Count < 2)
            return;

        FileSystemEntryViewModel entry = _viewModel.SelectedFiles[^1];
        NewNameBar.IsVisible = true;
        NameInputBox.Focus();
        NameInputBox.Text = entry.Name;
        NameInputBox.SelectionStart = 0;
        NameInputBox.SelectionEnd = entry.FileSystemEntry.NameWoExtension.Length;
    }

    private void OnRenameEntryRequested(FileSystemEntryViewModel entry) =>
        FocusInlineNameEditor(entry);

    private void BeginInlineRename(FileSystemEntryViewModel entry)
    {
        entry.BeginRename();
        FocusInlineNameEditor(entry);
    }

    private void FocusInlineNameEditor(FileSystemEntryViewModel entry)
    {
        FileDisplay.ScrollIntoView(entry);
        Dispatcher.UIThread.Post(
            () =>
            {
                if (!entry.IsRenaming)
                    return;

                TextBox? editor = FileDisplay
                    .GetVisualDescendants()
                    .OfType<TextBox>()
                    .FirstOrDefault(textBox =>
                        ReferenceEquals(textBox.DataContext, entry)
                        && textBox.Classes.Contains("InlineNameEditor")
                    );
                if (editor is null)
                    return;

                editor.Focus();
                editor.SelectionStart = 0;
                editor.SelectionEnd = Math.Min(
                    entry.FileSystemEntry.NameWoExtension.Length,
                    editor.Text?.Length ?? 0
                );
            },
            DispatcherPriority.Loaded
        );
    }

    private void InlineNameEditorLostFocus(object sender, RoutedEventArgs e)
    {
        if (
            sender is not TextBox editor
            || editor.DataContext is not FileSystemEntryViewModel entry
        )
            return;

        Dispatcher.UIThread.Post(() =>
        {
            if (!entry.IsRenaming)
                return;

            for (
                Visual? current = FocusManager?.GetFocusedElement() as Visual;
                current is not null;
                current = current.GetVisualParent()
            )
                if (ReferenceEquals(current, editor))
                    return;

            entry.IsRenaming = false;
        });
    }

    private void InputBarLostFocus(object sender, RoutedEventArgs e) =>
        Dispatcher.UIThread.Post(() =>
        {
            for (
                Visual? current = FocusManager?.GetFocusedElement() as Visual;
                current is not null;
                current = current.GetVisualParent()
            )
                if (ReferenceEquals(current, sender))
                    return;

            NewNameBar.IsVisible = false;
        });

    private void PathBoxLostFocus(object sender, RoutedEventArgs e) =>
        PathBox.Text = _viewModel?.PathBoxText ?? string.Empty;

    private void NameEntered(object? sender = null, RoutedEventArgs? e = null)
    {
        if (NameInputBox.Text is string newName)
        {
            ExecuteCommand(_viewModel?.RenameCommand, newName);
            NewNameBar.IsVisible = false;
            NameInputBox.Text = string.Empty;
        }
    }
    

    private void ListView(object? sender = null, RoutedEventArgs? e = null)
    {
        FileDisplay.ItemsPanel = _previousPanel = _listViewPanel;
        FileDisplay.ItemTemplate = _previousTemplate = _listViewTemplate;
        SetHorizontalScrolling(true);
        AsterSettings.DisplayMode = DisplayMode.ListView;
    }
    
    private void IconView(object? sender = null, RoutedEventArgs? e = null)
    {
        FileDisplay.ItemsPanel = _previousPanel = _iconViewPanel;
        FileDisplay.ItemTemplate = _previousTemplate = _iconViewTemplate;
        SetHorizontalScrolling(false);
        AsterSettings.DisplayMode = DisplayMode.IconView;
    }

    private void SetHorizontalScrolling(bool enabled) =>
        FileContentScrollViewer.HorizontalScrollBarVisibility = enabled
            ? ScrollBarVisibility.Auto
            : ScrollBarVisibility.Disabled;

    private async void OpenSettings(object sender, RoutedEventArgs e)
    {
        SettingsWindow settingsWindow = new();
        await settingsWindow.ShowDialog(this);
        ApplyShortcutBindings();
    }

    private void SuppressHotKeys()
    {
        KeyBindings.Clear();
        foreach (Button button in _buttonHotKeys.Keys)
            button.HotKey = null;
    }
    
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        if (e.Source is TextBox)
            SuppressHotKeys();
    }

    private void RestoreHotKeys()
    {
        KeyBindings.AddRange(_keyBindings);
        foreach ((Button button, KeyGesture? gesture) in _buttonHotKeys)
            button.HotKey = gesture;
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        if (e.Source is TextBox)
            RestoreHotKeys();
    }

    private void TunnelKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Source is TextBox editor && editor.Classes.Contains("InlineNameEditor"))
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                CommitInlineName(editor);
            }
            else if (e.Key == Key.Escape)
            {
                e.Handled = true;
                if (editor.DataContext is FileSystemEntryViewModel entry)
                {
                    entry.IsRenaming = false;
                    FocusSink.Focus();
                }
            }
            return;
        }

        switch (e)
        {
            case { Key: Key.Enter }:
                OnEnterPressed(e);
                return;
            case { Key: Key.Escape }:
                OnEscapePressed(e);
                return;
        }

        if (
            e.Key == _searchGesture.Key
            && e.KeyModifiers == _searchGesture.KeyModifiers
            && (
                _searchGesture.KeyModifiers != KeyModifiers.None
                || FocusManager?.GetFocusedElement() is not TextBox
            )
        )
        {
            OnCtrlFPressed(e);
            return;
        }

        if (
            e.Key is not (Key.Up or Key.Down or Key.Left or Key.Right)
            || FileDisplay.IsKeyboardFocusWithin
            || FocusManager?.GetFocusedElement() is TextBox
        )
            return;

        if (FileDisplay.ItemCount > 0)
        {
            FileDisplay.SelectedIndex = 0;
            FileDisplay.ContainerFromIndex(0)?.Focus();
        }
        e.Handled = true;
    }

    private void CommitInlineName(TextBox editor)
    {
        if (
            _viewModel is null
            || editor.DataContext is not FileSystemEntryViewModel entry
            || !entry.IsRenaming
        )
            return;

        string newName = (editor.Text ?? string.Empty).Trim();
        entry.IsRenaming = false;
        FocusSink.Focus();
        if (
            string.IsNullOrWhiteSpace(newName)
            || string.Equals(newName, entry.Name, StringComparison.Ordinal)
        )
            return;

        _viewModel.SelectedFiles.Clear();
        _viewModel.SelectedFiles.Add(entry);
        ExecuteCommand(_viewModel.RenameCommand, newName);
    }

    private void OnCtrlFPressed(KeyEventArgs e)
    {
        e.Handled = true;
        if (SearchBox.IsFocused)
            ClearFocus();
        else
            SearchBox.Focus();
    }

    private void ClearFocus()
    {
        FocusSink.Focus();
        SpecialsListBox.SelectedItems?.Clear();
        QuickAccessListBox.SelectedItems?.Clear();
        DrivesListBox.SelectedItems?.Clear();
    }

    private void OnEnterPressed(KeyEventArgs e)
    {
        e.Handled = true;
        if (NewNameBar.IsVisible)
        {
            if (NewNameBar.IsVisible)
                NameEntered();

            return;
        }

        if (PathBox.IsFocused)
        {
            if (PathBox.Text is string path)
                ExecuteCommand(_viewModel?.SetNewLocationCommand, path);
            ClearFocus();
            return;
        }

        if (_viewModel is not null)
        {
            if (SearchBox.IsFocused && !string.IsNullOrWhiteSpace(SearchBox.Text))
            {
                ExecuteCommand(_viewModel.SearchCommand, SearchBox.Text);
                ClearFocus();
            }
            else if (_viewModel.SelectedFiles.Count == 1)
                ExecuteCommand(_viewModel.OpenEntryCommand, _viewModel.SelectedFiles[0]);
            else if (_viewModel.SelectedFiles.Count > 1)
                ExecuteCommand(_viewModel.OpenEntriesCommand);
        }
    }

    private void OnEscapePressed(KeyEventArgs e)
    {
        e.Handled = true;
        _viewModel?.SelectedFiles.Clear();
        ClearFocus();
    }

    private static void ExecuteCommand(ICommand? command, object? parameter = null)
    {
        if (command?.CanExecute(parameter) == true)
            command.Execute(parameter);
    }
    
    private void OnClosing(object? sender, WindowClosingEventArgs? e)
    {
        _viewModel?.Dispose();
        AsterSettings.SaveSettings();
    }
}
