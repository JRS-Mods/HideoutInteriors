using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace HideoutInteriors
{
    /// <summary>
    /// The kept files changed by something else while the hideout's up: in a hideout shared between players, the mod that shares
    /// it writes another player's things and decorations here as they save them. Once a second (never in decor mode, where this
    /// player's own changes are being made) the files are looked at, and if they've been written since they were read or saved
    /// here, the hideout's made to match them: only what differs is touched, and nothing's saved back.
    /// </summary>
    internal static partial class Interiors
    {
        private static DateTime itemsStamp, decorStamp;
        private static float nextKeptLook;

        // ---- what's being carried, shown to the other players as it moves (and theirs shown here) ----------------------

        // A thing as both games know it: a decoration by its id, one of the hideout's own things by its key. Null for one that
        // isn't kept yet (a copy just made, still being carried): the others see it once it's put down.
        private static string LiveKey(Transform t)
        {
            if (t == null) return null;
            DecorTag tag = t.GetComponent<DecorTag>();
            if (tag != null) return tag.Id != null && decorLayout.ContainsKey(tag.Id) ? "decor:" + tag.Id : null;
            return keyOf.TryGetValue(t, out string key) && key != null ? "item:" + key : null;
        }

        private static Transform ByLiveKey(string key)
        {
            if (key == null) return null;
            if (key.StartsWith("decor:", StringComparison.Ordinal)) return decorObjects.TryGetValue(key.Substring(6), out Transform d) ? d : null;
            if (key.StartsWith("item:", StringComparison.Ordinal)) return Resolve(key.Substring(5));
            return null;
        }

        /// <summary>What's being carried or turned in decor mode just now, each by its key, with where it is.</summary>
        internal static List<KeyValuePair<string, Pose>> CarriedNow()
        {
            var list = new List<KeyValuePair<string, Pose>>();
            if (!decorOn || raidCopy) return list;
            void Add(Transform t)
            {
                string key = LiveKey(t);
                if (key != null) list.Add(new KeyValuePair<string, Pose>(key, new Pose(t.position, t.rotation)));
            }
            if (dragging) foreach (Carry c in carrying) Add(c.Thing);
            else if (axisDrag >= 0) foreach (var (thing, _, _) in axisStart) Add(thing);
            return list;
        }

        /// <summary>Where a thing (by its key) is just now. False if it isn't in the hideout.</summary>
        internal static bool PoseOf(string key, out Pose pose)
        {
            pose = default;
            Transform t = raidCopy ? null : ByLiveKey(key);
            if (t == null) return false;
            pose = new Pose(t.position, t.rotation);
            return true;
        }

        // The culled parts of the things being shown moved, found once each.
        private static readonly Dictionary<Transform, CullingObject[]> liveCulled = new Dictionary<Transform, CullingObject[]>();

        /// <summary>
        /// Another player's carried thing, shown here where they have it. Nothing's saved: their put-down comes in the kept files.
        /// False if it isn't here, or this player's decorating (their own changes are being made).
        /// </summary>
        internal static bool ShowCarried(string key, Pose pose)
        {
            if (decorOn || raidCopy) return false;
            Transform t = ByLiveKey(key);
            if (t == null) return false;
            t.SetPositionAndRotation(pose.position, pose.rotation);
            if (CullingManager.Instance != null)
            {
                if (!liveCulled.TryGetValue(t, out CullingObject[] culled))
                {
                    if (liveCulled.Count > 64) liveCulled.Clear();
                    liveCulled[t] = culled = t.GetComponentsInChildren<CullingObject>(true);
                }
                foreach (CullingObject c in culled) if (c != null) try { CullingManager.Instance.UpdateSphere(c); } catch (Exception) { }
            }
            return true;
        }

        /// <summary>The kept files have just been written by something else: looked at on the next frame.</summary>
        internal static void KeptWritten() => nextKeptLook = 0;

        private static DateTime WrittenAt(string path)
        {
            try { return path != null && File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue; }
            catch (Exception) { return DateTime.MinValue; }
        }

        // The kept files as read or written here just now.
        private static void Stamped()
        {
            itemsStamp = WrittenAt(itemsFile);
            decorStamp = WrittenAt(decorFile);
        }

        private static Dictionary<string, T> ReadKept<T>(string path)
        {
            if (path == null || !File.Exists(path)) return new Dictionary<string, T>();
            return JsonConvert.DeserializeObject<Dictionary<string, T>>(File.ReadAllText(path)) ?? new Dictionary<string, T>();
        }

        // Now: as decor mode opens, so what's edited is what's there (five times a second otherwise, so someone else's change shows
        // as soon as it's written here: only the files' dates are looked at; never in decor mode).
        private static void KeptTick(bool now = false)
        {
            if (decorOn || raidCopy || profileId == null || itemsFile == null || (!now && Time.unscaledTime < nextKeptLook)) return;
            nextKeptLook = Time.unscaledTime + .2f;
            if (WrittenAt(itemsFile) == itemsStamp && WrittenAt(decorFile) == decorStamp) return;
            Dictionary<string, ItemPlacement> items;
            Dictionary<string, DecorRecord> decor;
            try
            {
                items = ReadKept<ItemPlacement>(itemsFile);
                decor = ReadKept<DecorRecord>(decorFile);
            }
            catch (Exception e)
            {
                // Mid-write, most likely: looked at again when it's written next.
                Plugin.Log.LogWarning($"Decor: the kept files have changed but couldn't be read just now ({e.Message}); the hideout's left as it is.");
                Stamped();
                return;
            }
            Stamped();
            // As LoadItems reads them: 1.4.0 files kept a thing with its own area or in the hideout.
            foreach (var entry in items)
                if (entry.Value != null && entry.Value.Owner == null) entry.Value.Owner = entry.Value.WithArea ? AreaTypeOf(entry.Key) : "";
            if (SameJson(items, itemLayout) && SameJson(decor, decorLayout)) return;
            // Undo can't go back past someone else's change.
            ForgetHistory();
            MatchLayout(items, decor);
            // Some things wait for their areas to set themselves up, as on coming in.
            settleUntil = Mathf.Max(settleUntil, Time.unscaledTime + 5);
            Plugin.Log.LogInfo($"Decor: changed by someone else; the hideout shows it now ({itemLayout.Count} thing(s) moved or hidden, {decorLayout.Count} decoration(s)).");
        }
    }
}
