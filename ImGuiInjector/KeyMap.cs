using System;
using System.Collections.Generic;
using ImGuiNET;
using UnityEngine.InputSystem;

namespace ImGuiInjector;

internal static class KeyMap
{
    private static readonly Dictionary<string, string> Renamed = new()
    {
        ["Backquote"] = "GraveAccent",
        ["Quote"] = "Apostrophe",
        ["Equals"] = "Equal",
        ["ContextMenu"] = "Menu",
        ["NumpadPlus"] = "KeypadAdd",
        ["NumpadMinus"] = "KeypadSubtract",
        ["NumpadPeriod"] = "KeypadDecimal",
        ["NumpadEquals"] = "KeypadEqual"
    };

    public static readonly (Key Key, ImGuiKey Target)[] Keys = Build();

    private static (Key, ImGuiKey)[] Build()
    {
        var keys = new List<(Key, ImGuiKey)>();

        for (var key = Key.Space; key <= Key.F12; key++)
        {
            var name = key.ToString();
            if (!Renamed.TryGetValue(name, out var target))
                target = name.Replace("Digit", "_").Replace("Numpad", "Keypad");

            if (Enum.TryParse<ImGuiKey>(target, out var result))
                keys.Add((key, result));
        }

        keys.Add((Key.LeftMeta, ImGuiKey.LeftSuper));
        keys.Add((Key.RightMeta, ImGuiKey.RightSuper));

        return keys.ToArray();
    }
}
