using System;
using System.Reflection;
using EFT;
using EFT.Hideout;
using EFT.InputSystem;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace HideoutInteriors
{
    internal static partial class Interiors
    {
        /// <summary>Each on its own: one the game changed doesn't take the others with it.</summary>
        internal static void Patch()
        {
            screenHooked = Enable(new ScreenShownPatch(), "the hideout's screen is looked for every couple of seconds instead");
            Enable(new CommandPatch(), "Escape may leave the hideout");
            Enable(new EdgePanPatch(), "the view may move at the screen's edges in decor mode");
            Enable(new MovePatch(), "the camera may move while you type");
            Enable(new RotatePatch(), "the camera may turn while you type");
            Enable(new PlayerInputPatch(), "the player may walk while a screen's used in first person");
        }

        private static bool Enable(ModulePatch patch, string without)
        {
            try { patch.Enable(); return true; }
            catch (Exception e) { Plugin.Log.LogWarning($"{patch.GetType().Name} couldn't be set up, so {without}: {e.Message}"); return false; }
        }

        private sealed class ScreenShownPatch : ModulePatch
        {
            protected override MethodBase GetTargetMethod() => AccessTools.GetDeclaredMethods(typeof(HideoutScreenRear))
                .Find(m => m.Name == nameof(HideoutScreenRear.Show) && m.GetParameters().Length >= 2 && m.GetParameters()[1].ParameterType == typeof(HideoutPlayerOwner));

            [PatchPrefix]
            private static void Prefix(HideoutScreenRear __instance, HideoutPlayerOwner playerOwner) => ScreenShown(__instance, playerOwner);
        }

        private sealed class CommandPatch : ModulePatch
        {
            protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(HideoutScreenOverlay), nameof(HideoutScreenOverlay.TranslateCommand));

            [PatchPrefix]
            private static bool Prefix(ECommand command, ref InputNode.ETranslateResult __result) => Command(command, ref __result);
        }

        private sealed class EdgePanPatch : ModulePatch
        {
            protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(FreeSpaceCameraMover), nameof(FreeSpaceCameraMover.MoveAccordingMousePosition));

            [PatchPrefix]
            private static bool Prefix() => EdgePan();
        }

        // While the search box has the keyboard, the overview's keys (WASD, Q and E) leave the camera alone.
        private sealed class MovePatch : ModulePatch
        {
            protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(FreeSpaceCameraMover), nameof(FreeSpaceCameraMover.Move), new[] { typeof(Vector3) });

            [PatchPrefix]
            private static bool Prefix() => NotTyping();
        }

        private sealed class RotatePatch : ModulePatch
        {
            protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(FreeSpaceCameraMover), nameof(FreeSpaceCameraMover.Rotate));

            [PatchPrefix]
            private static bool Prefix() => NotTyping();
        }

        // Using a screen in first person: the player stands still and the mouse is free.
        private sealed class PlayerInputPatch : ModulePatch
        {
            protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(InputNode), nameof(InputNode.TranslateInput));

            [PatchPrefix]
            private static bool Prefix(InputNode __instance, ref Il2CppStructArray<float> axes, ref ECursorResult shouldLockCursor) => PlayerInput(__instance, axes, ref shouldLockCursor);
        }
    }
}
