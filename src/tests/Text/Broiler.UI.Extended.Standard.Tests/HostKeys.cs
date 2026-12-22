using Broiler.Input;
using Broiler.Input.Keyboard;
using Broiler.Input.Text;

namespace Broiler.UI.Standard.Tests;

/// <summary>
/// Key presses as the hosts really send them. Hosts name and number the same key differently, and a control has to
/// know it from all of them.
/// </summary>
internal static class HostKeys
{
    public static readonly string[] Hosts =
    [
        "StandardLegacyGraphicsInputAdapter", "Broiler.Input.Keyboard.Windows", "Broiler.Hosting.Linux",
        "Broiler.Input.Keyboard.Linux", "Broiler.Code on Linux", "Broiler.Hosting.Android", "a browser",
    ];

    // What Windows, Linux and Android number the key.
    private static readonly Dictionary<string, (int Windows, int Linux, int Android)> Codes = new()
    {
        ["Left"] = (37, 105, 21), ["Right"] = (39, 106, 22), ["Up"] = (38, 103, 19), ["Down"] = (40, 108, 20),
        ["Home"] = (36, 102, 122), ["End"] = (35, 107, 123), ["PageUp"] = (33, 104, 92), ["PageDown"] = (34, 109, 93),
        ["Backspace"] = (8, 14, 67), ["Delete"] = (46, 111, 112), ["Enter"] = (13, 28, 66), ["Tab"] = (9, 15, 61),
        ["Escape"] = (27, 1, 111), ["Space"] = (32, 57, 62), ["F3"] = (114, 61, 133), ["F10"] = (121, 68, 140),
        ["A"] = (65, 30, 29), ["B"] = (66, 48, 30), ["C"] = (67, 46, 31), ["F"] = (70, 33, 34), ["V"] = (86, 47, 50),
        ["X"] = (88, 45, 52), ["Y"] = (89, 21, 53), ["Z"] = (90, 44, 54),
    };

    /// <summary>
    /// Keys of Linux and Android with their codes there. Windows has another key under each of these codes.
    /// </summary>
    public static TheoryData<string, int> SharedCodes => new()
    {
        { "Quote", 40 }, // Linux; the down arrow
        { "Semicolon", 39 }, // Linux; the right arrow
        { "Equal", 13 }, // Linux; Enter
        { "BracketRight", 27 }, // Linux; Escape
        { "C", 46 }, // Linux, as Broiler.Code names it; Delete
        { "7", 8 }, // the same; Backspace
        { "KeyL", 40 }, // Android; the down arrow
        { "KeyR", 46 }, // Android; Delete
        { "Digit1", 8 }, // Android; Backspace
        { "Digit2", 9 }, // Android; Tab
        { "Digit6", 13 }, // Android; Enter
    };

    /// <summary>A press such as "Down" or "Ctrl+Shift+Z" as the host sends it.</summary>
    public static UiInputEvent Press(string host, string press)
    {
        string[] parts = press.Split('+');
        KeyboardModifierState modifiers = KeyboardModifierState.None;
        if (parts.Contains("Ctrl"))
            modifiers |= KeyboardModifierState.Control;
        if (parts.Contains("Shift"))
            modifiers |= KeyboardModifierState.Shift;

        string key = parts[^1];
        (int windows, int linux, int android) = Codes[key];
        string full = key.Length == 1 ? "Key" + key : key is "Left" or "Right" or "Up" or "Down" ? "Arrow" + key : key;
        return host switch
        {
            "StandardLegacyGraphicsInputAdapter" => Key($"VirtualKey:{windows}", windows, modifiers),
            "Broiler.Input.Keyboard.Windows" => Key(full, windows, modifiers),
            "Broiler.Hosting.Linux" => Key(key, key[0] == 'F' && key.Length > 1 ? linux : windows, modifiers),
            "Broiler.Input.Keyboard.Linux" => Key(full, linux, modifiers),
            "Broiler.Code on Linux" => Key(key.Length == 1 ? key : full, linux, modifiers),
            "Broiler.Hosting.Android" => Key(full, android, modifiers),
            "a browser" => Key(key.Length == 1 && !parts.Contains("Shift") ? key.ToLowerInvariant() : key, windows, modifiers),
            _ => throw new ArgumentOutOfRangeException(nameof(host), host, null),
        };
    }

    public static UiInputEvent Key(string name, int code, KeyboardModifierState modifiers = KeyboardModifierState.None) =>
        UiInputEvent.FromKeyboardKey(new KeyboardKeyEvent(
            Header(), KeyboardKey.FromName(name), KeyboardKeyTransition.Down, modifiers, code, 0, 1, false, false, Source: InputEventSource.Synthetic));

    public static UiInputEvent Text(string text) => UiInputEvent.FromTextInput(new TextInputEvent(Header(), text, InputEventSource.Synthetic));

    private static InputEventHeader Header() =>
        new(InputDeviceId.FromOpaqueValue("keyboard"), new InputTimestamp(1, TimeSpan.TicksPerSecond, "keys"), 1);
}
