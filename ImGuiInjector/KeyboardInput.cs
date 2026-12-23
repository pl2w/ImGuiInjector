using System;
using ImGuiNET;
using UnityEngine.InputSystem;

namespace ImGuiInjector;

internal sealed class KeyboardInput : IDisposable
{
    private Keyboard _keyboard;

    public void Update()
    {
        Listen(Keyboard.current);

        if (_keyboard == null)
            return;

        var io = ImGui.GetIO();
        io.AddKeyEvent(ImGuiKey.ModCtrl, _keyboard.ctrlKey.isPressed);
        io.AddKeyEvent(ImGuiKey.ModShift, _keyboard.shiftKey.isPressed);
        io.AddKeyEvent(ImGuiKey.ModAlt, _keyboard.altKey.isPressed);

        foreach (var (key, target) in KeyMap.Keys)
            io.AddKeyEvent(target, _keyboard[key].isPressed);
    }

    public void Dispose() => Listen(null);

    private void Listen(Keyboard keyboard)
    {
        if (keyboard == _keyboard)
            return;

        if (_keyboard != null)
            _keyboard.onTextInput -= OnTextInput;

        _keyboard = keyboard;

        if (_keyboard != null)
            _keyboard.onTextInput += OnTextInput;
    }

    private static void OnTextInput(char character) => ImGui.GetIO().AddInputCharacterUTF16(character);
}
