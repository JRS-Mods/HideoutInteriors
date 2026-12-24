using System;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using SPTushonka.Reflection.Il2Cpp;
using UnityEngine;

namespace HideoutInteriors
{
    /// <summary>
    /// Hideout Interiors: decor mode for the hideout's overview. Point at the hideout's things to outline them, select a few,
    /// move and turn them (arrows, rings or by dragging), give them to another area or to none, hide them, and put in copies
    /// of anything the hideout has. Works with or without Hideout Extensions.
    /// </summary>
    [BepInPlugin(Id, "JRS-HideoutInteriors", Version)]
    // Loaded after Fika where it's installed, so the co-op link finds it.
    [BepInDependency("com.fika.core", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Plugin : BasePlugin
    {
        public const string Id = "jrs.hideoutinteriors";
        public const string Version = "2.0.0";
        internal static new ManualLogSource Log;
        internal static string Folder;

        public override void Load()
        {
            Log = base.Log;
            Folder = System.IO.Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
            Il2CppInjection.RegisterAll(typeof(Plugin).Assembly, Log);
            Interiors.Bind(Config);
            Interiors.Patch();
            Interiors.LoadLink();
            Runner runner = AddComponent<Runner>();
            // OnGUI draws with GUI only (no GUILayout): its layout pass, run every frame everywhere, isn't needed.
            runner.useGUILayout = false;
            Log.LogInfo($"Hideout Interiors {Version} loaded.");
#if SELFTEST
            Interiors.SelfTestStart(runner);
#endif
        }
    }

    /// <summary>The plugin's frames: a BepInEx 6 plugin isn't a component itself.</summary>
    internal sealed class Runner : MonoBehaviour
    {
        public Runner(IntPtr pointer) : base(pointer) { }

        private void Update()
        {
#if SELFTEST
            Interiors.SelfTestTick();
#endif
            Interiors.Tick();
            Interiors.ShareTick();
        }

        // What a click or the use key would do to the poster, screen or computer pointed at.
        private void OnGUI() => Interiors.QuickGui();
    }
}
