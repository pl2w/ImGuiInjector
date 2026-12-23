using BepInEx;
using BepInEx.Logging;
using UnityEngine;

namespace ImGuiInjector;

[BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
public class Plugin : BaseUnityPlugin
{
    public static ManualLogSource Log;
    
    void Awake()
    {
        Log = Logger;
        
        var go = new GameObject("ImGuiHost");
        DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<ImGuiHost>();
    }
}

public static class PluginInfo
{
    public const string Guid = "xyz.pl2w.imguiinjector";
    public const string Name = "ImGuiInjector";
    public const string Version = "1.1.0";
}