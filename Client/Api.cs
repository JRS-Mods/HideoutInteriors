namespace HideoutInteriors
{
    /// <summary>
    /// For a mod that loads the hideout's scene as a raid map: the playing profile's arrangement of the
    /// hideout, as text to keep or send to the other players in the raid, and that put into the raid's copy of the hideout.
    /// Reference HideoutInteriors.dll, or find these by name, and call them only where the mod is installed.
    /// </summary>
    public static class HideoutInteriorsApi
    {
        /// <summary>The things the playing profile has moved, given away or hidden, and its decorations. Call it in the raid, as the map loads.</summary>
        public static string RaidCopySnapshot() => Interiors.RaidSnapshot();

        /// <summary>
        /// Puts a <see cref="RaidCopySnapshot"/> (this player's, or the host's in co-op) into the hideout scene that's loaded as
        /// the raid's map, after its areas are where they'll stand. It all goes with the raid; the hideout's own files are left alone.
        /// Since 1.0.0 the mod also does this by itself a few seconds into a raid on a hideout ("Show my layout in hideout raids"):
        /// calling this, before or after, replaces what that put in, so a mod that moves the areas should still call it.
        /// </summary>
        public static void BuildRaidCopy(string snapshot) => Interiors.BuildRaidCopy(snapshot);

        /// <summary>
        /// Adds a thing of your mod's to decor mode's panel, under <paramref name="kind"/>: one of the panel's tabs (Storage,
        /// Furniture, Lighting, Electronics, Kitchen, Building &amp; tools, Junk or Other: "Tools" and "Building" go under Building &amp; tools), or a name of your own, which becomes a tab of its own
        /// after those. <paramref name="make"/> builds one, which the copies are taken from: its look and lights are kept, and
        /// the copies get one box collider round them on its layer. Placed ones are kept by <paramref name="key"/>, so call
        /// this every game, at startup.
        /// </summary>
        public static void AddDecor(string key, string name, string kind, System.Func<UnityEngine.GameObject> make) => Interiors.AddExtra(key, name, kind, make);

        /// <summary>
        /// As <see cref="AddDecor(string, string, string, System.Func{UnityEngine.GameObject})"/>, but a hideout can only have
        /// <paramref name="limit"/> of it: the panel shows how many are in, and won't put in more (0: no limit).
        /// </summary>
        public static void AddDecor(string key, string name, string kind, System.Func<UnityEngine.GameObject> make, int limit) => Interiors.AddExtra(key, name, kind, make, limit);

        /// <summary>The ones of yours (by the key you added it with) placed in the hideout or the raid's copy of it right now.</summary>
        public static System.Collections.Generic.List<UnityEngine.Transform> DecorOf(string key) => Interiors.PlacedExtras(key);

        /// <summary>
        /// An area of your mod's in the hideout (a kennel, a workbench): <paramref name="root"/>'s children with something
        /// to see are each a thing that decor mode can move, turn, size or hide, like the hideout's own. Where they're put
        /// is kept against <paramref name="root"/> under <paramref name="key"/> (with the playing profile), so they go
        /// wherever you move the root, and stay with this area (they're never given to another, and can't be copied).
        /// Call it each time the root's children are built (every hideout visit, after a rebuild): what was kept is put
        /// back then. Name the children the same each time; children of the same name are told apart by their order.
        /// <paramref name="name"/> is what decor mode calls the area ("Rex's kennel").
        /// </summary>
        public static void AddArea(string key, string name, UnityEngine.Transform root) => Interiors.AddModArea(key, name, root);

        /// <summary>The area added with <paramref name="key"/> is gone (what was kept for it is kept for next time).</summary>
        public static void RemoveArea(string key) => Interiors.RemoveModArea(key);

        // ---- a hideout shared between players: what one carries, shown to the others as it moves ----

        /// <summary>
        /// What's being carried (or turned with the handles) in decor mode just now: each thing by a key both players' games
        /// know it by, with where it is. Empty when nothing is. A copy just made isn't in it until it's put down.
        /// </summary>
        public static System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, UnityEngine.Pose>> Carried() => Interiors.CarriedNow();

        /// <summary>Where a thing (by its key from <see cref="Carried"/>) is just now. False if it isn't in the hideout.</summary>
        public static bool PoseOf(string key, out UnityEngine.Pose pose) => Interiors.PoseOf(key, out pose);

        /// <summary>
        /// Another player's carried thing (by its key from their <see cref="Carried"/>), shown here where they have it. Nothing's
        /// saved: where they put it down comes in the kept files. False if it isn't here, or this player is decorating.
        /// </summary>
        public static bool ShowCarried(string key, UnityEngine.Pose pose) => Interiors.ShowCarried(key, pose);

        /// <summary>The kept files have just been written by something else: looked at on the next frame, not in a fifth of a second.</summary>
        public static void KeptWritten() => Interiors.KeptWritten();
    }
}
