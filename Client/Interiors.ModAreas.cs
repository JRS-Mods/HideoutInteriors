using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HideoutInteriors
{
    /// <summary>
    /// Areas of other mods' (a dog's kennel): a root the mod builds, each of whose children with something to see is one
    /// thing. Its things move like an area's: kept against the root (so they go wherever the mod puts the root), always
    /// with their own area (never given to another, or set free), hidden, sized or sent back like the hideout's own.
    /// They're kept in the items file under "@" and the mod's key; they come back when the mod adds its area again.
    /// They can't be copied: they're the mod's, with the mod's workings in them.
    /// </summary>
    internal static partial class Interiors
    {
        private const string ModAreaPrefix = "@";

        private sealed class ModArea { public string Name; public Transform Root; }
        private static readonly Dictionary<string, ModArea> modAreas = new Dictionary<string, ModArea>();

        internal static void AddModArea(string key, string name, Transform root)
        {
            if (string.IsNullOrEmpty(key) || root == null) return;
            string type = ModAreaPrefix + key.Replace('/', '_');
            bool known = modAreas.TryGetValue(type, out ModArea had) && had.Root == root;
            // The same root under another key (the mod gave it to someone else): only the newest counts.
            foreach (string other in modAreas.Where(p => p.Key != type && p.Value.Root == root).Select(p => p.Key).ToList())
            {
                modAreas.Remove(other);
                ForgetModThings(other);
            }
            modAreas[type] =new ModArea { Name = string.IsNullOrEmpty(name) ? key : name, Root = root };
            // Built again (a new level): what was found under it before is gone or replaced.
            ForgetModThings(type);
            ThingsChanged();
            if (!known) Plugin.Log.LogInfo($"Decor: '{name}' is an area of another mod's.");
            if (style != null && !raidCopy) PlaceItems(type);
        }

        internal static void RemoveModArea(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            string type = ModAreaPrefix + key.Replace('/', '_');
            if (!modAreas.Remove(type)) return;
            ForgetModThings(type);
            ThingsChanged();
        }

        private static void ForgetModThings(string type)
        {
            string prefix = type + "/";
            foreach (string key in resolved.Keys.Where(k => k.StartsWith(prefix, System.StringComparison.Ordinal)).ToList())
            {
                if (resolved[key] != null) keyOf.Remove(resolved[key]);
                resolved.Remove(key);
            }
            foreach (Transform gone in keyOf.Where(p => p.Key == null).Select(p => p.Key).ToList()) keyOf.Remove(gone);
        }

        private static bool IsModType(string type) => type != null && type.StartsWith(ModAreaPrefix, System.StringComparison.Ordinal);

        private static bool IsModKey(string key) => key != null && IsModType(AreaTypeOf(key));

        private static Transform ModRoot(string type) => type != null && modAreas.TryGetValue(type, out ModArea a) && a.Root != null ? a.Root : null;

        private static bool IsModRoot(Transform t) => t != null && modAreas.Values.Any(a => a.Root == t);

        private static string ModAreaName(string type) => modAreas.TryGetValue(type, out ModArea a) ? a.Name : "another mod's area";

        /// <summary>
        /// True if 'part' is in one of the mods' areas; 'thing' is the thing it's part of (null for what's nothing to see:
        /// a lamp, a trigger), 'type' the area.
        /// </summary>
        private static bool InModArea(Transform part, out Transform thing, out string type)
        {
            thing = null; type = null;
            if (part == null || modAreas.Count == 0) return false;
            foreach (var pair in modAreas)
            {
                Transform root = pair.Value.Root;
                if (root == null || !part.IsChildOf(root)) continue;
                type = pair.Key;
                if (part == root) return true;
                Transform t = part;
                while (t.parent != root) t = t.parent;
                if (IsModThing(t)) thing = t;
                return true;
            }
            return false;
        }

        private static bool IsModThing(Transform t) =>
            !NotAThing(t) && (t.GetComponentsInChildren<MeshFilter>(true).Any(f => f.GetComponent<MeshRenderer>() != null) || t.GetComponentInChildren<SkinnedMeshRenderer>(true) != null);

        // The things of every mod's area (showing ones only, if asked).
        private static IEnumerable<Transform> ModThings(bool showingOnly)
        {
            foreach (ModArea a in modAreas.Values.ToList())
            {
                if (a.Root == null || (showingOnly && !a.Root.gameObject.activeInHierarchy)) continue;
                foreach (Transform child in a.Root)
                    if ((!showingOnly || child.gameObject.activeInHierarchy) && IsModThing(child)) yield return child;
            }
        }

        private static void PlaceModAreas()
        {
            foreach (string type in modAreas.Keys.ToList())
                if (ModRoot(type) != null) PlaceItems(type);
        }

        /// <summary>
        /// A mod's thing the mouse's ray goes into before 'reach' (they often have no colliders to be hit): the nearest.
        /// </summary>
        private static bool ModThingOnRay(Ray ray, float reach, out Transform thing, out Bounds box)
        {
            thing = null; box = default;
            float nearest = reach;
            foreach (Transform t in ModThings(true))
            {
                if (IsLocked(t) || !Bounds(t, out Bounds b) || !b.IntersectRay(ray, out float d) || d > nearest) continue;
                nearest = d; thing = t; box = b;
            }
            return thing != null;
        }
    }
}
