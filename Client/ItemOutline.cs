using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using EFT.CameraControl;
using RenderStackStructure.HighlightStructure;
using UnityEngine;
using UnityEngine.Rendering;
using Renderers = Il2CppSystem.Collections.Generic.List<UnityEngine.Renderer>;

namespace HideoutInteriors
{
    /// <summary>
    /// The outline round things pointed at or selected: the game's own (<see cref="Highlight"/> of the render stack, the
    /// white line round an area you point at on the overview), given our things' renderers. While the game outlines an
    /// area of its own (an icon pointed at), it's left alone, and our things come back after.
    /// </summary>
    internal static class ItemOutline
    {
        private static Renderers ours = new Renderers();
        private static bool changed;
        private static Color color = Color.white;
        private static readonly List<Transform> things = new List<Transform>();
        // The game's outline while it has our things, and how thick it was.
        private static Highlight lent;
        private static float gameWidth;
        private const float Width = 3f;

        /// <summary>Outlines these things in this colour (nothing: lets the game's outline go).</summary>
        public static void Set(IList<Transform> those, Color tint)
        {
            bool same = tint == color && those.Count == things.Count;
            for (int i = 0; same && i < those.Count; i++) same = those[i] == things[i];
            if (same) return;
            color = tint;
            things.Clear(); things.AddRange(those);
            ours = new Renderers();
            foreach (Transform t in things)
            {
                if (t == null) continue;
                foreach (Renderer r in t.GetComponentsInChildren<Renderer>(false))
                    if (r.enabled && (r is SkinnedMeshRenderer || (r is MeshRenderer && r.shadowCastingMode != ShadowCastingMode.ShadowsOnly))) ours.Add(r);
            }
            changed = true;
            Apply();
        }

        /// <summary>Every frame: our things are outlined unless the game is outlining one of its areas.</summary>
        public static void Apply()
        {
            Highlight line = null;
            try { line = CameraManager.Instance?.EffectsController?.MeshHighlighter?.TryCast<HighlighterController>()?._highlight?.TryCast<Highlight>(); }
            catch (Exception) { }
            if (line == null) return;
            // The game giving it a target of its own takes our renderers off it.
            bool mine = lent != null && line.Pointer == lent.Pointer && line._useRenderers;
            if (ours.Count == 0)
            {
                if (mine) { line.Target = null; line.Enabled = false; }
                GiveBack();
                return;
            }
            // The game's own (an area pointed at): it goes first.
            if (!mine && line.Enabled && line.Target != null) return;
            if (lent == null || line.Pointer != lent.Pointer)
            {
                GiveBack();
                lent = line;
                gameWidth = line.Profile._lineWidth;
            }
            line.Color = color;
            line.Profile._lineWidth = Width;
            if (!mine || changed) line.SetRenderers(ours.Cast<Il2CppSystem.Collections.Generic.IReadOnlyList<Renderer>>());
            changed = false;
            if (!line.Enabled) line.Enabled = true;
        }

        private static void GiveBack()
        {
            if (lent != null && lent.Profile != null) lent.Profile._lineWidth = gameWidth;
            lent = null;
        }

        /// <summary>No more outlines from us (decor mode closed, the hideout left).</summary>
        public static void Clear()
        {
            things.Clear();
            ours = new Renderers();
            Apply();
        }
    }

    /// <summary>Marks a decoration (a copy of one of the hideout's things put in from decor mode) with its id.</summary>
    internal sealed class DecorTag : MonoBehaviour
    {
        public DecorTag(IntPtr pointer) : base(pointer) { }

        public string Id;
        public string Source;
        // How big against the thing it copies (1 = as the game has it), and that thing's size in the world.
        public float Scale = 1;
        public Vector3 BaseScale = Vector3.one;
        // Stretched along its own X, Y and Z on top of that (1, 1, 1: its own shape).
        public Vector3 Stretch = Vector3.one;
        // Posters and TV screens: the picture or video (a link, or a file in the media folder), the face's size in
        // metres (a height of 0 follows the picture's shape), whether its sound is off and how loud it is (of the
        // settings' video volume).
        public string Media;
        public float Width, Height;
        public bool Muted;
        public float Volume = 1;
        // How bright a screen is (of the settings' screen brightness).
        public float Brightness = 1;
        // A list of pictures or videos it goes through in order (and how long each picture stays), and its frame's style.
        public string[] Playlist;
        public float Interval;
        public int Frame;
        // Its group, name, lock, light and what it does (see ThingMeta).
        public ThingMeta Meta = new ThingMeta();
    }

    /// <summary>
    /// What a thing has on top of where it stands: the group it's locked into, a name of your own, whether it's locked
    /// against picking, how its lights are set, and whether it's open, alive (its animations play), wandering, or (one
    /// of the hideout's own) stopped. Kept with the thing; left out of the file while it's all as it comes.
    /// </summary>
    internal sealed class ThingMeta
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string Group;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string Label;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Locked;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool LightOff;
        // "#rrggbb", or left out for the lamp's own colour.
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string LightColor;
        // How bright against its own (1).
        [System.ComponentModel.DefaultValue(1f)]
        public float LightPower = 1;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Open, Alive, Wander, Still;

        [JsonIgnore]
        public bool IsDefault => Group == null && Label == null && !Locked && !LightOff && LightColor == null && LightPower == 1f && !Open && !Alive && !Wander && !Still;

        public ThingMeta Clone() => (ThingMeta)MemberwiseClone();
    }
}
