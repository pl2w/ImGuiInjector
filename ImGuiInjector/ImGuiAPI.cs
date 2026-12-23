using System;
using System.Collections.Generic;
using ImGuiNET;

namespace ImGuiInjector;

public static class ImGuiAPI
{
    private class Entry
    {
        public string Id; 
        public Action Draw; 
        public bool Faulted;
    }
    
    private static readonly List<Entry> Entries = [];

    public static bool Visible { get; set; } = true;
    public static bool WantCaptureMouse    => ImGui.GetIO().WantCaptureMouse;
    public static bool WantCaptureKeyboard => ImGui.GetIO().WantCaptureKeyboard;

    public static void Register(string id, Action draw)
    {
        Unregister(id);
        Entries.Add(new Entry
        {
            Id = id, 
            Draw = draw
        });
    }

    public static void Unregister(string id) => Entries.RemoveAll(e => e.Id == id);

    internal static void DrawAll()
    {
        foreach (var e in Entries.ToArray())
        {
            if (e.Faulted) 
                continue;

            try
            {
                e.Draw();
            }
            catch (Exception ex)
            {
                e.Faulted = true;
                Plugin.Log.LogError($"'{e.Id}' threw and was disabled: {ex}");
            }
        }
    }
}