using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;

namespace Aster.Core.Models;

public enum HotkeyAction
{
    GoBack,
    GoForward,
    Reload,
    OpenTerminal,
    NewFile,
    NewDirectory,
    Cut,
    Copy,
    Paste,
    Rename,
    MoveToTrash,
    PermanentlyDelete,
    Undo,
    Redo,
    SelectAll,
    SelectNone,
    InvertSelection,
    GoUp,
    Preview,
    Search,
}

public enum HotkeyTarget
{
    Button,
    KeyBinding,
    WindowHandler,
}

public sealed record HotkeyDefinition(
    HotkeyAction Action,
    string Description,
    KeyGesture DefaultGesture,
    HotkeyTarget Target
);

public static class HotkeyCatalog
{
    public static IReadOnlyList<HotkeyDefinition> Definitions { get; } =
    [
        new(HotkeyAction.GoBack, "Go back", new(Key.Left, KeyModifiers.Alt), HotkeyTarget.Button),
        new(HotkeyAction.GoForward, "Go forward", new(Key.Right, KeyModifiers.Alt), HotkeyTarget.Button),
        new(HotkeyAction.Reload, "Reload current folder", new(Key.F5), HotkeyTarget.Button),
        new(HotkeyAction.OpenTerminal, "Open terminal here", new(Key.F12, KeyModifiers.Shift), HotkeyTarget.Button),
        new(HotkeyAction.NewFile, "Create new file", new(Key.N, KeyModifiers.Control), HotkeyTarget.Button),
        new(HotkeyAction.NewDirectory, "Create new directory", new(Key.N, KeyModifiers.Control | KeyModifiers.Shift), HotkeyTarget.Button),
        new(HotkeyAction.Cut, "Cut selected items", new(Key.X, KeyModifiers.Control), HotkeyTarget.Button),
        new(HotkeyAction.Copy, "Copy selected items", new(Key.C, KeyModifiers.Control), HotkeyTarget.Button),
        new(HotkeyAction.Paste, "Paste items", new(Key.V, KeyModifiers.Control), HotkeyTarget.Button),
        new(HotkeyAction.Rename, "Rename selected item", new(Key.F2), HotkeyTarget.Button),
        new(HotkeyAction.MoveToTrash, "Move to Trash", new(Key.Delete), HotkeyTarget.Button),
        new(HotkeyAction.PermanentlyDelete, "Delete permanently", new(Key.Delete, KeyModifiers.Shift), HotkeyTarget.KeyBinding),
        new(HotkeyAction.Undo, "Undo", new(Key.Z, KeyModifiers.Control), HotkeyTarget.KeyBinding),
        new(HotkeyAction.Redo, "Redo", new(Key.Y, KeyModifiers.Control), HotkeyTarget.KeyBinding),
        new(HotkeyAction.SelectAll, "Select all items", new(Key.A, KeyModifiers.Control), HotkeyTarget.KeyBinding),
        new(HotkeyAction.SelectNone, "Clear selection", new(Key.L, KeyModifiers.Control | KeyModifiers.Shift), HotkeyTarget.KeyBinding),
        new(HotkeyAction.InvertSelection, "Invert selection", new(Key.Multiply), HotkeyTarget.KeyBinding),
        new(HotkeyAction.GoUp, "Go to parent folder", new(Key.Up, KeyModifiers.Alt), HotkeyTarget.KeyBinding),
        new(HotkeyAction.Preview, "Preview selected file", new(Key.Space), HotkeyTarget.KeyBinding),
        new(HotkeyAction.Search, "Search", new(Key.F, KeyModifiers.Control), HotkeyTarget.WindowHandler),
    ];

    public static Dictionary<string, string> CreateDefaultBindings() =>
        Definitions.ToDictionary(
            definition => definition.Action.ToString(),
            definition => FormatGesture(definition.DefaultGesture)
        );

    public static Dictionary<string, string> Normalize(
        IReadOnlyDictionary<string, string>? bindings
    )
    {
        Dictionary<string, string> normalized = new(StringComparer.Ordinal);
        HashSet<(Key Key, KeyModifiers Modifiers)> usedGestures = [];

        foreach (HotkeyDefinition definition in Definitions)
        {
            KeyGesture gesture = definition.DefaultGesture;
            if (
                bindings is not null
                && bindings.TryGetValue(definition.Action.ToString(), out string? configured)
                && TryParseGesture(configured, out KeyGesture parsed)
            )
                gesture = parsed;

            if (!usedGestures.Add((gesture.Key, gesture.KeyModifiers)))
                return CreateDefaultBindings();

            normalized[definition.Action.ToString()] = FormatGesture(gesture);
        }

        return normalized;
    }

    public static KeyGesture GetGesture(
        IReadOnlyDictionary<string, string>? bindings,
        HotkeyAction action
    )
    {
        HotkeyDefinition definition = Definitions.First(item => item.Action == action);
        return bindings is not null
            && bindings.TryGetValue(action.ToString(), out string? configured)
            && TryParseGesture(configured, out KeyGesture gesture)
                ? gesture
                : definition.DefaultGesture;
    }

    public static string GetDisplay(
        IReadOnlyDictionary<string, string>? bindings,
        HotkeyAction action
    ) => FormatGesture(GetGesture(bindings, action));

    public static string FormatGesture(KeyGesture gesture)
    {
        List<string> parts = [];

        if ((gesture.KeyModifiers & KeyModifiers.Control) != 0)
            parts.Add("Ctrl");
        if ((gesture.KeyModifiers & KeyModifiers.Shift) != 0)
            parts.Add("Shift");
        if ((gesture.KeyModifiers & KeyModifiers.Alt) != 0)
            parts.Add("Alt");
        if ((gesture.KeyModifiers & KeyModifiers.Meta) != 0)
            parts.Add("Meta");

        parts.Add(gesture.Key.ToString());
        return string.Join('+', parts);
    }

    public static bool TryParseGesture(string? value, out KeyGesture gesture)
    {
        gesture = new(Key.None);
        if (string.IsNullOrWhiteSpace(value))
            return false;

        string[] parts = value.Split('+', StringSplitOptions.TrimEntries);
        KeyModifiers modifiers = KeyModifiers.None;

        for (int i = 0; i < parts.Length - 1; i++)
        {
            KeyModifiers modifier;
            switch (parts[i].ToUpperInvariant())
            {
                case "CTRL":
                case "CONTROL":
                    modifier = KeyModifiers.Control;
                    break;
                case "SHIFT":
                    modifier = KeyModifiers.Shift;
                    break;
                case "ALT":
                    modifier = KeyModifiers.Alt;
                    break;
                case "META":
                    modifier = KeyModifiers.Meta;
                    break;
                default:
                    return false;
            }

            modifiers |= modifier;
        }

        if (
            !Enum.TryParse(parts[^1], true, out Key key)
            || !Enum.IsDefined(key)
            || IsReservedKey(key)
            || IsModifierKey(key)
        )
            return false;

        gesture = new KeyGesture(key, modifiers);
        return true;
    }

    private static bool IsReservedKey(Key key) => key is Key.None or Key.Enter or Key.Escape;

    private static bool IsModifierKey(Key key) =>
        key is Key.LeftCtrl
            or Key.RightCtrl
            or Key.LeftShift
            or Key.RightShift
            or Key.LeftAlt
            or Key.RightAlt
            or Key.LWin
            or Key.RWin;
}
